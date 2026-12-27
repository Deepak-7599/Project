using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Features.About;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Tests;

public sealed class AboutServiceTests
{
    [Fact]
    public async Task PublishedQueryHidesDraftsAndOrdersSections()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var database = new FarmsDbContext(options);
        database.AboutContent.AddRange(
            Section("later", "Later", 2, true),
            Section("draft", "Draft", 0, false),
            Section("first", "First", 1, true));
        await database.SaveChangesAsync();
        var service = new AboutService(database);

        var published = await service.GetPublishedAsync(CancellationToken.None);
        var all = await service.GetAllAsync(CancellationToken.None);

        Assert.Equal(["First", "Later"], published.Select(section => section.Title));
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task SaveNormalizesContentAndReportsDuplicateSectionKeys()
    {
        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var database = new FarmsDbContext(options);
        var service = new AboutService(database);
        var request = new AboutContentRequest
        {
            SectionKey = " Our-Story ",
            Title = " Our story ",
            Body = " Carefully grown turmeric. ",
            ImageUrl = " https://example.com/farm.jpg ",
            DisplayOrder = 1,
            IsPublished = true
        };

        var created = await service.CreateAsync(request, 42, CancellationToken.None);
        var duplicate = await service.CreateAsync(
            request with { SectionKey = "our-story" },
            42,
            CancellationToken.None);

        Assert.Equal("our-story", created.Content!.SectionKey);
        Assert.Equal("Our story", created.Content.Title);
        Assert.Equal("https://example.com/farm.jpg", created.Content.ImageUrl);
        Assert.True(duplicate.SectionKeyConflict);
        Assert.Null(duplicate.Content);
    }

    private static AboutContent Section(
        string key,
        string title,
        int order,
        bool published) =>
        new()
        {
            SectionKey = key,
            Title = title,
            Body = $"{title} content",
            DisplayOrder = order,
            IsPublished = published,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedByUserId = 1
        };
}
