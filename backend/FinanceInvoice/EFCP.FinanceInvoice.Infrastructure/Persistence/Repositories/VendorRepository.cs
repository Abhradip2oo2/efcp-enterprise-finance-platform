using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence.Repositories;

public sealed class VendorRepository : IVendorRepository
{
    private readonly FinanceDbContext _db;

    public VendorRepository(FinanceDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsByGstinAsync(string normalizedGstin, CancellationToken cancellationToken) =>
        _db.Vendors.AnyAsync(v => v.Gstin == normalizedGstin, cancellationToken);

    public Task<Vendor?> GetByIdAsync(Guid vendorId, CancellationToken cancellationToken) =>
        _db.Vendors.FirstOrDefaultAsync(v => v.Id == vendorId, cancellationToken);

    public async Task<PagedResult<VendorDto>> SearchPagedAsync(
        string? search,
        string? verificationStatus,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var q = _db.Vendors.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            q = q.Where(v => v.LegalName.ToLower().Contains(term) || v.Gstin.ToLower().Contains(term) || v.Pan.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(verificationStatus) &&
            Enum.TryParse<VendorVerificationStatus>(verificationStatus, ignoreCase: true, out var statusEnum))
        {
            q = q.Where(v => v.VerificationStatus == statusEnum);
        }

        if (isActive.HasValue)
            q = q.Where(v => v.IsActive == isActive.Value);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(v => v.LegalName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VendorDto(
                v.Id,
                v.LegalName,
                v.Gstin,
                v.Pan,
                v.StateCode,
                v.ContactEmail,
                v.ContactPhone,
                v.BankAccountNumberMasked,
                v.IfscCode,
                v.VerificationStatus.ToString(),
                v.VerificationRemarks,
                v.IsActive,
                v.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<VendorDto>(items, page, pageSize, total);
    }

    public Task AddAsync(Vendor vendor, CancellationToken cancellationToken) =>
        _db.Vendors.AddAsync(vendor, cancellationToken).AsTask();

    public Task AddOutboxMessageAsync(OutboxMessage message, CancellationToken cancellationToken) =>
        _db.OutboxMessages.AddAsync(message, cancellationToken).AsTask();
}
