using RentCar.Models.Entities;

namespace RentCar.Models.ViewModels;

/// <summary>Client + aggregated rental figures.</summary>
public class ClientListItem : Client
{
    public int RentalsCount { get; set; }
    public decimal TotalSpent { get; set; }

    public string StandingText => IsBlacklisted ? "Blacklisted" : "Good standing";
    public string LicenseExpiryText => LicenseExpiry?.ToString("dd MMM yyyy") ?? "—";
}
