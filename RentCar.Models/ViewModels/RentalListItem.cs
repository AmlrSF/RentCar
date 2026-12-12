using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.ViewModels;

/// <summary>Rental joined with car, client and paid amount (for grids).</summary>
public class RentalListItem
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public int ClientId { get; set; }
    public string CarTitle { get; set; } = "";
    public string Plate { get; set; } = "";
    public string ClientName { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime? ActualReturnDate { get; set; }
    public int Days { get; set; }
    public decimal DailyRate { get; set; }
    public decimal Discount { get; set; }
    public decimal ExtraFees { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal Deposit { get; set; }
    public decimal PaidAmount { get; set; }
    public string? PickupLocation { get; set; }
    public string? ReturnLocation { get; set; }
    public int? StartMileage { get; set; }
    public int? EndMileage { get; set; }
    public string? Notes { get; set; }
    public RentalStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public string Reference => $"RC-{Id:D5}";
    public decimal Balance => TotalPrice - PaidAmount;
    public string StatusText => IsOverdue ? "Overdue" : Status.ToText();
    public bool IsOverdue => Status == RentalStatus.Active && EndDate.Date < DateTime.Today;
    public string StartText => StartDate.ToString("dd MMM yyyy");
    public string EndText => EndDate.ToString("dd MMM yyyy");
    public string Period => $"{StartDate:dd MMM} → {EndDate:dd MMM yyyy}";
}
