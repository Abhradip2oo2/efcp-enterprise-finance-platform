using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Finance;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;

namespace EFCP.FinanceInvoice.Application.Features.Invoices;

public sealed record IdempotentCreateInvoiceResult(InvoiceDetailDto Invoice, bool Replayed);

public interface IInvoiceService
{
    Task<PagedResult<InvoiceSummaryDto>> SearchAsync(InvoiceSearchQuery query, CancellationToken cancellationToken);
    Task<InvoiceDetailDto> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken);
    Task<IdempotentCreateInvoiceResult> CreateDraftAsync(CreateInvoiceRequest request, string? idempotencyKey, CancellationToken cancellationToken);
    Task<InvoiceDetailDto> UpdateDraftAsync(Guid invoiceId, UpdateInvoiceRequest request, CancellationToken cancellationToken);
    Task CancelAsync(Guid invoiceId, string correlationId, CancellationToken cancellationToken);
}

public sealed class InvoiceService : IInvoiceService
{
    private const string CreateEndpointKey = "POST:/api/v1/invoices";
    private const string DefaultBuyerGstStateCode = "27";

    private readonly IInvoiceRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public InvoiceService(
        IInvoiceRepository repository,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    public Task<PagedResult<InvoiceSummaryDto>> SearchAsync(InvoiceSearchQuery query, CancellationToken cancellationToken)
    {
        var normalized = query with
        {
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, 100)
        };
        return _repository.SearchPagedAsync(normalized, cancellationToken);
    }

    public async Task<InvoiceDetailDto> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        await _repository.GetDetailDtoByIdAsync(invoiceId, cancellationToken)
            ?? throw new KeyNotFoundException("Invoice not found.");

    public async Task<IdempotentCreateInvoiceResult> CreateDraftAsync(
        CreateInvoiceRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existingRecord = await _repository.GetIdempotencyRecordAsync(idempotencyKey.Trim(), CreateEndpointKey, cancellationToken);
            if (existingRecord is not null)
            {
                var cachedDto = JsonSerializer.Deserialize<InvoiceDetailDto>(existingRecord.ResponseBodyJson)!;
                return new IdempotentCreateInvoiceResult(cachedDto, Replayed: true);
            }
        }

        var vendor = await _repository.GetVendorByIdAsync(request.VendorId, cancellationToken)
            ?? throw new DomainException("vendor.not_found", "Vendor does not exist in this organization.");
        if (!vendor.IsActive)
            throw new DomainException("vendor.inactive", "Cannot create an invoice for an inactive vendor.");

        var normalizedNumber = request.InvoiceNumber.Trim().ToUpperInvariant();
        if (await _repository.InvoiceNumberExistsForVendorAsync(vendor.Id, normalizedNumber, null, cancellationToken))
            throw new DomainException("invoice.duplicate_number", $"Invoice '{normalizedNumber}' already exists for this vendor.");

        var snapshot = await _repository.GetTenantEntitlementAsync(tenantId, cancellationToken);
        var utcNow = _dateTime.UtcNow;
        if (snapshot is not null && snapshot.MaxMonthlyInvoices > 0)
        {
            var monthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthlyCount = await _repository.CountInvoicesCreatedThisMonthAsync(monthStart, cancellationToken);
            if (monthlyCount >= snapshot.MaxMonthlyInvoices)
                throw new DomainException("subscription.invoice_limit_reached", $"Monthly invoice quota ({snapshot.MaxMonthlyInvoices}) reached.");
        }

        var buyerState = snapshot?.GstStateCode ?? DefaultBuyerGstStateCode;
        var currency = snapshot?.Currency ?? "INR";

        var invoice = new Invoice(
            tenantId,
            vendor.Id,
            request.DepartmentId ?? _currentUser.DepartmentId,
            userId,
            normalizedNumber,
            request.InvoiceDate,
            request.DueDate,
            currency,
            request.Notes);

        invoice.RecalculateAndReplaceItems(
            vendor.StateCode,
            buyerState,
            MapSpecs(request.Items));

