using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.Auth;

namespace ViadhaiFarms.Api.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        FarmsDbContext database,
        RoleManager<IdentityRole<int>> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        await database.Database.MigrateAsync(cancellationToken);
        await SeedIdentityAsync(roleManager, userManager, configuration, logger);
    }

    public static async Task SeedIdentityAsync(
        RoleManager<IdentityRole<int>> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        await EnsureRoleAsync(roleManager, UserRoles.Admin);
        await EnsureRoleAsync(roleManager, UserRoles.Customer);

        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        if (!AuthValidation.IsValidEmail(email) || !AuthValidation.IsValidPassword(password))
        {
            throw new InvalidOperationException(
                "Configure BootstrapAdmin:Email and a strong BootstrapAdmin:Password externally.");
        }

        var normalizedEmail = email!.Trim().ToLowerInvariant();
        var admin = await userManager.FindByEmailAsync(normalizedEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                EmailConfirmed = true,
                FullName = configuration["BootstrapAdmin:FullName"]?.Trim()
                    is { Length: > 0 } fullName
                    ? fullName
                    : "Viadhai Farms Admin",
                CreatedAt = DateTimeOffset.UtcNow,
                IsActive = true
            };
            var createResult = await userManager.CreateAsync(admin, password!);
            if (!createResult.Succeeded)
            {
                var codes = string.Join(", ", createResult.Errors.Select(error => error.Code));
                throw new InvalidOperationException(
                    $"The configured bootstrap administrator could not be created ({codes}).");
            }
        }

        var roles = await userManager.GetRolesAsync(admin);
        if (roles.Contains(UserRoles.Customer, StringComparer.Ordinal) &&
            !roles.Contains(UserRoles.Admin, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:Email belongs to a Customer account and cannot be promoted automatically.");
        }

        if (!roles.Contains(UserRoles.Admin, StringComparer.Ordinal))
        {
            var addRoleResult = await userManager.AddToRoleAsync(admin, UserRoles.Admin);
            if (!addRoleResult.Succeeded)
            {
                throw new InvalidOperationException("The configured administrator role could not be assigned.");
            }
        }

        logger.LogInformation("Identity roles and the configured bootstrap administrator are ready.");
    }

    private static async Task EnsureRoleAsync(
        RoleManager<IdentityRole<int>> roleManager,
        string roleName)
    {
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole<int>(roleName));
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"The {roleName} role could not be created.");
        }
    }
}
