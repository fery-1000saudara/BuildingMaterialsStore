using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Exceptions;
using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.Login;

public sealed class LoginCommandHandler(
    IAuthIdentityService identityService,
    IAuthTokenService tokenService)
    : IRequestHandler<LoginCommand, AuthTokenResponse>
{
    public async Task<AuthTokenResponse> Handle(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var user = await identityService.CheckPasswordSignInAsync(
            command.Email.Trim(),
            command.Password,
            cancellationToken);
        if (user is null)
        {
            throw new AuthenticationFailedException();
        }

        return tokenService.CreateAccessToken(user);
    }
}
