namespace RentCar.Models.Exceptions;

public class PermissionDeniedException : RentCarException
{
    public PermissionDeniedException(string message) : base(message) { }
}
