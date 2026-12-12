using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.Entities;

public class Rental : BaseEntity
{
    public int CarId { get; set; }
    public int ClientId { get; set; }
    public int? CreatedByUserId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime? ActualReturnDate { get; set; }
    public int Days { get; set; }
    /// <summary>Price per day frozen at booking time.</summary>
    public decimal DailyRate { get; set; }
    public decimal Discount { get; set; }
    /// <summary>Late fees, damages, fuel...</summary>
    public decimal ExtraFees { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal Deposit { get; set; }
    public string? PickupLocation { get; set; }
    public string? ReturnLocation { get; set; }
    public int? StartMileage { get; set; }
    public int? EndMileage { get; set; }
    public RentalStatus Status { get; set; } = RentalStatus.Pending;
    public string? Notes { get; set; }

    public string Reference => $"RC-{Id:D5}";
    public decimal Subtotal => DailyRate * Days;
}
