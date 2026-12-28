using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using ViadhaiFarms.Api.Domain;

namespace ViadhaiFarms.Api.Features.Admin;

public static class AdminEndpoints
{
    private const int MaximumPage = 1_000_000;
    private const int MaximumPageSize = 100;
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin));

        admin.MapGet("/customers", GetCustomersAsync)
            .WithName("GetAdminCustomers")
            .WithSummary("Search and page Customer accounts")
            .WithDescription("Returns Customer profile details without Identity credentials or hashes.")
            .Produces<AdminPageResponse<AdminCustomerResponse>>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        admin.MapGet("/customers/countries", GetCustomerCountriesAsync)
            .WithName("GetAdminCustomerCountries")
            .WithSummary("List countries used by Customer profiles")
            .Produces<IReadOnlyList<string>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        admin.MapGet("/customers/export.xlsx", ExportCustomersAsync)
            .WithName("ExportAdminCustomers")
            .WithSummary("Export filtered Customer accounts to Excel")
            .WithDescription("Exports all matching Customers and writes all text values as literal text cells.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelContentType)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        admin.MapGet("/customers/{customerId:int}/enquiries", GetCustomerEnquiriesAsync)
            .WithName("GetAdminCustomerEnquiries")
            .WithSummary("List enquiries submitted by one Customer")
            .Produces<AdminPageResponse<AdminEnquiryResponse>>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        admin.MapGet("/enquiries", GetEnquiriesAsync)
            .WithName("GetAdminEnquiries")
            .WithSummary("List all Customer enquiries")
            .Produces<AdminPageResponse<AdminEnquiryResponse>>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return endpoints;
    }

    private static async Task<Results<
        Ok<AdminPageResponse<AdminCustomerResponse>>,
        ValidationProblem>> GetCustomersAsync(
        IAdminQueryService service,
        CancellationToken cancellationToken,
        string? search = null,
        string? country = null,
        DateOnly? registeredFrom = null,
        DateOnly? registeredTo = null,
        int page = 1,
        int pageSize = 25)
    {
        var filter = new AdminCustomerFilter(search, country, registeredFrom, registeredTo);
        var errors = Validate(filter, page, pageSize);
        if (errors.Count != 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var result = await service.GetCustomersAsync(
            filter,
            page,
            pageSize,
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<IReadOnlyList<string>>> GetCustomerCountriesAsync(
        IAdminQueryService service,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.GetCustomerCountriesAsync(cancellationToken));

    private static async Task<Results<
        FileContentHttpResult,
        ValidationProblem>> ExportCustomersAsync(
        IAdminQueryService service,
        CancellationToken cancellationToken,
        string? search = null,
        string? country = null,
        DateOnly? registeredFrom = null,
        DateOnly? registeredTo = null)
    {
        var filter = new AdminCustomerFilter(search, country, registeredFrom, registeredTo);
        var errors = Validate(filter, null, null);
        if (errors.Count != 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var content = await service.ExportCustomersAsync(filter, cancellationToken);
        var filename = $"viadhai-customers-{DateTime.UtcNow:yyyyMMdd}.xlsx";
        return TypedResults.File(content, ExcelContentType, filename);
    }

    private static async Task<Results<
        Ok<AdminPageResponse<AdminEnquiryResponse>>,
        NotFound,
        ValidationProblem>> GetCustomerEnquiriesAsync(
        int customerId,
        IAdminQueryService service,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 25)
    {
        var errors = ValidatePage(page, pageSize);
        if (errors.Count != 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var result = await service.GetCustomerEnquiriesAsync(
            customerId,
            page,
            pageSize,
            cancellationToken);
        return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
    }

    private static async Task<Results<
        Ok<AdminPageResponse<AdminEnquiryResponse>>,
        ValidationProblem>> GetEnquiriesAsync(
        IAdminQueryService service,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 25)
    {
        var errors = ValidatePage(page, pageSize);
        if (errors.Count != 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return TypedResults.Ok(await service.GetEnquiriesAsync(page, pageSize, cancellationToken));
    }

    private static Dictionary<string, string[]> Validate(
        AdminCustomerFilter filter,
        int? page,
        int? pageSize)
    {
        var errors = new Dictionary<string, string[]>();
        if (filter.Search?.Length > 200)
        {
            errors["search"] = ["Search must be 200 characters or fewer."];
        }

        if (filter.Country?.Length > 100)
        {
            errors["country"] = ["Country must be 100 characters or fewer."];
        }

        if (filter.RegisteredFrom is { } from
            && filter.RegisteredTo is { } to
            && from > to)
        {
            errors["registeredTo"] = ["The end date must be on or after the start date."];
        }

        if (page is { } currentPage && pageSize is { } currentPageSize)
        {
            foreach (var (key, message) in ValidatePageValues(currentPage, currentPageSize))
            {
                errors[key] = [message];
            }
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidatePage(int page, int pageSize) =>
        ValidatePageValues(page, pageSize)
            .ToDictionary(item => item.Key, item => new[] { item.Value });

    private static Dictionary<string, string> ValidatePageValues(int page, int pageSize)
    {
        var errors = new Dictionary<string, string>();
        if (page is < 1 or > MaximumPage)
        {
            errors["page"] = $"Page must be between 1 and {MaximumPage}.";
        }

        if (pageSize is < 1 or > MaximumPageSize)
        {
            errors["pageSize"] = $"Page size must be between 1 and {MaximumPageSize}.";
        }

        return errors;
    }
}
