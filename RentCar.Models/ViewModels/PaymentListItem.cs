using RentCar.Models.Common;
using RentCar.Models.Enums;

namespace RentCar.Models.ViewModels;

public class PaymentListItem
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public string CarTitle { get; set; } = "";
    public string ClientName { get; set; } = "";
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentKind Kind { get; set; }
    public string? Reference { get; set; }
    public string? ReceivedBy { get; set; }
    public DateTime PaidAt { get; set; }

    public string RentalRef => $"RC-{RentalId:D5}";
    public decimal SignedAmount => Kind == PaymentKind.Refund ? -Amount : Amount;
    public string MethodText => Method.ToText();
    public string KindText => Kind.ToText();
    public string PaidText => PaidAt.ToString("dd MMM yyyy HH:mm");
}
