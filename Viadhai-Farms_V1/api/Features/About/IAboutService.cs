namespace ViadhaiFarms.Api.Features.About;

public interface IAboutService
{
    Task<IReadOnlyList<AboutContentResponse>> GetPublishedAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AboutContentResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<AboutContentResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<AboutSaveOutcome> CreateAsync(
        AboutContentRequest request,
        int updatedByUserId,
        CancellationToken cancellationToken);
    Task<AboutSaveOutcome> UpdateAsync(
        int id,
        AboutContentRequest request,
        int updatedByUserId,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
