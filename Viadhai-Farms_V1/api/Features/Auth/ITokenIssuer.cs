using ViadhaiFarms.Api.Domain.Entities;

namespace ViadhaiFarms.Api.Features.Auth;

public interface ITokenIssuer
{
    AuthResponse Create(
        ApplicationUser user,
        IEnumerable<string> roles,
        AuthUserResponse responseUser);
}
