namespace RentCar.Models.Exceptions;

public class InvalidInputException : RentCarException
{
    public InvalidInputException(string message) : base(message) { }
}
