using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using ViadhaiFarms.Api.Domain;

namespace ViadhaiFarms.Api.Features.About;

public static class AboutEndpoints
{
    public static IEndpointRouteBuilder MapAboutEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var about = endpoints.MapGroup("/api/about")
            .WithTags("About Us")
            .RequireAuthorization(policy =>
                policy.RequireRole(UserRoles.Admin, UserRoles.Customer));
        about.MapGet("/", GetPublishedAsync)
            .WithName("GetPublishedAboutContent")
            .WithSummary("List published About Us sections")
            .Produces<IReadOnlyList<AboutContentResponse>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        var adminAbout = endpoints.MapGroup("/api/admin/about")
            .WithTags("Admin About Us")
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin));
        adminAbout.MapGet("/", GetAllAsync)
            .WithName("GetAllAboutContent")
            .WithSummary("List all About Us sections for editing")
            .Produces<IReadOnlyList<AboutContentResponse>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        adminAbout.MapGet("/{id:int}", GetByIdAsync)
            .WithName("GetAboutContentById")
            .WithSummary("Get an About Us section for editing")
            .Produces<AboutContentResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        adminAbout.MapPost("/", CreateAsync)
            .WithName("CreateAboutContent")
            .WithSummary("Create an About Us section")
            .Produces<AboutContentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);
        adminAbout.MapPut("/{id:int}", UpdateAsync)
            .WithName("UpdateAboutContent")
            .WithSummary("Update an About Us section")
            .Produces<AboutContentResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
        adminAbout.MapDelete("/{id:int}", DeleteAsync)
            .WithName("DeleteAboutContent")
            .WithSummary("Delete an About Us section")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Ok<IReadOnlyList<AboutContentResponse>>> GetPublishedAsync(
        IAboutService aboutService,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await aboutService.GetPublishedAsync(cancellationToken));

    private static async Task<Ok<IReadOnlyList<AboutContentResponse>>> GetAllAsync(
        IAboutService aboutService,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await aboutService.GetAllAsync(cancellationToken));

    private static async Task<Results<Ok<AboutContentResponse>, NotFound>> GetByIdAsync(
        int id,
        IAboutService aboutService,
        CancellationToken cancellationToken)
    {
        var section = await aboutService.GetByIdAsync(id, cancellationToken);
        return section is null ? TypedResults.NotFound() : TypedResults.Ok(section);
    }

    private static async Task<Results<
        Created<AboutContentResponse>,
        Conflict<ProblemDetails>>> CreateAsync(
        AboutContentRequest request,
        ClaimsPrincipal user,
        IAboutService aboutService,
        CancellationToken cancellationToken)
    {
        var outcome = await aboutService.CreateAsync(
            request,
            GetUserId(user),
            cancellationToken);
        return outcome.SectionKeyConflict
            ? ConflictResult("An About Us section with that key already exists.")
            : TypedResults.Created(
                $"/api/admin/about/{outcome.Content?.Id}",
                outcome.Content ?? throw new InvalidOperationException(
                    "About Us creation returned no content."));
    }

    private static async Task<Results<
        Ok<AboutContentResponse>,
        NotFound,
        Conflict<ProblemDetails>>> UpdateAsync(
        int id,
        AboutContentRequest request,
        ClaimsPrincipal user,
        IAboutService aboutService,
        CancellationToken cancellationToken)
    {
        var outcome = await aboutService.UpdateAsync(
            id,
            request,
            GetUserId(user),
            cancellationToken);
        if (outcome.NotFound)
        {
            return TypedResults.NotFound();
        }

        return outcome.SectionKeyConflict
            ? ConflictResult("An About Us section with that key already exists.")
            : TypedResults.Ok(outcome.Content
                ?? throw new InvalidOperationException("About Us update returned no content."));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteAsync(
        int id,
        IAboutService aboutService,
        CancellationToken cancellationToken)
    {
        var deleted = await aboutService.DeleteAsync(id, cancellationToken);
        return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static Conflict<ProblemDetails> ConflictResult(string detail) =>
        TypedResults.Conflict(new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "About Us section key conflict",
            Detail = detail
        });

    private static int GetUserId(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(id, out var userId)
            ? userId
            : throw new InvalidOperationException("The Admin user ID claim is missing or invalid.");
    }
}
