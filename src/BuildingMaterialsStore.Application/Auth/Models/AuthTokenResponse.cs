namespace BuildingMaterialsStore.Application.Auth.Models;

/// <summary>JWT access token issued after a successful login.</summary>
public sealed record AuthTokenResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string TokenType = "Bearer");
