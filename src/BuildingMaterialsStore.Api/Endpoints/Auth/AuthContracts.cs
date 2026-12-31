using System.ComponentModel.DataAnnotations;

namespace BuildingMaterialsStore.Api.Endpoints.Auth;

/// <summary>Payload for creating an account.</summary>
public sealed record RegisterRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Payload for signing in with an email address and password.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(1), MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Payload for requesting a password-reset email.</summary>
public sealed record ForgotPasswordRequest
{
    [Required, EmailAddress, StringLength(256)]
    public required string Email { get; init; }
}

/// <summary>Payload for setting a new password with a reset token.</summary>
public sealed record ResetPasswordRequest
{
    [Required]
    public required string UserId { get; init; }

    [Required]
    public required string Token { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public required string NewPassword { get; init; }
}
