using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.ForgotPassword;

public sealed class ForgotPasswordCommandHandler(
    IAuthIdentityService identityService,
    IAuthNotificationService notificationService)
    : IRequestHandler<ForgotPasswordCommand, MessageResponse>
{
    private const string RecoveryMessage =
        "If the address belongs to an eligible account, a password-reset link will be sent.";

    public async Task<MessageResponse> Handle(
        ForgotPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var user = await identityService.FindByEmailAsync(
            command.Email.Trim(),
            cancellationToken);
        if (user is null || !user.EmailConfirmed)
        {
            return new MessageResponse(RecoveryMessage);
        }

        var token = await identityService.GeneratePasswordResetTokenAsync(
            user.Id,
            cancellationToken);
        if (token is not null)
        {
            await notificationService.SendPasswordResetAsync(user, token, cancellationToken);
        }

        return new MessageResponse(RecoveryMessage);
    }
}
