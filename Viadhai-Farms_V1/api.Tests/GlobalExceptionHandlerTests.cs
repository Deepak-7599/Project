using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ViadhaiFarms.Api.Middleware;

namespace ViadhaiFarms.Api.Tests;

public sealed class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task UnhandledExceptionsReturnSafeProblemDetailsAndAreNotLeaked()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/failure", static (HttpContext _) =>
            Task.FromException(new InvalidOperationException("Sensitive database details.")));
        await app.StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.GetAsync("/failure");
        var rawProblem = await response.Content.ReadAsStringAsync();
        using var problem = JsonDocument.Parse(rawProblem);

        Assert.Equal(500, (int)response.StatusCode);
        Assert.Equal(500, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("An unexpected error occurred.", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("The request could not be completed.", problem.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain("Sensitive database details.", rawProblem, StringComparison.Ordinal);
    }
}
