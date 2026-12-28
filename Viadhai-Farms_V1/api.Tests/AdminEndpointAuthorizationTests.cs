using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ViadhaiFarms.Api.Domain;
using ViadhaiFarms.Api.Features.Admin;

namespace ViadhaiFarms.Api.Tests;

public sealed class AdminEndpointAuthorizationTests
{
    [Fact]
    public async Task GuestAndCustomerCannotAccessAdminCustomerOrEnquiryEndpoints()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var guest = app.GetTestClient();
        using var customer = app.GetTestClient();
        customer.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);

        var adminPaths = new[]
        {
            "/api/admin/customers",
            "/api/admin/customers/countries",
            "/api/admin/customers/1/enquiries",
            "/api/admin/enquiries",
            "/api/admin/customers/export.xlsx"
        };
        foreach (var path in adminPaths)
        {
            using var guestResponse = await guest.GetAsync(path);
            using var customerResponse = await customer.GetAsync(path);

            Assert.Equal(HttpStatusCode.Unauthorized, guestResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, customerResponse.StatusCode);
        }
    }

    [Fact]
    public async Task AdminCanReadCustomerAndEnquiryListsAndExportExcel()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var admin = app.GetTestClient();
        admin.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);

        using var customers = await admin.GetAsync("/api/admin/customers");
        using var customerEnquiries = await admin.GetAsync("/api/admin/customers/1/enquiries");
        using var enquiries = await admin.GetAsync("/api/admin/enquiries");
        using var export = await admin.GetAsync("/api/admin/customers/export.xlsx");

        Assert.Equal(HttpStatusCode.OK, customers.StatusCode);
        Assert.Equal(HttpStatusCode.OK, customerEnquiries.StatusCode);
        Assert.Equal(HttpStatusCode.OK, enquiries.StatusCode);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            export.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task InvalidCustomerFilterReturnsValidationProblem()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var admin = app.GetTestClient();
        admin.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);

        using var response = await admin.GetAsync(
            "/api/admin/customers?registeredFrom=2026-02-01&registeredTo=2026-01-01&pageSize=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<IAdminQueryService, TestAdminQueryService>();

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAdminEndpoints();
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

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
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
}
