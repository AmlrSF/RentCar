namespace RentCar.Models.Exceptions;

public class CarNotAvailableException : RentCarException
{
    public CarNotAvailableException()
        : base("This car is not available for the selected dates.") { }
}
