using EFCP.FinanceInvoice.Application.Common.Interfaces;

namespace EFCP.FinanceInvoice.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
