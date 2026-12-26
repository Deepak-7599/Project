using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.Auth;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class AuthRegistrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CustomerRegistrationPersistsMarketingChoiceAndCaptureTime(bool consent)
    {
        await using var provider = CreateIdentityProvider();
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
        await roleManager.CreateAsync(new IdentityRole<int>(UserRoles.Customer));

        var database = services.GetRequiredService<FarmsDbContext>();
        var authService = new AuthService(
            database,
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            services.GetRequiredService<SignInManager<ApplicationUser>>(),
            new FixedTokenIssuer());
        var startedAt = DateTimeOffset.UtcNow;

        var outcome = await authService.RegisterAsync(new RegisterRequest
        {
            FullName = "Buyer Example",
            Email = $"buyer-{consent}@example.com",
            Password = "StrongBuyer!2026",
            CompanyName = "Example Imports",
            Country = "India",
            Mobile = "+919876543210",
            MarketingConsent = consent
        }, CancellationToken.None);

        Assert.NotNull(outcome.Response);
        Assert.Equal(UserRoles.Customer, outcome.Response.User.Role);
        var profile = await database.CustomerProfiles.SingleAsync();
        Assert.Equal(consent, profile.MarketingConsent);
        Assert.InRange(profile.MarketingConsentAt, startedAt, DateTimeOffset.UtcNow);
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync($"buyer-{consent}@example.com");
        Assert.NotNull(user);
        Assert.True(await userManager.CheckPasswordAsync(user, "StrongBuyer!2026"));
        Assert.True(await userManager.IsInRoleAsync(user, UserRoles.Customer));
    }

    [Fact]
    public async Task AdminRegistrationCreatesAnIdentityAdminWithoutCustomerProfile()
    {
        await using var provider = CreateIdentityProvider();
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
        await roleManager.CreateAsync(new IdentityRole<int>(UserRoles.Admin));

        var authService = new AuthService(
            services.GetRequiredService<FarmsDbContext>(),
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            services.GetRequiredService<SignInManager<ApplicationUser>>(),
            new FixedTokenIssuer());
        var outcome = await authService.RegisterAdminAsync(new RegisterAdminRequest
        {
            FullName = "New Administrator",
            Email = "new-admin@example.com",
            Password = "StrongAdmin!2026"
        }, CancellationToken.None);

        Assert.NotNull(outcome.User);
        Assert.Equal(UserRoles.Admin, outcome.User.Role);
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("new-admin@example.com");
        Assert.NotNull(user);
        Assert.True(await userManager.CheckPasswordAsync(user, "StrongAdmin!2026"));
        Assert.True(await userManager.IsInRoleAsync(user, UserRoles.Admin));
        Assert.Empty(await services.GetRequiredService<FarmsDbContext>().CustomerProfiles.ToListAsync());
    }

    private static ServiceProvider CreateIdentityProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddAuthentication();
        services.AddDbContext<FarmsDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(warnings =>
                    warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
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
            .AddEntityFrameworkStores<FarmsDbContext>()
            .AddSignInManager();
        return services.BuildServiceProvider();
    }

    private sealed class FixedTokenIssuer : ITokenIssuer
    {
        public AuthResponse Create(
            ApplicationUser user,
            IEnumerable<string> roles,
            AuthUserResponse responseUser) =>
            new("test-token", DateTimeOffset.UtcNow.AddMinutes(1), responseUser);
    }
}
