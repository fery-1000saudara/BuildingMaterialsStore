using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Models;
using BuildingMaterialsStore.Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BuildingMaterialsStore.Infrastructure.Security;

public sealed class AuthTokenService(
    IOptions<JwtOptions> options,
    TimeProvider timeProvider) : IAuthTokenService
{
    public AuthTokenResponse CreateAccessToken(UserAccount user)
    {
        var jwtOptions = options.Value;
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(jwtOptions.AccessTokenMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Name, user.FullName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var token = new JwtSecurityToken(
            jwtOptions.Issuer,
            jwtOptions.Audience,
            claims,
            now.UtcDateTime,
            expiresAt.UtcDateTime,
            credentials);

        return new AuthTokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
