using BuildingMaterialsStore.Application.Auth.Models;
using MediatR;

namespace BuildingMaterialsStore.Application.Auth.Register;

public sealed record RegisterCommand(string FullName, string Email, string Password)
    : IRequest<MessageResponse>;
