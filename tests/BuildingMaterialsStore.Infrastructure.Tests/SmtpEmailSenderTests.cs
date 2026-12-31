using BuildingMaterialsStore.Application.Common.Exceptions;
using BuildingMaterialsStore.Infrastructure.Email;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BuildingMaterialsStore.Infrastructure.Tests;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task SendAsync_MissingHostOrFromEmail_ThrowsEmailDeliveryException()
    {
        var options = Options.Create(new SmtpOptions
        {
            Host = string.Empty,
            FromEmail = string.Empty,
            Port = 587
        });
        var sender = new SmtpEmailSender(options, NullLogger<SmtpEmailSender>.Instance);

        var exception = await Assert.ThrowsAsync<EmailDeliveryException>(() =>
            sender.SendAsync("ayu@example.com", "Subject", "<p>Body</p>", CancellationToken.None));

        Assert.Contains("Smtp:Host", exception.Message);
        Assert.Contains("Smtp:FromEmail", exception.Message);
    }
}
