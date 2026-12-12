using RentCar.Models.Enums;

namespace RentCar.Models.Requests;

public class PaymentRequest
{
    public int RentalId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public PaymentKind Kind { get; set; } = PaymentKind.Payment;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}
