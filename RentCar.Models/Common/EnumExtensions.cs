using System.Text.RegularExpressions;

namespace RentCar.Models.Common;

public static class EnumExtensions
{
    /// <summary>"OilChange" -> "Oil Change", "BankTransfer" -> "Bank Transfer".</summary>
    public static string ToText(this Enum value) =>
        Regex.Replace(value.ToString(), "(?<=[a-z])(?=[A-Z])", " ");
}
