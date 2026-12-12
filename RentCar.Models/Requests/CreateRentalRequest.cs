namespace RentCar.Models.Requests;

public class CreateRentalRequest
{
    public int CarId { get; set; }
    /// <summary>Ignored for Client users (their own client record is used).</summary>
    public int ClientId { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(1);
    public string? PickupLocation { get; set; }
    public string? ReturnLocation { get; set; }
    public decimal Discount { get; set; }
    public decimal Deposit { get; set; }
    public string? Notes { get; set; }
}
