namespace RentCar.Models.Common;

/// <summary>Base class for every table-backed entity.</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
