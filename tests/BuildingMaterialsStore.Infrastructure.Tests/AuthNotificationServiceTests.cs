using BuildingMaterialsStore.Domain.Users;
using BuildingMaterialsStore.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace BuildingMaterialsStore.Infrastructure.Tests;

public sealed class AuthNotificationServiceTests
{
    [Fact]
    public async Task SendEmailVerificationAsync_UsesProvidedTokenWithoutDoubleEncoding()
    {
        var sender = new RecordingEmailSender();
        var options = Options.Create(new AuthLinkOptions
        {
            PublicBaseUrl = "https://api.example.com/",
            PasswordResetUrl = "https://app.example.com/reset-password"
        });
        var service = new AuthNotificationService(sender, options);
        var user = new UserAccount("user+1", "ayu@example.com", "Ayu Pratama", false);

        await service.SendEmailVerificationAsync(user, "token_abc-123", CancellationToken.None);

        Assert.Equal("ayu@example.com", sender.Recipient);
        Assert.Equal("Verify your email", sender.Subject);
        Assert.Contains(
            "https://api.example.com/api/auth/verify-email?userId=user%2B1&amp;token=token_abc-123",
            sender.HtmlBody);
    }

    [Fact]
    public async Task SendPasswordResetAsync_UsesConfiguredResetUrlAndEscapesQueryParameters()
    {
        var sender = new RecordingEmailSender();
        var options = Options.Create(new AuthLinkOptions
        {
            PublicBaseUrl = "https://api.example.com",
            PasswordResetUrl = "https://app.example.com/reset-password"
        });
        var service = new AuthNotificationService(sender, options);
        var user = new UserAccount("user+1", "ayu@example.com", "Ayu Pratama", true);

        await service.SendPasswordResetAsync(user, "reset+token/1=", CancellationToken.None);

        Assert.Equal("ayu@example.com", sender.Recipient);
        Assert.Equal("Reset your password", sender.Subject);
        Assert.Contains(
            "https://app.example.com/reset-password?userId=user%2B1&amp;token=reset%2Btoken%2F1%3D",
            sender.HtmlBody);
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public string? Recipient { get; private set; }
        public string? Subject { get; private set; }
        public string? HtmlBody { get; private set; }

        public Task SendAsync(
            string recipient,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken)
        {
            Recipient = recipient;
            Subject = subject;
            HtmlBody = htmlBody;
            return Task.CompletedTask;
        }
    }
}
