using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Finance;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Features.Payments;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Domain.Enums;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Infrastructure.Services;

public sealed class PaymentService : IPaymentService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;

    public PaymentService(
        FinanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<PaymentDto> RecordPaymentAsync(
        Guid invoiceId,
        RecordPaymentRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context required.");
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("Authenticated user required.");

        var invoice = await _db.Invoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new KeyNotFoundException("Invoice not found.");

        if (invoice.Status is not (InvoiceStatus.Approved or InvoiceStatus.PaymentPending))
            throw new DomainException("payment.invalid_invoice_status", $"Payments can only be recorded for Approved or PaymentPending invoices (current: '{invoice.Status}').");

        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, ignoreCase: true, out var method))
            throw new DomainException("payment.invalid_method", $"Unsupported payment method '{request.PaymentMethod}'.");

        var existingPaid = invoice.Payments
            .Where(p => p.Status == PaymentStatus.Completed)
            .Sum(p => p.Amount);

        if (existingPaid + request.Amount > invoice.GrandTotal)
            throw new DomainException("payment.exceeds_total", $"Payment exceeds remaining invoice balance ({invoice.GrandTotal - existingPaid:N2}).");

        if (await _db.Payments.AnyAsync(p => p.PaymentReference == request.PaymentReference.Trim(), cancellationToken))
            throw new DomainException("payment.duplicate_reference", $"Payment reference '{request.PaymentReference}' already exists.");

        var paidAt = request.PaidAtUtc ?? _dateTime.UtcNow;
        var payment = new Payment(tenantId, invoice.Id, request.Amount, method, request.PaymentReference, paidAt, userId);
        await _db.Payments.AddAsync(payment, cancellationToken);

        var newTotalPaid = existingPaid + payment.Amount;
        if (newTotalPaid >= invoice.GrandTotal)
        {
            invoice.MarkPaid();
            var utcNow = _dateTime.UtcNow;
            var envelope = new IntegrationEventEnvelope<InvoicePaidV1>(
                Guid.NewGuid(),
                FinanceEventTypes.InvoicePaidV1,
                utcNow,
                tenantId,
                userId,
                correlationId,
                1,
                new InvoicePaidV1(invoice.Id, tenantId, invoice.InvoiceNumber, payment.Amount, payment.PaymentReference, paidAt));

            await _db.OutboxMessages.AddAsync(
                new OutboxMessage(FinanceEventTypes.InvoicePaidV1, JsonSerializer.Serialize(envelope), utcNow),
                cancellationToken);
        }
        else if (invoice.Status == InvoiceStatus.Approved)
        {
            invoice.MarkPaymentPending();
        }

        await _db.SaveChangesAsync(cancellationToken);

        return new PaymentDto(
            payment.Id,
            invoice.Id,
            invoice.InvoiceNumber,
            payment.Amount,
            payment.PaymentMethod.ToString(),
            payment.PaymentReference,
            payment.Status.ToString(),
            payment.PaidAtUtc,
            payment.RecordedByUserId);
    }

    public async Task<PagedResult<PaymentDto>> GetPaymentsAsync(
        Guid? invoiceId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = _db.Payments.AsNoTracking();
        if (invoiceId.HasValue)
            q = q.Where(p => p.InvoiceId == invoiceId.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(p => p.PaidAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PaymentDto(
                p.Id,
                p.InvoiceId,
                p.Invoice!.InvoiceNumber,
                p.Amount,
                p.PaymentMethod.ToString(),
                p.PaymentReference,
                p.Status.ToString(),
                p.PaidAtUtc,
                p.RecordedByUserId))
            .ToListAsync(cancellationToken);

        return new PagedResult<PaymentDto>(items, page, pageSize, total);
    }
}
