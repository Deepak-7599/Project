using System.ComponentModel.DataAnnotations;

namespace ViadhaiFarms.Api.Features.Products;

/// <summary>Fields used to create or update a turmeric product.</summary>
public sealed record ProductRequest
{
    /// <summary>Turmeric type or export grade name.</summary>
    [Required, StringLength(120, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string Type { get; init; }

    /// <summary>Unit price, greater than zero.</summary>
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Price { get; init; }

    /// <summary>Three-letter ISO currency code.</summary>
    [Required, RegularExpression("^[A-Z]{3}$")]
    public required string Currency { get; init; }

    /// <summary>Pricing and sale unit, such as kg or tonne.</summary>
    [Required, StringLength(40, MinimumLength = 1), RegularExpression(@".*\S.*")]
    public required string Unit { get; init; }

    /// <summary>Short product description.</summary>
    [Required, StringLength(500, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string ShortDescription { get; init; }

    /// <summary>Detailed product specification.</summary>
    [Required, StringLength(2000, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string Specification { get; init; }

    /// <summary>Common applications and uses for the product.</summary>
    [Required, StringLength(1000, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string Uses { get; init; }
}

/// <summary>Image metadata returned with a product.</summary>
public sealed record ProductImageResponse(
    int Id,
    string ImageUrl,
    string? AltText,
    int DisplayOrder,
    bool IsPrimary);

/// <summary>Image metadata exposed on the public product showcase.</summary>
public sealed record PublicProductImageResponse(
    string ImageUrl,
    string? AltText,
    int DisplayOrder,
    bool IsPrimary);

/// <summary>A public product summary that excludes export price and specification.</summary>
public sealed record PublicProductResponse(
    int Id,
    string Type,
    string ShortDescription,
    IReadOnlyList<PublicProductImageResponse> Images);

/// <summary>Product details and associated images returned by the API.</summary>
public sealed record ProductResponse(
    int Id,
    string Type,
    decimal Price,
    string Currency,
    string Unit,
    string ShortDescription,
    string Specification,
    string Uses,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ProductImageResponse> Images);

/// <summary>Outcome of uploading product images.</summary>
public sealed record ProductImageUploadOutcome(
    IReadOnlyList<ProductImageResponse>? Images,
    IReadOnlyDictionary<string, string[]>? Errors,
    bool ProductNotFound);

/// <summary>Stored image metadata used by the API to serve a validated file.</summary>
public sealed record StoredProductImage(
    string FileName,
    string ContentType);
