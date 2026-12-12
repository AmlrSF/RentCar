namespace RentCar.Models.Exceptions;

public class NotFoundException : RentCarException
{
    public NotFoundException(string message) : base(message) { }
}
