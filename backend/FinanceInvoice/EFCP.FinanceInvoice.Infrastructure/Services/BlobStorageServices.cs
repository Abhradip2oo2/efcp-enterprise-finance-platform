using System.Collections.Concurrent;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Features.Documents;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Infrastructure.Services;

public sealed class AzureBlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _client;

    public AzureBlobStorageService(BlobServiceClient client) => _client = client;

    public async Task UploadAsync(string containerName, string blobName, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var container = _client.GetBlobContainerClient(containerName);
        await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
        var blob = container.GetBlobClient(blobName);
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, cancellationToken);
    }

    public async Task<Stream> DownloadAsync(string containerName, string blobName, CancellationToken cancellationToken)
    {
        var blob = _client.GetBlobContainerClient(containerName).GetBlobClient(blobName);
        var response = await blob.DownloadStreamingAsync(cancellationToken: cancellationToken);
        return response.Value.Content;
    }
}

public sealed class InMemoryBlobStorageService : IBlobStorageService
{
    private readonly ConcurrentDictionary<string, byte[]> _store = new();

    public async Task UploadAsync(string containerName, string blobName, Stream content, string contentType, CancellationToken cancellationToken)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, cancellationToken);
        _store[$"{containerName}/{blobName}"] = ms.ToArray();
    }

    public Task<Stream> DownloadAsync(string containerName, string blobName, CancellationToken cancellationToken)
    {
        if (!_store.TryGetValue($"{containerName}/{blobName}", out var bytes))
            throw new KeyNotFoundException("Blob content not found.");
        return Task.FromResult<Stream>(new MemoryStream(bytes));
    }
}

public sealed class DocumentService : IDocumentService
{
    private const string ContainerName = "efcp-documents";
    private const long MaxBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf",
        "image/png",
        "image/jpeg",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
    };

    private readonly FinanceDbContext _db;
    private readonly IBlobStorageService _blobStorage;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;

    public DocumentService(
        FinanceDbContext db,
        IBlobStorageService blobStorage,
        ITenantContext tenantContext,
        ICurrentUserService currentUser)
    {
        _db = db;
        _blobStorage = blobStorage;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<DocumentDto> UploadAsync(
        Guid? invoiceId,
        string fileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        if (sizeBytes <= 0 || sizeBytes > MaxBytes)
            throw new DomainException("document.invalid_size", "File size must be between 1 byte and 10 MB.");
        if (!AllowedTypes.Contains(contentType))
            throw new DomainException("document.unsupported_type", $"Content type '{contentType}' is not allowed.");

        if (invoiceId.HasValue && !await _db.Invoices.AnyAsync(i => i.Id == invoiceId.Value, cancellationToken))
            throw new KeyNotFoundException("Invoice not found.");

        var safeFileName = Path.GetFileName(fileName);
        var blobName = $"{tenantId:N}/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}_{safeFileName}";

        await _blobStorage.UploadAsync(ContainerName, blobName, content, contentType, cancellationToken);

        var doc = new Document(tenantId, invoiceId, ContainerName, blobName, safeFileName, contentType, sizeBytes, userId);
        await _db.Documents.AddAsync(doc, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return new DocumentDto(doc.Id, doc.InvoiceId, doc.FileName, doc.ContentType, doc.SizeBytes, doc.UploadedByUserId, doc.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<DocumentDto>> ListAsync(Guid? invoiceId, CancellationToken cancellationToken)
    {
        var q = _db.Documents.AsNoTracking();
        if (invoiceId.HasValue)
            q = q.Where(d => d.InvoiceId == invoiceId.Value);

        return await q
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => new DocumentDto(d.Id, d.InvoiceId, d.FileName, d.ContentType, d.SizeBytes, d.UploadedByUserId, d.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentDownloadResult> DownloadAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var doc = await _db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken)
            ?? throw new KeyNotFoundException("Document not found.");

        var stream = await _blobStorage.DownloadAsync(doc.BlobContainer, doc.BlobName, cancellationToken);
        return new DocumentDownloadResult(stream, doc.ContentType, doc.FileName);
    }
}
