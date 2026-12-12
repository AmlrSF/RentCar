namespace RentCar.Business.Data;

/// <summary>SQL fragments built from the enums, so numbers never drift from the C# code.</summary>
public static class SqlConst
{
    /// <summary>Rentals that block a car: (1,2,3)</summary>
    public static readonly string OpenRentals =
        $"({(int)RentalStatus.Pending},{(int)RentalStatus.Confirmed},{(int)RentalStatus.Active})";

    /// <summary>Rentals that count as real business: (2,3,4)</summary>
    public static readonly string BillableRentals =
        $"({(int)RentalStatus.Confirmed},{(int)RentalStatus.Active},{(int)RentalStatus.Completed})";

    /// <summary>Net money received for a payments row.</summary>
    public static readonly string PaidExpr =
        $"CASE Kind WHEN {(int)PaymentKind.Payment} THEN Amount WHEN {(int)PaymentKind.Refund} THEN -Amount ELSE 0 END";
}
