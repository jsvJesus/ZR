using System.Security.Cryptography;

namespace Network.Security;

/// <summary>Access to the isolated loopback lobby; never an account credential.</summary>
public static class DevelopmentKey
{
    public const string EnvironmentVariable = "ZONE_REBORN_DEV_KEY";

    public static byte[] Read()
    {
        string? encoded = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrEmpty(encoded))
        {
            if (OperatingSystem.IsWindows()) return WindowsDevelopmentKeyStore.ReadOrCreate();
            throw new InvalidOperationException($"Задайте {EnvironmentVariable}: общий случайный ключ разработки из 32 байт в Base64. Автоматическое хранилище доступно только в Windows.");
        }
        if (encoded.Length > 128)
            throw new InvalidOperationException($"{EnvironmentVariable} должен содержать случайный ключ из 32 байт в Base64.");

        byte[] key;
        try { key = Convert.FromBase64String(encoded); }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{EnvironmentVariable} должен содержать случайный ключ из 32 байт в Base64.");
        }
        if (key.Length != 32)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException($"{EnvironmentVariable} после декодирования должен содержать ровно 32 байта. Используйте одинаковый ключ у сервера и клиента либо уберите переменную у обоих для автоматического локального ключа.");
        }
        return key;
    }
}
