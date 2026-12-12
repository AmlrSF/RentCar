using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.Entities;

public class Car : BaseEntity
{
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; } = DateTime.Today.Year;
    public string Plate { get; set; } = "";
    public string? Vin { get; set; }
    public CarCategory Category { get; set; } = CarCategory.Sedan;
    public string? Color { get; set; }
    public TransmissionType Transmission { get; set; } = TransmissionType.Manual;
    public FuelType FuelType { get; set; } = FuelType.Diesel;
    public int Seats { get; set; } = 5;
    public int Doors { get; set; } = 4;
    public int Mileage { get; set; }
    public decimal DailyPrice { get; set; }
    public CarStatus Status { get; set; } = CarStatus.Available;
    public string? ImagePath { get; set; }
    public string? Description { get; set; }
    /// <summary>Comma separated: "GPS, Bluetooth, Leather seats".</summary>
    public string? Features { get; set; }
    public DateTime? InsuranceExpiry { get; set; }
    public DateTime? InspectionExpiry { get; set; }
    public DateTime? NextMaintenanceDate { get; set; }
    public bool IsActive { get; set; } = true;

    // ---- display helpers (not columns)
    public string Title => $"{Brand} {Model}";
    public string StatusText => Status.ToText();
    public string CategoryText => Category.ToText();
    public IEnumerable<string> FeatureList =>
        (Features ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    public bool InsuranceExpiringSoon => InsuranceExpiry.HasValue && InsuranceExpiry.Value.Date <= DateTime.Today.AddDays(30);
    public bool InspectionExpiringSoon => InspectionExpiry.HasValue && InspectionExpiry.Value.Date <= DateTime.Today.AddDays(30);
}
