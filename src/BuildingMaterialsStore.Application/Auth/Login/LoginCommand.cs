using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.Login;

public sealed record LoginCommand(string Email, string Password)
    : IRequest<AuthTokenResponse>;
