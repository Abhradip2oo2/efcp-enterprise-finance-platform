using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Application.Features.Compliance;
using EFCP.IdentityCompliance.Application.Features.Organization;
using EFCP.IdentityCompliance.Application.Features.Subscriptions;
using EFCP.IdentityCompliance.Infrastructure.Email;
using EFCP.IdentityCompliance.Infrastructure.Messaging;
using EFCP.IdentityCompliance.Infrastructure.MultiTenancy;
using EFCP.IdentityCompliance.Infrastructure.Persistence;
using EFCP.IdentityCompliance.Infrastructure.Persistence.Repositories;
using EFCP.IdentityCompliance.Infrastructure.Security;
using EFCP.IdentityCompliance.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EFCP.IdentityCompliance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(opts =>
        {
            var section = configuration.GetSection(JwtOptions.SectionName);
            if (!string.IsNullOrWhiteSpace(section["Issuer"])) opts.Issuer = section["Issuer"]!;
            if (!string.IsNullOrWhiteSpace(section["Audience"])) opts.Audience = section["Audience"]!;
            if (int.TryParse(section["AccessTokenMinutes"], out var atm)) opts.AccessTokenMinutes = atm;
            if (int.TryParse(section["RefreshTokenDays"], out var rtd)) opts.RefreshTokenDays = rtd;
            if (!string.IsNullOrWhiteSpace(section["KeyId"])) opts.KeyId = section["KeyId"]!;
            opts.PrivateKeyPem = section["PrivateKeyPem"];
            if (bool.TryParse(section["AllowEphemeralKey"], out var allow)) opts.AllowEphemeralKey = allow;
        });

        services.Configure<RabbitMqOptions>(opts =>
        {
            var section = configuration.GetSection(RabbitMqOptions.SectionName);
            if (bool.TryParse(section["Enabled"], out var enabled)) opts.Enabled = enabled;
            if (!string.IsNullOrWhiteSpace(section["HostName"])) opts.HostName = section["HostName"]!;
            if (int.TryParse(section["Port"], out var port)) opts.Port = port;
            if (!string.IsNullOrWhiteSpace(section["UserName"])) opts.UserName = section["UserName"]!;
            if (!string.IsNullOrWhiteSpace(section["Password"])) opts.Password = section["Password"]!;
        });

        services.Configure<EmailOptions>(opts =>
        {
            var section = configuration.GetSection(EmailOptions.SectionName);
            if (!string.IsNullOrWhiteSpace(section["Mode"])) opts.Mode = section["Mode"]!;
            if (!string.IsNullOrWhiteSpace(section["SmtpHost"])) opts.SmtpHost = section["SmtpHost"]!;
            if (int.TryParse(section["SmtpPort"], out var port)) opts.SmtpPort = port;
            if (bool.TryParse(section["UseSsl"], out var ssl)) opts.UseSsl = ssl;
            opts.Username = section["Username"];
            opts.Password = section["Password"];
            if (!string.IsNullOrWhiteSpace(section["FromAddress"])) opts.FromAddress = section["FromAddress"]!;
            if (!string.IsNullOrWhiteSpace(section["FromName"])) opts.FromName = section["FromName"]!;
            if (!string.IsNullOrWhiteSpace(section["PickupDirectoryPath"])) opts.PickupDirectoryPath = section["PickupDirectoryPath"]!;
            if (!string.IsNullOrWhiteSpace(section["FrontendBaseUrl"])) opts.FrontendBaseUrl = section["FrontendBaseUrl"]!;
        });

        services.AddSingleton<RsaKeyProvider>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IComplianceRepository, ComplianceRepository>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IFinanceEventProcessor, FinanceEventProcessor>();

        services.AddHostedService<IdentityOutboxPublisher>();
        services.AddHostedService<FinanceEventsConsumer>();

        var connectionString = configuration.GetConnectionString("IdentityDb");
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<IdentityDbContext>());

        return services;
    }
}
