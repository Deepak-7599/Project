using Microsoft.AspNetCore.Identity;

namespace ViadhaiFarms.Api.Domain.Entities;

public sealed class ApplicationUser : IdentityUser<int>
{
    public required string FullName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public CustomerProfile? CustomerProfile { get; set; }
}
