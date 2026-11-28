namespace EFCP.IdentityCompliance.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>
    /// Delivery mode: "Smtp", "PickupDirectory", or "LogOnly".
    /// </summary>
    public string Mode { get; set; } = "LogOnly";
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "noreply@efcp.local";
    public string FromName { get; set; } = "EFCP Enterprise Platform";
    public string PickupDirectoryPath { get; set; } = "logs/emails";
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
}
