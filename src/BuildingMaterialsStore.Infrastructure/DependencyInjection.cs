using System.Text;
using BuildingMaterialsStore.Application.Auth.Abstractions;
using BuildingMaterialsStore.Infrastructure.Data;
using BuildingMaterialsStore.Infrastructure.Email;
using BuildingMaterialsStore.Infrastructure.Security;
using BuildingMaterialsStore.Infrastructure.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingMaterialsStore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "SQL Server connection string is missing. Configure ConnectionStrings:DefaultConnection " +
                "using User Secrets for development or the ConnectionStrings__DefaultConnection environment variable.");
        }

        services.AddDbContext<AuthDbContext>(options => options.UseSqlServer(connectionString));
        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddSignInManager()
            .AddEntityFrameworkStores<AuthDbContext>()
            .AddDefaultTokenProviders();

        services
            .AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.Issuer) &&
                !string.IsNullOrWhiteSpace(options.Audience),
                "Jwt:Issuer and Jwt:Audience must be configured.")
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.SigningKey) &&
                Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
                "Jwt:SigningKey must be configured and contain at least 32 UTF-8 bytes. " +
                "For development, set it with User Secrets.")
            .Validate(
                options => options.AccessTokenMinutes is > 0 and <= 1440,
                "Jwt:AccessTokenMinutes must be between 1 and 1440.")
            .ValidateOnStart();

        services
            .AddOptions<AuthLinkOptions>()
            .BindConfiguration(AuthLinkOptions.SectionName)
            .Validate(
                options => IsHttpOrHttpsAbsoluteUri(options.PublicBaseUrl),
                "Auth:PublicBaseUrl must be a valid absolute HTTP or HTTPS URL.")
            .Validate(
                options => IsHttpOrHttpsAbsoluteUri(options.PasswordResetUrl),
                "Auth:PasswordResetUrl must be a valid absolute HTTP or HTTPS URL.")
            .ValidateOnStart();

        services
            .AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.SectionName)
            .Validate(
                options => options.Port is >= 1 and <= 65535,
                "Smtp:Port must be between 1 and 65535.")
            .Validate(
                options => !(options.UseSsl && options.UseStartTls),
                "Configure only one of Smtp:UseSsl or Smtp:UseStartTls.")
            .Validate(
                options => string.IsNullOrWhiteSpace(options.Username) ||
                           !string.IsNullOrWhiteSpace(options.Password),
                "Smtp:Password is required when Smtp:Username is set.")
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuthIdentityService, IdentityAuthService>();
        services.AddScoped<IAuthNotificationService, AuthNotificationService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IAuthTokenService, AuthTokenService>();

        return services;
    }

    private static bool IsHttpOrHttpsAbsoluteUri(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
