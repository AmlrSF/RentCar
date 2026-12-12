namespace RentCar.Business.Interfaces;

public interface IRentalService
{
    List<RentalListItem> Search(RentalFilter filter);
    RentalListItem? GetById(int id);
    Rental Create(CreateRentalRequest request);
    void Confirm(int rentalId);
    /// <summary>Client picks up the car: rental becomes Active and the car Rented.</summary>
    void Start(int rentalId);
    void Return(ReturnRentalRequest request);
    void Cancel(int rentalId, string? reason);
}
