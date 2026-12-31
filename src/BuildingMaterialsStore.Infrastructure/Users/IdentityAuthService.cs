using System.Text;
using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace BuildingMaterialsStore.Infrastructure.Users;

public sealed class IdentityAuthService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager) : IAuthIdentityService
{
    public async Task<UserAccount?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : ToAccount(user);
    }

    public async Task<UserCreationResult> CreateUserAsync(
        string fullName,
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = new AppUser
        {
            FullName = fullName,
            Email = email,
            UserName = email
        };
        var result = await userManager.CreateAsync(user, password);
        return result.Succeeded
            ? UserCreationResult.Created(ToAccount(user))
            : UserCreationResult.Failed(result.Errors.Select(error =>
                new IdentityErrorInfo(error.Code, error.Description)));
    }

    public async Task<UserAccount?> CheckPasswordSignInAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !user.EmailConfirmed)
        {
            return null;
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, password, true);
        return result.Succeeded ? ToAccount(user) : null;
    }

    public async Task<string?> GenerateEmailVerificationTokenAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || user.EmailConfirmed)
        {
            return null;
        }

        var rawToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
        return EncodeToken(rawToken);
    }

    public async Task<bool> ConfirmEmailAsync(
        string userId,
        string token,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        var decodedToken = DecodeToken(token);
        if (user is null || decodedToken is null)
        {
            return false;
        }

        var result = await userManager.ConfirmEmailAsync(user, decodedToken);
        return result.Succeeded;
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || !user.EmailConfirmed)
        {
            return null;
        }

        var rawToken = await userManager.GeneratePasswordResetTokenAsync(user);
        return EncodeToken(rawToken);
    }

    public async Task<IdentityOperationResult> ResetPasswordAsync(
        string userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        var decodedToken = DecodeToken(token);
        if (user is null || !user.EmailConfirmed || decodedToken is null)
        {
            return IdentityOperationResult.Failure([]);
        }

        var result = await userManager.ResetPasswordAsync(user, decodedToken, newPassword);
        return result.Succeeded
            ? IdentityOperationResult.Success()
            : IdentityOperationResult.Failure(result.Errors.Select(error => error.Description));
    }

    private static UserAccount ToAccount(AppUser user) =>
        new(user.Id, user.Email!, user.FullName, user.EmailConfirmed);

    private static string EncodeToken(string token) =>
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? DecodeToken(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
