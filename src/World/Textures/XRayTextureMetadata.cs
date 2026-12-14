using System.Buffers.Binary;
using System.Text;

namespace ZoneReborn.World.Textures;

/// <summary>STextureParams::Load, xrRender/ETextureParams.{h,cpp} (X-Ray/Anomaly).</summary>
internal sealed record XRayTextureMetadata
{
    public string BumpName { get; private init; } = "";
    public uint? BumpMode { get; private init; }
    public float VirtualHeight { get; private init; } = 0.05f;
    public float Material { get; private init; } = 1;
    public uint Flags { get; private init; }

    public static XRayTextureMetadata Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 4 * 1024 * 1024) throw new InvalidDataException("THM exceeds the size limit.");
        using var reader = new BinaryReader(stream);
        var result = new XRayTextureMetadata();
        bool texture = false;
        while (stream.Position < stream.Length)
        {
            if (stream.Length - stream.Position < 8) throw new InvalidDataException("Truncated THM chunk header.");
            uint id = reader.ReadUInt32(), size = reader.ReadUInt32();
            if (size > stream.Length - stream.Position) throw new InvalidDataException("Truncated THM chunk.");
            long end = stream.Position + size;
            uint kind = id & 0x7fffffff;
            if (kind is 0x0812 or 0x0816 or 0x0817)
            {
                if ((id & 0x80000000) != 0) throw new InvalidDataException("Compressed THM parameters are unsupported.");
                byte[] data = reader.ReadBytes(checked((int)size));
                if (kind == 0x0812)
                {
                    if (data.Length < 32) throw new InvalidDataException("Truncated THM texture parameters.");
                    result = result with { Flags = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4)) };
                    texture = true;
                }
                else if (kind == 0x0816)
                {
                    if (data.Length < 8) throw new InvalidDataException("Truncated THM material.");
                    uint material = BinaryPrimitives.ReadUInt32LittleEndian(data);
                    float weight = Finite(BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(4)));
                    result = result with { Material = Math.Clamp(material + (material < 4 ? weight : 0), 0, 4) };
                }
                else
                {
                    if (data.Length < 9) throw new InvalidDataException("Truncated THM bump parameters.");
                    int zero = Array.IndexOf(data, (byte)0, 8);
                    if (zero < 0) throw new InvalidDataException("Unterminated THM bump name.");
                    result = result with
                    {
                        VirtualHeight = Math.Clamp(Finite(BinaryPrimitives.ReadSingleLittleEndian(data)), 0, 0.1f),
                        BumpMode = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(4)),
                        BumpName = Encoding.UTF8.GetString(data, 8, zero - 8)
                    };
                }
            }
            stream.Position = end; // Skip thumbnail and all unrelated/unknown chunks.
        }
        if (!texture) throw new InvalidDataException("THM has no texture parameters.");
        return result;
    }

    private static float Finite(float value) => float.IsFinite(value) ? value
        : throw new InvalidDataException("Non-finite THM parameter.");
}
