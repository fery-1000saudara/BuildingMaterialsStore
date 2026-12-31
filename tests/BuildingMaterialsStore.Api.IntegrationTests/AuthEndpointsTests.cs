using System.Net;
using System.Net.Http.Json;
using BuildingMaterialsStore.Application.Auth.Models;
using BuildingMaterialsStore.Application.Common.Exceptions;
using BuildingMaterialsStore.Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace BuildingMaterialsStore.Api.IntegrationTests;

public sealed class AuthEndpointsTests
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Register_ValidPayload_ReturnsAcceptedAndSendsVerificationEmail()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { fullName = "Ayu Pratama", email = "ayu@example.com", password = "SecurePass123" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, factory.NotificationService.VerificationCalls);
        var body = await response.Content.ReadFromJsonAsync<MessageResponse>();
        Assert.NotNull(body);
        Assert.Contains("verification link", body.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_InvalidPayload_ReturnsBadRequestValidationProblemDetails()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { fullName = "A", email = "invalid", password = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithBearerToken()
    {
        await using var factory = new AuthApiFactory();
        factory.IdentityService.SignInUser =
            new UserAccount("user-1", "ayu@example.com", "Ayu Pratama", true);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "ayu@example.com", password = "SecurePass123" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<AuthTokenResponse>();
        Assert.NotNull(token);
        Assert.Equal("Bearer", token.TokenType);
        Assert.False(string.IsNullOrWhiteSpace(token.AccessToken));
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsUnauthorizedProblemDetails()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "ayu@example.com", password = "WrongPassword" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(401, problem.Status);
    }

    [Fact]
    public async Task VerifyEmail_InvalidToken_ReturnsBadRequestProblemDetails()
    {
        await using var factory = new AuthApiFactory();
        factory.IdentityService.ConfirmEmailResult = false;
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/auth/verify-email?userId=user-1&token=bad-token");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
    }

    [Fact]
    public async Task ForgotPassword_EmailDeliveryFailure_ReturnsServiceUnavailableProblemDetails()
    {
        await using var factory = new AuthApiFactory();
        factory.IdentityService.ExistingUser =
            new UserAccount("user-1", "ayu@example.com", "Ayu Pratama", true);
        factory.NotificationService.ExceptionToThrow =
            new EmailDeliveryException("SMTP server unreachable.");
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new { email = "ayu@example.com" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(503, problem.Status);
    }
}
