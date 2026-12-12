namespace RentCar.Business.Interfaces;

public interface ICarService
{
    List<Car> Search(CarSearchFilter filter);
    Car? GetById(int id);
    Car Save(Car car);
    void Delete(int id);
    /// <summary>Cars that can be booked between the two dates.</summary>
    List<Car> GetAvailable(DateTime start, DateTime end, int? excludeRentalId = null);
    bool IsAvailable(int carId, DateTime start, DateTime end, int? excludeRentalId = null);
}
