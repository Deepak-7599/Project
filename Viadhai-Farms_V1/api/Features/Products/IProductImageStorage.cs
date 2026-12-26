using Microsoft.AspNetCore.Http;

namespace ViadhaiFarms.Api.Features.Products;

public interface IProductImageStorage
{
    Task<(IReadOnlyList<StoredProductImage>? Images, IReadOnlyDictionary<string, string[]>? Errors)>
        SaveAsync(IReadOnlyList<IFormFile> files, CancellationToken cancellationToken);
    StoredProductImage? Find(string fileName);
    string? FindPath(string fileName);
    Task DeleteAsync(string fileName, CancellationToken cancellationToken);
}
