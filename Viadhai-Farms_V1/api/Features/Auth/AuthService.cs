using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Features.Auth;

public sealed class AuthService(
    FarmsDbContext database,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITokenIssuer tokenIssuer) : IAuthService
{
    public async Task<RegistrationOutcome> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = AuthValidation.ValidateRegistration(request);
        if (validationErrors.Count != 0)
        {
            return new RegistrationOutcome(null, validationErrors, false);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return new RegistrationOutcome(null, null, true);
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            CreatedAt = now,
            IsActive = true
        };
        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var duplicateEmail = createResult.Errors.Any(error =>
                error.Code is "DuplicateEmail" or "DuplicateUserName");
            if (duplicateEmail)
            {
                return new RegistrationOutcome(null, null, true);
            }

            var errors = createResult.Errors
                .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal)
                    ? "password"
                    : "account")
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Description).ToArray());
            return new RegistrationOutcome(null, errors, false);
        }

        var roleResult = await userManager.AddToRoleAsync(user, UserRoles.Customer);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("The Customer role could not be assigned.");
        }

        var profile = new CustomerProfile
        {
            UserId = user.Id,
            CompanyName = request.CompanyName.Trim(),
            Country = request.Country.Trim(),
            Mobile = request.Mobile.Trim(),
            MarketingConsent = request.MarketingConsent,
            MarketingConsentAt = now
        };
        database.CustomerProfiles.Add(profile);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RegistrationOutcome(
            CreateResponse(user, profile, [UserRoles.Customer]),
            null,
            false);
    }

    public async Task<AdminRegistrationOutcome> RegisterAdminAsync(
        RegisterAdminRequest request,
        CancellationToken cancellationToken)
    {
        var validationErrors = AuthValidation.ValidateAdminRegistration(request);
        if (validationErrors.Count != 0)
        {
            return new AdminRegistrationOutcome(null, validationErrors, false);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return new AdminRegistrationOutcome(null, null, true);
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
            IsActive = true
        };
        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return new AdminRegistrationOutcome(null, null, true);
            }

            var errors = createResult.Errors
                .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal)
                    ? "password"
                    : "account")
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Description).ToArray());
            return new AdminRegistrationOutcome(null, errors, false);
        }

        var roleResult = await userManager.AddToRoleAsync(user, UserRoles.Admin);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("The Admin role could not be assigned.");
        }

        await transaction.CommitAsync(cancellationToken);
        return new AdminRegistrationOutcome(
            CreateUserResponse(user, null, [UserRoles.Admin]),
            null,
            false);
    }

    public async Task<AuthUserResponse?> GetAdminByIdAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return roles.Contains(UserRoles.Admin, StringComparer.Ordinal)
            ? CreateUserResponse(user, null, roles)
            : null;
    }

    public async Task<AuthResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        if (!roles.Contains(UserRoles.Admin, StringComparer.Ordinal) &&
            !roles.Contains(UserRoles.Customer, StringComparer.Ordinal))
        {
            return null;
        }

        var profile = await database.CustomerProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id, cancellationToken);
        return CreateResponse(user, profile, roles);
    }

    public async Task<AuthUserResponse?> GetCurrentUserAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        if (!roles.Contains(UserRoles.Admin, StringComparer.Ordinal) &&
            !roles.Contains(UserRoles.Customer, StringComparer.Ordinal))
        {
            return null;
        }

        var profile = await database.CustomerProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id, cancellationToken);
        return CreateUserResponse(user, profile, roles);
    }

    private AuthResponse CreateResponse(
        ApplicationUser user,
        CustomerProfile? profile,
        IEnumerable<string> roles)
    {
        var responseUser = CreateUserResponse(user, profile, roles);
        return tokenIssuer.Create(user, roles, responseUser);
    }

    private static AuthUserResponse CreateUserResponse(
        ApplicationUser user,
        CustomerProfile? profile,
        IEnumerable<string> roles) =>
        new(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            roles.Contains(UserRoles.Admin, StringComparer.Ordinal)
                ? UserRoles.Admin
                : UserRoles.Customer,
            profile?.CompanyName,
            profile?.Country,
            profile?.Mobile);

}
