using System.Text.Json;

namespace Network.Client;

public sealed class NetworkClientSettings
{
    public int Port { get; init; } = 27015;
    public string PublicDataRoot { get; init; } = "public-data";
    public bool IsolatedDevelopment { get; init; }

    public static NetworkClientSettings Load()
    {
        string path = ZoneReborn.Bootstrap.ApplicationLayout.ConfigurationFile("network-client.json");
        NetworkClientSettings settings = JsonSerializer.Deserialize<NetworkClientSettings>(File.ReadAllBytes(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
            ?? throw new InvalidDataException("Network client configuration is empty.");
        if (!settings.IsolatedDevelopment || settings.Port is < 1 or > 65535 || string.IsNullOrWhiteSpace(settings.PublicDataRoot))
            throw new InvalidDataException("Configure an explicitly isolated development session and a valid port/public catalog in network-client.json.");
        return settings;
    }

    public string ResolvePublicDataRoot() => Path.GetFullPath(PublicDataRoot, ZoneReborn.Bootstrap.ApplicationLayout.Root);
}
