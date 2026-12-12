namespace RentCar.Models.Enums;

public enum UserRole
{
    /// <summary>Full access: fleet, users, maintenance, reports.</summary>
    Admin = 1,
    /// <summary>Rental-desk staff: clients, bookings, payments.</summary>
    Renter = 2,
    /// <summary>Customer: browses cars, books, sees own rentals and payments.</summary>
    Client = 3
}
