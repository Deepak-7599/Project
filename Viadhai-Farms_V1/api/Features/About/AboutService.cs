using Microsoft.EntityFrameworkCore;
using ViadhaiFarms.Api.Domain.Entities;
using ViadhaiFarms.Api.Infrastructure.Persistence;

namespace ViadhaiFarms.Api.Features.About;

public sealed class AboutService(FarmsDbContext database) : IAboutService
{
    public async Task<IReadOnlyList<AboutContentResponse>> GetPublishedAsync(
        CancellationToken cancellationToken)
    {
        var sections = await database.AboutContent
            .AsNoTracking()
            .Where(section => section.IsPublished)
            .OrderBy(section => section.DisplayOrder)
            .ThenBy(section => section.Id)
            .ToListAsync(cancellationToken);
        return sections.Select(ToResponse).ToArray();
    }

    public async Task<IReadOnlyList<AboutContentResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var sections = await database.AboutContent
            .AsNoTracking()
            .OrderBy(section => section.DisplayOrder)
            .ThenBy(section => section.Id)
            .ToListAsync(cancellationToken);
        return sections.Select(ToResponse).ToArray();
    }

    public async Task<AboutContentResponse?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var section = await database.AboutContent
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return section is null ? null : ToResponse(section);
    }

    public async Task<AboutSaveOutcome> CreateAsync(
        AboutContentRequest request,
        int updatedByUserId,
        CancellationToken cancellationToken)
    {
        var sectionKey = NormalizeKey(request.SectionKey);
        if (await database.AboutContent.AnyAsync(
                section => section.SectionKey == sectionKey,
                cancellationToken))
        {
            return new AboutSaveOutcome(null, true, false);
        }

        var now = DateTimeOffset.UtcNow;
        var section = new AboutContent
        {
            SectionKey = sectionKey,
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            ImageUrl = NormalizeImageUrl(request.ImageUrl),
            DisplayOrder = request.DisplayOrder,
            IsPublished = request.IsPublished,
            CreatedAt = now,
            UpdatedAt = now,
            UpdatedByUserId = updatedByUserId
        };
        database.AboutContent.Add(section);
        await database.SaveChangesAsync(cancellationToken);
        return new AboutSaveOutcome(ToResponse(section), false, false);
    }

    public async Task<AboutSaveOutcome> UpdateAsync(
        int id,
        AboutContentRequest request,
        int updatedByUserId,
        CancellationToken cancellationToken)
    {
        var section = await database.AboutContent
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (section is null)
        {
            return new AboutSaveOutcome(null, false, true);
        }

        var sectionKey = NormalizeKey(request.SectionKey);
        if (await database.AboutContent.AnyAsync(
                item => item.Id != id && item.SectionKey == sectionKey,
                cancellationToken))
        {
            return new AboutSaveOutcome(null, true, false);
        }

        section.SectionKey = sectionKey;
        section.Title = request.Title.Trim();
        section.Body = request.Body.Trim();
        section.ImageUrl = NormalizeImageUrl(request.ImageUrl);
        section.DisplayOrder = request.DisplayOrder;
        section.IsPublished = request.IsPublished;
        section.UpdatedAt = DateTimeOffset.UtcNow;
        section.UpdatedByUserId = updatedByUserId;
        await database.SaveChangesAsync(cancellationToken);
        return new AboutSaveOutcome(ToResponse(section), false, false);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var section = await database.AboutContent
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (section is null)
        {
            return false;
        }

        database.AboutContent.Remove(section);
        await database.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static string NormalizeKey(string sectionKey) => sectionKey.Trim().ToLowerInvariant();

    private static string? NormalizeImageUrl(string? imageUrl) =>
        string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();

    private static AboutContentResponse ToResponse(AboutContent section) =>
        new(
            section.Id,
            section.SectionKey,
            section.Title,
            section.Body,
            section.ImageUrl,
            section.DisplayOrder,
            section.IsPublished,
            section.CreatedAt,
            section.UpdatedAt);
}
