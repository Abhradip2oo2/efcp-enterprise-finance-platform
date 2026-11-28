using System.Text;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace EFCP.IdentityCompliance.Infrastructure.Messaging;

public sealed class IdentityOutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly IDateTimeProvider _dateTime;
    private readonly ILogger<IdentityOutboxPublisher> _logger;

    public IdentityOutboxPublisher(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        IDateTimeProvider dateTime,
        ILogger<IdentityOutboxPublisher> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _dateTime = dateTime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("IdentityOutboxPublisher disabled via configuration.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishPendingBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "IdentityOutboxPublisher cycle failed; retrying shortly.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task PublishPendingBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && m.RetryCount < 10)
            .OrderBy(m => m.OccurredAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
            return;

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        channel.ExchangeDeclare(_options.ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.ConfirmSelect();

        foreach (var message in pending)
        {
            try
            {
                var props = channel.CreateBasicProperties();
                props.Persistent = true;
                props.MessageId = message.Id.ToString();
                props.ContentType = "application/json";

                var body = Encoding.UTF8.GetBytes(message.PayloadJson);
                channel.BasicPublish(_options.ExchangeName, message.EventType, props, body);
                channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));

                message.MarkProcessed(_dateTime.UtcNow);
            }
            catch (Exception ex)
            {
                message.RecordFailure(ex.Message);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
