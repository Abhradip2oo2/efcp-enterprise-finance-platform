using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Domain.Entities;

namespace EFCP.FinanceInvoice.Application.Features.Invoices;

public sealed record InvoiceLineItemInput(
    string Description,
    string? HsnSacCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal GstRatePercent);

public sealed record CreateInvoiceRequest(
    Guid VendorId,
    Guid? DepartmentId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly DueDate,
    string? Notes,
    IReadOnlyList<InvoiceLineItemInput> Items);

public sealed record UpdateInvoiceRequest(
    Guid? DepartmentId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly DueDate,
    string? Notes,
    IReadOnlyList<InvoiceLineItemInput> Items);

public sealed record InvoiceItemDto(
    Guid Id,
    string Description,
    string? HsnSacCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal GstRatePercent,
    decimal TaxableAmount,
    decimal TaxAmount);

public sealed record InvoiceTaxDto(
    string TaxType,
    decimal RatePercent,
    decimal TaxableAmount,
    decimal TaxAmount);

public sealed record InvoiceSummaryDto(
    Guid Id,
    Guid VendorId,
    string VendorName,
    Guid? DepartmentId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly DueDate,
    string Status,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    string Currency,
    DateTime CreatedAtUtc);

public sealed record InvoiceDetailDto(
    Guid Id,
    Guid VendorId,
    string VendorName,
    string VendorStateCode,
    Guid? DepartmentId,
    Guid CreatedByUserId,
    Guid? SubmittedByUserId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly DueDate,
    string Status,
    decimal SubTotal,
    decimal TotalTax,
    decimal GrandTotal,
    string Currency,
    string? Notes,
    string? RejectionReason,
    DateTime? SubmittedAtUtc,
    IReadOnlyList<InvoiceItemDto> Items,
    IReadOnlyList<InvoiceTaxDto> Taxes);

public sealed record InvoiceSearchQuery(
    string? Search,
    string? Status,
    Guid? VendorId,
    Guid? DepartmentId,
    DateOnly? FromDate,
    DateOnly? ToDate,
    int Page = 1,
    int PageSize = 20);

public interface IInvoiceRepository
{
    Task<Vendor?> GetVendorByIdAsync(Guid vendorId, CancellationToken cancellationToken);
    Task<TenantEntitlementSnapshot?> GetTenantEntitlementAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<int> CountInvoicesCreatedThisMonthAsync(DateTime monthStartUtc, CancellationToken cancellationToken);
    Task<bool> InvoiceNumberExistsForVendorAsync(Guid vendorId, string normalizedInvoiceNumber, Guid? excludeInvoiceId, CancellationToken cancellationToken);
    Task<Invoice?> GetByIdWithDetailsAsync(Guid invoiceId, CancellationToken cancellationToken);
    Task<InvoiceDetailDto?> GetDetailDtoByIdAsync(Guid invoiceId, CancellationToken cancellationToken);
    Task<PagedResult<InvoiceSummaryDto>> SearchPagedAsync(InvoiceSearchQuery query, CancellationToken cancellationToken);
    Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string key, string endpoint, CancellationToken cancellationToken);
    Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken);
    Task AddAsync(Invoice invoice, CancellationToken cancellationToken);
    Task AddOutboxMessageAsync(OutboxMessage message, CancellationToken cancellationToken);
}
