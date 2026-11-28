using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using EFCP.IdentityCompliance.Application.Features.Organization;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EFCP.IdentityCompliance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IComplianceService, ComplianceService>();
        return services;
    }
}
