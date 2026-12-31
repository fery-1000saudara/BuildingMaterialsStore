using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Domain.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuildingMaterialsStore.Api.IntegrationTests;

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    public FakeAuthIdentityService IdentityService { get; } = new();
    public FakeAuthNotificationService NotificationService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            "Server=(localdb)\\mssqllocaldb;Database=BuildingMaterialsStoreTests;Trusted_Connection=True;");
        builder.UseSetting("Jwt:Issuer", "BuildingMaterialsStore.Tests");
        builder.UseSetting("Jwt:Audience", "BuildingMaterialsStore.Tests.Client");
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-at-least-32-bytes!");
        builder.UseSetting("Jwt:AccessTokenMinutes", "60");
        builder.UseSetting("Auth:PublicBaseUrl", "https://api.test.local");
        builder.UseSetting("Auth:PasswordResetUrl", "https://app.test.local/reset-password");
        builder.UseSetting("Smtp:Host", "localhost");
        builder.UseSetting("Smtp:Port", "1025");
        builder.UseSetting("Smtp:FromEmail", "no-reply@test.local");
        builder.UseSetting("Smtp:UseStartTls", "false");
        builder.UseSetting("Smtp:UseSsl", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuthIdentityService>();
            services.RemoveAll<IAuthNotificationService>();
            services.AddSingleton<IAuthIdentityService>(IdentityService);
            services.AddSingleton<IAuthNotificationService>(NotificationService);
        });
    }

    public sealed class FakeAuthIdentityService : IAuthIdentityService
    {
        public UserAccount? ExistingUser { get; set; }
        public UserAccount? SignInUser { get; set; }
        public bool ConfirmEmailResult { get; set; }
        public string? PasswordResetToken { get; set; } = "reset-token";

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(ExistingUser);

        public Task<UserCreationResult> CreateUserAsync(
            string fullName,
            string email,
            string password,
            CancellationToken cancellationToken) =>
            Task.FromResult(UserCreationResult.Created(new UserAccount("user-1", email, fullName, false)));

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
            Task.FromResult(PasswordResetToken);

        public Task<IdentityOperationResult> ResetPasswordAsync(
            string userId,
            string token,
            string newPassword,
            CancellationToken cancellationToken) =>
            Task.FromResult(IdentityOperationResult.Success());
    }

    public sealed class FakeAuthNotificationService : IAuthNotificationService
    {
        public int VerificationCalls { get; private set; }
        public Exception? ExceptionToThrow { get; set; }

        public Task SendEmailVerificationAsync(
            UserAccount user,
            string token,
            CancellationToken cancellationToken)
        {
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            VerificationCalls++;
            return Task.CompletedTask;
        }

        public Task SendPasswordResetAsync(
            UserAccount user,
            string token,
            CancellationToken cancellationToken)
        {
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return Task.CompletedTask;
        }
    }
}
