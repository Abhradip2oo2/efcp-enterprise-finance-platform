using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Finance;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;

namespace EFCP.FinanceInvoice.Application.Features.Vendors;

public interface IVendorService
{
    Task<PagedResult<VendorDto>> SearchAsync(string? search, string? verificationStatus, bool? isActive, int page, int pageSize, CancellationToken cancellationToken);
    Task<VendorDto> GetByIdAsync(Guid vendorId, CancellationToken cancellationToken);
    Task<VendorDto> RegisterAsync(RegisterVendorRequest request, string correlationId, CancellationToken cancellationToken);
    Task<VendorDto> UpdateAsync(Guid vendorId, UpdateVendorRequest request, CancellationToken cancellationToken);
    Task<VendorDto> VerifyAsync(Guid vendorId, VerifyVendorRequest request, CancellationToken cancellationToken);
    Task ChangeStatusAsync(Guid vendorId, bool isActive, CancellationToken cancellationToken);
}

public sealed class VendorService : IVendorService
{
    private readonly IVendorRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public VendorService(
        IVendorRepository repository,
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

    public Task<PagedResult<VendorDto>> SearchAsync(
        string? search,
        string? verificationStatus,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        _repository.SearchPagedAsync(search, verificationStatus, isActive, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), cancellationToken);

    public async Task<VendorDto> GetByIdAsync(Guid vendorId, CancellationToken cancellationToken)
    {
        var vendor = await _repository.GetByIdAsync(vendorId, cancellationToken)
            ?? throw new KeyNotFoundException("Vendor not found.");
        return Map(vendor);
    }

    public async Task<VendorDto> RegisterAsync(
        RegisterVendorRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var normalizedGstin = request.Gstin.Trim().ToUpperInvariant();

        if (await _repository.ExistsByGstinAsync(normalizedGstin, cancellationToken))
            throw new DomainException("vendor.gstin_exists", $"Vendor with GSTIN '{normalizedGstin}' already exists in this organization.");

        var vendor = new Vendor(
            tenantId,
            request.LegalName,
            normalizedGstin,
            request.Pan,
            request.StateCode,
            request.ContactEmail,
            request.ContactPhone,
            request.BankAccountNumberMasked,
            request.IfscCode);

        await _repository.AddAsync(vendor, cancellationToken);

        var utcNow = _dateTime.UtcNow;
        var envelope = new IntegrationEventEnvelope<VendorRegisteredV1>(
            Guid.NewGuid(),
            FinanceEventTypes.VendorRegisteredV1,
            utcNow,
            tenantId,
            _currentUser.UserId,
            correlationId,
            1,
            new VendorRegisteredV1(vendor.Id, tenantId, vendor.LegalName, vendor.Gstin, vendor.StateCode));

        await _repository.AddOutboxMessageAsync(
            new OutboxMessage(FinanceEventTypes.VendorRegisteredV1, JsonSerializer.Serialize(envelope), utcNow),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(vendor);
    }

    public async Task<VendorDto> UpdateAsync(Guid vendorId, UpdateVendorRequest request, CancellationToken cancellationToken)
    {
        var vendor = await _repository.GetByIdAsync(vendorId, cancellationToken)
            ?? throw new KeyNotFoundException("Vendor not found.");

        vendor.UpdateProfile(
            request.LegalName,
            request.StateCode,
            request.ContactEmail,
            request.ContactPhone,
            request.BankAccountNumberMasked,
            request.IfscCode);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(vendor);
    }

    public async Task<VendorDto> VerifyAsync(Guid vendorId, VerifyVendorRequest request, CancellationToken cancellationToken)
    {
        var vendor = await _repository.GetByIdAsync(vendorId, cancellationToken)
            ?? throw new KeyNotFoundException("Vendor not found.");

        vendor.Verify(request.Approved, request.Remarks);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(vendor);
    }

    public async Task ChangeStatusAsync(Guid vendorId, bool isActive, CancellationToken cancellationToken)
    {
        var vendor = await _repository.GetByIdAsync(vendorId, cancellationToken)
            ?? throw new KeyNotFoundException("Vendor not found.");

        vendor.SetActive(isActive);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static VendorDto Map(Vendor v) =>
        new(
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
            v.CreatedAtUtc);
}
