namespace EFCP.IdentityCompliance.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public bool Enabled { get; set; }
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "efcp_mq";
    public string Password { get; set; } = "DevRabbit@2026!";
    public string ExchangeName { get; set; } = "efcp.events";
    public string DeadLetterExchangeName { get; set; } = "efcp.events.dlx";
}
