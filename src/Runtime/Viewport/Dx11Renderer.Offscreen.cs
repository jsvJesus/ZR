using Runtime.Viewport.Characters;
using SharpDX;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using Vector3 = System.Numerics.Vector3;

namespace Runtime.Viewport;

public sealed partial class Dx11Renderer
{
    private Texture2D? _offscreenOutput;
    private Texture2D? _offscreenReadback;

    public static Dx11Renderer CreateOffscreen() => new(nint.Zero);

    private RenderTargetView CreateOffscreenTarget()
    {
        var description = new Texture2DDescription
        {
            Width = _width,
            Height = _height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.B8G8R8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.RenderTarget,
            CpuAccessFlags = CpuAccessFlags.None,
            OptionFlags = ResourceOptionFlags.None
        };
        _offscreenOutput = new Texture2D(_device, description);
        description.Usage = ResourceUsage.Staging;
        description.BindFlags = BindFlags.None;
        description.CpuAccessFlags = CpuAccessFlags.Read;
        _offscreenReadback = new Texture2D(_device, description);
        return new RenderTargetView(_device, _offscreenOutput);
    }

    public void CopyOffscreenFrame(IntPtr destination, int rowBytes)
    {
        if (_offscreenOutput == null || _offscreenReadback == null)
            throw new InvalidOperationException("Рендерер не настроен для вывода во внешнее изображение.");
        int stride = checked(_width * 4);
        if (destination == IntPtr.Zero || rowBytes < stride)
            throw new ArgumentException("Недостаточный размер строки изображения.");

        _context.CopyResource(_offscreenOutput, _offscreenReadback);
        var mapped = _context.MapSubresource(
            _offscreenReadback, 0, MapMode.Read, SharpDX.Direct3D11.MapFlags.None);
        try
        {
            for (int row = 0; row < _height; row++)
                Utilities.CopyMemory(
                    IntPtr.Add(destination, row * rowBytes),
                    IntPtr.Add(mapped.DataPointer, row * mapped.RowPitch),
                    stride);
        }
        finally
        {
            _context.UnmapSubresource(_offscreenReadback, 0);
        }
    }

    public void SetIdleCharacter(AssetPaths assets, CharacterAsset asset, Vector3 position, float yaw)
    {
        var character = new CharacterRenderer(_device, _context, assets, asset);
        try { character.UpdateNpcPose(position, yaw, 0); }
        catch { character.Dispose(); throw; }
        ClearCharacter();
        _character = character;
    }

    public (float MinY, float MaxY, float Radius) GetIdleCharacterBounds() =>
        _character?.GetInventoryPreviewBounds() ?? (0f, 1.8f, 0.4f);

    public void UpdateIdleCharacter(Vector3 position, float yaw, double animationTime) =>
        _character?.UpdateNpcPose(position, yaw, animationTime);

    private void DisposeOffscreenTargets()
    {
        _offscreenReadback?.Dispose();
        _offscreenReadback = null;
        _offscreenOutput?.Dispose();
        _offscreenOutput = null;
    }
}
