using System.Diagnostics;
using System.Numerics;
using Runtime.Viewport;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;

namespace Runtime.UI.MainMenu;

public sealed class MainMenuSceneRenderer : IDisposable
{
    private const float FieldOfView = 1.05f;

    private readonly MainMenuScene _scene;
    private readonly Dx11Renderer _renderer;
    private readonly AssetPaths _assets;

    private readonly FreeCamera _camera = new();

    private readonly Stopwatch _animation =
        Stopwatch.StartNew();

    private (float MinY, float MaxY, float Radius) _bounds =
        (0, 1.8f, 0.4f);

    private bool _hasCharacter;
    private bool _faceFocus;
    private bool _disposed;

    private int _width;
    private int _height;

    public MainMenuSceneRenderer(
        AssetPaths assets,
        MainMenuScene scene,
        CharacterAsset? character)
    {
        _assets = assets;
        _scene = scene;

        _renderer = Dx11Renderer.CreateOffscreen();

        try
        {
            _renderer.SetLevel(
                scene.Level,
                assets);

            _renderer.SetEnvironment(
                scene.Environment);

            SetCharacter(character);
        }
        catch
        {
            _renderer.Dispose();

            throw;
        }
    }

    public void SetFaceFocus(bool enabled)
    {
        if (_faceFocus == enabled)
        {
            return;
        }

        _faceFocus = enabled;

        _width = 0;
        _height = 0;
    }

    public void SetCharacter(
        CharacterAsset? character)
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);

        if (character is null)
        {
            _renderer.ClearCharacter();

            _hasCharacter = false;
        }
        else
        {
            _renderer.SetIdleCharacter(
                _assets,
                character,
                _scene.PlayerPosition,
                _scene.PlayerYaw);

            _bounds =
                _renderer.GetIdleCharacterBounds();

            _hasCharacter = true;
        }

        _width = 0;
        _height = 0;
    }

    public void Render(
        int width,
        int height,
        IntPtr destination,
        int rowBytes)
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);

        if (width < 1 || height < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(width));
        }

        if (_width != width ||
            _height != height)
        {
            FrameCharacter(width, height);

            _width = width;
            _height = height;
        }

        _renderer.UpdateIdleCharacter(
            _scene.PlayerPosition,
            _scene.PlayerYaw,
            _animation.Elapsed.TotalSeconds);

        _renderer.Render(
            _camera,
            width,
            height,
            showGrid: false);

        _renderer.CopyOffscreenFrame(
            destination,
            rowBytes);
    }

    private void FrameCharacter(
        int width,
        int height)
    {
        var authored =
            _scene.Level.Manifest.Camera;

        _camera.Restore(
            new(
                authored.X,
                authored.Y,
                authored.Z,
                authored.Yaw,
                authored.Pitch,
                authored.Speed));

        if (!_hasCharacter)
        {
            return;
        }

        bool compact = width <= 1100;

        float rem = MathF.Min(
            width * (
                compact
                    ? 0.0125f
                    : 0.01f),

            height * (
                compact
                    ? 0.02222222f
                    : 0.01777778f));

        float top = 3.8f * rem;
        float bottom = 4.7f * rem;

        float available = MathF.Max(
            0.25f,
            (height - top - bottom) / height);

        float tangent =
            MathF.Tan(FieldOfView * 0.5f);

        float bodyHeight = MathF.Max(
            0.5f,
            _bounds.MaxY - _bounds.MinY);

        float distance;
        float centerHeight;

        if (_faceFocus)
        {
            centerHeight =
                _bounds.MaxY - bodyHeight * 0.09f;

            distance = MathF.Max(
                0.58f,
                bodyHeight * 0.32f);
        }
        else
        {
            centerHeight =
                (_bounds.MinY + _bounds.MaxY) * 0.5f;

            distance = MathF.Max(
                1.75f,
                bodyHeight /
                (2f * tangent * available * 0.86f));

            distance = MathF.Max(
                distance,
                _bounds.Radius /
                (tangent * (width / (float)height) * 0.6f));
        }

        Vector3 center =
            _scene.PlayerPosition +
            Vector3.UnitY * centerHeight;

        float centerNdc =
            (bottom - top) / height;

        Vector3 position =
            center -
            _camera.LookDirection * distance -
            _camera.UpDirection *
            (centerNdc * distance * tangent);

        _camera.Restore(
            new(
                position.X,
                position.Y,
                position.Z,
                authored.Yaw,
                authored.Pitch,
                authored.Speed));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _renderer.Dispose();
    }
}
