using System.Net;
using System.Net.Mail;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EFCP.IdentityCompliance.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task SendUserInvitationAsync(
        string toEmail,
        string fullName,
        string organizationName,
        string tenantSlug,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var loginUrl = $"{_options.FrontendBaseUrl.TrimEnd('/')}/login";
        var encodedName = WebUtility.HtmlEncode(fullName);
        var encodedOrg = WebUtility.HtmlEncode(organizationName);
        var encodedSlug = WebUtility.HtmlEncode(tenantSlug);
        var encodedRoles = WebUtility.HtmlEncode(string.Join(", ", roles));
        var encodedEmail = WebUtility.HtmlEncode(toEmail);

        var subject = $"You're invited to {organizationName} on EFCP";
        var htmlBody = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#0f172a;">
              <h2 style="color:#4f46e5;">Welcome to EFCP Enterprise Platform</h2>
              <p>Hi {encodedName},</p>
              <p>You have been invited to join <strong>{encodedOrg}</strong> with role(s): <strong>{encodedRoles}</strong>.</p>
              <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:16px;margin:16px 0;">
                <p style="margin:4px 0;"><strong>Login URL:</strong> <a href="{loginUrl}">{loginUrl}</a></p>
                <p style="margin:4px 0;"><strong>Organization Slug:</strong> <code>{encodedSlug}</code></p>
                <p style="margin:4px 0;"><strong>Email:</strong> {encodedEmail}</p>
              </div>
              <p style="font-size:13px;color:#475569;">Please ask your organization administrator for your initial temporary password.</p>
            </div>
            """;

        return SendEmailAsync(toEmail, subject, htmlBody, cancellationToken);
    }

    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (string.Equals(_options.Mode, "LogOnly", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Email [LogOnly] to {Recipient} | Subject: {Subject}", toEmail, subject);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        if (string.Equals(_options.Mode, "PickupDirectory", StringComparison.OrdinalIgnoreCase))
        {
            var dir = Path.GetFullPath(_options.PickupDirectoryPath);
            Directory.CreateDirectory(dir);
            using var pickupClient = new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = dir
            };
            await pickupClient.SendMailAsync(message, cancellationToken);
            _logger.LogInformation("Email saved as .eml in {Directory} for {Recipient}", dir, toEmail);
            return;
        }

        using var smtpClient = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = _options.UseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            smtpClient.Credentials = new NetworkCredential(_options.Username, _options.Password);
        }

        await smtpClient.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Email sent via SMTP ({Host}:{Port}) to {Recipient}", _options.SmtpHost, _options.SmtpPort, toEmail);
    }
}
