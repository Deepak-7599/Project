namespace ViadhaiFarms.Api.Domain.Entities;

public sealed class AboutContent
{
    public int Id { get; set; }
    public required string SectionKey { get; set; }
    public required string Title { get; set; }
    public required string Body { get; set; }
    public string? ImageUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPublished { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int UpdatedByUserId { get; set; }
    public ApplicationUser UpdatedByUser { get; set; } = null!;
}
