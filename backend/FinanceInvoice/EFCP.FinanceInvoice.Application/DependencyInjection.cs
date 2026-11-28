using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EFCP.FinanceInvoice.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IVendorService, VendorService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IApprovalService, ApprovalService>();
        return services;
    }
}
