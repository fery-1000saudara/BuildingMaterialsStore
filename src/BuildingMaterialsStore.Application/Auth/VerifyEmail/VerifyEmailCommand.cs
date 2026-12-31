using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.VerifyEmail;

public sealed record VerifyEmailCommand(string UserId, string Token)
    : IRequest<MessageResponse>;
