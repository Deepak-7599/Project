using System.ComponentModel.DataAnnotations;

namespace ViadhaiFarms.Api.Features.About;

/// <summary>Fields used to create or update an About Us section.</summary>
public sealed record AboutContentRequest
{
    /// <summary>Unique lowercase key used to identify the section.</summary>
    [Required, StringLength(100, MinimumLength = 1), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public required string SectionKey { get; init; }

    /// <summary>Section heading.</summary>
    [Required, StringLength(200, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string Title { get; init; }

    /// <summary>Section body text.</summary>
    [Required, StringLength(20000, MinimumLength = 1), RegularExpression(@"(?s).*\S.*")]
    public required string Body { get; init; }

    /// <summary>Optional HTTPS or site-relative image URL.</summary>
    [StringLength(2048), RegularExpression(@"^(?:https://[^\s]+|/(?!/)[^\s]*)?$")]
    public string? ImageUrl { get; init; }

    /// <summary>Position of the section in the About Us page.</summary>
    [Range(0, 10000)]
    public int DisplayOrder { get; init; }

    /// <summary>Whether the section is visible to Customers and Admins.</summary>
    public bool IsPublished { get; init; }
}

/// <summary>About Us content returned by the API.</summary>
public sealed record AboutContentResponse(
    int Id,
    string SectionKey,
    string Title,
    string Body,
    string? ImageUrl,
    int DisplayOrder,
    bool IsPublished,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record AboutSaveOutcome(
    AboutContentResponse? Content,
    bool SectionKeyConflict,
    bool NotFound);
