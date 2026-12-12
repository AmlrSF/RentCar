using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.Entities;

public class MaintenanceRecord : BaseEntity
{
    public int CarId { get; set; }
    public MaintenanceType Type { get; set; } = MaintenanceType.OilChange;
    public string? Description { get; set; }
    public decimal Cost { get; set; }
    public DateTime ServiceDate { get; set; } = DateTime.Today;
    public int? Mileage { get; set; }
    public string? Workshop { get; set; }
    public DateTime? NextDueDate { get; set; }
    /// <summary>false = car is in the workshop right now.</summary>
    public bool IsCompleted { get; set; }
}
