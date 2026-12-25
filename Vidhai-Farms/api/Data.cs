using System.Net.Mail;
using Microsoft.EntityFrameworkCore;

namespace VidhaiFarms.Api;

public sealed record LoginRequest(string Email, string Password);
public sealed record ProductRequest(string Type, decimal Price, string Specification, string ImageUrl);
public sealed record EnquiryRequest(int ProductId, string CompanyName, string Email, string Mobile, string Message);

public sealed class FarmsDb(DbContextOptions<FarmsDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().Property(product => product.Price).HasPrecision(18, 2);
        modelBuilder.Entity<Enquiry>().HasOne<Product>()
            .WithMany().HasForeignKey(enquiry => enquiry.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class Product
{
    public int Id { get; set; }
    public required string Type { get; set; }
    public decimal Price { get; set; }
    public required string Specification { get; set; }
    public required string ImageUrl { get; set; }
}

public sealed class Enquiry
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required string ProductType { get; set; }
    public required string CompanyName { get; set; }
    public required string Email { get; set; }
    public required string Mobile { get; set; }
    public required string Message { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class EnquiryMailer(IConfiguration configuration)
{
    public async Task SendAsync(Enquiry enquiry)
    {
        var host = configuration["Email:Host"];
        var from = configuration["Email:From"];
        var adminTo = configuration["Email:AdminTo"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from) ||
            string.IsNullOrWhiteSpace(adminTo))
            throw new InvalidOperationException("Configure Email:Host, Email:From, and Email:AdminTo to send enquiries.");

        using var message = new MailMessage(from, adminTo)
        {
            Subject = $"New Vidhai Farms enquiry: {enquiry.ProductType}",
            Body = $"Company: {enquiry.CompanyName}\nEmail: {enquiry.Email}\nMobile: {enquiry.Mobile}\n\n{enquiry.Message}"
        };
        using var client = new SmtpClient(host, configuration.GetValue("Email:Port", 587))
        {
            EnableSsl = true
        };
        var username = configuration["Email:Username"];
        var password = configuration["Email:Password"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new System.Net.NetworkCredential(username, password);
        await client.SendMailAsync(message);
    }
}
