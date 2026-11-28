using EFCP.FinanceInvoice.Application.Common.Models;

namespace EFCP.FinanceInvoice.Application.Features.Payments;

public sealed record RecordPaymentRequest(
    decimal Amount,
    string PaymentMethod,
    string PaymentReference,
    DateTime? PaidAtUtc);

public sealed record PaymentDto(
    Guid Id,
    Guid InvoiceId,
    string InvoiceNumber,
    decimal Amount,
    string PaymentMethod,
    string PaymentReference,
    string Status,
    DateTime PaidAtUtc,
    Guid RecordedByUserId);

public interface IPaymentService
{
    Task<PaymentDto> RecordPaymentAsync(Guid invoiceId, RecordPaymentRequest request, string correlationId, CancellationToken cancellationToken);
    Task<PagedResult<PaymentDto>> GetPaymentsAsync(Guid? invoiceId, int page, int pageSize, CancellationToken cancellationToken);
}
