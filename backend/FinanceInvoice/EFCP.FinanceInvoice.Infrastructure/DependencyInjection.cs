using Azure.Storage.Blobs;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Application.Features.Documents;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using EFCP.FinanceInvoice.Application.Features.Payments;
using EFCP.FinanceInvoice.Application.Features.Reports;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using EFCP.FinanceInvoice.Infrastructure.Jobs;
using EFCP.FinanceInvoice.Infrastructure.Messaging;
using EFCP.FinanceInvoice.Infrastructure.MultiTenancy;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using EFCP.FinanceInvoice.Infrastructure.Persistence.Repositories;
using EFCP.FinanceInvoice.Infrastructure.Security;
using EFCP.FinanceInvoice.Infrastructure.Services;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EFCP.FinanceInvoice.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtValidationOptions>(opts =>
        {
            var section = configuration.GetSection(JwtValidationOptions.SectionName);
            if (!string.IsNullOrWhiteSpace(section["Issuer"])) opts.Issuer = section["Issuer"]!;
            if (!string.IsNullOrWhiteSpace(section["Audience"])) opts.Audience = section["Audience"]!;
            if (!string.IsNullOrWhiteSpace(section["JwksUri"])) opts.JwksUri = section["JwksUri"]!;
            opts.PublicKeyPem = section["PublicKeyPem"];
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

        // Redis distributed cache when configured; in-memory distributed cache fallback for standalone/tests
        var redisConn = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConn))
            services.AddStackExchangeRedisCache(o => o.Configuration = redisConn);
        else
            services.AddDistributedMemoryCache();

        // Azure Blob Storage (Azurite locally) with in-memory fallback when unconfigured
        var blobConn = configuration.GetConnectionString("BlobStorage");
        if (!string.IsNullOrWhiteSpace(blobConn))
            services.AddSingleton<IBlobStorageService>(_ => new AzureBlobStorageService(new BlobServiceClient(blobConn)));
        else
            services.AddSingleton<IBlobStorageService, InMemoryBlobStorageService>();

        services.AddHttpClient("IdentityInternalClient", c => c.Timeout = TimeSpan.FromSeconds(5));

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<IVendorRepository, VendorRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IApprovalRepository, ApprovalRepository>();
        services.AddScoped<ITenantEntitlementResolver, TenantEntitlementResolver>();

        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IIdentityEventProcessor, IdentityEventProcessor>();
        services.AddScoped<ApprovalEscalationJob>();

        services.AddHostedService<FinanceOutboxPublisher>();
        services.AddHostedService<IdentityEventsConsumer>();

        var connectionString = configuration.GetConnectionString("FinanceDb");
        services.AddDbContext<FinanceDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(FinanceDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FinanceDbContext>());

        if (bool.TryParse(configuration["Hangfire:Enabled"], out var hfEnabled) && hfEnabled && !string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddHangfire(cfg => cfg.UseSqlServerStorage(connectionString));
            services.AddHangfireServer();
        }

        return services;
    }
}
