using BuildingMaterialsStore.Application.Auth.ForgotPassword;
using BuildingMaterialsStore.Application.Auth.Login;
using BuildingMaterialsStore.Application.Auth.Models;
using BuildingMaterialsStore.Application.Auth.Register;
using BuildingMaterialsStore.Application.Auth.ResetPassword;
using BuildingMaterialsStore.Application.Auth.VerifyEmail;
using MediatR;

namespace BuildingMaterialsStore.Api.Endpoints.Auth;

public static class AuthEndpoints
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth")
            .WithTags("Authentication")
            .RequireRateLimiting("auth");

        auth.MapPost("/register", async (
                RegisterRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var response = await sender.Send(
                    new RegisterCommand(request.FullName, request.Email, request.Password),
                    cancellationToken);
                return TypedResults.Accepted((string?)null, response);
            })
            .WithName("Register")
            .WithSummary("Register a new account")
            .WithDescription("Creates an account and sends an email verification link.")
            .Produces<MessageResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        auth.MapPost("/login", async (
                LoginRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var response = await sender.Send(
                    new LoginCommand(request.Email, request.Password),
                    cancellationToken);
                return TypedResults.Ok(response);
            })
            .WithName("Login")
            .WithSummary("Sign in and receive a JWT access token")
            .WithDescription("Only email-verified accounts can sign in.")
            .Produces<AuthTokenResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapGet("/verify-email", async (
                string userId,
                string token,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var response = await sender.Send(
                    new VerifyEmailCommand(userId, token),
                    cancellationToken);
                return TypedResults.Ok(response);
            })
            .WithName("VerifyEmail")
            .WithSummary("Verify an account email address")
            .WithDescription("Consumes the single-use verification token delivered by email.")
            .Produces<MessageResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/forgot-password", async (
                ForgotPasswordRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var response = await sender.Send(
                    new ForgotPasswordCommand(request.Email),
                    cancellationToken);
                return TypedResults.Ok(response);
            })
            .WithName("ForgotPassword")
            .WithSummary("Request a password-reset link")
            .WithDescription("Returns the same message whether or not an eligible account exists.")
            .Produces<MessageResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        auth.MapPost("/reset-password", async (
                ResetPasswordRequest request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var response = await sender.Send(
                    new ResetPasswordCommand(request.UserId, request.Token, request.NewPassword),
                    cancellationToken);
                return TypedResults.Ok(response);
            })
            .WithName("ResetPassword")
            .WithSummary("Set a new password using a reset token")
            .WithDescription("Consumes the single-use reset token delivered by email.")
            .Produces<MessageResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return app;
    }
}
