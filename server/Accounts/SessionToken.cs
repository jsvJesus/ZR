using System.Security.Cryptography;

namespace Server.Accounts;

internal static class SessionToken
{
    private const int TokenSize = 32;

    public static string Create()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(TokenSize);

        try
        {
            return Convert.ToHexString(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public static byte[] Hash(string token)
    {
        if (!TryHash(token, out byte[] hash))
        {
            throw new ArgumentException(
                "Invalid session token.",
                nameof(token));
        }

        return hash;
    }

    public static bool TryHash(
        string? token,
        out byte[] hash)
    {
        hash = [];

        if (token is null || token.Length != TokenSize * 2)
        {
            return false;
        }

        byte[] bytes;

        try
        {
            bytes = Convert.FromHexString(token);
        }
        catch (FormatException)
        {
            return false;
        }

        try
        {
            if (bytes.Length != TokenSize)
            {
                return false;
            }

            hash = SHA256.HashData(bytes);

            return true;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }
}
