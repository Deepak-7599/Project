namespace ViadhaiFarms.Api.Features.Auth;

public interface IAuthService
{
    Task<RegistrationOutcome> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AdminRegistrationOutcome> RegisterAdminAsync(
        RegisterAdminRequest request,
        CancellationToken cancellationToken);
    Task<AuthUserResponse?> GetAdminByIdAsync(int userId, CancellationToken cancellationToken);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthUserResponse?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken);
}
