using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Exceptions;
using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.Register;

public sealed class RegisterCommandHandler(
    IAuthIdentityService identityService,
    IAuthNotificationService notificationService)
    : IRequestHandler<RegisterCommand, MessageResponse>
{
    private const string RegistrationMessage =
        "If the address can be registered, an email verification link will be sent.";

    public async Task<MessageResponse> Handle(
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var email = command.Email.Trim();
        var user = await identityService.FindByEmailAsync(email, cancellationToken);

        if (user is null)
        {
            var creation = await identityService.CreateUserAsync(
                command.FullName.Trim(),
                email,
                command.Password,
                cancellationToken);

            if (!creation.Succeeded)
            {
                if (creation.Errors.Any(error =>
                        error.Code is "DuplicateEmail" or "DuplicateUserName"))
                {
                    return new MessageResponse(RegistrationMessage);
                }

                throw new IdentityOperationException(
                    creation.Errors.Select(error => error.Description));
            }

            user = creation.User!;
        }

        if (!user.EmailConfirmed)
        {
            var token = await identityService.GenerateEmailVerificationTokenAsync(
                user.Id,
                cancellationToken);
            if (token is not null)
            {
                await notificationService.SendEmailVerificationAsync(user, token, cancellationToken);
            }
        }

        return new MessageResponse(RegistrationMessage);
    }
}
