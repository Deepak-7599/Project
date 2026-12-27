namespace ViadhaiFarms.Api.Domain.Entities;

public enum EnquiryStatus
{
    Pending,
    InReview,
    Responded,
    Closed
}

public sealed class Enquiry
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int ProductId { get; set; }
    public string? BuyerCompanyName { get; set; }
    public string? BuyerContactName { get; set; }
    public required string BuyerEmail { get; set; }
    public string? BuyerCountry { get; set; }
    public string? BuyerMobile { get; set; }
    public decimal? QuantityRequired { get; set; }
    public string? QuantityUnit { get; set; }
    public required string Message { get; set; }
    public EnquiryStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ApplicationUser Customer { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
