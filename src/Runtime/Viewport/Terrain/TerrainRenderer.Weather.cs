using System.Numerics;
using ZoneReborn.World.Terrain.Models;

namespace Runtime.Viewport.Terrain;

internal readonly record struct SurfaceWeather(Vector4 Surface, Vector4 Pattern, Vector4 Options);

internal sealed partial class TerrainRenderer
{
    internal SurfaceWeather RoadWeather(TerrainSurfaceType type)
    {
        var layer = _level.Layers.FirstOrDefault(item => !item.IsArchived && item.Settings.SurfaceType == type)
            ?? _level.Layers[0];
        return WeatherFor(layer, type);
    }

    private SurfaceWeather WeatherFor(TerrainLayer layer, TerrainSurfaceType type)
    {
        var weather = layer.Settings.Weather;
        float moisture = _level.TerrainDocument?.MaterialWetness(layer.Index) ?? 0f;
        return new SurfaceWeather(
            new Vector4(weather.WetnessEnabled ? moisture : 0f, weather.Darkening,
                weather.WetRoughness, weather.WetSpecular),
            new Vector4(weather.Patchiness, weather.PatchScaleMeters,
                weather.PuddlesEnabled ? weather.PuddleStrength : 0f, moisture),
            new Vector4(weather.ReactToRain ? 1f : 0f, weather.ReflectionsEnabled ? 1f : 0f,
                type == TerrainSurfaceType.Asphalt ? 1f : 0f, 0f));
    }

    public void UpdateWeatherWetness(
        float rainIntensity,
        float deltaSeconds)
    {
        _level.TerrainDocument?.AdvanceWeatherWetness(
            rainIntensity,
            deltaSeconds);
    }
}
