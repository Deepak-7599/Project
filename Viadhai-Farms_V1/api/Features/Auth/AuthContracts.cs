using System.ComponentModel.DataAnnotations;

namespace ViadhaiFarms.Api.Features.Auth;

/// <summary>Buyer details used to register a Customer account.</summary>
public sealed record RegisterRequest
{
    /// <summary>Full name displayed on the buyer account.</summary>
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    /// <summary>Unique email address used to sign in.</summary>
    [Required, EmailAddress, StringLength(320)]
    public required string Email { get; init; }

    /// <summary>Password meeting the configured Identity password policy.</summary>
    [Required, StringLength(128, MinimumLength = 12)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\p{L}\p{N}]).+$")]
    public required string Password { get; init; }

    /// <summary>Buyer company name.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string CompanyName { get; init; }

    /// <summary>Buyer country.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Country { get; init; }

    /// <summary>Buyer mobile number in international format, including its country code.</summary>
    [Required, RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public required string Mobile { get; init; }

    /// <summary>Whether the buyer agrees to receive marketing communications.</summary>
    public bool MarketingConsent { get; init; }
}

/// <summary>Details for creating an additional Admin account.</summary>
public sealed record RegisterAdminRequest
{
    /// <summary>Full name displayed on the Admin account.</summary>
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    /// <summary>Unique email address used to sign in.</summary>
    [Required, EmailAddress, StringLength(320)]
    public required string Email { get; init; }

    /// <summary>Password meeting the configured Identity password policy.</summary>
    [Required, StringLength(128, MinimumLength = 12)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\p{L}\p{N}]).+$")]
    public required string Password { get; init; }
}

/// <summary>Credentials submitted to obtain a JWT.</summary>
public sealed record LoginRequest
{
    /// <summary>Email address associated with the account.</summary>
    [Required, EmailAddress, StringLength(320)]
    public required string Email { get; init; }

    /// <summary>Account password.</summary>
    [Required, StringLength(128)]
    public required string Password { get; init; }
}

/// <summary>Public account profile returned to the authenticated user.</summary>
public sealed record AuthUserResponse(
    int Id,
    string FullName,
    string Email,
    string Role,
    string? CompanyName,
    string? Country,
    string? Mobile);

/// <summary>JWT and account profile returned after registration or sign-in.</summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    AuthUserResponse User);

/// <summary>Outcome of a customer account registration.</summary>
public sealed record RegistrationOutcome(
    AuthResponse? Response,
    IReadOnlyDictionary<string, string[]>? Errors,
    bool EmailConflict);

/// <summary>Outcome of an Admin account registration.</summary>
public sealed record AdminRegistrationOutcome(
    AuthUserResponse? User,
    IReadOnlyDictionary<string, string[]>? Errors,
    bool EmailConflict);
