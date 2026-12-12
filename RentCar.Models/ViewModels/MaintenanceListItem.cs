using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.ViewModels;

public class MaintenanceListItem
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string CarTitle { get; set; } = "";
    public string Plate { get; set; } = "";
    public MaintenanceType Type { get; set; }
    public string? Description { get; set; }
    public decimal Cost { get; set; }
    public DateTime ServiceDate { get; set; }
    public int? Mileage { get; set; }
    public string? Workshop { get; set; }
    public DateTime? NextDueDate { get; set; }
    public bool IsCompleted { get; set; }

    public string TypeText => Type.ToText();
    public string StatusText => IsCompleted ? "Done" : "In workshop";
    public string ServiceText => ServiceDate.ToString("dd MMM yyyy");
    public string NextDueText => NextDueDate?.ToString("dd MMM yyyy") ?? "—";
}
