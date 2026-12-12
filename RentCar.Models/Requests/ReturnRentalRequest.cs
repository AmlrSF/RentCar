using RentCar.Models.Enums;

namespace RentCar.Models.Requests;

public class ReturnRentalRequest
{
    public int RentalId { get; set; }
    public DateTime ActualReturnDate { get; set; } = DateTime.Today;
    public int? EndMileage { get; set; }
    /// <summary>Damages, fuel, cleaning... (late fee is added automatically).</summary>
    public decimal ExtraFees { get; set; }
    public string? Notes { get; set; }
    /// <summary>Optional payment collected at return.</summary>
    public decimal PayNowAmount { get; set; }
    public PaymentMethod PayMethod { get; set; } = PaymentMethod.Cash;
}
