using System.Net;
using BuildingMaterialsStore.Application.Auth.Exceptions;
using BuildingMaterialsStore.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BuildingMaterialsStore.Api.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ApplicationValidationException validationException)
        {
            logger.LogInformation("Request rejected with {StatusCode}: Validation failed", StatusCodes.Status400BadRequest);
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(
                new ValidationProblemDetails(
                    validationException.Errors.ToDictionary(pair => pair.Key, pair => pair.Value))
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed",
                    Instance = httpContext.Request.Path
                },
                cancellationToken);
            return true;
        }

        var (status, title, detail) = exception switch
        {
            AuthenticationFailedException authFailed =>
                (StatusCodes.Status401Unauthorized, "Unauthorized", authFailed.Message),
            InvalidAuthTokenException invalidToken =>
                (StatusCodes.Status400BadRequest, "Invalid token", invalidToken.Message),
            BadHttpRequestException badRequestException =>
                (badRequestException.StatusCode, "Invalid request",
                    "The request body is malformed or exceeds the allowed size."),
            IdentityOperationException identityException =>
                (StatusCodes.Status400BadRequest, "Invalid account data",
                    string.Join(" ", identityException.Errors)),
            EmailDeliveryException emailException =>
                (StatusCodes.Status503ServiceUnavailable, "Email service unavailable",
                    emailException.Message),
            _ => (0, string.Empty, string.Empty)
        };

        if (status == 0)
        {
            return false;
        }

        if (status >= (int)HttpStatusCode.InternalServerError)
        {
            logger.LogError(exception, "Request failed while communicating with an external service.");
        }
        else
        {
            logger.LogInformation("Request rejected with {StatusCode}: {Title}", status, title);
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            cancellationToken);
        return true;
    }
}
