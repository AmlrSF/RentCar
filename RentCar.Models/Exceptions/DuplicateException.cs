namespace RentCar.Models.Exceptions;

public class DuplicateException : RentCarException
{
    public DuplicateException(string message) : base(message) { }
}
