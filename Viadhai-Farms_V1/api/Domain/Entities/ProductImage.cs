namespace ViadhaiFarms.Api.Domain.Entities;

public sealed class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required string ImageUrl { get; set; }
    public string? AltText { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPrimary { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Product Product { get; set; } = null!;
}
