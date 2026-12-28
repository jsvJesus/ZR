using System.Text.Json;

namespace Runtime.Viewport;

internal sealed record GraphicsSettings
{
    private static readonly string PathName = Path.Combine(
        System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
        "ZoneReborn", "graphics.json");

    public int WindowWidth { get; init; }
    public bool Fullscreen { get; init; }
    public int ShadowSize { get; init; } = 2048;
    public int ShadowDistance { get; init; } = 35;
    public int GrassDistance { get; init; } = 40;
    public int AmbientOcclusion { get; init; } = 2;
    public int Reflections { get; init; } = 1;
    public bool Taa { get; init; } = true;
    public bool Bloom { get; init; } = true;
    public bool VSync { get; init; } = true;
    public int FrameLimit { get; init; } = 60;

    internal static GraphicsSettings[] Presets { get; } =
    [
        new() { ShadowSize = 0, GrassDistance = 20, AmbientOcclusion = 0, Reflections = 0, Bloom = false },
        new() { ShadowSize = 1024, ShadowDistance = 30, GrassDistance = 30, AmbientOcclusion = 1, Reflections = 0 },
        new(),
        new() { ShadowDistance = 60, GrassDistance = 70, AmbientOcclusion = 3, Reflections = 2 }
    ];

    internal static GraphicsSettings Load()
    {
        try
        {
            if (File.Exists(PathName) &&
                JsonSerializer.Deserialize<GraphicsSettings>(File.ReadAllText(PathName)) is { } settings &&
                settings.WindowWidth is 0 or 1280 or 1600 or 1920 or 2560 &&
                settings.ShadowSize is 0 or 1024 or 2048 &&
                settings.ShadowDistance is 10 or 20 or 30 or 35 or 40 or 50 or 60 or 70 or 80 or 90 or 100 &&
                settings.GrassDistance is 0 or 10 or 20 or 30 or 35 or 40 or 50 or 60 or 70 or 80 or 90 or 100 &&
                settings.AmbientOcclusion is >= 0 and <= 3 &&
                settings.Reflections is >= 0 and <= 2 &&
                settings.FrameLimit is 0 or 30 or 60 or 90 or 120 or 144)
            {
                return settings;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Trace.TraceWarning(ex.Message);
        }

        return new GraphicsSettings();
    }

    internal void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        string temporary = PathName + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, PathName, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
