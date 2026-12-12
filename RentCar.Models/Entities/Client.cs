using RentCar.Models.Common;

namespace RentCar.Models.Entities;

public class Client : BaseEntity
{
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    /// <summary>National ID / passport number.</summary>
    public string? NationalId { get; set; }
    public string? LicenseNumber { get; set; }
    public DateTime? LicenseExpiry { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; } = "Morocco";
    public string? Notes { get; set; }
    public bool IsBlacklisted { get; set; }
    /// <summary>Linked login account (clients who registered themselves).</summary>
    public int? UserId { get; set; }

    public int? Age => DateOfBirth.HasValue
        ? (int)((DateTime.Today - DateOfBirth.Value.Date).TotalDays / 365.25) : null;
    public bool LicenseExpired => LicenseExpiry.HasValue && LicenseExpiry.Value.Date < DateTime.Today;
}
