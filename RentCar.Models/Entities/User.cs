using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.Entities;

public class User : BaseEntity
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? PasswordHash { get; set; }
    public string? GoogleId { get; set; }
    public UserRole Role { get; set; } = UserRole.Client;
    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime? LastLoginAt { get; set; }

    // ---- display helpers (not columns)
    public string RoleText => Role.ToText();
    public string StatusText => IsActive ? "Enabled" : "Disabled";
    public string LastLoginText => LastLoginAt?.ToString("dd MMM yyyy HH:mm") ?? "Never";
    public string CreatedText => CreatedAt.ToString("dd MMM yyyy");
    public bool HasPassword => !string.IsNullOrEmpty(PasswordHash);
    public string Initials
    {
        get
        {
            var p = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return p.Length == 0 ? "?" : p.Length == 1 ? p[0][..1].ToUpper() : (p[0][..1] + p[^1][..1]).ToUpper();
        }
    }
}
