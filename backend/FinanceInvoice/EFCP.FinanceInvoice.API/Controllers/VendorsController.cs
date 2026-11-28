using EFCP.FinanceInvoice.API.Security;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EFCP.FinanceInvoice.API.Controllers;

[ApiController]
[Route("api/v1/vendors")]
public sealed class VendorsController : ControllerBase
{
    private readonly IVendorService _vendorService;
    private readonly IValidator<RegisterVendorRequest> _registerValidator;
    private readonly IValidator<UpdateVendorRequest> _updateValidator;

    public VendorsController(
        IVendorService vendorService,
        IValidator<RegisterVendorRequest> registerValidator,
        IValidator<UpdateVendorRequest> updateValidator)
    {
        _vendorService = vendorService;
        _registerValidator = registerValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [RequirePermission(PermissionCodes.VendorsRead)]
    public async Task<ActionResult<PagedResult<VendorDto>>> Search(
        [FromQuery] string? search,
        [FromQuery] string? verificationStatus,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _vendorService.SearchAsync(search, verificationStatus, isActive, page, pageSize, cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission(PermissionCodes.VendorsRead)]
    public async Task<ActionResult<VendorDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _vendorService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [RequirePermission(PermissionCodes.VendorsCreate)]
    public async Task<ActionResult<VendorDto>> Register(
        [FromBody] RegisterVendorRequest request,
        CancellationToken cancellationToken)
    {
        await _registerValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _vendorService.RegisterAsync(request, HttpContext.TraceIdentifier, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(PermissionCodes.VendorsUpdate)]
    public async Task<ActionResult<VendorDto>> Update(
        Guid id,
        [FromBody] UpdateVendorRequest request,
        CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        return Ok(await _vendorService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPatch("{id:guid}/verify")]
    [RequirePermission(PermissionCodes.VendorsVerify)]
    public async Task<ActionResult<VendorDto>> Verify(
        Guid id,
        [FromBody] VerifyVendorRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _vendorService.VerifyAsync(id, request, cancellationToken));

    [HttpPatch("{id:guid}/status")]
    [RequirePermission(PermissionCodes.VendorsVerify)]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeVendorStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _vendorService.ChangeStatusAsync(id, request.IsActive, cancellationToken);
        return NoContent();
    }
}
