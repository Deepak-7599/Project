using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Features.Products;

public sealed class ProductService(
    FarmsDbContext database,
    IProductImageStorage imageStorage) : IProductService
{
    public async Task<IReadOnlyList<PublicProductResponse>> GetPublicAsync(
        CancellationToken cancellationToken)
    {
        var products = await database.Products
            .AsNoTracking()
            .Include(product => product.Images)
            .OrderBy(product => product.Type)
            .ToListAsync(cancellationToken);
        return products.Select(ToPublicResponse).ToArray();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var products = await database.Products
            .AsNoTracking()
            .Include(product => product.Images)
            .OrderBy(product => product.Type)
            .ToListAsync(cancellationToken);
        return products.Select(ToResponse).ToArray();
    }

    public async Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var product = await database.Products
            .AsNoTracking()
            .Include(item => item.Images)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return product is null ? null : ToResponse(product);
    }

    public async Task<ProductResponse> CreateAsync(
        ProductRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var product = new Product
        {
            Type = request.Type.Trim(),
            Price = request.Price,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            Unit = request.Unit.Trim(),
            ShortDescription = request.ShortDescription.Trim(),
            Specification = request.Specification.Trim(),
            Uses = request.Uses.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        database.Products.Add(product);
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse?> UpdateAsync(
        int id,
        ProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await database.Products
            .Include(item => item.Images)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        product.Type = request.Type.Trim();
        product.Price = request.Price;
        product.Currency = request.Currency.Trim().ToUpperInvariant();
        product.Unit = request.Unit.Trim();
        product.ShortDescription = request.ShortDescription.Trim();
        product.Specification = request.Specification.Trim();
        product.Uses = request.Uses.Trim();
        product.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var product = await database.Products
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        database.Products.Remove(product);
        await database.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ProductImageUploadOutcome> UploadImagesAsync(
        int id,
        IReadOnlyList<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var product = await database.Products
            .Include(item => item.Images)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null)
        {
            return new ProductImageUploadOutcome(null, null, true);
        }

        if (files.Count + product.Images.Count > ProductImageStorage.MaximumImagesPerUpload)
        {
            return new ProductImageUploadOutcome(
                null,
                new Dictionary<string, string[]>
                {
                    ["images"] = [$"A product can have at most {ProductImageStorage.MaximumImagesPerUpload} images."]
                },
                false);
        }

        var (storedImages, errors) = await imageStorage.SaveAsync(files, cancellationToken);
        if (errors is not null)
        {
            return new ProductImageUploadOutcome(null, errors, false);
        }

        var createdAt = DateTimeOffset.UtcNow;
        var firstImage = product.Images.Count == 0;
        var firstNewDisplayOrder = product.Images.Count == 0
            ? 0
            : product.Images.Max(image => image.DisplayOrder) + 1;
        var images = storedImages
            ?? throw new InvalidOperationException("Validated image storage returned no files.");
        for (var index = 0; index < images.Count; index++)
        {
            var storedImage = images[index];
            var productImage = new ProductImage
            {
                ImageUrl = $"/api/products/images/{storedImage.FileName}",
                AltText = product.Type,
                DisplayOrder = firstNewDisplayOrder + index,
                IsPrimary = firstImage && index == 0,
                CreatedAt = createdAt
            };
            product.Images.Add(productImage);
        }

        var databaseSaved = false;
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            databaseSaved = true;
        }
        finally
        {
            if (!databaseSaved)
            {
                foreach (var image in images)
                {
                    await imageStorage.DeleteAsync(image.FileName, CancellationToken.None);
                }
            }
        }

        return new ProductImageUploadOutcome(
            product.Images.OrderBy(image => image.DisplayOrder).Select(ToImageResponse).ToArray(),
            null,
            false);
    }

    public async Task<bool> DeleteImageAsync(
        int productId,
        int imageId,
        CancellationToken cancellationToken)
    {
        var image = await database.ProductImages
            .SingleOrDefaultAsync(
                item => item.Id == imageId && item.ProductId == productId,
                cancellationToken);
        if (image is null)
        {
            return false;
        }

        var fileName = Path.GetFileName(image.ImageUrl);
        database.ProductImages.Remove(image);
        await database.SaveChangesAsync(cancellationToken);
        await imageStorage.DeleteAsync(fileName, cancellationToken);

        var remainingImages = await database.ProductImages
            .Where(item => item.ProductId == productId)
            .OrderBy(item => item.DisplayOrder)
            .ToListAsync(cancellationToken);
        if (remainingImages.Count > 0 && !remainingImages.Any(item => item.IsPrimary))
        {
            remainingImages[0].IsPrimary = true;
            await database.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    private static ProductResponse ToResponse(Product product) =>
        new(
            product.Id,
            product.Type,
            product.Price,
            product.Currency,
            product.Unit,
            product.ShortDescription,
            product.Specification,
            product.Uses,
            product.CreatedAt,
            product.UpdatedAt,
            product.Images
                .OrderBy(image => image.DisplayOrder)
                .Select(ToImageResponse)
                .ToArray());

    private static PublicProductResponse ToPublicResponse(Product product) =>
        new(
            product.Id,
            product.Type,
            product.ShortDescription,
            product.Images
                .OrderBy(image => image.DisplayOrder)
                .Select(image => new PublicProductImageResponse(
                    $"/api/public/products/images/{Uri.EscapeDataString(Path.GetFileName(image.ImageUrl))}",
                    image.AltText,
                    image.DisplayOrder,
                    image.IsPrimary))
                .ToArray());

    private static ProductImageResponse ToImageResponse(ProductImage image) =>
        new(image.Id, image.ImageUrl, image.AltText, image.DisplayOrder, image.IsPrimary);
}
