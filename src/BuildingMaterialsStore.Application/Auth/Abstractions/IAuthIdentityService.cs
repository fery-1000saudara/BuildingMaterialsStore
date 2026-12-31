using BuildingMaterialsStore.Domain.Users;

namespace BuildingMaterialsStore.Application.Auth.Abstractions;

public interface IAuthIdentityService
{
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<UserCreationResult> CreateUserAsync(
        string fullName,
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<UserAccount?> CheckPasswordSignInAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<string?> GenerateEmailVerificationTokenAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<bool> ConfirmEmailAsync(
        string userId,
        string token,
        CancellationToken cancellationToken);

    Task<string?> GeneratePasswordResetTokenAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<IdentityOperationResult> ResetPasswordAsync(
        string userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken);
}
