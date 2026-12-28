using System.IO;
using System.Runtime.InteropServices;
using SharpDX;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Textures.Dds;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.Viewport.Terrain;

internal sealed class TerrainTexture : IDisposable
{
    public ShaderResourceView View { get; }

    public TerrainTexture(Device device, DdsImage image) : this(device, image.Width, image.Height,
        image.Format switch
        {
            DdsPixelFormat.Bc1 => Format.BC1_UNorm,
            DdsPixelFormat.Bc2 => Format.BC2_UNorm,
            DdsPixelFormat.Bc3 => Format.BC3_UNorm,
            DdsPixelFormat.Rgba8 => Format.R8G8B8A8_UNorm,
            _ => throw new InvalidDataException("Unsupported Terrain texture format.")
        }, image.MipLevels) { }

    private TerrainTexture(Device device, int width, int height, Format format, IReadOnlyList<DdsMipLevel> mips)
    {
        var pins = new GCHandle[mips.Count];
        try
        {
            var boxes = new DataBox[mips.Count];
            for (int index = 0; index < mips.Count; index++)
            {
                pins[index] = GCHandle.Alloc(mips[index].Data, GCHandleType.Pinned);
                boxes[index] = new DataBox(pins[index].AddrOfPinnedObject(), mips[index].RowPitch, mips[index].Data.Length);
            }
            using var texture = new Texture2D(device, new Texture2DDescription
            {
                Width = width, Height = height, ArraySize = 1, MipLevels = mips.Count,
                Format = format, SampleDescription = new SampleDescription(1, 0),
                Usage = ResourceUsage.Immutable, BindFlags = BindFlags.ShaderResource
            }, boxes);
            View = new ShaderResourceView(device, texture);
        }
        finally
        {
            foreach (var pin in pins) if (pin.IsAllocated) pin.Free();
        }
    }

    public static TerrainTexture Bc1(Device device, byte[] data) => new(device, 256, 256, Format.BC1_UNorm,
        new[] { new DdsMipLevel(256, 256, 512, data) });

    public static TerrainTexture Mask(Device device, byte[] data) => data.Length == 32768 ? Bc1(device, data)
        : Rgba(device, 256, 256, data);

    public static TerrainTexture Rgba(Device device, int width, int height, byte[] data) =>
        new(device, width, height, Format.R8G8B8A8_UNorm, new[] { new DdsMipLevel(width, height, width * 4, data) });

    public static TerrainTexture Holes(
        Device device,
        ZoneReborn.World.Terrain.TerrainHoles holes)
    {
        return new TerrainTexture(
            device,
            holes.Width,
            holes.Height,
            Format.R16_UInt,
            new[]
            {
                new DdsMipLevel(
                    holes.Width,
                    holes.Height,
                    holes.Width * sizeof(ushort),
                    holes.Pixels16()
                )
            }
        );
    }

    public static TerrainTexture Elevation(Device device, TerrainSurfaceGrid grid)
    {
        var heights = new float[grid.Positions.Length];
        for (int i = 0; i < heights.Length; i++)
        {
            heights[i] = grid.Positions[i].Y;
        }

        return FloatGrid(device, grid.Side, heights);
    }

    public static TerrainTexture WeightSum(Device device, float[] weights) =>
        FloatGrid(device, 256, weights);

    private static TerrainTexture FloatGrid(Device device, int side, float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        System.Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return new TerrainTexture(device, side, side, Format.R32_Float,
            new[] { new DdsMipLevel(side, side, side * sizeof(float), bytes) });
    }

    public static TerrainTexture Solid(Device device, byte red, byte green, byte blue) => new(device,
        new DdsImage(1, 1, DdsPixelFormat.Rgba8,
            new[] { new DdsMipLevel(1, 1, 4, new[] { red, green, blue, (byte)255 }) }));

    public void Dispose() => View.Dispose();
}
