using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Domain.Entities;

namespace EFCP.FinanceInvoice.Application.Features.Vendors;

public sealed record VendorDto(
    Guid Id,
    string LegalName,
    string Gstin,
    string Pan,
    string StateCode,
    string ContactEmail,
    string? ContactPhone,
    string? BankAccountNumberMasked,
    string? IfscCode,
    string VerificationStatus,
    string? VerificationRemarks,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record RegisterVendorRequest(
    string LegalName,
    string Gstin,
    string Pan,
    string StateCode,
    string ContactEmail,
    string? ContactPhone,
    string? BankAccountNumberMasked,
    string? IfscCode);

public sealed record UpdateVendorRequest(
    string LegalName,
    string StateCode,
    string ContactEmail,
    string? ContactPhone,
    string? BankAccountNumberMasked,
    string? IfscCode);

public sealed record VerifyVendorRequest(bool Approved, string? Remarks);

public sealed record ChangeVendorStatusRequest(bool IsActive);

public interface IVendorRepository
{
    Task<bool> ExistsByGstinAsync(string normalizedGstin, CancellationToken cancellationToken);
    Task<Vendor?> GetByIdAsync(Guid vendorId, CancellationToken cancellationToken);
    Task<PagedResult<VendorDto>> SearchPagedAsync(string? search, string? verificationStatus, bool? isActive, int page, int pageSize, CancellationToken cancellationToken);
    Task AddAsync(Vendor vendor, CancellationToken cancellationToken);
    Task AddOutboxMessageAsync(OutboxMessage message, CancellationToken cancellationToken);
}
