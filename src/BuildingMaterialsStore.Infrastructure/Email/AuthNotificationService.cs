using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Domain.Users;
using Microsoft.Extensions.Options;

namespace BuildingMaterialsStore.Infrastructure.Email;

public sealed class AuthNotificationService(
    IEmailSender emailSender,
    IOptions<AuthLinkOptions> linkOptions) : IAuthNotificationService
{
    public Task SendEmailVerificationAsync(
        UserAccount user,
        string token,
        CancellationToken cancellationToken)
    {
        var baseUrl = linkOptions.Value.PublicBaseUrl.TrimEnd('/');
        var link = $"{baseUrl}/api/auth/verify-email" +
                   $"?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";
        var safeLink = System.Net.WebUtility.HtmlEncode(link);
        return emailSender.SendAsync(
            user.Email,
            "Verify your email",
            $"<p>Confirm your email address:</p><p><a href=\"{safeLink}\">Verify email</a></p>",
            cancellationToken);
    }

    public Task SendPasswordResetAsync(
        UserAccount user,
        string token,
        CancellationToken cancellationToken)
    {
        var resetUri = new UriBuilder(linkOptions.Value.PasswordResetUrl)
        {
            Query =
                $"userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}"
        };
        var safeLink = System.Net.WebUtility.HtmlEncode(resetUri.Uri.ToString());
        return emailSender.SendAsync(
            user.Email,
            "Reset your password",
            $"<p>Use the following link to reset your password:</p><p><a href=\"{safeLink}\">Reset password</a></p>",
            cancellationToken);
    }
}
