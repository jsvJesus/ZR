using System.Security.Cryptography;

namespace Network.Security;

/// <summary>Access to the isolated loopback lobby; never an account credential.</summary>
public static class DevelopmentKey
{
    public const string EnvironmentVariable = "ZONE_REBORN_DEV_KEY";

    public static byte[] Read()
    {
        string? encoded = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(encoded) || encoded.Length > 128)
            throw new InvalidOperationException($"Set {EnvironmentVariable} to a Base64-encoded random 32-byte development key in both server and client environments.");

        byte[] key;
        try { key = Convert.FromBase64String(encoded); }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{EnvironmentVariable} must contain a Base64-encoded random 32-byte development key.");
        }
        if (key.Length != 32)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException($"{EnvironmentVariable} must decode to exactly 32 bytes.");
        }
        return key;
    }
}
