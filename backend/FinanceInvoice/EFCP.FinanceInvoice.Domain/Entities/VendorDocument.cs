using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class VendorDocument : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid VendorId { get; private set; }
    public string DocumentType { get; private set; } = string.Empty;
    public string BlobPath { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public DateTime UploadedAtUtc { get; private set; }

    public Vendor? Vendor { get; private set; }

    private VendorDocument() { }

    public VendorDocument(Guid tenantId, Guid vendorId, string documentType, string blobPath, string fileName, long sizeBytes, DateTime uploadedAtUtc)
    {
        TenantId = tenantId;
        VendorId = vendorId;
        DocumentType = documentType.Trim();
        BlobPath = blobPath;
        FileName = fileName.Trim();
        SizeBytes = sizeBytes;
        UploadedAtUtc = uploadedAtUtc;
    }
}
