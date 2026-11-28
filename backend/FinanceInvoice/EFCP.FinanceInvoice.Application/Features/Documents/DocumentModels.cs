namespace EFCP.FinanceInvoice.Application.Features.Documents;

public sealed record DocumentDto(
    Guid Id,
    Guid? InvoiceId,
    string FileName,
    string ContentType,
    long SizeBytes,
    Guid UploadedByUserId,
    DateTime CreatedAtUtc);

public sealed record DocumentDownloadResult(
    Stream Content,
    string ContentType,
    string FileName);

public interface IBlobStorageService
{
    Task UploadAsync(string containerName, string blobName, Stream content, string contentType, CancellationToken cancellationToken);
    Task<Stream> DownloadAsync(string containerName, string blobName, CancellationToken cancellationToken);
}

public interface IDocumentService
{
    Task<DocumentDto> UploadAsync(Guid? invoiceId, string fileName, string contentType, long sizeBytes, Stream content, CancellationToken cancellationToken);
    Task<IReadOnlyList<DocumentDto>> ListAsync(Guid? invoiceId, CancellationToken cancellationToken);
    Task<DocumentDownloadResult> DownloadAsync(Guid documentId, CancellationToken cancellationToken);
}
