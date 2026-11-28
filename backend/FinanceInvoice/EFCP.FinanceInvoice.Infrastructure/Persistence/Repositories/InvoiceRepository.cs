using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence.Repositories;

public sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly FinanceDbContext _db;

    public InvoiceRepository(FinanceDbContext db)
    {
        _db = db;
    }

    public Task<Vendor?> GetVendorByIdAsync(Guid vendorId, CancellationToken cancellationToken) =>
        _db.Vendors.FirstOrDefaultAsync(v => v.Id == vendorId, cancellationToken);

    public Task<TenantEntitlementSnapshot?> GetTenantEntitlementAsync(Guid tenantId, CancellationToken cancellationToken) =>
        _db.TenantEntitlementSnapshots.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);

    public Task<int> CountInvoicesCreatedThisMonthAsync(DateTime monthStartUtc, CancellationToken cancellationToken) =>
        _db.Invoices.CountAsync(i => i.CreatedAtUtc >= monthStartUtc, cancellationToken);

    public Task<bool> InvoiceNumberExistsForVendorAsync(
        Guid vendorId,
        string normalizedInvoiceNumber,
        Guid? excludeInvoiceId,
        CancellationToken cancellationToken)
    {
        var q = _db.Invoices.Where(i => i.VendorId == vendorId && i.InvoiceNumber == normalizedInvoiceNumber);
        if (excludeInvoiceId.HasValue)
            q = q.Where(i => i.Id != excludeInvoiceId.Value);
        return q.AnyAsync(cancellationToken);
    }

    public Task<Invoice?> GetByIdWithDetailsAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        _db.Invoices
            .Include(i => i.Vendor)
            .Include(i => i.Items)
            .Include(i => i.Taxes)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken);

    public async Task<InvoiceDetailDto?> GetDetailDtoByIdAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        await _db.Invoices
            .AsNoTracking()
            .Where(i => i.Id == invoiceId)
            .Select(i => new InvoiceDetailDto(
                i.Id,
                i.VendorId,
                i.Vendor!.LegalName,
                i.Vendor.StateCode,
                i.DepartmentId,
                i.CreatedByUserId,
                i.SubmittedByUserId,
                i.InvoiceNumber,
                i.InvoiceDate,
                i.DueDate,
                i.Status.ToString(),
                i.SubTotal,
                i.TotalTax,
                i.GrandTotal,
                i.Currency,
                i.Notes,
                i.RejectionReason,
                i.SubmittedAtUtc,
                i.Items.Select(item => new InvoiceItemDto(
                    item.Id, item.Description, item.HsnSacCode, item.Quantity, item.UnitPrice,
                    item.DiscountAmount, item.GstRatePercent, item.TaxableAmount, item.TaxAmount)).ToList(),
                i.Taxes.Select(tax => new InvoiceTaxDto(
                    tax.TaxType.ToString(), tax.RatePercent, tax.TaxableAmount, tax.TaxAmount)).ToList()))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<InvoiceSummaryDto>> SearchPagedAsync(
        InvoiceSearchQuery query,
        CancellationToken cancellationToken)
    {
        var q = _db.Invoices.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(i => i.InvoiceNumber.ToLower().Contains(term) || i.Vendor!.LegalName.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<InvoiceStatus>(query.Status, ignoreCase: true, out var statusEnum))
        {
            q = q.Where(i => i.Status == statusEnum);
        }

        if (query.VendorId.HasValue)
            q = q.Where(i => i.VendorId == query.VendorId.Value);

        if (query.DepartmentId.HasValue)
            q = q.Where(i => i.DepartmentId == query.DepartmentId.Value);

        if (query.FromDate.HasValue)
            q = q.Where(i => i.InvoiceDate >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(i => i.InvoiceDate <= query.ToDate.Value);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(i => new InvoiceSummaryDto(
                i.Id,
                i.VendorId,
                i.Vendor!.LegalName,
                i.DepartmentId,
                i.InvoiceNumber,
                i.InvoiceDate,
                i.DueDate,
                i.Status.ToString(),
                i.SubTotal,
                i.TotalTax,
                i.GrandTotal,
                i.Currency,
                i.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<InvoiceSummaryDto>(items, query.Page, query.PageSize, total);
    }

    public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string key, string endpoint, CancellationToken cancellationToken) =>
        _db.IdempotencyRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.IdempotencyKey == key && r.Endpoint == endpoint, cancellationToken);

    public Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken) =>
        _db.IdempotencyRecords.AddAsync(record, cancellationToken).AsTask();

    public Task AddAsync(Invoice invoice, CancellationToken cancellationToken) =>
        _db.Invoices.AddAsync(invoice, cancellationToken).AsTask();

    public Task AddOutboxMessageAsync(OutboxMessage message, CancellationToken cancellationToken) =>
        _db.OutboxMessages.AddAsync(message, cancellationToken).AsTask();
}
