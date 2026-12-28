namespace ViadhaiFarms.Api.Features.Admin;

/// <summary>Filters used to list or export Customer accounts.</summary>
public sealed record AdminCustomerFilter(
    string? Search,
    string? Country,
    DateOnly? RegisteredFrom,
    DateOnly? RegisteredTo);

/// <summary>One Customer account and its safe-to-display profile details.</summary>
public sealed record AdminCustomerResponse(
    int Id,
    string FullName,
    string Email,
    string? Mobile,
    string? CompanyName,
    string? Country,
    DateTimeOffset RegisteredAt,
    bool IsActive,
    bool EmailConfirmed,
    bool MarketingConsent,
    DateTimeOffset? MarketingConsentAt);

/// <summary>One Customer enquiry, including related Customer and Product labels.</summary>
public sealed record AdminEnquiryResponse(
    int Id,
    int CustomerId,
    string CustomerName,
    string CustomerEmail,
    int ProductId,
    string ProductType,
    string? BuyerCompanyName,
    string? BuyerContactName,
    string BuyerEmail,
    string? BuyerCountry,
    string? BuyerMobile,
    decimal? QuantityRequired,
    string? QuantityUnit,
    string Message,
    string Status,
    DateTimeOffset CreatedAt);

/// <summary>A page of results and the total matching item count.</summary>
public sealed record AdminPageResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
