namespace RentCar.Models.Exceptions;

/// <summary>Base type for all expected (user-facing) errors.</summary>
public class RentCarException : Exception
{
    public RentCarException(string message) : base(message) { }
}
