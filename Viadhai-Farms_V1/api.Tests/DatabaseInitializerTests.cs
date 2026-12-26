using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class DatabaseInitializerTests
{
    [Fact]
    public async Task SeedIdentityCreatesRolesAndConfiguredAdminIdempotently()
    {
        await using var provider = CreateIdentityProvider();
        await using var scope = provider.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BootstrapAdmin:Email"] = "admin@example.com",
                ["BootstrapAdmin:Password"] = "StrongAdmin!2026",
                ["BootstrapAdmin:FullName"] = "Viadhai Admin"
            })
            .Build();

        await DatabaseInitializer.SeedIdentityAsync(
            roleManager, userManager, configuration, NullLogger.Instance);
        await DatabaseInitializer.SeedIdentityAsync(
            roleManager, userManager, configuration, NullLogger.Instance);

        Assert.True(await roleManager.RoleExistsAsync(UserRoles.Admin));
        Assert.True(await roleManager.RoleExistsAsync(UserRoles.Customer));

        var admin = await userManager.FindByEmailAsync("admin@example.com");
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, UserRoles.Admin));
        Assert.True(await userManager.CheckPasswordAsync(admin, "StrongAdmin!2026"));
    }

    [Fact]
    public async Task DeletingProductMarksItDeletedAndHidesItFromNormalQueries()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var database = new FarmsDbContext(options);
        var product = new Product
        {
            Type = "Turmeric powder",
            Price = 12.50m,
            Currency = "USD",
            Unit = "kg",
            ShortDescription = "Export grade turmeric.",
            Specification = "Export grade",
            Uses = "Culinary use",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        database.Products.Add(product);
        await database.SaveChangesAsync();
        var enquiry = new Enquiry
        {
            CustomerId = 42,
            ProductId = product.Id,
            BuyerEmail = "buyer@example.com",
            Message = "Please share export details.",
            CreatedAt = DateTimeOffset.UtcNow
        };
        database.Enquiries.Add(enquiry);
        await database.SaveChangesAsync();

        database.Products.Remove(product);
        await database.SaveChangesAsync();

        Assert.True(product.IsDeleted);
        Assert.Empty(await database.Products.ToListAsync());
        Assert.Single(await database.Products.IgnoreQueryFilters().ToListAsync());
        Assert.Equal(enquiry.Id, Assert.Single(await database.Enquiries.ToListAsync()).Id);
    }

    private static ServiceProvider CreateIdentityProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<FarmsDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<FarmsDbContext>();
        return services.BuildServiceProvider();
    }
}
