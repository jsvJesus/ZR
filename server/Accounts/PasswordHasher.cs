using System.Globalization;
using System.Security.Cryptography;

namespace Server.Accounts;

internal static class PasswordHasher
{
    private const string Algorithm = "pbkdf2-sha256";

    private const int Iterations = 600_000;
    private const int SaltSize = 32;
    private const int HashSize = 32;

    public static string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        byte[] salt = RandomNumberGenerator.GetBytes(
            SaltSize);

        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        try
        {
            return string.Join(
                "$",
                Algorithm,
                Iterations.ToString(
                    CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt),
                Convert.ToBase64String(hash));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    public static bool VerifyPassword(
        string password,
        string storedHash)
    {
        if (string.IsNullOrEmpty(password) ||
            string.IsNullOrWhiteSpace(storedHash) ||
            storedHash.Length > 512)
        {
            return false;
        }

        string[] parts = storedHash.Split('$');

        if (parts.Length != 4 ||
            !string.Equals(
                parts[0],
                Algorithm,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(
                parts[1],
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int iterations) ||
            iterations != Iterations)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;

        try
        {
            salt = Convert.FromBase64String(parts[2]);

            expectedHash = Convert.FromBase64String(
                parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length != SaltSize ||
            expectedHash.Length != HashSize)
        {
            return false;
        }

        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        try
        {
            return CryptographicOperations.FixedTimeEquals(
                expectedHash,
                actualHash);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(actualHash);
        }
    }
}
