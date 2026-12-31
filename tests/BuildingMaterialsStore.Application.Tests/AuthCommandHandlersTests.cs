using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Application.Auth.Exceptions;
using BuildingMaterialsStore.Application.Auth.ForgotPassword;
using BuildingMaterialsStore.Application.Auth.Login;
using BuildingMaterialsStore.Application.Auth.Models;
using BuildingMaterialsStore.Application.Auth.Register;
using BuildingMaterialsStore.Application.Auth.ResetPassword;
using BuildingMaterialsStore.Application.Auth.VerifyEmail;
using BuildingMaterialsStore.Domain.Users;

namespace BuildingMaterialsStore.Application.Tests;

public sealed class AuthCommandHandlersTests
{
    [Fact]
    public async Task Register_CreatesUserAndSendsVerificationEmail()
    {
        var identity = new FakeAuthIdentityService();
        var notifications = new FakeAuthNotificationService();
        var handler = new RegisterCommandHandler(identity, notifications);

        var response = await handler.Handle(
            new RegisterCommand("  Ayu Pratama  ", "  ayu@example.com  ", "SecurePass123"),
            CancellationToken.None);

        Assert.Equal("ayu@example.com", identity.CreatedEmail);
        Assert.Equal("Ayu Pratama", identity.CreatedFullName);
        Assert.Equal(1, identity.CreateUserCalls);
        Assert.Equal(1, notifications.VerificationCalls);
        Assert.Equal("verify-token", notifications.VerificationToken);
        Assert.Equal(identity.CreatedUser, notifications.VerificationUser);
        Assert.Contains("verification link", response.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_ExistingUnverifiedUser_ResendsVerificationWithoutCreatingUser()
    {
        var existingUser = new UserAccount("user-1", "ayu@example.com", "Ayu Pratama", false);
        var identity = new FakeAuthIdentityService { ExistingUser = existingUser };
        var notifications = new FakeAuthNotificationService();
        var handler = new RegisterCommandHandler(identity, notifications);

        await handler.Handle(
            new RegisterCommand("Different Name", existingUser.Email, "SecurePass123"),
            CancellationToken.None);

        Assert.Equal(0, identity.CreateUserCalls);
        Assert.Equal(1, notifications.VerificationCalls);
        Assert.Equal(existingUser, notifications.VerificationUser);
    }

    [Fact]
    public async Task Register_DuplicateEmailRace_ReturnsGenericResponseWithoutSendingEmail()
    {
        var identity = new FakeAuthIdentityService
        {
            CreationResult = UserCreationResult.Failed(
                [new IdentityErrorInfo("DuplicateEmail", "Email is already taken.")])
        };
        var notifications = new FakeAuthNotificationService();
        var handler = new RegisterCommandHandler(identity, notifications);

        var response = await handler.Handle(
            new RegisterCommand("Ayu Pratama", "ayu@example.com", "SecurePass123"),
            CancellationToken.None);

        Assert.Contains("verification link", response.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("already taken", response.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, notifications.VerificationCalls);
    }

    [Fact]
    public async Task Login_UnverifiedAccount_IsRejectedWithoutIssuingToken()
    {
        var identity = new FakeAuthIdentityService();
        var tokenService = new FakeAuthTokenService();
        var handler = new LoginCommandHandler(identity, tokenService);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            handler.Handle(
                new LoginCommand("ayu@example.com", "SecurePass123"),
                CancellationToken.None));

        Assert.Equal(0, tokenService.CreateTokenCalls);
    }

    [Fact]
    public async Task Login_VerifiedAccount_ReturnsAccessToken()
    {
        var verifiedUser = new UserAccount("user-1", "ayu@example.com", "Ayu Pratama", true);
        var identity = new FakeAuthIdentityService { SignInUser = verifiedUser };
        var tokenService = new FakeAuthTokenService();
        var handler = new LoginCommandHandler(identity, tokenService);

        var response = await handler.Handle(
            new LoginCommand("  ayu@example.com  ", "SecurePass123"),
            CancellationToken.None);

        Assert.Equal("test-token", response.AccessToken);
        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(1, tokenService.CreateTokenCalls);
    }

    [Fact]
    public async Task VerifyEmail_ValidToken_ReturnsSuccessMessage()
    {
        var identity = new FakeAuthIdentityService { ConfirmEmailResult = true };
        var handler = new VerifyEmailCommandHandler(identity);

        var response = await handler.Handle(
            new VerifyEmailCommand("user-1", "valid-token"),
            CancellationToken.None);

        Assert.Contains("verified", response.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerifyEmail_InvalidToken_ThrowsInvalidAuthTokenException()
    {
        var identity = new FakeAuthIdentityService { ConfirmEmailResult = false };
        var handler = new VerifyEmailCommandHandler(identity);

        await Assert.ThrowsAsync<InvalidAuthTokenException>(() =>
            handler.Handle(
                new VerifyEmailCommand("user-1", "bad-token"),
                CancellationToken.None));
    }

    [Fact]
    public async Task ForgotPassword_UnknownAccount_ReturnsGenericResponseWithoutSendingEmail()
    {
        var identity = new FakeAuthIdentityService();
        var notifications = new FakeAuthNotificationService();
        var handler = new ForgotPasswordCommandHandler(identity, notifications);

        var response = await handler.Handle(
            new ForgotPasswordCommand("unknown@example.com"),
            CancellationToken.None);

        Assert.Contains("eligible account", response.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, notifications.PasswordResetCalls);
    }

    [Fact]
    public async Task ResetPassword_InvalidToken_ThrowsInvalidAuthTokenException()
    {
        var identity = new FakeAuthIdentityService
        {
            ResetResult = IdentityOperationResult.Failure([])
        };
        var handler = new ResetPasswordCommandHandler(identity);

        await Assert.ThrowsAsync<InvalidAuthTokenException>(() =>
            handler.Handle(
                new ResetPasswordCommand("user-1", "invalid-token", "NewSecurePass123"),
                CancellationToken.None));

        Assert.Equal(1, identity.ResetPasswordCalls);
    }

    [Fact]
    public async Task ResetPassword_ValidToken_ReturnsSuccessMessage()
    {
        var identity = new FakeAuthIdentityService
        {
            ResetResult = IdentityOperationResult.Success()
        };
        var handler = new ResetPasswordCommandHandler(identity);

        var response = await handler.Handle(
            new ResetPasswordCommand("user-1", "valid-token", "NewSecurePass123"),
            CancellationToken.None);

        Assert.Contains("reset successfully", response.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, identity.ResetPasswordCalls);
    }

    [Fact]
    public async Task ResetPassword_IdentityErrors_ThrowsIdentityOperationException()
    {
        var identity = new FakeAuthIdentityService
        {
            ResetResult = IdentityOperationResult.Failure(["Password is too weak."])
        };
        var handler = new ResetPasswordCommandHandler(identity);

        var exception = await Assert.ThrowsAsync<IdentityOperationException>(() =>
            handler.Handle(
                new ResetPasswordCommand("user-1", "valid-token", "weak"),
                CancellationToken.None));

        Assert.Single(exception.Errors);
        Assert.Equal("Password is too weak.", exception.Errors[0]);
    }

    private sealed class FakeAuthIdentityService : IAuthIdentityService
    {
        public UserAccount? ExistingUser { get; init; }
        public UserAccount? SignInUser { get; init; }
        public bool ConfirmEmailResult { get; init; } = true;
        public UserAccount CreatedUser { get; } =
            new("new-user", "ayu@example.com", "Ayu Pratama", false);
        public UserCreationResult CreationResult { get; init; } =
            UserCreationResult.Created(new("new-user", "ayu@example.com", "Ayu Pratama", false));
        public IdentityOperationResult ResetResult { get; init; } =
            IdentityOperationResult.Success();
        public string? CreatedEmail { get; private set; }
        public string? CreatedFullName { get; private set; }
        public int CreateUserCalls { get; private set; }
        public int ResetPasswordCalls { get; private set; }

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(ExistingUser);

        public Task<UserCreationResult> CreateUserAsync(
            string fullName,
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            CreateUserCalls++;
            CreatedFullName = fullName;
            CreatedEmail = email;
            return Task.FromResult(CreationResult);
        }

        public Task<UserAccount?> CheckPasswordSignInAsync(
            string email,
            string password,
            CancellationToken cancellationToken) =>
            Task.FromResult(SignInUser);

        public Task<string?> GenerateEmailVerificationTokenAsync(
            string userId,
            CancellationToken cancellationToken) =>
            Task.FromResult<string?>("verify-token");

        public Task<bool> ConfirmEmailAsync(
            string userId,
            string token,
            CancellationToken cancellationToken) =>
            Task.FromResult(ConfirmEmailResult);

        public Task<string?> GeneratePasswordResetTokenAsync(
            string userId,
            CancellationToken cancellationToken) =>
            Task.FromResult<string?>("reset-token");

        public Task<IdentityOperationResult> ResetPasswordAsync(
            string userId,
            string token,
            string newPassword,
            CancellationToken cancellationToken)
        {
            ResetPasswordCalls++;
            return Task.FromResult(ResetResult);
        }
    }

    private sealed class FakeAuthNotificationService : IAuthNotificationService
    {
        public int VerificationCalls { get; private set; }
        public int PasswordResetCalls { get; private set; }
        public UserAccount? VerificationUser { get; private set; }
        public string? VerificationToken { get; private set; }

        public Task SendEmailVerificationAsync(
            UserAccount user,
            string token,
            CancellationToken cancellationToken)
        {
            VerificationCalls++;
            VerificationUser = user;
            VerificationToken = token;
            return Task.CompletedTask;
        }

        public Task SendPasswordResetAsync(
            UserAccount user,
            string token,
            CancellationToken cancellationToken)
        {
            PasswordResetCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAuthTokenService : IAuthTokenService
    {
        public int CreateTokenCalls { get; private set; }

        public AuthTokenResponse CreateAccessToken(UserAccount user)
        {
            CreateTokenCalls++;
            return new AuthTokenResponse("test-token", DateTimeOffset.UtcNow);
        }
    }
}
