using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Documents;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1/documents")]
public sealed class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documentService;

    public DocumentsController(IDocumentService documentService)
    {
        _documentService = documentService;
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.DocumentsRead)]
    public async Task<ActionResult<IReadOnlyList<DocumentDto>>> List(
        [FromQuery] Guid? invoiceId,
        CancellationToken cancellationToken) =>
        Ok(await _documentService.ListAsync(invoiceId, cancellationToken));

    [HttpPost]
    [RequirePermission(PermissionCodes.DocumentsUpload)]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<ActionResult<DocumentDto>> Upload(
        [FromForm] Guid? invoiceId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Title = "Empty file", Status = StatusCodes.Status400BadRequest });

        await using var stream = file.OpenReadStream();
        var doc = await _documentService.UploadAsync(invoiceId, file.FileName, file.ContentType, file.Length, stream, cancellationToken);
        return CreatedAtAction(nameof(Download), new { id = doc.Id }, doc);
    }

    [HttpGet("{id:guid}/download")]
    [RequirePermission(PermissionCodes.DocumentsRead)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var result = await _documentService.DownloadAsync(id, cancellationToken);
        return File(result.Content, result.ContentType, result.FileName);
    }
}
