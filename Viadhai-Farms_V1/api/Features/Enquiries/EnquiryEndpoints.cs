using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Features.Auth;

namespace ViadhaiFarms.Api.Features.Enquiries;

public static class EnquiryEndpoints
{
    public static IEndpointRouteBuilder MapEnquiryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var enquiries = endpoints.MapGroup("/api/enquiries")
            .WithTags("Enquiries");

        enquiries.MapPost("/", CreateAsync)
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Customer))
            .RequireRateLimiting(AuthRateLimiting.EnquirySubmissionPolicy)
            .WithName("CreateEnquiry")
            .WithSummary("Submit a product enquiry")
            .WithDescription("Saves the enquiry before attempting an Admin email notification.")
            .Produces<EnquiryResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status429TooManyRequests);

        enquiries.MapGet("/{id:int}", GetByIdAsync)
            .RequireAuthorization(policy =>
                policy.RequireRole(UserRoles.Admin, UserRoles.Customer))
            .WithName("GetEnquiryById")
            .WithSummary("Get an enquiry owned by the Customer or any enquiry as Admin")
            .Produces<EnquiryResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> CreateAsync(
        CreateEnquiryRequest request,
        ClaimsPrincipal user,
        IEnquiryService enquiryService,
        CancellationToken cancellationToken)
    {
        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                validationResults,
                validateAllProperties: true))
        {
            var errors = validationResults
                .SelectMany(result => result.MemberNames.Select(member =>
                    (Member: JsonNamingPolicy.CamelCase.ConvertName(member), result.ErrorMessage)))
                .GroupBy(item => item.Member)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(item => item.ErrorMessage ?? "The value is invalid.").ToArray());
            return TypedResults.ValidationProblem(errors);
        }

        var customerId = GetUserId(user);
        var outcome = await enquiryService.CreateAsync(request, customerId, cancellationToken);
        if (outcome.ProductNotFound)
        {
            return TypedResults.NotFound();
        }

        var enquiry = outcome.Enquiry
            ?? throw new InvalidOperationException("Enquiry creation returned no result.");
        return TypedResults.Created($"/api/enquiries/{enquiry.Id}", enquiry);
    }

    private static async Task<Results<Ok<EnquiryResponse>, NotFound>> GetByIdAsync(
        int id,
        ClaimsPrincipal user,
        IEnquiryService enquiryService,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(user);
        var enquiry = await enquiryService.GetByIdAsync(
            id,
            userId,
            user.IsInRole(UserRoles.Admin),
            cancellationToken);
        return enquiry is null ? TypedResults.NotFound() : TypedResults.Ok(enquiry);
    }

    private static int GetUserId(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(id, out var userId)
            ? userId
            : throw new InvalidOperationException("The authenticated user ID claim is missing or invalid.");
    }
}
