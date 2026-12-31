using BuildingMaterialsStore.Application.Auth.Models;
using BuildingMaterialsStore.Domain.Users;

namespace BuildingMaterialsStore.Application.Auth.Abstractions;

public interface IAuthTokenService
{
    AuthTokenResponse CreateAccessToken(UserAccount user);
}
