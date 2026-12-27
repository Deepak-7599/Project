using Microsoft.AspNetCore.Http;

namespace ViadhaiFarms.Api.Features.Products;

public interface IProductService
{
    Task<IReadOnlyList<PublicProductResponse>> GetPublicAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse?> UpdateAsync(int id, ProductRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<ProductImageUploadOutcome> UploadImagesAsync(
        int id,
        IReadOnlyList<IFormFile> files,
        CancellationToken cancellationToken);
    Task<bool> DeleteImageAsync(int productId, int imageId, CancellationToken cancellationToken);
}
