using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.Auth;
using ViadhaiFarms.Api.Features.Enquiries;

namespace ViadhaiFarms.Api.Tests;

public sealed class EnquiryEndpointTests
{
    [Fact]
    public async Task GuestCannotSubmitAnEnquiry()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.PostAsJsonAsync("/api/enquiries", ValidRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CustomerCannotSubmitAnInvalidQuantity()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);
        client.DefaultRequestHeaders.Add("X-Test-User", "42");
        var request = ValidRequest() with { QuantityRequired = 0 };

        using var response = await client.PostAsJsonAsync("/api/enquiries", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CustomerCanSubmitAndReadTheirEnquiryButNotAnotherCustomers()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);
        client.DefaultRequestHeaders.Add("X-Test-User", "42");

        using var createResponse = await client.PostAsJsonAsync("/api/enquiries", ValidRequest());
        var created = await createResponse.Content.ReadFromJsonAsync<EnquiryResponse>();
        using var ownResponse = await client.GetAsync($"/api/enquiries/{created!.Id}");
        using var otherCustomerClient = app.GetTestClient();
        otherCustomerClient.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);
        otherCustomerClient.DefaultRequestHeaders.Add("X-Test-User", "43");
        using var otherResponse = await otherCustomerClient.GetAsync($"/api/enquiries/{created.Id}");

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal($"/api/enquiries/{created.Id}", createResponse.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherResponse.StatusCode);
    }

    [Fact]
    public async Task AdminCanReadAnyEnquiryButCannotSubmitAsACustomer()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);
        client.DefaultRequestHeaders.Add("X-Test-User", "99");

        using var seededReadResponse = await client.GetAsync("/api/enquiries/1");
        using var createResponse = await client.PostAsJsonAsync("/api/enquiries", ValidRequest());

        Assert.Equal(HttpStatusCode.OK, seededReadResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
    }

    [Fact]
    public async Task EnquirySubmissionIsRateLimitedPerCustomer()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);
        client.DefaultRequestHeaders.Add("X-Test-User", "42");

        var responses = new List<HttpResponseMessage>();
        for (var index = 0; index < 6; index++)
        {
            responses.Add(await client.PostAsJsonAsync("/api/enquiries", ValidRequest()));
        }

        Assert.All(responses.Take(5), response =>
            Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.Equal(HttpStatusCode.TooManyRequests, responses[5].StatusCode);

        using var otherCustomerClient = app.GetTestClient();
        otherCustomerClient.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);
        otherCustomerClient.DefaultRequestHeaders.Add("X-Test-User", "43");
        using var otherCustomerResponse = await otherCustomerClient.PostAsJsonAsync(
            "/api/enquiries",
            ValidRequest());

        Assert.Equal(HttpStatusCode.Created, otherCustomerResponse.StatusCode);
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddValidation();
        builder.Services.AddRateLimiter(AuthRateLimiting.Configure);
        builder.Services.AddSingleton<IEnquiryService, TestEnquiryService>();

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapEnquiryEndpoints();
        return app;
    }

    private static CreateEnquiryRequest ValidRequest() =>
        new()
        {
            ProductId = 1,
            BuyerCompanyName = "Example Imports",
            BuyerContactName = "Buyer Example",
            BuyerEmail = "buyer@example.test",
            BuyerMobile = "+14155550123",
            BuyerCountry = "United States",
            QuantityRequired = 125.5m,
            QuantityUnit = "kg",
            Message = "Please share the export specifications."
        };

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

            var userId = Request.Headers["X-Test-User"].FirstOrDefault() ?? "42";
            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.Role, role),
                    new Claim(ClaimTypes.NameIdentifier, userId)
                ],
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }

    private sealed class TestEnquiryService : IEnquiryService
    {
        private readonly List<EnquiryResponse> enquiries =
        [
            new EnquiryResponse(
                1,
                42,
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
                DateTimeOffset.UtcNow)
        ];

        public Task<EnquiryCreateOutcome> CreateAsync(
            CreateEnquiryRequest request,
            int customerId,
            CancellationToken cancellationToken)
        {
            var now = DateTimeOffset.UtcNow;
            var enquiry = new EnquiryResponse(
                enquiries.Count + 1,
                customerId,
                request.ProductId,
                request.BuyerCompanyName,
                request.BuyerContactName,
                request.BuyerEmail,
                request.BuyerCountry,
                request.BuyerMobile,
                request.QuantityRequired,
                request.QuantityUnit,
                request.Message,
                EnquiryStatus.Pending,
                now);
            enquiries.Add(enquiry);
            return Task.FromResult(new EnquiryCreateOutcome(enquiry, false));
        }

        public Task<EnquiryResponse?> GetByIdAsync(
            int id,
            int customerId,
            bool isAdmin,
            CancellationToken cancellationToken)
        {
            var enquiry = enquiries.SingleOrDefault(item =>
                item.Id == id && (isAdmin || item.CustomerId == customerId));
            return Task.FromResult(enquiry);
        }
    }
}
