using System.Security.Claims;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Features.Products;

namespace ViadhaiFarms.Api.Tests;

public sealed class ProductEndpointAuthorizationTests
{
    [Fact]
    public async Task CustomerCanReadProductsButCannotMutateThem()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);

        using var getResponse = await client.GetAsync("/api/products");
        using var postResponse = await client.PostAsync(
            "/api/admin/products",
            new StringContent(ProductJson, Encoding.UTF8, "application/json"));

        Assert.Equal(StatusCodes.Status200OK, (int)getResponse.StatusCode);
        Assert.Equal(StatusCodes.Status403Forbidden, (int)postResponse.StatusCode);
    }

    [Fact]
    public async Task GuestCannotReadProducts()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.GetAsync("/api/products");

        Assert.Equal(StatusCodes.Status401Unauthorized, (int)response.StatusCode);
    }

    [Fact]
    public async Task GuestCanReadPublicProductSummariesWithoutExportDetails()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.GetAsync("/api/public/products");
        var json = await response.Content.ReadAsStringAsync();
        using var imageResponse = await client.GetAsync("/api/public/products/images/unknown.png");

        Assert.Equal(StatusCodes.Status200OK, (int)response.StatusCode);
        Assert.DoesNotContain("\"price\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"specification\"", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(StatusCodes.Status404NotFound, (int)imageResponse.StatusCode);
    }

    [Fact]
    public async Task AdminCanCreateProduct()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);

        using var response = await client.PostAsync(
            "/api/admin/products",
            new StringContent(ProductJson, Encoding.UTF8, "application/json"));

        Assert.Equal(StatusCodes.Status201Created, (int)response.StatusCode);
        Assert.Equal("/api/products/1", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task AdminCanUploadProductImagesAsMultipartFormData()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([1, 2, 3]), "images", "turmeric.png");

        using var response = await client.PostAsync("/api/admin/products/1/images", content);

        Assert.Equal(StatusCodes.Status201Created, (int)response.StatusCode);
        Assert.Equal("/api/products/1", response.Headers.Location?.OriginalString);
        var images = await response.Content.ReadFromJsonAsync<List<ProductImageResponse>>();
        Assert.Single(images!);
    }

    [Fact]
    public async Task ImageUploadEndpointDeclaresTheMaximumRequestSize()
    {
        await using var app = CreateApp();
        await app.StartAsync();

        var endpoint = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Single(candidate =>
                candidate.RoutePattern.RawText == "/api/admin/products/{id:int}/images");
        var requestLimit = endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>();

        Assert.Equal(ProductImageStorage.MaximumRequestBytes, requestLimit?.MaxRequestBodySize);
    }

    private const string ProductJson = """
        {
          "type": "Erode Special",
          "price": 100,
          "currency": "INR",
          "unit": "kg",
          "shortDescription": "Carefully prepared turmeric.",
          "specification": "Whole dried turmeric fingers.",
          "uses": "Culinary and ingredient applications."
        }
        """;

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<IProductService, TestProductService>();
        builder.Services.AddSingleton<IProductImageStorage, TestProductImageStorage>();

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapProductEndpoints();
        return app;
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var role = Request.Headers["X-Test-Role"].ToString();
            if (string.IsNullOrWhiteSpace(role))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Role, role)],
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }

    private sealed class TestProductService : IProductService
    {
        public Task<IReadOnlyList<PublicProductResponse>> GetPublicAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PublicProductResponse>>(
            [
                new PublicProductResponse(
                    1,
                    "Erode Special",
                    "Carefully prepared turmeric.",
                    [])
            ]);

        public Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProductResponse>>([]);

        public Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult<ProductResponse?>(null);

        public Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new ProductResponse(
                1,
                request.Type,
                request.Price,
                request.Currency,
                request.Unit,
                request.ShortDescription,
                request.Specification,
                request.Uses,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow,
                []));

        public Task<ProductResponse?> UpdateAsync(
            int id,
            ProductRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProductResponse?>(null);

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<ProductImageUploadOutcome> UploadImagesAsync(
            int id,
            IReadOnlyList<IFormFile> files,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ProductImageUploadOutcome(
                files.Select((_, index) => new ProductImageResponse(
                    index + 1,
                    $"/api/products/images/test-{index}.png",
                    "Erode Special",
                    index,
                    index == 0)).ToArray(),
                null,
                false));

        public Task<bool> DeleteImageAsync(
            int productId,
            int imageId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);
    }

    private sealed class TestProductImageStorage : IProductImageStorage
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
