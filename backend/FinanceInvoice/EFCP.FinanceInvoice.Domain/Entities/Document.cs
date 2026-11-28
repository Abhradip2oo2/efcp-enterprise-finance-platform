using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class Document : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid? InvoiceId { get; private set; }
    public string BlobContainer { get; private set; } = string.Empty;
    public string BlobName { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public Guid UploadedByUserId { get; private set; }

    public Invoice? Invoice { get; private set; }

    private Document() { }

    public Document(
        Guid tenantId,
        Guid? invoiceId,
        string blobContainer,
        string blobName,
        string fileName,
        string contentType,
        long sizeBytes,
        Guid uploadedByUserId)
    {
        TenantId = tenantId;
        InvoiceId = invoiceId;
        BlobContainer = blobContainer;
        BlobName = blobName;
        FileName = fileName.Trim();
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UploadedByUserId = uploadedByUserId;
    }
}
