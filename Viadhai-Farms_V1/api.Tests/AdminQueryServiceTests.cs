using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.Admin;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class AdminQueryServiceTests
{
    [Fact]
    public async Task CustomerSearchCountryDateFiltersAndPagingApplyToCustomerRoleOnly()
    {
        await using var database = await CreateDatabaseAsync();
        var service = new AdminQueryService(database);

        var page = await service.GetCustomersAsync(
            new AdminCustomerFilter("Acme", "India", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)),
            1,
            1,
            CancellationToken.None);
        var secondPage = await service.GetCustomersAsync(
            new AdminCustomerFilter("Acme", "India", null, null),
            2,
            1,
            CancellationToken.None);
        var responseJson = JsonSerializer.Serialize(page);

        var customer = Assert.Single(page.Items);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(2, secondPage.TotalCount);
        Assert.Equal(10, Assert.Single(secondPage.Items).Id);
        Assert.Equal("Acme Exporters", customer.CompanyName);
        Assert.True(customer.MarketingConsent);
        Assert.DoesNotContain("PasswordHash", responseJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NormalizedEmail", responseJson, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["India", "United States"], await service.GetCustomerCountriesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ExportContainsOnlyFilteredCustomersAndStoresFormulaLikeValuesAsText()
    {
        await using var database = await CreateDatabaseAsync();
        var service = new AdminQueryService(database);
        var bytes = await service.ExportCustomersAsync(
            new AdminCustomerFilter("=HYPERLINK", "India", null, null),
            CancellationToken.None);

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheet("Customers");

        Assert.Equal("Marketing consent", worksheet.Cell(1, 10).GetString());
        Assert.Equal(2, worksheet.LastRowUsed()!.RowNumber());
        Assert.Equal("=HYPERLINK(\"https://example.test\")", worksheet.Cell(2, 2).GetString());
        Assert.Equal(XLDataType.Text, worksheet.Cell(2, 2).DataType);
        Assert.False(worksheet.Cell(2, 2).HasFormula);
        Assert.Equal("Acme Exporters", worksheet.Cell(2, 5).GetString());
        Assert.Equal("+919876543210", worksheet.Cell(2, 4).GetString());
        Assert.Equal(XLDataType.Text, worksheet.Cell(2, 4).DataType);
        Assert.True(worksheet.Cell(2, 10).GetBoolean());
        Assert.Equal(XLDataType.Text, worksheet.Cell(2, 5).DataType);
        Assert.False(worksheet.Cell(2, 5).HasFormula);
    }

    [Fact]
    public async Task CustomerEnquiriesIncludeSoftDeletedProductHistory()
    {
        await using var database = await CreateDatabaseAsync();
        var service = new AdminQueryService(database);

        var customerPage = await service.GetCustomerEnquiriesAsync(
            10,
            1,
            25,
            CancellationToken.None);
        var allPage = await service.GetEnquiriesAsync(1, 25, CancellationToken.None);

        var customerEnquiry = Assert.Single(customerPage!.Items);
        Assert.Equal("Archived turmeric grade", customerEnquiry.ProductType);
        Assert.Equal(1, allPage.TotalCount);
        Assert.Null(await service.GetCustomerEnquiriesAsync(20, 1, 25, CancellationToken.None));
    }

    private static async Task<FarmsDbContext> CreateDatabaseAsync()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var database = new FarmsDbContext(options);
        var registeredAt = new DateTimeOffset(2026, 1, 15, 8, 30, 0, TimeSpan.Zero);
        var customer = new ApplicationUser
        {
            Id = 10,
            UserName = "buyer@example.test",
            Email = "buyer@example.test",
            PasswordHash = "this-must-never-be-exported",
            FullName = "=HYPERLINK(\"https://example.test\")",
            CreatedAt = registeredAt,
            IsActive = true,
            EmailConfirmed = true
        };
        var profile = new CustomerProfile
        {
            UserId = customer.Id,
            User = customer,
            CompanyName = "Acme Exporters",
            Country = "India",
            Mobile = "+919876543210",
            MarketingConsent = true,
            MarketingConsentAt = registeredAt
        };
        var admin = new ApplicationUser
        {
            Id = 20,
            UserName = "admin@example.test",
            Email = "admin@example.test",
            PasswordHash = "admin-hash-must-not-be-included",
            FullName = "Site Admin",
            CreatedAt = registeredAt,
            IsActive = true
        };
        var secondCustomer = new ApplicationUser
        {
            Id = 11,
            UserName = "buyer2@example.test",
            Email = "buyer2@example.test",
            FullName = "Buyer Two",
            CreatedAt = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero),
            IsActive = true
        };
        var thirdCustomer = new ApplicationUser
        {
            Id = 12,
            UserName = "buyer3@example.test",
            Email = "buyer3@example.test",
            FullName = "Other Buyer",
            CreatedAt = new DateTimeOffset(2026, 1, 20, 0, 0, 0, TimeSpan.Zero),
            IsActive = true
        };
        var secondProfile = new CustomerProfile
        {
            UserId = secondCustomer.Id,
            User = secondCustomer,
            CompanyName = "Acme Imports",
            Country = "India",
            Mobile = "+919876543211",
            MarketingConsent = false,
            MarketingConsentAt = registeredAt
        };
        var thirdProfile = new CustomerProfile
        {
            UserId = thirdCustomer.Id,
            User = thirdCustomer,
            CompanyName = "Other Imports",
            Country = "United States",
            Mobile = "+14155550124",
            MarketingConsent = false,
            MarketingConsentAt = registeredAt
        };
        var product = new Product
        {
            Id = 4,
            Type = "Archived turmeric grade",
            Price = 100,
            Currency = "INR",
            Unit = "kg",
            ShortDescription = "Archived item",
            Specification = "Archived specification",
            Uses = "Archived use",
            CreatedAt = registeredAt,
            UpdatedAt = registeredAt,
            IsDeleted = true
        };

        database.Roles.AddRange(
            new IdentityRole<int>
            {
                Id = 1,
                Name = UserRoles.Customer,
                NormalizedName = UserRoles.Customer.ToUpperInvariant()
            },
            new IdentityRole<int>
            {
                Id = 2,
                Name = UserRoles.Admin,
                NormalizedName = UserRoles.Admin.ToUpperInvariant()
            });
        database.Users.AddRange(customer, secondCustomer, thirdCustomer, admin);
        database.CustomerProfiles.AddRange(profile, secondProfile, thirdProfile);
        database.UserRoles.AddRange(
            new IdentityUserRole<int> { UserId = customer.Id, RoleId = 1 },
            new IdentityUserRole<int> { UserId = secondCustomer.Id, RoleId = 1 },
            new IdentityUserRole<int> { UserId = thirdCustomer.Id, RoleId = 1 },
            new IdentityUserRole<int> { UserId = admin.Id, RoleId = 2 });
        database.Products.Add(product);
        database.Enquiries.Add(new Enquiry
        {
            Id = 7,
            CustomerId = customer.Id,
            ProductId = product.Id,
            BuyerCompanyName = profile.CompanyName,
            BuyerContactName = customer.FullName,
            BuyerEmail = customer.Email!,
            BuyerCountry = profile.Country,
            BuyerMobile = profile.Mobile,
            QuantityRequired = 50,
            QuantityUnit = "kg",
            Message = "Please send the export specification.",
            Status = EnquiryStatus.Pending,
            CreatedAt = registeredAt
        });
        await database.SaveChangesAsync();
        return database;
    }
}
