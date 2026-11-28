using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Enums;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class Vendor : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string LegalName { get; private set; } = string.Empty;
    public string Gstin { get; private set; } = string.Empty;
    public string Pan { get; private set; } = string.Empty;
    public string StateCode { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public string? ContactPhone { get; private set; }
    public string? BankAccountNumberMasked { get; private set; }
    public string? IfscCode { get; private set; }
    public VendorVerificationStatus VerificationStatus { get; private set; } = VendorVerificationStatus.Pending;
    public string? VerificationRemarks { get; private set; }
    public bool IsActive { get; private set; } = true;
    public byte[] RowVersion { get; private set; } = [];

    public ICollection<VendorDocument> Documents { get; private set; } = new List<VendorDocument>();
    public ICollection<Invoice> Invoices { get; private set; } = new List<Invoice>();

    private Vendor() { }

    public Vendor(
        Guid tenantId,
        string legalName,
        string gstin,
        string pan,
        string stateCode,
        string contactEmail,
        string? contactPhone = null,
        string? bankAccountNumberMasked = null,
        string? ifscCode = null)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException("vendor.invalid_tenant", "TenantId is required.");
        if (string.IsNullOrWhiteSpace(legalName))
            throw new DomainException("vendor.invalid_name", "Vendor legal name is required.");
        if (string.IsNullOrWhiteSpace(gstin) || gstin.Trim().Length != 15)
            throw new DomainException("vendor.invalid_gstin", "GSTIN must be 15 characters.");
        if (string.IsNullOrWhiteSpace(pan) || pan.Trim().Length != 10)
            throw new DomainException("vendor.invalid_pan", "PAN must be 10 characters.");
        if (string.IsNullOrWhiteSpace(stateCode) || stateCode.Trim().Length != 2)
            throw new DomainException("vendor.invalid_state_code", "State code must be 2 characters.");
        if (string.IsNullOrWhiteSpace(contactEmail))
            throw new DomainException("vendor.invalid_email", "Contact email is required.");

        TenantId = tenantId;
        LegalName = legalName.Trim();
        Gstin = gstin.Trim().ToUpperInvariant();
        Pan = pan.Trim().ToUpperInvariant();
        StateCode = stateCode.Trim().ToUpperInvariant();
        ContactEmail = contactEmail.Trim().ToLowerInvariant();
        ContactPhone = contactPhone?.Trim();
        BankAccountNumberMasked = bankAccountNumberMasked?.Trim();
        IfscCode = ifscCode?.Trim().ToUpperInvariant();
        VerificationStatus = VendorVerificationStatus.Pending;
        IsActive = true;
    }

    public void UpdateProfile(
        string legalName,
        string stateCode,
        string contactEmail,
        string? contactPhone,
        string? bankAccountNumberMasked,
        string? ifscCode)
    {
        if (string.IsNullOrWhiteSpace(legalName))
            throw new DomainException("vendor.invalid_name", "Vendor legal name is required.");
        if (string.IsNullOrWhiteSpace(stateCode) || stateCode.Trim().Length != 2)
            throw new DomainException("vendor.invalid_state_code", "State code must be 2 characters.");

        LegalName = legalName.Trim();
        StateCode = stateCode.Trim().ToUpperInvariant();
        ContactEmail = contactEmail.Trim().ToLowerInvariant();
        ContactPhone = contactPhone?.Trim();
        BankAccountNumberMasked = bankAccountNumberMasked?.Trim();
        IfscCode = ifscCode?.Trim().ToUpperInvariant();
    }

    public void Verify(bool approved, string? remarks)
    {
        VerificationStatus = approved ? VendorVerificationStatus.Verified : VendorVerificationStatus.Rejected;
        VerificationRemarks = remarks?.Trim();
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}
