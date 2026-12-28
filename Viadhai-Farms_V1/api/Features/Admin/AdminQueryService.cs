using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Features.Admin;

public sealed class AdminQueryService(FarmsDbContext database) : IAdminQueryService
{
    public async Task<AdminPageResponse<AdminCustomerResponse>> GetCustomersAsync(
        AdminCustomerFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var roleId = await GetCustomerRoleIdAsync(cancellationToken);
        if (roleId is null)
        {
            return new AdminPageResponse<AdminCustomerResponse>([], page, pageSize, 0);
        }

        var query = ApplyCustomerFilters(
            database.Users.AsNoTracking().Where(user =>
                database.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id && userRole.RoleId == roleId)),
            filter);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(user => user.CreatedAt)
            .ThenByDescending(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new AdminCustomerResponse(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.CustomerProfile == null
                    ? user.PhoneNumber
                    : user.CustomerProfile.Mobile,
                user.CustomerProfile == null
                    ? null
                    : user.CustomerProfile.CompanyName,
                user.CustomerProfile == null
                    ? null
                    : user.CustomerProfile.Country,
                user.CreatedAt,
                user.IsActive,
                user.EmailConfirmed,
                user.CustomerProfile != null && user.CustomerProfile.MarketingConsent,
                user.CustomerProfile != null && user.CustomerProfile.MarketingConsent
                    ? user.CustomerProfile.MarketingConsentAt
                    : null))
            .ToListAsync(cancellationToken);