        await _repository.AddAsync(invoice, cancellationToken);

        var detailDto = MapDetail(invoice, vendor);

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            await _repository.AddIdempotencyRecordAsync(
                new IdempotencyRecord(
                    tenantId,
                    idempotencyKey.Trim(),
                    CreateEndpointKey,
                    201,
                    JsonSerializer.Serialize(detailDto),
                    utcNow),
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new IdempotentCreateInvoiceResult(detailDto, Replayed: false);
    }

    public async Task<InvoiceDetailDto> UpdateDraftAsync(
        Guid invoiceId,
        UpdateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var invoice = await _repository.GetByIdWithDetailsAsync(invoiceId, cancellationToken)
            ?? throw new KeyNotFoundException("Invoice not found.");

        var normalizedNumber = request.InvoiceNumber.Trim().ToUpperInvariant();
        if (await _repository.InvoiceNumberExistsForVendorAsync(invoice.VendorId, normalizedNumber, invoice.Id, cancellationToken))
            throw new DomainException("invoice.duplicate_number", $"Invoice '{normalizedNumber}' already exists for this vendor.");

        var snapshot = await _repository.GetTenantEntitlementAsync(tenantId, cancellationToken);
        var buyerState = snapshot?.GstStateCode ?? DefaultBuyerGstStateCode;

        invoice.UpdateDraftDetails(
            request.DepartmentId,
            normalizedNumber,
            request.InvoiceDate,
            request.DueDate,
            request.Notes);

        invoice.RecalculateAndReplaceItems(
            invoice.Vendor!.StateCode,
            buyerState,
            MapSpecs(request.Items));

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(invoice, invoice.Vendor);
    }

    public async Task CancelAsync(Guid invoiceId, string correlationId, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        var invoice = await _repository.GetByIdWithDetailsAsync(invoiceId, cancellationToken)
            ?? throw new KeyNotFoundException("Invoice not found.");

        invoice.Cancel();

        var utcNow = _dateTime.UtcNow;
        var envelope = new IntegrationEventEnvelope<InvoiceCancelledV1>(
            Guid.NewGuid(),
            FinanceEventTypes.InvoiceCancelledV1,
            utcNow,
            tenantId,
            userId,
            correlationId,
            1,
            new InvoiceCancelledV1(invoice.Id, tenantId, invoice.InvoiceNumber, userId));

        await _repository.AddOutboxMessageAsync(
            new OutboxMessage(FinanceEventTypes.InvoiceCancelledV1, JsonSerializer.Serialize(envelope), utcNow),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyList<InvoiceItemSpec> MapSpecs(IReadOnlyList<InvoiceLineItemInput> items) =>
        items.Select(i => new InvoiceItemSpec(
            i.Description,
            i.HsnSacCode,
            i.Quantity,
            i.UnitPrice,
            i.DiscountAmount,
            i.GstRatePercent)).ToList();

    private static InvoiceDetailDto MapDetail(Invoice invoice, Vendor vendor) =>
        new(
            invoice.Id,
            invoice.VendorId,
            vendor.LegalName,
            vendor.StateCode,
            invoice.DepartmentId,
            invoice.CreatedByUserId,
            invoice.SubmittedByUserId,
            invoice.InvoiceNumber,
            invoice.InvoiceDate,
            invoice.DueDate,
            invoice.Status.ToString(),
            invoice.SubTotal,
            invoice.TotalTax,
            invoice.GrandTotal,
            invoice.Currency,
            invoice.Notes,
            invoice.RejectionReason,
            invoice.SubmittedAtUtc,
            invoice.Items.Select(i => new InvoiceItemDto(
                i.Id, i.Description, i.HsnSacCode, i.Quantity, i.UnitPrice, i.DiscountAmount,
                i.GstRatePercent, i.TaxableAmount, i.TaxAmount)).ToList(),
            invoice.Taxes.Select(t => new InvoiceTaxDto(
                t.TaxType.ToString(), t.RatePercent, t.TaxableAmount, t.TaxAmount)).ToList());
}
