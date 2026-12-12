namespace RentCar.Models.Enums;

public enum RentalStatus
{
    /// <summary>Requested by a client, waiting for staff confirmation.</summary>
    Pending = 1,
    Confirmed = 2,
    /// <summary>Car has been picked up.</summary>
    Active = 3,
    Completed = 4,
    Cancelled = 5
}
