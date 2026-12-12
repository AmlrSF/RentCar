using System.Security.Cryptography;

namespace RentCar.Business.Security;

/// <summary>PBKDF2-SHA256, 100k iterations, random salt. Stored as "salt.hash" (base64).</summary>
public static class PasswordHasher
{
    const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var h = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(h)}";
    }

    public static bool Verify(string password, string stored)
    {
        try
        {
            var parts = stored.Split('.');
            var salt = Convert.FromBase64String(parts[0]);
            var expected = Convert.FromBase64String(parts[1]);
            var h = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(h, expected);
        }
        catch { return false; }
    }

    /// <summary>At least 8 characters with a letter and a digit.</summary>
    public static void EnsureStrong(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 ||
            !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new InvalidInputException("Password must be at least 8 characters and contain letters and numbers.");
    }
}
