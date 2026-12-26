namespace ViadhaiFarms.Api.Domain.Entities;

public sealed class Product
{
    public int Id { get; set; }
    public required string Type { get; set; }
    public decimal Price { get; set; }
    public required string Currency { get; set; }
    public required string Unit { get; set; }
    public required string ShortDescription { get; set; }
    public required string Specification { get; set; }
    public required string Uses { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public ICollection<ProductImage> Images { get; } = new List<ProductImage>();
    public ICollection<Enquiry> Enquiries { get; } = new List<Enquiry>();
}
