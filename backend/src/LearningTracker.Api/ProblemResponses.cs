using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using LearningTracker.Api.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace LearningTracker.Api;

public sealed class ProblemResponses(ILogger<ProblemResponses> logger) : IExceptionHandler
{
    public static ProblemHttpResult NotFound(string detail) =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not Found", detail: detail);

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ApiProblemException problem => (problem.StatusCode, problem.Title, problem.Detail),
            ArgumentException or ValidationException =>
                (StatusCodes.Status400BadRequest, "Bad Request", "The request contains invalid input."),
            BadHttpRequestException or JsonException =>
                (StatusCodes.Status400BadRequest, "Bad Request", "The request body is invalid."),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            logger.LogError(
                exception,
                "Unhandled API request failure for {RequestMethod} {RequestPath}",
                httpContext.Request.Method,
                httpContext.Request.Path);
            return false;
        }

        logger.LogWarning(
            "API request rejected with {StatusCode} for {RequestMethod} {RequestPath}",
            statusCode,
            httpContext.Request.Method,
            httpContext.Request.Path);

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);
        return true;
    }
}