        return new AdminPageResponse<AdminCustomerResponse>(items, page, pageSize, totalCount);
    }

    public async Task<IReadOnlyList<string>> GetCustomerCountriesAsync(
        CancellationToken cancellationToken)
    {
        var roleId = await GetCustomerRoleIdAsync(cancellationToken);
        if (roleId is null)
        {
            return [];
        }

        return await database.CustomerProfiles
            .AsNoTracking()
            .Where(profile =>
                profile.Country != null
                && profile.Country != string.Empty
                && database.UserRoles.Any(userRole =>
                    userRole.UserId == profile.UserId && userRole.RoleId == roleId))
            .Select(profile => profile.Country!)
            .Distinct()
            .OrderBy(country => country)
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminPageResponse<AdminEnquiryResponse>?> GetCustomerEnquiriesAsync(
        int customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var roleId = await GetCustomerRoleIdAsync(cancellationToken);
        if (roleId is null || !await database.UserRoles.AnyAsync(
                userRole => userRole.UserId == customerId && userRole.RoleId == roleId,
                cancellationToken))
        {
            return null;
        }

        return await GetEnquiriesPageAsync(customerId, page, pageSize, cancellationToken);
    }

    public Task<AdminPageResponse<AdminEnquiryResponse>> GetEnquiriesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        GetEnquiriesPageAsync(null, page, pageSize, cancellationToken);

    public async Task<byte[]> ExportCustomersAsync(
        AdminCustomerFilter filter,
        CancellationToken cancellationToken)
    {
        var roleId = await GetCustomerRoleIdAsync(cancellationToken);
        var query = database.Users.AsNoTracking().Where(user =>
            roleId != null
            && database.UserRoles.Any(userRole =>
                userRole.UserId == user.Id && userRole.RoleId == roleId));
        var customers = await ApplyCustomerFilters(query, filter)
            .OrderByDescending(user => user.CreatedAt)
            .ThenByDescending(user => user.Id)
            .Select(user => new AdminCustomerResponse(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.CustomerProfile == null
                    ? user.PhoneNumber
                    : user.CustomerProfile.Mobile,
                user.CustomerProfile == null
                    ? null
                    : user.CustomerProfile.CompanyName,
                user.CustomerProfile == null
                    ? null
                    : user.CustomerProfile.Country,
                user.CreatedAt,
                user.IsActive,
                user.EmailConfirmed,
                user.CustomerProfile != null && user.CustomerProfile.MarketingConsent,
                user.CustomerProfile != null && user.CustomerProfile.MarketingConsent
                    ? user.CustomerProfile.MarketingConsentAt
                    : null))
            .ToListAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Customers");
        var headers = new[]
        {
            "Customer ID",
            "Full name",
            "Email",
            "Mobile",
            "Company",
            "Country",
            "Registered at (UTC)",
            "Active",
            "Email confirmed",
            "Marketing consent",
            "Marketing consent at (UTC)"
        };
        for (var column = 0; column < headers.Length; column++)
        {
            SetTextCell(worksheet, 1, column + 1, headers[column]);
        }

        for (var index = 0; index < customers.Count; index++)
        {
            var row = index + 2;
            var customer = customers[index];
            worksheet.Cell(row, 1).Value = customer.Id;
            SetTextCell(worksheet, row, 2, customer.FullName);
            SetTextCell(worksheet, row, 3, customer.Email);
            SetTextCell(worksheet, row, 4, customer.Mobile);
            SetTextCell(worksheet, row, 5, customer.CompanyName);
            SetTextCell(worksheet, row, 6, customer.Country);
            SetDateCell(worksheet.Cell(row, 7), customer.RegisteredAt);
            worksheet.Cell(row, 8).Value = customer.IsActive;
            worksheet.Cell(row, 9).Value = customer.EmailConfirmed;
            worksheet.Cell(row, 10).Value = customer.MarketingConsent;
            if (customer.MarketingConsentAt is { } consentAt)
            {
                SetDateCell(worksheet.Cell(row, 11), consentAt);
            }
            else
            {
                SetTextCell(worksheet, row, 11, null);
            }
        }

        var header = worksheet.Range(1, 1, 1, headers.Length);
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#294434");
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        worksheet.SheetView.FreezeRows(1);
        worksheet.RangeUsed()!.SetAutoFilter();
        worksheet.Columns().AdjustToContents(1, 60);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private IQueryable<ApplicationUser> ApplyCustomerFilters(
        IQueryable<ApplicationUser> query,
        AdminCustomerFilter filter)
    {
        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(user =>
                user.FullName.Contains(search)
                || (user.Email != null && user.Email.Contains(search))
                || (user.PhoneNumber != null && user.PhoneNumber.Contains(search))
                || (user.CustomerProfile != null
                    && ((user.CustomerProfile.CompanyName != null
                            && user.CustomerProfile.CompanyName.Contains(search))
                        || (user.CustomerProfile.Country != null
                            && user.CustomerProfile.Country.Contains(search))
                        || (user.CustomerProfile.Mobile != null
                            && user.CustomerProfile.Mobile.Contains(search)))));
        }

        var country = filter.Country?.Trim();
        if (!string.IsNullOrEmpty(country))
        {
            query = query.Where(user =>
                user.CustomerProfile != null && user.CustomerProfile.Country == country);
        }

        if (filter.RegisteredFrom is { } from)
        {
            var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(user => user.CreatedAt >= start);
        }

        if (filter.RegisteredTo is { } to && to != DateOnly.MaxValue)
        {
            var endExclusive = new DateTimeOffset(
                to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero);
            query = query.Where(user => user.CreatedAt < endExclusive);
        }

        return query;
    }

    private async Task<AdminPageResponse<AdminEnquiryResponse>> GetEnquiriesPageAsync(
        int? customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query =
            from enquiry in database.Enquiries.AsNoTracking()
            join customer in database.Users.AsNoTracking()
                on enquiry.CustomerId equals customer.Id
            join product in database.Products.IgnoreQueryFilters().AsNoTracking()
                on enquiry.ProductId equals product.Id
            select new { Enquiry = enquiry, Customer = customer, Product = product };

        if (customerId is { } id)
        {
            query = query.Where(item => item.Enquiry.CustomerId == id);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(item => item.Enquiry.CreatedAt)
            .ThenByDescending(item => item.Enquiry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new AdminEnquiryResponse(
                item.Enquiry.Id,
                item.Enquiry.CustomerId,
                item.Customer.FullName,
                item.Customer.Email ?? string.Empty,
                item.Enquiry.ProductId,
                item.Product.Type,
                item.Enquiry.BuyerCompanyName,
                item.Enquiry.BuyerContactName,
                item.Enquiry.BuyerEmail,
                item.Enquiry.BuyerCountry,
                item.Enquiry.BuyerMobile,
                item.Enquiry.QuantityRequired,
                item.Enquiry.QuantityUnit,
                item.Enquiry.Message,
                item.Enquiry.Status.ToString(),
                item.Enquiry.CreatedAt))
            .ToListAsync(cancellationToken);

        return new AdminPageResponse<AdminEnquiryResponse>(items, page, pageSize, totalCount);
    }

    private Task<int?> GetCustomerRoleIdAsync(CancellationToken cancellationToken) =>
        database.Roles
            .AsNoTracking()
            .Where(role => role.Name == UserRoles.Customer)
            .Select(role => (int?)role.Id)
            .SingleOrDefaultAsync(cancellationToken);

    private static void SetTextCell(IXLWorksheet worksheet, int row, int column, string? value)
    {
        var cell = worksheet.Cell(row, column);
        cell.Value = value ?? string.Empty;
    }

    private static void SetDateCell(IXLCell cell, DateTimeOffset value)
    {
        cell.Value = value.UtcDateTime;
        cell.Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
    }
}
