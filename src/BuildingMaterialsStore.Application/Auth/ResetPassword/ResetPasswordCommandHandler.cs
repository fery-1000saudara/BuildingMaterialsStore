using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Exceptions;
using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.ResetPassword;

public sealed class ResetPasswordCommandHandler(IAuthIdentityService identityService)
    : IRequestHandler<ResetPasswordCommand, MessageResponse>
{
    public async Task<MessageResponse> Handle(
        ResetPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var result = await identityService.ResetPasswordAsync(
            command.UserId,
            command.Token,
            command.NewPassword,
            cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Errors.Count == 0)
            {
                throw new InvalidAuthTokenException();
            }

            throw new IdentityOperationException(result.Errors);
        }

        return new MessageResponse("Password reset successfully.");
    }
}
