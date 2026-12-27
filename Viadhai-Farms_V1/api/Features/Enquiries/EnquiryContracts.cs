using System.ComponentModel.DataAnnotations;
using ViadhaiFarms.Api.Domain.Entities;

namespace ViadhaiFarms.Api.Features.Enquiries;

/// <summary>Fields submitted by a Customer to create a product enquiry.</summary>
public sealed record CreateEnquiryRequest
{
    /// <summary>Product the Customer is enquiring about.</summary>
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    /// <summary>Buyer company name.</summary>
    [Required, StringLength(200, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string BuyerCompanyName { get; init; }

    /// <summary>Name of the buyer contact person.</summary>
    [Required, StringLength(120, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string BuyerContactName { get; init; }

    /// <summary>Buyer email address for follow-up.</summary>
    [Required, EmailAddress, StringLength(320)]
    public required string BuyerEmail { get; init; }

    /// <summary>Buyer mobile number in international format.</summary>
    [Required, RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public required string BuyerMobile { get; init; }

    /// <summary>Buyer country.</summary>
    [Required, StringLength(100, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string BuyerCountry { get; init; }

    /// <summary>Quantity requested in the specified unit.</summary>
    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal QuantityRequired { get; init; }

    /// <summary>Unit for the requested quantity, such as kg or tonne.</summary>
    [Required, StringLength(40, MinimumLength = 1), RegularExpression(@".*\S.*")]
    public required string QuantityUnit { get; init; }

    /// <summary>Additional information from the buyer.</summary>
    [Required, StringLength(4000, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string Message { get; init; }
}

/// <summary>Saved enquiry details returned by the API.</summary>
public sealed record EnquiryResponse(
    int Id,
    int CustomerId,
    int ProductId,
    string? BuyerCompanyName,
    string? BuyerContactName,
    string BuyerEmail,
    string? BuyerCountry,
    string? BuyerMobile,
    decimal? QuantityRequired,
    string? QuantityUnit,
    string Message,
    EnquiryStatus Status,
    DateTimeOffset CreatedAt);

/// <summary>Result of saving a Customer enquiry.</summary>
public sealed record EnquiryCreateOutcome(EnquiryResponse? Enquiry, bool ProductNotFound);

/// <summary>Data used to compose the Admin email notification for an enquiry.</summary>
public sealed record EnquiryEmailMessage(
    int EnquiryId,
    string ProductType,
    string BuyerCompanyName,
    string BuyerContactName,
    string BuyerEmail,
    string BuyerMobile,
    string BuyerCountry,
    decimal QuantityRequired,
    string QuantityUnit,
    string Message,
    DateTimeOffset CreatedAt);
