using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email)
    : IRequest<MessageResponse>;
