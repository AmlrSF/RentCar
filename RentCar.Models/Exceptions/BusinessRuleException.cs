namespace RentCar.Models.Exceptions;

public class BusinessRuleException : RentCarException
{
    public BusinessRuleException(string message) : base(message) { }
}
