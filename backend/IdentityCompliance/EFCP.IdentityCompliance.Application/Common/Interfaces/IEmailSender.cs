namespace EFCP.IdentityCompliance.Application.Common.Interfaces;

public interface IEmailSender
{
    Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default);

    Task SendUserInvitationAsync(
        string toEmail,
        string fullName,
        string organizationName,
        string tenantSlug,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);
}
