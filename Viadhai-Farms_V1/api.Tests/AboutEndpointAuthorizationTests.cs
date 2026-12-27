using System.Net;
using System.Net.Http.Json;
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
using ViadhaiFarms.Api.Features.About;

namespace ViadhaiFarms.Api.Tests;

public sealed class AboutEndpointAuthorizationTests
{
    [Fact]
    public async Task GuestCannotReadAboutContent()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var customerContent = await client.GetAsync("/api/about");
        using var adminContent = await client.GetAsync("/api/admin/about");

        Assert.Equal(HttpStatusCode.Unauthorized, customerContent.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, adminContent.StatusCode);
    }

    [Fact]
    public async Task CustomerCanReadPublishedSectionsButCannotManageThem()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Customer);

        using var readResponse = await client.GetAsync("/api/about");
        var sections = await readResponse.Content.ReadFromJsonAsync<List<AboutContentResponse>>();
        using var adminResponse = await client.GetAsync("/api/admin/about");
        using var createResponse = await client.PostAsync(
            "/api/admin/about",
            new StringContent(ContentJson, Encoding.UTF8, "application/json"));
        var publishedSection = Assert.Single(sections!);

        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);
        Assert.True(publishedSection.IsPublished);
        Assert.Equal(HttpStatusCode.Forbidden, adminResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
    }

    [Fact]
    public async Task AdminCanCreateUpdateAndDeleteAboutSections()
    {
        await using var app = CreateApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", UserRoles.Admin);

        using var createResponse = await client.PostAsync(
            "/api/admin/about",
            new StringContent(ContentJson, Encoding.UTF8, "application/json"));
        var created = await createResponse.Content.ReadFromJsonAsync<AboutContentResponse>();
        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/admin/about/{created!.Id}",
            new
            {
                sectionKey = "our-story",
                title = "Our updated story",
                body = "Updated farm story.",
                imageUrl = (string?)null,
                displayOrder = 2,
                isPublished = true
            });
        using var deleteResponse = await client.DeleteAsync($"/api/admin/about/{created.Id}");
        using var missingResponse = await client.GetAsync($"/api/admin/about/{created.Id}");

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal($"/api/admin/about/{created.Id}", createResponse.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    private const string ContentJson = """
        {
          "sectionKey": "farm-story",
          "title": "Our story",
          "body": "Carefully grown turmeric.",
          "imageUrl": null,
          "displayOrder": 1,
          "isPublished": true
        }
        """;

    private static WebApplication CreateApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<IAboutService, TestAboutService>();

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapAboutEndpoints();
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
                [
                    new Claim(ClaimTypes.Role, role),
                    new Claim(ClaimTypes.NameIdentifier, "1")
                ],
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }

    private sealed class TestAboutService : IAboutService
    {
        private readonly List<AboutContentResponse> sections =
        [
            CreateContent(1, "farm-story", "Our story", true),
            CreateContent(2, "farm-values", "Our values", false)
        ];

        public Task<IReadOnlyList<AboutContentResponse>> GetPublishedAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AboutContentResponse>>(
                sections.Where(section => section.IsPublished).ToArray());

        public Task<IReadOnlyList<AboutContentResponse>> GetAllAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AboutContentResponse>>(sections.ToArray());

        public Task<AboutContentResponse?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken) =>
            Task.FromResult(sections.SingleOrDefault(section => section.Id == id));

        public Task<AboutSaveOutcome> CreateAsync(
            AboutContentRequest request,
            int updatedByUserId,
            CancellationToken cancellationToken)
        {
            var section = CreateContent(
                sections.Max(content => content.Id) + 1,
                request.SectionKey,
                request.Title,
                request.IsPublished);
            sections.Add(section);
            return Task.FromResult(new AboutSaveOutcome(section, false, false));
        }

        public Task<AboutSaveOutcome> UpdateAsync(
            int id,
            AboutContentRequest request,
            int updatedByUserId,
            CancellationToken cancellationToken)
        {
            var index = sections.FindIndex(section => section.Id == id);
            if (index < 0)
            {
                return Task.FromResult(new AboutSaveOutcome(null, false, true));
            }

            var section = CreateContent(id, request.SectionKey, request.Title, request.IsPublished);
            sections[index] = section;
            return Task.FromResult(new AboutSaveOutcome(section, false, false));
        }

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var section = sections.SingleOrDefault(item => item.Id == id);
            return Task.FromResult(section is not null && sections.Remove(section));
        }

        private static AboutContentResponse CreateContent(
            int id,
            string sectionKey,
            string title,
            bool isPublished)
        {
            var now = DateTimeOffset.UtcNow;
            return new AboutContentResponse(
                id,
                sectionKey,
                title,
                "Carefully grown turmeric.",
                null,
                id,
                isPublished,
                now,
                now);
        }
    }
}
