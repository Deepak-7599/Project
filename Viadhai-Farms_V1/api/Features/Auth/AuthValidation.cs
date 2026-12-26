using System.Net.Mail;

namespace ViadhaiFarms.Api.Features.Auth;

public static class AuthValidation
{
    public static Dictionary<string, string[]> ValidateRegistration(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        AddIf(errors, "fullName",
            string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length is < 2 or > 120,
            "Enter a name between 2 and 120 characters.");
        AddIf(errors, "email",
            !IsValidEmail(request.Email),
            "Enter a valid email address of no more than 320 characters.");
        AddIf(errors, "password",
            !IsValidPassword(request.Password),
            "Use 12 to 128 characters with an uppercase letter, lowercase letter, number, and symbol.");
        AddIf(errors, "companyName",
            string.IsNullOrWhiteSpace(request.CompanyName) || request.CompanyName.Trim().Length > 200,
            "Enter a company name of no more than 200 characters.");
        AddIf(errors, "country",
            string.IsNullOrWhiteSpace(request.Country) || request.Country.Trim().Length > 100,
            "Enter a country of no more than 100 characters.");
        AddIf(errors, "mobile",
            !IsValidInternationalMobile(request.Mobile),
            "Enter a mobile number with a + country code and 8 to 15 digits.");
        return errors;
    }

    public static Dictionary<string, string[]> ValidateAdminRegistration(RegisterAdminRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        AddIf(errors, "fullName",
            string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length is < 2 or > 120,
            "Enter a name between 2 and 120 characters.");
        AddIf(errors, "email",
            !IsValidEmail(request.Email),
            "Enter a valid email address of no more than 320 characters.");
        AddIf(errors, "password",
            !IsValidPassword(request.Password),
            "Use 12 to 128 characters with an uppercase letter, lowercase letter, number, and symbol.");
        return errors;
    }

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        email.Length <= 320 &&
        MailAddress.TryCreate(email.Trim(), out var parsed) &&
        string.Equals(parsed.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool IsValidPassword(string? password) =>
        password is { Length: >= 12 and <= 128 } &&
        password.Any(character => character is >= 'A' and <= 'Z') &&
        password.Any(character => character is >= 'a' and <= 'z') &&
        password.Any(character => character is >= '0' and <= '9') &&
        password.Any(character => !char.IsLetterOrDigit(character));

    public static bool IsValidInternationalMobile(string? mobile) =>
        mobile is { Length: >= 9 and <= 16 } &&
        mobile[0] == '+' &&
        mobile[1] is >= '1' and <= '9' &&
        mobile[1..].All(char.IsAsciiDigit);

    private static void AddIf(
        IDictionary<string, string[]> errors,
        string field,
        bool invalid,
        string message)
    {
        if (invalid)
        {
            errors[field] = [message];
        }
    }
}
