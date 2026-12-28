using System.Security.Claims;
using System.Text;
using System.Text.Json;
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
using ViadhaiFarms.Api.Features.Auth;

namespace ViadhaiFarms.Api.Tests;

public sealed class AuthEndpointAuthorizationTests
{
    [Fact]
    public async Task CustomerIsForbiddenFromAdminRegistrationEndpoint()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);

        using var response = await client.PostAsync(
            "/api/auth/admins",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(StatusCodes.Status403Forbidden, (int)response.StatusCode);
    }

    [Fact]
    public async Task AdminCanCreateAdminAccount()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);

        using var response = await client.PostAsync(
            "/api/auth/admins",
            new StringContent(
                """
                {
                  "fullName": "New Admin",
                  "email": "new-admin@example.com",
                  "password": "StrongAdmin!2026"
                }
                """,
                Encoding.UTF8,
                "application/json"));

        Assert.Equal(StatusCodes.Status201Created, (int)response.StatusCode);
        Assert.Equal("/api/auth/admins/42", response.Headers.Location?.OriginalString);

        using var createdAdmin = await client.GetAsync("/api/auth/admins/42");
        Assert.Equal(StatusCodes.Status200OK, (int)createdAdmin.StatusCode);
    }

    [Fact]
    public async Task LoginIsRateLimitedByClientIp()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var response = await client.PostAsync(
                "/api/auth/login",
                new StringContent(
                    """
                    {
                      "email": "buyer@example.com",
                      "password": "StrongPassword!2026"
                    }
                    """,
                    Encoding.UTF8,
                    "application/json"));

            Assert.Equal(StatusCodes.Status401Unauthorized, (int)response.StatusCode);
        }

        using var limitedResponse = await client.PostAsync(
            "/api/auth/login",
            new StringContent(
                """
                {
                  "email": "buyer@example.com",
                  "password": "StrongPassword!2026"
                }
                """,
                Encoding.UTF8,
                "application/json"));

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)limitedResponse.StatusCode);
        Assert.Equal("application/problem+json", limitedResponse.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await limitedResponse.Content.ReadAsStringAsync());
        Assert.Equal(429, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Too many requests.", problem.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task RegistrationIsRateLimitedByClientIp()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var response = await client.PostAsync(
                "/api/auth/register",
                new StringContent(
                    """
                    {
                      "fullName": "Test Buyer",
                      "email": "buyer@example.com",
                      "password": "StrongPassword!2026",
                      "companyName": "Example Imports",
                      "country": "United States",
                      "mobile": "+14155550123",
                      "marketingConsent": false
                    }
                    """,
                    Encoding.UTF8,
                    "application/json"));

            Assert.Equal(StatusCodes.Status201Created, (int)response.StatusCode);
        }

        using var limitedResponse = await client.PostAsync(
            "/api/auth/register",
            new StringContent(
                """
                {
                  "fullName": "Test Buyer",
                  "email": "buyer@example.com",
                  "password": "StrongPassword!2026",
                  "companyName": "Example Imports",
                  "country": "United States",
                  "mobile": "+14155550123",
                  "marketingConsent": false
                }
                """,
                Encoding.UTF8,
                "application/json"));

        Assert.Equal(StatusCodes.Status429TooManyRequests, (int)limitedResponse.StatusCode);
        Assert.Equal("application/problem+json", limitedResponse.Content.Headers.ContentType?.MediaType);
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<IAuthService, TestAuthService>();
        builder.Services.AddRateLimiter(AuthRateLimiting.Configure);

        var app = builder.Build();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAuthEndpoints();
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

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "7"),
                new Claim(ClaimTypes.Role, role)
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed class TestAuthService : IAuthService
    {
        public Task<RegistrationOutcome> RegisterAsync(
            RegisterRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new RegistrationOutcome(
                new AuthResponse(
                    "test-token",
                    DateTimeOffset.UtcNow.AddMinutes(5),
                    new AuthUserResponse(
                        42,
                        request.FullName,
                        request.Email,
                        UserRoles.Customer,
                        request.CompanyName,
                        request.Country,
                        request.Mobile)),
                null,
                false));

        public Task<AdminRegistrationOutcome> RegisterAdminAsync(
            RegisterAdminRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new AdminRegistrationOutcome(
                new AuthUserResponse(42, request.FullName, request.Email, UserRoles.Admin, null, null, null),
                null,
                false));

        public Task<AuthResponse?> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthResponse?>(null);

        public Task<AuthUserResponse?> GetCurrentUserAsync(
            int userId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<AuthUserResponse?> GetAdminByIdAsync(
            int userId,
            CancellationToken cancellationToken) =>
            Task.FromResult<AuthUserResponse?>(new AuthUserResponse(
                userId,
                "New Admin",
                "new-admin@example.com",
                UserRoles.Admin,
                null,
                null,
                null));
    }
}
