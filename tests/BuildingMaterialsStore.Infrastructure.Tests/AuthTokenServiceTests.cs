using System.IdentityModel.Tokens.Jwt;
using BuildingMaterialsStore.Domain.Users;
using BuildingMaterialsStore.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace BuildingMaterialsStore.Infrastructure.Tests;

public sealed class AuthTokenServiceTests
{
    [Fact]
    public void CreateAccessToken_ReturnsJwtWithExpectedClaimsAndExpiry()
    {
        var fixedNow = new DateTimeOffset(2026, 12, 31, 7, 0, 0, TimeSpan.Zero);
        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            SigningKey = "this-is-a-very-long-test-signing-key-32-bytes!",
            AccessTokenMinutes = 45
        });
        var service = new AuthTokenService(jwtOptions, new FixedTimeProvider(fixedNow));
        var user = new UserAccount("user-42", "ayu@example.com", "Ayu Pratama", true);

        var response = service.CreateAccessToken(user);

        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(fixedNow.AddMinutes(45), response.ExpiresAt);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(response.AccessToken);
        Assert.Equal("TestIssuer", token.Issuer);
        Assert.Contains("TestAudience", token.Audiences);
        Assert.Equal("user-42", token.Subject);
        Assert.Equal("ayu@example.com", token.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Ayu Pratama", token.Claims.First(c => c.Type == JwtRegisteredClaimNames.Name).Value);
        Assert.False(string.IsNullOrWhiteSpace(token.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
