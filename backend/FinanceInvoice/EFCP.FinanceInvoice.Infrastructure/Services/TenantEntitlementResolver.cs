using System.Net.Http.Json;
using System.Text.Json;
using EFCP.Contracts.Events.Identity;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;

namespace EFCP.FinanceInvoice.Infrastructure.Services;

public interface ITenantEntitlementResolver
{
    Task<TenantEntitlementSnapshot?> ResolveAsync(Guid tenantId, CancellationToken cancellationToken);
}

public sealed class TenantEntitlementResolver : ITenantEntitlementResolver
{
    private readonly FinanceDbContext _db;
    private readonly IDistributedCache _cache;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IDateTimeProvider _dateTime;

    public TenantEntitlementResolver(
        FinanceDbContext db,
        IDistributedCache cache,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IDateTimeProvider dateTime)
    {
        _db = db;
        _cache = cache;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _dateTime = dateTime;
    }

    public async Task<TenantEntitlementSnapshot?> ResolveAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var cacheKey = $"efcp:{tenantId:N}:entitlements";
        var cachedJson = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cachedJson))
        {
            var dto = JsonSerializer.Deserialize<TenantEntitlementDto>(cachedJson);
            if (dto is not null)
                return new TenantEntitlementSnapshot(dto.TenantId, dto.GstStateCode, dto.Currency, dto.PlanCode, dto.SubscriptionStatus, dto.MaxMonthlyInvoices, dto.AdvancedWorkflowEnabled, _dateTime.UtcNow);
        }

        var local = await _db.TenantEntitlementSnapshots.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId, cancellationToken);
        if (local is not null)
        {
            var dto = new TenantEntitlementDto(local.TenantId, local.GstStateCode, local.Currency, local.PlanCode, local.SubscriptionStatus, 0, local.MaxMonthlyInvoices, 0, local.AdvancedWorkflowEnabled);
            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(dto),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) }, cancellationToken);
            return local;
        }

        // Synchronous internal REST fallback on cold cache/snapshot miss
        var baseUrl = _configuration["IdentityService:BaseUrl"];
        var apiKey = _configuration["InternalAuth:ApiKey"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(apiKey))
            return null;

        var client = _httpClientFactory.CreateClient("IdentityInternalClient");
        using var req = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl.TrimEnd('/')}/api/v1/internal/tenants/{tenantId}/entitlements");
        req.Headers.Add("X-Internal-Api-Key", apiKey);

        var res = await client.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode)
            return null;

        var remote = await res.Content.ReadFromJsonAsync<TenantEntitlementDto>(cancellationToken: cancellationToken);
        if (remote is null)
            return null;

        var snapshot = new TenantEntitlementSnapshot(remote.TenantId, remote.GstStateCode, remote.Currency, remote.PlanCode, remote.SubscriptionStatus, remote.MaxMonthlyInvoices, remote.AdvancedWorkflowEnabled, _dateTime.UtcNow);
        await _db.TenantEntitlementSnapshots.AddAsync(snapshot, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(remote),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) }, cancellationToken);

        return snapshot;
    }
}
