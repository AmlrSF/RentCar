using RentCar.Models.Enums;

namespace RentCar.Models.Requests;

public class CarSearchFilter
{
    public string? Keyword { get; set; }
    public CarCategory? Category { get; set; }
    public CarStatus? Status { get; set; }
    public TransmissionType? Transmission { get; set; }
    public FuelType? Fuel { get; set; }
}

public class RentalFilter
{
    public string? Keyword { get; set; }
    public RentalStatus? Status { get; set; }
}

public class PaymentFilter
{
    public string? Keyword { get; set; }
    public PaymentMethod? Method { get; set; }
}
