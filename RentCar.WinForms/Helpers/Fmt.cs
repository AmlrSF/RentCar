using System.Globalization;

namespace RentCar.WinForms.Helpers;

public static class Fmt
{
    public static string Money(decimal v)
    {
        var text = v % 1 == 0 ? v.ToString("N0", CultureInfo.CurrentCulture) : v.ToString("N2", CultureInfo.CurrentCulture);
        return $"{text} {AppSettings.Current.Currency}";
    }

    /// <summary>12 400 -> 12.4k, 1 250 000 -> 1.3M</summary>
    public static string Compact(decimal v)
    {
        var a = Math.Abs(v);
        if (a >= 1_000_000) return (v / 1_000_000m).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        if (a >= 1_000) return (v / 1_000m).ToString("0.#", CultureInfo.InvariantCulture) + "k";
        return v.ToString("0", CultureInfo.InvariantCulture);
    }

    public static string Date(DateTime? d) => d?.ToString("dd MMM yyyy") ?? "—";

    public static string Greeting()
    {
        var h = DateTime.Now.Hour;
        return h < 12 ? "Good morning" : h < 18 ? "Good afternoon" : "Good evening";
    }
}
