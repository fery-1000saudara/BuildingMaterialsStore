using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Exceptions;
using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.VerifyEmail;

public sealed class VerifyEmailCommandHandler(IAuthIdentityService identityService)
    : IRequestHandler<VerifyEmailCommand, MessageResponse>
{
    public async Task<MessageResponse> Handle(
        VerifyEmailCommand command,
        CancellationToken cancellationToken)
    {
        var confirmed = await identityService.ConfirmEmailAsync(
            command.UserId,
            command.Token,
            cancellationToken);
        if (!confirmed)
        {
            throw new InvalidAuthTokenException();
        }

        return new MessageResponse("Email verified successfully.");
    }
}
