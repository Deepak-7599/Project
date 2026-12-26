namespace ViadhaiFarms.Api.Domain.Entities;

public sealed class CustomerProfile
{
    public int UserId { get; set; }
    public string? CompanyName { get; set; }
    public string? Country { get; set; }
    public string? Mobile { get; set; }
    public bool MarketingConsent { get; set; }
    public DateTimeOffset MarketingConsentAt { get; set; }
    public ApplicationUser User { get; set; } = null!;
}
