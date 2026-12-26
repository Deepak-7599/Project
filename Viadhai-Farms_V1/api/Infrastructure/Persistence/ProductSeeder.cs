using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;

namespace ViadhaiFarms.Api.Infrastructure.Persistence;

public static class ProductSeeder
{
    private static readonly (string Type, string Description, string Specification, string Uses)[] Samples =
    [
        (
            "Erode Special",
            "A carefully prepared turmeric grade from the Erode growing region.",
            "Whole dried turmeric fingers, sorted and packed to buyer requirements.",
            "Suitable for culinary, spice-processing, and ingredient applications."),
        (
            "Salem Turmeric",
            "A versatile turmeric selection prepared for wholesale export enquiries.",
            "Whole dried turmeric fingers, cleaned and graded to order.",
            "Suitable for food preparation, spice blends, and food manufacturing."),
        (
            "Lakadong Turmeric",
            "A distinctive turmeric selection offered for international buyers.",
            "Whole dried turmeric fingers, with packing specifications confirmed per order.",
            "Suitable for culinary use, spice blends, and ingredient applications.")
    ];

    public static async Task SeedAsync(
        FarmsDbContext database,
        CancellationToken cancellationToken = default)
    {
        var existingTypes = await database.Products
            .IgnoreQueryFilters()
            .Select(product => product.Type)
            .ToListAsync(cancellationToken);
        var existing = existingTypes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;
        var samples = Samples
            .Where(sample => !existing.Contains(sample.Type))
            .Select(sample => new Product
            {
                Type = sample.Type,
                Price = 100m,
                Currency = "INR",
                Unit = "kg",
                ShortDescription = sample.Description,
                Specification = sample.Specification,
                Uses = sample.Uses,
                CreatedAt = now,
                UpdatedAt = now
            })
            .ToArray();

        if (samples.Length == 0)
        {
            return;
        }

        database.Products.AddRange(samples);
        await database.SaveChangesAsync(cancellationToken);
    }
}
