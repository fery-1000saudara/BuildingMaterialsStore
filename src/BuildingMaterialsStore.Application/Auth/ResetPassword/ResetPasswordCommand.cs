using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.ResetPassword;

public sealed record ResetPasswordCommand(string UserId, string Token, string NewPassword)
    : IRequest<MessageResponse>;
