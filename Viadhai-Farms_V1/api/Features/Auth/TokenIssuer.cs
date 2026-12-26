using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ViadhaiFarms.Api.Domain.Entities;

namespace ViadhaiFarms.Api.Features.Auth;

public sealed class TokenIssuer(IConfiguration configuration) : ITokenIssuer
{
    public AuthResponse Create(
        ApplicationUser user,
        IEnumerable<string> roles,
        AuthUserResponse responseUser)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key is not configured.")));
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(
            configuration.GetValue("Jwt:LifetimeMinutes", 60));
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email
                ?? throw new InvalidOperationException("The user account has no email address."))
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt, responseUser);
    }
}
