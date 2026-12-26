using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using ViadhaiFarms.Api.Domain;
using Microsoft.AspNetCore.RateLimiting;

namespace ViadhaiFarms.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth").WithTags("Authentication");

        auth.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimiting.RegistrationPolicy)
            .WithName("RegisterCustomer")
            .WithSummary("Register a Customer account")
            .WithDescription("Creates a buyer account, profile, and Customer role membership.")
            .Produces<AuthResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        auth.MapPost("/admins", RegisterAdminAsync)
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin))
            .RequireRateLimiting(AuthRateLimiting.RegistrationPolicy)
            .WithName("RegisterAdmin")
            .WithSummary("Create an Admin account")
            .WithDescription("Creates an Admin account. Only a logged-in Admin can call this endpoint.")
            .Produces<AuthUserResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        auth.MapGet("/admins/{id:int}", GetAdminByIdAsync)
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin))
            .WithName("GetAdminById")
            .WithSummary("Get an Admin account")
            .WithDescription("Returns a single Admin account. Only logged-in Admins can call this endpoint.")
            .Produces<AuthUserResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        auth.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimiting.LoginPolicy)
            .WithName("Login")
            .WithSummary("Sign in and receive a JWT")
            .WithDescription("Validates credentials and returns a JWT with the user's Identity roles.")
            .Produces<AuthResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        auth.MapGet("/me", GetCurrentUserAsync)
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin, UserRoles.Customer))
            .WithName("GetCurrentUser")
            .WithSummary("Get the current account profile")
            .WithDescription("Returns the authenticated account and its Customer profile, if present.")
            .Produces<AuthUserResponse>()
            .Produces(StatusCodes.Status401Unauthorized);

        return endpoints;
    }

    private static async Task<Results<
        Created<AuthUserResponse>,
        Conflict<ProblemDetails>,
        ValidationProblem>> RegisterAdminAsync(
        RegisterAdminRequest request,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        var outcome = await authService.RegisterAdminAsync(request, cancellationToken);
        if (outcome.EmailConflict)
        {
            return TypedResults.Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "An account with this email already exists."
            });
        }

        if (outcome.Errors is not null)
        {
            return TypedResults.ValidationProblem(outcome.Errors);
        }

        var user = outcome.User
            ?? throw new InvalidOperationException("Admin registration returned no result.");
        return TypedResults.Created($"/api/auth/admins/{user.Id}", user);
    }

    private static async Task<Results<Ok<AuthUserResponse>, NotFound>> GetAdminByIdAsync(
        int id,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        var user = await authService.GetAdminByIdAsync(id, cancellationToken);
        return user is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(user);
    }

    private static async Task<Results<
        Created<AuthResponse>,
        Conflict<ProblemDetails>,
        ValidationProblem>> RegisterAsync(
        RegisterRequest request,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        var outcome = await authService.RegisterAsync(request, cancellationToken);
        if (outcome.EmailConflict)
        {
            return TypedResults.Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "An account with this email already exists."
            });
        }

        if (outcome.Errors is not null)
        {
            return TypedResults.ValidationProblem(outcome.Errors);
        }

        var response = outcome.Response
            ?? throw new InvalidOperationException("Customer registration returned no result.");
        return TypedResults.Created("/api/auth/me", response);
    }

    private static async Task<Results<Ok<AuthResponse>, UnauthorizedHttpResult>> LoginAsync(
        LoginRequest request,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, cancellationToken);
        return response is null
            ? TypedResults.Unauthorized()
            : TypedResults.Ok(response);
    }

    private static async Task<Results<Ok<AuthUserResponse>, UnauthorizedHttpResult>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var user = await authService.GetCurrentUserAsync(userId, cancellationToken);
        return user is null
            ? TypedResults.Unauthorized()
            : TypedResults.Ok(user);
    }
}
