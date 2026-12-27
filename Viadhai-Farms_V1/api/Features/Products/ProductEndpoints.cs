using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ViadhaiFarms.Api.Domain;

namespace ViadhaiFarms.Api.Features.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var publicProducts = endpoints.MapGroup("/api/public/products")
            .WithTags("Public Products");
        publicProducts.MapGet("/", GetPublicAsync)
            .AllowAnonymous()
            .WithName("GetPublicProducts")
            .WithSummary("List public turmeric product summaries")
            .WithDescription("Returns product names, short descriptions, and images without price or specification.")
            .Produces<IReadOnlyList<PublicProductResponse>>();
        publicProducts.MapGet("/images/{fileName}", GetImage)
            .AllowAnonymous()
            .WithName("GetPublicProductImage")
            .WithSummary("Get an image displayed on the public product showcase")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        var products = endpoints.MapGroup("/api/products")
            .WithTags("Products")
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin, UserRoles.Customer));

        products.MapGet("/", GetAllAsync)
            .WithName("GetProducts")
            .WithSummary("List available turmeric products")
            .WithDescription("Returns products that have not been soft-deleted, with image metadata.")
            .Produces<IReadOnlyList<ProductResponse>>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        products.MapGet("/{id:int}", GetByIdAsync)
            .WithName("GetProductById")
            .WithSummary("Get a turmeric product")
            .Produces<ProductResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        products.MapGet("/images/{fileName}", GetImage)
            .WithName("GetProductImage")
            .WithSummary("Get an authenticated product image")
            .WithDescription("Serves a previously validated image to Customers and Admins.")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        var adminProducts = endpoints.MapGroup("/api/admin/products")
            .WithTags("Admin Products")
            .RequireAuthorization(policy => policy.RequireRole(UserRoles.Admin));

        adminProducts.MapPost("/", CreateAsync)
            .WithName("CreateProduct")
            .WithSummary("Create a turmeric product")
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        adminProducts.MapPut("/{id:int}", UpdateAsync)
            .WithName("UpdateProduct")
            .WithSummary("Update a turmeric product")
            .Produces<ProductResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        adminProducts.MapDelete("/{id:int}", DeleteAsync)
            .WithName("DeleteProduct")
            .WithSummary("Soft-delete a turmeric product")
            .WithDescription("Marks the product deleted and preserves existing enquiry history.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
        adminProducts.MapPost("/{id:int}/images", UploadImagesAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(ProductImageStorage.MaximumRequestBytes))
            .WithName("UploadProductImages")
            .WithSummary("Upload multiple product images")
            .WithDescription("Accepts JPEG, PNG, or WebP images, up to 10 images of 5 MiB each.")
            .Produces<IReadOnlyList<ProductImageResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status413PayloadTooLarge);
        adminProducts.MapDelete("/{id:int}/images/{imageId:int}", DeleteImageAsync)
            .WithName("DeleteProductImage")
            .WithSummary("Delete a product image")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Ok<IReadOnlyList<PublicProductResponse>>> GetPublicAsync(
        IProductService productService,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await productService.GetPublicAsync(cancellationToken));

    private static async Task<Ok<IReadOnlyList<ProductResponse>>> GetAllAsync(
        IProductService productService,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await productService.GetAllAsync(cancellationToken));

    private static async Task<Results<Ok<ProductResponse>, NotFound>> GetByIdAsync(
        int id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);
        return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
    }

    private static Results<PhysicalFileHttpResult, NotFound> GetImage(
        string fileName,
        IProductImageStorage imageStorage)
    {
        var image = imageStorage.Find(fileName);
        var path = imageStorage.FindPath(fileName);
        return image is not null && path is not null
            ? TypedResults.PhysicalFile(path, image.ContentType)
            : TypedResults.NotFound();
    }

    private static async Task<Created<ProductResponse>> CreateAsync(
        ProductRequest request,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var product = await productService.CreateAsync(request, cancellationToken);
        return TypedResults.Created($"/api/products/{product.Id}", product);
    }

    private static async Task<Results<Ok<ProductResponse>, NotFound>> UpdateAsync(
        int id,
        ProductRequest request,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var product = await productService.UpdateAsync(id, request, cancellationToken);
        return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
    }

    private static async Task<Results<NoContent, NotFound>> DeleteAsync(
        int id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var deleted = await productService.DeleteAsync(id, cancellationToken);
        return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<
        Created<IReadOnlyList<ProductImageResponse>>,
        NotFound,
        ValidationProblem>> UploadImagesAsync(
        int id,
        HttpRequest request,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var form = await request.ReadFormAsync(cancellationToken);
        var images = form.Files.GetFiles("images");
        var outcome = await productService.UploadImagesAsync(id, images, cancellationToken);
        if (outcome.ProductNotFound)
        {
            return TypedResults.NotFound();
        }

        if (outcome.Errors is not null)
        {
            return TypedResults.ValidationProblem(outcome.Errors);
        }

        var uploadedImages = outcome.Images
            ?? throw new InvalidOperationException("Image upload returned no image list.");
        return TypedResults.Created($"/api/products/{id}", uploadedImages);
    }

    private static async Task<Results<NoContent, NotFound>> DeleteImageAsync(
        int id,
        int imageId,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var deleted = await productService.DeleteImageAsync(id, imageId, cancellationToken);
        return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }
}
