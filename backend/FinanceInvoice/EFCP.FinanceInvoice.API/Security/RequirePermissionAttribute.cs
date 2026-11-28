using Microsoft.AspNetCore.Authorization;

namespace EFCP.FinanceInvoice.API.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "perm:";

    public RequirePermissionAttribute(string permission)
        : base(PolicyPrefix + permission)
    {
    }
}
