using BuildingMaterialsStore.Application.Common.Exceptions;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BuildingMaterialsStore.Infrastructure.Email;

public sealed class SmtpEmailSender(
    IOptions<SmtpOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        var missingSettings = new List<string>();
        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            missingSettings.Add("Smtp:Host");
        }

        if (string.IsNullOrWhiteSpace(smtp.FromEmail))
        {
            missingSettings.Add("Smtp:FromEmail");
        }

        if (smtp.Port is < 1 or > 65535)
        {
            missingSettings.Add("Smtp:Port (must be between 1 and 65535)");
        }

        if (smtp.UseSsl && smtp.UseStartTls)
        {
            missingSettings.Add("configure only one of Smtp:UseSsl or Smtp:UseStartTls");
        }

        if (!string.IsNullOrWhiteSpace(smtp.Username) &&
            string.IsNullOrWhiteSpace(smtp.Password))
        {
            missingSettings.Add("Smtp:Password (required when Smtp:Username is set)");
        }

        if (missingSettings.Count > 0)
        {
            throw new EmailDeliveryException(
                $"SMTP configuration is incomplete: {string.Join(", ", missingSettings)}. " +
                "Set these values in User Secrets or environment variables.");
        }

        var socketOptions = smtp.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : smtp.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(smtp.FromName, smtp.FromEmail));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(smtp.Host, smtp.Port, socketOptions, cancellationToken);
            if (!string.IsNullOrWhiteSpace(smtp.Username))
            {
                await client.AuthenticateAsync(smtp.Username, smtp.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (
            exception is SmtpCommandException or
                SmtpProtocolException or
                ServiceNotConnectedException or
                ServiceNotAuthenticatedException or
                MailKit.Security.AuthenticationException or
                MailKit.Security.SaslException or
                MailKit.Security.SslHandshakeException or
                System.IO.IOException or
                System.Net.Sockets.SocketException or
                System.Security.Authentication.AuthenticationException or
                TimeoutException)
        {
            var tlsMode = smtp.UseSsl ? "SSL" : smtp.UseStartTls ? "STARTTLS" : "none";
            logger.LogError(
                exception,
                "SMTP delivery failed for {Host}:{Port} using {TlsMode}. Check server reachability, TLS, and authentication settings.",
                smtp.Host,
                smtp.Port,
                tlsMode);
            throw new EmailDeliveryException(
                "Email delivery failed. Verify the SMTP host, port, TLS mode, and credentials.",
                exception);
        }
    }
}

