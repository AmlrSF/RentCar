using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.Entities;

public class Payment : BaseEntity
{
    public int RentalId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public PaymentKind Kind { get; set; } = PaymentKind.Payment;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public int? ReceivedByUserId { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Now;
}
