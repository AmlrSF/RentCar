namespace RentCar.Business.Helpers;

public static class Pricing
{
    /// <summary>Rental days = nights between pickup and return, minimum 1.</summary>
    public static int Days(DateTime start, DateTime end) => Math.Max(1, (end.Date - start.Date).Days);

    public static int LateDays(DateTime plannedEnd, DateTime actualReturn) =>
        Math.Max(0, (actualReturn.Date - plannedEnd.Date).Days);

    public static decimal LateFee(decimal dailyRate, int lateDays) =>
        Math.Round(dailyRate * lateDays * AppSettings.Current.LateFeeMultiplier, 2);
}
