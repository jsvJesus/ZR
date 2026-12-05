using System.Diagnostics;
using System.Text.Json;
using ZoneReborn.World.Assets;

namespace Runtime.UI.Scope
{
    internal sealed record ScopeProfile(
        string Texture,
        float ReticleScale,
        float Radius,
        float[] Color,
        float[] Zoom,
        bool BlackEdge)
    {
        public bool UseScreenScope =>
            BlackEdge &&
            Zoom.Any(value => value > 1f);
    }

    internal sealed class ScopeCatalog
    {
        private readonly Dictionary<string, ScopeProfile> _profiles =
            new(StringComparer.Ordinal);

        public ScopeCatalog(AssetPaths assets)
        {
            string path = Path.Combine(
                assets.Root,
                "config",
                "weapon-scopes.json");

            try
            {
                var profiles = JsonSerializer.Deserialize<
                    Dictionary<string, ScopeProfile>>(
                    File.ReadAllText(path),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (profiles == null)
                {
                    return;
                }

                foreach (var pair in profiles)
                {
                    if (IsValid(pair.Value))
                    {
                        _profiles.Add(
                            pair.Key,
                            pair.Value);
                    }
                }
            }
            catch (Exception exception) when (
                exception is IOException or
                UnauthorizedAccessException or
                JsonException)
            {
                Trace.TraceWarning(
                    $"Scope catalog: {exception.Message}");
            }
        }

        public ScopeProfile? Find(string scopeType)
        {
            if (string.IsNullOrWhiteSpace(scopeType))
            {
                return null;
            }

            return _profiles.TryGetValue(
                scopeType,
                out ScopeProfile? profile)
                ? profile
                : null;
        }

        private static bool IsValid(ScopeProfile? profile)
        {
            return profile != null &&
                   !string.IsNullOrWhiteSpace(profile.Texture) &&
                   float.IsFinite(profile.ReticleScale) &&
                   profile.ReticleScale > 0f &&
                   float.IsFinite(profile.Radius) &&
                   profile.Radius > 0f &&
                   profile.Color is { Length: 4 } &&
                   profile.Color.All(float.IsFinite) &&
                   profile.Zoom is { Length: > 0 } &&
                   profile.Zoom.All(value =>
                       float.IsFinite(value) &&
                       value >= 1f);
        }
    }
}
