using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.About;
using ViadhaiFarms.Api.Features.Admin;
using ViadhaiFarms.Api.Features.Auth;
using ViadhaiFarms.Api.Features.Enquiries;
using ViadhaiFarms.Api.Features.Products;

namespace ViadhaiFarms.Api.Tests;

public sealed class ApiAuthorizationMatrixTests
{
    [Fact]
    public async Task EveryApiEndpointEnforcesItsGuestCustomerAndAdminAccess()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();

        foreach (var endpoint in Endpoints)
        {
            foreach (var role in new string?[] { null, UserRoles.Customer, UserRoles.Admin })
            {
                using var request = new HttpRequestMessage(endpoint.Method, endpoint.Path)
                {
                    Content = endpoint.CreateContent?.Invoke()
                };
                if (role is not null)
                {
                    request.Headers.Add("X-Test-Role", role);
                }

                using var response = await client.SendAsync(request);
                Assert.True(
                    response.StatusCode == endpoint.ExpectedStatus(role),
                    $"{role ?? "Guest"} received {(int)response.StatusCode} for " +
                    $"{endpoint.Method} {endpoint.Path}; expected " +
                    $"{(int)endpoint.ExpectedStatus(role)}.");
            }
        }
    }

    private static readonly EndpointProbe[] Endpoints =
    [
        Public(HttpMethod.Get, "/health", HttpStatusCode.OK),
        Public(HttpMethod.Post, "/api/auth/register", HttpStatusCode.Created, () => Json(RegisterJson)),
        Public(HttpMethod.Post, "/api/auth/login", HttpStatusCode.OK, () => Json(LoginJson)),
        Protected(HttpMethod.Post, "/api/auth/admins", () => Json(AdminRegisterJson), HttpStatusCode.Created),
        Protected(HttpMethod.Get, "/api/auth/admins/42", null, HttpStatusCode.OK),
        CustomerOrAdmin(HttpMethod.Get, "/api/auth/me", null, HttpStatusCode.OK),

        Public(HttpMethod.Get, "/api/public/products", HttpStatusCode.OK),
        Public(HttpMethod.Get, "/api/public/products/images/unknown.png", HttpStatusCode.NotFound),
        CustomerOrAdmin(HttpMethod.Get, "/api/products", null, HttpStatusCode.OK),
        CustomerOrAdmin(HttpMethod.Get, "/api/products/1", null, HttpStatusCode.OK),
        CustomerOrAdmin(HttpMethod.Get, "/api/products/images/unknown.png", null, HttpStatusCode.NotFound),
        Protected(HttpMethod.Post, "/api/admin/products", () => Json(ProductJson), HttpStatusCode.Created),
        Protected(HttpMethod.Put, "/api/admin/products/1", () => Json(ProductJson), HttpStatusCode.OK),
        Protected(HttpMethod.Delete, "/api/admin/products/1", null, HttpStatusCode.NoContent),
        Protected(
            HttpMethod.Post,
            "/api/admin/products/1/images",
            CreateImageUpload,
            HttpStatusCode.Created),
        Protected(
            HttpMethod.Delete,
            "/api/admin/products/1/images/1",
            null,
            HttpStatusCode.NoContent),

        CustomerOrAdmin(HttpMethod.Get, "/api/about", null, HttpStatusCode.OK),
        Protected(HttpMethod.Get, "/api/admin/about", null, HttpStatusCode.OK),
        Protected(HttpMethod.Get, "/api/admin/about/1", null, HttpStatusCode.OK),
        Protected(HttpMethod.Post, "/api/admin/about",         () => Json(AboutJson), HttpStatusCode.Created),
        Protected(HttpMethod.Put, "/api/admin/about/1", () => Json(AboutJson), HttpStatusCode.OK),
        Protected(HttpMethod.Delete, "/api/admin/about/1", null, HttpStatusCode.NoContent),

        CustomerOnly(HttpMethod.Post, "/api/enquiries", () => Json(EnquiryJson), HttpStatusCode.Created),
        CustomerOrAdmin(HttpMethod.Get, "/api/enquiries/1", null, HttpStatusCode.OK),

        Protected(HttpMethod.Get, "/api/admin/customers", null, HttpStatusCode.OK),
        Protected(HttpMethod.Get, "/api/admin/customers/countries", null, HttpStatusCode.OK),
        Protected(HttpMethod.Get, "/api/admin/customers/export.xlsx", null, HttpStatusCode.OK),
        Protected(HttpMethod.Get, "/api/admin/customers/42/enquiries", null, HttpStatusCode.OK),
        Protected(HttpMethod.Get, "/api/admin/enquiries", null, HttpStatusCode.OK)
    ];

    private static EndpointProbe Public(
        HttpMethod method,
        string path,
        HttpStatusCode status,
        Func<HttpContent?>? createContent = null) =>
        new(method, path, createContent, _ => status);

    private static EndpointProbe CustomerOrAdmin(
        HttpMethod method,
        string path,
        Func<HttpContent?>? createContent,
        HttpStatusCode allowedStatus) =>
        new(method, path, createContent, role => role switch
        {
            null => HttpStatusCode.Unauthorized,
            UserRoles.Customer or UserRoles.Admin => allowedStatus,
            _ => throw new InvalidOperationException($"Unexpected role {role}.")
        });

    private static EndpointProbe CustomerOnly(
        HttpMethod method,
        string path,
        Func<HttpContent?>? createContent,
        HttpStatusCode allowedStatus) =>
        new(method, path, createContent, role => role switch
        {
            null => HttpStatusCode.Unauthorized,
            UserRoles.Customer => allowedStatus,
            UserRoles.Admin => HttpStatusCode.Forbidden,
            _ => throw new InvalidOperationException($"Unexpected role {role}.")
        });

    private static EndpointProbe Protected(
        HttpMethod method,
        string path,
        Func<HttpContent?>? createContent,
        HttpStatusCode allowedStatus) =>
        new(method, path, createContent, role => role switch
        {
            null => HttpStatusCode.Unauthorized,
            UserRoles.Customer => HttpStatusCode.Forbidden,
            UserRoles.Admin => allowedStatus,
            _ => throw new InvalidOperationException($"Unexpected role {role}.")
        });

    private static HttpContent Json(string value) =>
        new StringContent(value, Encoding.UTF8, "application/json");

    private static HttpContent CreateImageUpload()
    {
        var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([1, 2, 3]), "images", "turmeric.png");
        return content;
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddRateLimiter(AuthRateLimiting.Configure);
        builder.Services.AddSingleton<IAuthService, TestAuthService>();
        builder.Services.AddSingleton<IProductService, TestProductService>();
        builder.Services.AddSingleton<IProductImageStorage, TestProductImageStorage>();
        builder.Services.AddSingleton<IAboutService, TestAboutService>();
        builder.Services.AddSingleton<IEnquiryService, TestEnquiryService>();
        builder.Services.AddSingleton<IAdminQueryService, TestAdminQueryService>();

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).AllowAnonymous();
        app.MapAuthEndpoints();
        app.MapProductEndpoints();
        app.MapAboutEndpoints();
        app.MapEnquiryEndpoints();
        app.MapAdminEndpoints();
        return app;
    }

    private sealed record EndpointProbe(
        HttpMethod Method,
        string Path,
        Func<HttpContent?>? CreateContent,
        Func<string?, HttpStatusCode> ExpectedStatus);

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
                [
                    new Claim(ClaimTypes.NameIdentifier, "42"),
                    new Claim(ClaimTypes.Role, role)
                ],
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }

    private sealed class TestAuthService : IAuthService
    {
        public Task<RegistrationOutcome> RegisterAsync(
            RegisterRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new RegistrationOutcome(
                AuthResponseFor(UserRoles.Customer),
                null,
                false));

        public Task<AdminRegistrationOutcome> RegisterAdminAsync(
            RegisterAdminRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new AdminRegistrationOutcome(
                UserFor(request.FullName, request.Email, UserRoles.Admin),
                null,
                false));

        public Task<AuthUserResponse?> GetAdminByIdAsync(
            int userId,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthUserResponse?>(UserFor("Test Admin", "admin@example.test", UserRoles.Admin));

        public Task<AuthResponse?> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthResponse?>(AuthResponseFor(UserRoles.Customer));

        public Task<AuthUserResponse?> GetCurrentUserAsync(
            int userId,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthUserResponse?>(UserFor("Test Customer", "customer@example.test", UserRoles.Customer));
    }

    private sealed class TestProductService : IProductService
    {
        public Task<IReadOnlyList<PublicProductResponse>> GetPublicAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PublicProductResponse>>([]);

        public Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ProductResponse>>([]);

        public Task<ProductResponse?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult<ProductResponse?>(ProductFor(id));

        public Task<ProductResponse> CreateAsync(
            ProductRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(ProductFor(1) with
            {
                Type = request.Type,
                Price = request.Price,
                Currency = request.Currency,
                Unit = request.Unit,
                ShortDescription = request.ShortDescription,
                Specification = request.Specification,
                Uses = request.Uses
            });

        public Task<ProductResponse?> UpdateAsync(
            int id,
            ProductRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult<ProductResponse?>(ProductFor(id));

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<ProductImageUploadOutcome> UploadImagesAsync(
            int id,
            IReadOnlyList<IFormFile> files,
            CancellationToken cancellationToken) =>
            Task.FromResult(new ProductImageUploadOutcome([], null, false));

        public Task<bool> DeleteImageAsync(
            int productId,
            int imageId,
            CancellationToken cancellationToken) =>
            Task.FromResult(true);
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

    private sealed class TestAboutService : IAboutService
    {
        public Task<IReadOnlyList<AboutContentResponse>> GetPublishedAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AboutContentResponse>>([AboutContentFor(1)]);

        public Task<IReadOnlyList<AboutContentResponse>> GetAllAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AboutContentResponse>>([AboutContentFor(1)]);

        public Task<AboutContentResponse?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken) =>
            Task.FromResult<AboutContentResponse?>(AboutContentFor(id));

        public Task<AboutSaveOutcome> CreateAsync(
            AboutContentRequest request,
            int updatedByUserId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new AboutSaveOutcome(AboutContentFor(1), false, false));

        public Task<AboutSaveOutcome> UpdateAsync(
            int id,
            AboutContentRequest request,
            int updatedByUserId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new AboutSaveOutcome(AboutContentFor(id), false, false));

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    private sealed class TestEnquiryService : IEnquiryService
    {
        public Task<EnquiryCreateOutcome> CreateAsync(
            CreateEnquiryRequest request,
            int customerId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new EnquiryCreateOutcome(EnquiryFor(customerId), false));

        public Task<EnquiryResponse?> GetByIdAsync(
            int id,
            int customerId,
            bool isAdmin,
            CancellationToken cancellationToken) =>
            Task.FromResult<EnquiryResponse?>(EnquiryFor(42) with { Id = id });
    }

    private sealed class TestAdminQueryService : IAdminQueryService
    {
        public Task<AdminPageResponse<AdminCustomerResponse>> GetCustomersAsync(
            AdminCustomerFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken) =>
            Task.FromResult(new AdminPageResponse<AdminCustomerResponse>([], page, pageSize, 0));

        public Task<IReadOnlyList<string>> GetCustomerCountriesAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        public Task<AdminPageResponse<AdminEnquiryResponse>?> GetCustomerEnquiriesAsync(
            int customerId,
            int page,
            int pageSize,
            CancellationToken cancellationToken) =>
            Task.FromResult<AdminPageResponse<AdminEnquiryResponse>?>(
                new AdminPageResponse<AdminEnquiryResponse>([], page, pageSize, 0));

        public Task<AdminPageResponse<AdminEnquiryResponse>> GetEnquiriesAsync(
            int page,
            int pageSize,
            CancellationToken cancellationToken) =>
            Task.FromResult(new AdminPageResponse<AdminEnquiryResponse>([], page, pageSize, 0));

        public Task<byte[]> ExportCustomersAsync(
            AdminCustomerFilter filter,
            CancellationToken cancellationToken) =>
            Task.FromResult(Array.Empty<byte>());
    }

    private static AuthResponse AuthResponseFor(string role) =>
        new("test-token", DateTimeOffset.UtcNow.AddMinutes(5), UserFor("Test User", "test@example.test", role));

    private static AuthUserResponse UserFor(string name, string email, string role) =>
        new(42, name, email, role, null, null, null);

    private static ProductResponse ProductFor(int id) =>
        new(
            id,
            "Erode Special",
            100,
            "INR",
            "kg",
            "Carefully prepared turmeric.",
            "Whole dried turmeric fingers.",
            "Culinary and ingredient applications.",
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            []);

    private static AboutContentResponse AboutContentFor(int id) =>
        new(
            id,
            "farm-story",
            "Our story",
            "Carefully grown turmeric.",
            null,
            1,
            true,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

    private static EnquiryResponse EnquiryFor(int customerId) =>
        new(
            1,
            customerId,
            1,
            "Example Imports",
            "Buyer Example",
            "buyer@example.test",
            "United States",
            "+14155550123",
            125.5m,
            "kg",
            "Please share the export specifications.",
            EnquiryStatus.Pending,
            DateTimeOffset.UtcNow);

    private const string RegisterJson = """
        {
          "fullName": "Test Customer",
          "email": "buyer@example.test",
          "password": "StrongPassword!2026",
          "companyName": "Example Imports",
          "country": "United States",
          "mobile": "+14155550123",
          "marketingConsent": false
        }
        """;

    private const string LoginJson = """
        {
          "email": "buyer@example.test",
          "password": "StrongPassword!2026"
        }
        """;

    private const string AdminRegisterJson = """
        {
          "fullName": "Test Admin",
          "email": "admin@example.test",
          "password": "StrongAdmin!2026"
        }
        """;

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

    private const string AboutJson = """
        {
          "sectionKey": "farm-story",
          "title": "Our story",
          "body": "Carefully grown turmeric.",
          "imageUrl": null,
          "displayOrder": 1,
          "isPublished": true
        }
        """;

    private const string EnquiryJson = """
        {
          "productId": 1,
          "buyerCompanyName": "Example Imports",
          "buyerContactName": "Buyer Example",
          "buyerEmail": "buyer@example.test",
          "buyerMobile": "+14155550123",
          "buyerCountry": "United States",
          "quantityRequired": 125.5,
          "quantityUnit": "kg",
          "message": "Please share the export specifications."
        }
        """;
}
