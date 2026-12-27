using System.Text.Json;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ViadhaiFarms.Api.Features.Auth;

public static class AuthRateLimiting
{
    private static readonly JsonSerializerOptions ProblemJsonOptions =
        new(JsonSerializerDefaults.Web);

    public const string LoginPolicy = "auth-login";
    public const string RegistrationPolicy = "auth-register";
    public const string EnquirySubmissionPolicy = "enquiry-submit";

    public static void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            var response = context.HttpContext.Response;
            response.StatusCode = StatusCodes.Status429TooManyRequests;
            response.ContentType = "application/problem+json";
            await JsonSerializer.SerializeAsync(response.Body, new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests.",
                Detail = "Wait before trying this action again.",
                Instance = context.HttpContext.Request.Path
            }, ProblemJsonOptions, cancellationToken);
        };
        options.AddPolicy(LoginPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        options.AddPolicy(RegistrationPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        options.AddPolicy(EnquirySubmissionPolicy, context =>
        {
            var customerId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var partitionKey = string.IsNullOrWhiteSpace(customerId)
                ? $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}"
                : $"customer:{customerId}";
            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        });
    }
}
