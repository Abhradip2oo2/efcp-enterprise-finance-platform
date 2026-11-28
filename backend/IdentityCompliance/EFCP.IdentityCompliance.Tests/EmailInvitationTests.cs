using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Application.Features.Organization;
using EFCP.IdentityCompliance.Infrastructure.Email;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EFCP.IdentityCompliance.Tests;

public class EmailInvitationTests : IClassFixture<IdentityWebAppFactory>
{
    private readonly IdentityWebAppFactory _factory;

    public EmailInvitationTests(IdentityWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateUser_Should_Trigger_Invitation_Email_Flag()
    {
        var client = _factory.CreateClient();
        var regRes = await client.PostAsJsonAsync("/api/v1/auth/register-organization",
            new RegisterOrganizationRequest("Invite Corp", "invite-corp", "27", "Admin", "admin@invite.com", "StrongPass@2026"));
        regRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = (await regRes.Content.ReadFromJsonAsync<AuthResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var userRes = await client.PostAsJsonAsync("/api/v1/users", new CreateUserRequest(
            "invited@invite.com", "Invited User", "StrongPass@2026", null, ["Employee"]));
        userRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await userRes.Content.ReadFromJsonAsync<UserDto>())!;

        created.InvitationEmailSent.Should().BeTrue();
    }

    [Fact]
    public async Task SmtpEmailSender_PickupDirectory_Should_Write_Eml_File()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"efcp-eml-{Guid.NewGuid():N}");
        try
        {
            var opts = Options.Create(new EmailOptions
            {
                Mode = "PickupDirectory",
                PickupDirectoryPath = tempDir,
                FromAddress = "noreply@efcp.local",
                FrontendBaseUrl = "http://localhost:5173"
            });

            var sender = new SmtpEmailSender(opts, NullLogger<SmtpEmailSender>.Instance);
            await sender.SendUserInvitationAsync(
                "user@example.com",
                "Test User",
                "Apex Solutions",
                "apex-enterprise",
                ["FinanceManager"]);

            var files = Directory.GetFiles(tempDir, "*.eml");
            files.Should().ContainSingle();
            var raw = await File.ReadAllTextAsync(files[0]);
            var unfolded = raw.Replace("=\r\n", string.Empty).Replace("=\n", string.Empty);
            unfolded.Should().Contain("Subject: You're invited to Apex Solutions on EFCP");
            unfolded.Should().Contain("apex-enterprise");
            unfolded.Should().Contain("http://localhost:5173/login");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
