using Microsoft.AspNetCore.Identity;

namespace SahneBilet.Infrastructure.Identity;

/// <summary>
/// ASP.NET Core Identity tabanlı uygulama kullanıcısı.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
