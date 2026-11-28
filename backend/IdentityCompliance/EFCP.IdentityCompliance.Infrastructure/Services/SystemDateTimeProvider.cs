using EFCP.IdentityCompliance.Application.Common.Interfaces;

namespace EFCP.IdentityCompliance.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
