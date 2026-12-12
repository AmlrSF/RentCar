using System.Text.RegularExpressions;

namespace RentCar.Business.Helpers;

/// <summary>Input validation helpers. All throw <see cref="InvalidInputException"/>.</summary>
public static class Guard
{
    static readonly Regex EmailRx = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled);

    public static string Required(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidInputException($"{field} is required.");
        return value.Trim();
    }

    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static string Email(string? value)
    {
        var e = Required(value, "Email").ToLowerInvariant();
        if (!EmailRx.IsMatch(e)) throw new InvalidInputException("Please enter a valid email address.");
        return e;
    }

    public static string? OptionalEmail(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : Email(value);

    public static string? Phone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        var digits = v.Count(char.IsDigit);
        if (digits < 8 || v.Any(ch => !(char.IsDigit(ch) || ch is '+' or ' ' or '-' or '(' or ')')))
            throw new InvalidInputException("Phone number is not valid.");
        return v;
    }

    public static void Positive(decimal value, string field)
    {
        if (value <= 0) throw new InvalidInputException($"{field} must be greater than zero.");
    }

    public static void Range(int value, int min, int max, string field)
    {
        if (value < min || value > max) throw new InvalidInputException($"{field} must be between {min} and {max}.");
    }
}
