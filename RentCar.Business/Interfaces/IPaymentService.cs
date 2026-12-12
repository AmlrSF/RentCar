namespace RentCar.Business.Interfaces;

public interface IPaymentService
{
    List<PaymentListItem> Search(PaymentFilter filter);
    List<PaymentListItem> GetByRental(int rentalId);
    Payment Add(PaymentRequest request);
}
