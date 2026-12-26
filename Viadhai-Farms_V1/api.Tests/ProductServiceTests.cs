using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.Products;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class ProductServiceTests
{
    [Fact]
    public async Task ProductCanBeCreatedUpdatedAndSoftDeletedWithoutLosingEnquiries()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var database = new FarmsDbContext(options);
        var service = new ProductService(database, new FakeProductImageStorage());
        var request = new ProductRequest
        {
            Type = " Erode Special ",
            Price = 100m,
            Currency = "inr",
            Unit = "kg",
            ShortDescription = " Carefully prepared turmeric. ",
            Specification = "Whole dried turmeric fingers.",
            Uses = "Culinary and ingredient applications."
        };

        var created = await service.CreateAsync(request, CancellationToken.None);
        Assert.Equal("Erode Special", created.Type);
        Assert.Equal("INR", created.Currency);

        var enquiry = new Enquiry
        {
            CustomerId = 42,
            ProductId = created.Id,
            BuyerEmail = "buyer@example.com",
            Message = "Please share export details.",
            CreatedAt = DateTimeOffset.UtcNow
        };
        database.Enquiries.Add(enquiry);
        await database.SaveChangesAsync();

        var updated = await service.UpdateAsync(
            created.Id,
            request with { Price = 125m, Unit = "tonne" },
            CancellationToken.None);
        Assert.NotNull(updated);
        Assert.Equal(125m, updated.Price);
        Assert.Equal("tonne", updated.Unit);

        Assert.True(await service.DeleteAsync(created.Id, CancellationToken.None));
        Assert.Null(await service.GetByIdAsync(created.Id, CancellationToken.None));
        Assert.Single(await database.Products.IgnoreQueryFilters().ToListAsync());
        Assert.Equal(enquiry.Id, Assert.Single(await database.Enquiries.ToListAsync()).Id);
    }

    [Fact]
    public async Task ProductSeederIsIdempotentAndDoesNotRestoreSoftDeletedSamples()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var database = new FarmsDbContext(options);

        await ProductSeeder.SeedAsync(database);
        await ProductSeeder.SeedAsync(database);

        var samples = await database.Products.ToListAsync();
        Assert.Equal(3, samples.Count);
        Assert.Contains(samples, product => product.Type == "Erode Special");
        Assert.All(samples, product =>
        {
            Assert.Equal(100m, product.Price);
            Assert.Equal("INR", product.Currency);
            Assert.Equal("kg", product.Unit);
        });

        database.Products.Remove(samples[0]);
        await database.SaveChangesAsync();
        await ProductSeeder.SeedAsync(database);
        Assert.Equal(2, (await database.Products.ToListAsync()).Count);
    }

    private sealed class FakeProductImageStorage : IProductImageStorage
    {
        public Task<(
            IReadOnlyList<StoredProductImage>? Images,
            IReadOnlyDictionary<string, string[]>? Errors)> SaveAsync(
            IReadOnlyList<IFormFile> files,
            CancellationToken cancellationToken) =>
            Task.FromResult<(
                IReadOnlyList<StoredProductImage>?,
                IReadOnlyDictionary<string, string[]>?)>(([], null));

        public StoredProductImage? Find(string fileName) => null;
        public string? FindPath(string fileName) => null;
        public Task DeleteAsync(string fileName, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
