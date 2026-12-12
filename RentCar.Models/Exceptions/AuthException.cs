namespace RentCar.Models.Exceptions;

public class AuthException : RentCarException
{
    public AuthException(string message) : base(message) { }
}
