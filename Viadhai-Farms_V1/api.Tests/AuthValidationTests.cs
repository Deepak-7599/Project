using ViadhaiFarms.Api.Features.Auth;

namespace ViadhaiFarms.Api.Tests;

public sealed class AuthValidationTests
{
    [Fact]
    public void RegistrationAcceptsValidBuyerDetailsAndDefaultsMarketingConsentToFalse()
    {
        var request = new RegisterRequest
        {
            FullName = "Buyer Name",
            Email = "buyer@example.com",
            Password = "StrongEnough!42",
            CompanyName = "Buyer Company",
            Country = "United States",
            Mobile = "+14155552671"
        };

        Assert.Empty(AuthValidation.ValidateRegistration(request));
        Assert.False(request.MarketingConsent);
    }

    [Fact]
    public void RegistrationRejectsInvalidEmailWeakPasswordAndOversizedFields()
    {
        var request = new RegisterRequest
        {
            FullName = "A",
            Email = "not-an-email",
            Password = "short",
            CompanyName = new string('c', 201),
            Country = new string('x', 101),
            Mobile = "4155552671"
        };

        var errors = AuthValidation.ValidateRegistration(request);

        Assert.Contains("fullName", errors.Keys);
        Assert.Contains("email", errors.Keys);
        Assert.Contains("password", errors.Keys);
        Assert.Contains("companyName", errors.Keys);
        Assert.Contains("country", errors.Keys);
        Assert.Contains("mobile", errors.Keys);
    }

    [Theory]
    [InlineData("+14155552671")]
    [InlineData("+919876543210")]
    public void InternationalMobileRequiresCountryCodeAndE164Length(string mobile)
    {
        Assert.True(AuthValidation.IsValidInternationalMobile(mobile));
    }

    [Theory]
    [InlineData("14155552671")]
    [InlineData("+012345678")]
    [InlineData("+1 4155552671")]
    [InlineData("+1234567")]
    [InlineData("+1234567890123456")]
    public void InternationalMobileRejectsMissingCountryCodeOrInvalidLength(string mobile)
    {
        Assert.False(AuthValidation.IsValidInternationalMobile(mobile));
    }

    [Theory]
    [InlineData("PlainPassword123")]
    [InlineData("plainpassword!42")]
    [InlineData("PASSWORD!42")]
    [InlineData("PlainPassword!")]
    [InlineData("Plain!4")]
    [InlineData("AbcdefghijÀ1")]
    public void PasswordMustMeetLengthAndCharacterRequirements(string password)
    {
        Assert.False(AuthValidation.IsValidPassword(password));
    }
}
