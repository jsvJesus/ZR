using System.Numerics;
using System.Text;
using ZoneReborn.World.Characters.Formats;

namespace ZoneReborn.World.Characters.Import;

internal sealed record ImportedCharacterMesh(SourceVertex[] Vertices, int[] Indices, string[] Palette,
    PackedSection Material);

/// <summary>Writes the subset of BigWorld resources consumed by both character and world-model readers.</summary>
internal static class CharacterResourceWriter
{
    internal static PackedSection Section(string name, object value, params PackedSection[] children) => new(name, value, children);

    public static void Write(string directory, string resource, SkeletonNode[] nodes, ImportedCharacterMesh[] meshes,
        CancellationToken token)
    {
        var visual = new List<PackedSection>();
        var children = Enumerable.Range(0, nodes.Length).ToLookup(index => nodes[index].Parent);
        foreach (int root in children[-1]) visual.Add(Node(root));
        var minimum = new Vector3(float.PositiveInfinity);
        var maximum = new Vector3(float.NegativeInfinity);
        var globals = new Matrix4x4[nodes.Length];
        var indices = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < nodes.Length; i++)
        {
            globals[i] = nodes[i].Parent < 0 ? nodes[i].Local : nodes[i].Local * globals[nodes[i].Parent];
            indices.Add(nodes[i].Name, i);
        }
        var streams = new List<(string Name, byte[] Data)>();
        for (int i = 0; i < meshes.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var mesh = meshes[i];
            string prefix = $"mesh{i}";
            streams.Add((prefix + ".vertices", Vertices(mesh, token)));
            streams.Add((prefix + ".indices", Indices(mesh, token)));
            streams.Add((prefix + ".uv2", Bytes(writer =>
            {
                foreach (var vertex in mesh.Vertices) { writer.Write(vertex.Uv2.X); writer.Write(vertex.Uv2.Y); }
            })));
            foreach (var vertex in mesh.Vertices)
            {
                var position = Vector3.Transform(vertex.Position, globals[indices[mesh.Palette[vertex.Bone0]]]) * vertex.Weights.X
                    + Vector3.Transform(vertex.Position, globals[indices[mesh.Palette[vertex.Bone1]]]) * vertex.Weights.Y
                    + Vector3.Transform(vertex.Position, globals[indices[mesh.Palette[vertex.Bone2]]]) * vertex.Weights.Z;
                minimum = Vector3.Min(minimum, position);
                maximum = Vector3.Max(maximum, position);
            }
            visual.Add(Section("renderSet", "",
                [Section("treatAsWorldSpaceObject", true),
                 .. mesh.Palette.Select(name => Section("node", name)),
                 Section("geometry", "", Section("vertices", prefix + ".vertices"),
                     Section("primitive", prefix + ".indices"), Section("stream", prefix + ".uv2"),
                     Section("primitiveGroup", 0, mesh.Material))]));
        }
        visual.Add(Section("boundingBox", "", Section("min", new[] { minimum.X, minimum.Y, minimum.Z }),
            Section("max", new[] { maximum.X, maximum.Y, maximum.Z })));
        string basename = Path.GetFileName(resource);
        File.WriteAllBytes(Path.Combine(directory, basename + ".primitives"), Primitives(streams));
        File.WriteAllBytes(Path.Combine(directory, basename + ".visual"), Pack(Section("", "", visual.ToArray())));
        File.WriteAllBytes(Path.Combine(directory, basename + ".model"), Pack(Section("", "", Section("nodefullVisual", resource))));

        PackedSection Node(int index)
        {
            token.ThrowIfCancellationRequested();
            var node = nodes[index];
            var m = node.Local;
            return Section("node", "", [Section("identifier", node.Name),
                Section("transform", new[] { m.M11, m.M12, m.M13, m.M21, m.M22, m.M23, m.M31, m.M32, m.M33, m.M41, m.M42, m.M43 }),
                .. children[index].Select(Node)]);
        }
    }

    private static byte[] Pack(PackedSection root)
    {
        var names = new Dictionary<string, ushort>(StringComparer.Ordinal);
        Collect(root);
        return Bytes(writer =>
        {
            writer.Write(0x62a14e45u);
            writer.Write((byte)0);
            foreach (string name in names.Keys) { writer.Write(Encoding.UTF8.GetBytes(name)); writer.Write((byte)0); }
            writer.Write((byte)0);
            writer.Write(Encode(root).Data);
        });

        void Collect(PackedSection section)
        {
            foreach (var child in section.Children)
            {
                if (!names.ContainsKey(child.Name)) names.Add(child.Name, checked((ushort)names.Count));
                Collect(child);
            }
        }

        (byte[] Data, uint Type) Encode(PackedSection section)
        {
            var (value, type) = Value(section.Value);
            if (section.Children.Length == 0) return (value, type);
            var encoded = section.Children.Select(Encode).ToArray();
            return (Bytes(writer =>
            {
                writer.Write(checked((ushort)section.Children.Length));
                writer.Write(Descriptor(value.Length, type));
                int offset = value.Length;
                for (int i = 0; i < encoded.Length; i++)
                {
                    offset = checked(offset + encoded[i].Data.Length);
                    writer.Write(names[section.Children[i].Name]);
                    writer.Write(Descriptor(offset, encoded[i].Type));
                }
                writer.Write(value);
                foreach (var child in encoded) writer.Write(child.Data);
            }), 0);
        }

        static uint Descriptor(int offset, uint type) => offset < 0x10000000
            ? (uint)offset | (type << 28) : throw new InvalidDataException("Метаданные модели слишком велики.");
        static (byte[], uint) Value(object value) => value switch
        {
            string text => (Encoding.UTF8.GetBytes(text), 1),
            int number => (Bytes(writer => writer.Write(number)), 2),
            float[] numbers => (Bytes(writer => { foreach (float number in numbers) writer.Write(number); }), 3),
            bool flag => (flag ? new byte[] { 1 } : [], 4),
            _ => throw new InvalidDataException("Неподдерживаемое значение метаданных модели.")
        };
    }

    private static byte[] Vertices(ImportedCharacterMesh mesh, CancellationToken token)
    {
        var vertices = mesh.Vertices;
        var tangents = new Vector3[vertices.Length];
        var binormals = new Vector3[vertices.Length];
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
            int a = mesh.Indices[i], b = mesh.Indices[i + 1], c = mesh.Indices[i + 2];
            var edge1 = vertices[b].Position - vertices[a].Position;
            var edge2 = vertices[c].Position - vertices[a].Position;
            var uv1 = vertices[b].Uv - vertices[a].Uv;
            var uv2 = vertices[c].Uv - vertices[a].Uv;
            float determinant = uv1.X * uv2.Y - uv1.Y * uv2.X;
            if (!float.IsFinite(determinant) || Math.Abs(determinant) < 1e-12f) continue;
            var tangent = (edge1 * uv2.Y - edge2 * uv1.Y) / determinant;
            var binormal = (edge2 * uv1.X - edge1 * uv2.X) / determinant;
            tangents[a] += tangent; tangents[b] += tangent; tangents[c] += tangent;
            binormals[a] += binormal; binormals[b] += binormal; binormals[c] += binormal;
        }
        return Bytes(writer =>
        {
            Header(writer, "xyznuviiiwwtb");
            writer.Write(vertices.Length);
            for (int i = 0; i < vertices.Length; i++)
            {
                if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
                var v = vertices[i];
                writer.Write(v.Position.X); writer.Write(v.Position.Y); writer.Write(v.Position.Z);
                writer.Write(Normal(v.Normal));
                writer.Write(v.Uv.X); writer.Write(v.Uv.Y);
                writer.Write(checked((byte)(v.Bone0 * 3))); writer.Write(checked((byte)(v.Bone1 * 3))); writer.Write(checked((byte)(v.Bone2 * 3)));
                int a = Math.Clamp((int)MathF.Round(v.Weights.X * 255), 0, 255);
                int b = Math.Clamp((int)MathF.Round(v.Weights.Y * 255), 0, 255 - a);
                writer.Write((byte)a); writer.Write((byte)b);
                var tangent = tangents[i] - v.Normal * Vector3.Dot(v.Normal, tangents[i]);
                float length = tangent.LengthSquared();
                tangent = float.IsFinite(length) && length > 1e-12f ? Vector3.Normalize(tangent)
                    : Vector3.Normalize(Vector3.Cross(Math.Abs(v.Normal.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitX, v.Normal));
                var binormal = Vector3.Cross(v.Normal, tangent);
                if (Vector3.Dot(binormal, binormals[i]) < 0) binormal = -binormal;
                writer.Write(Normal(tangent)); writer.Write(Normal(binormal));
            }
        });
    }

    private static byte[] Indices(ImportedCharacterMesh mesh, CancellationToken token) => Bytes(writer =>
    {
        Header(writer, "list32");
        writer.Write(mesh.Indices.Length); writer.Write(1);
        for (int i = 0; i < mesh.Indices.Length; i++)
        {
            if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
            writer.Write(mesh.Indices[i]);
        }
        writer.Write(0); writer.Write(mesh.Indices.Length / 3); writer.Write(0); writer.Write(mesh.Vertices.Length);
    });

    private static uint Normal(Vector3 value)
    {
        uint x = (uint)(int)MathF.Round(Math.Clamp(value.X, -1, 1) * 1023) & 0x7ff;
        uint y = (uint)(int)MathF.Round(Math.Clamp(value.Y, -1, 1) * 1023) & 0x7ff;
        uint z = (uint)(int)MathF.Round(Math.Clamp(value.Z, -1, 1) * 511) & 0x3ff;
        return x | (y << 11) | (z << 22);
    }

    private static void Header(BinaryWriter writer, string format)
    {
        byte[] bytes = new byte[64];
        Encoding.ASCII.GetBytes(format).CopyTo(bytes, 0);
        writer.Write(bytes);
    }

    private static byte[] Primitives(List<(string Name, byte[] Data)> sections) => Bytes(writer =>
    {
        writer.Write(0x42a14e65u);
        foreach (var section in sections) { writer.Write(section.Data); Align(writer); }
        long directory = writer.BaseStream.Position;
        foreach (var section in sections)
        {
            writer.Write(section.Data.Length); writer.Write(new byte[16]);
            byte[] name = Encoding.UTF8.GetBytes(section.Name);
            writer.Write(name.Length); writer.Write(name); Align(writer);
        }
        writer.Write(checked((int)(writer.BaseStream.Position - directory)));
    });

    private static void Align(BinaryWriter writer)
    {
        while ((writer.BaseStream.Position & 3) != 0) writer.Write((byte)0);
    }

    private static byte[] Bytes(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        write(writer);
        writer.Flush();
        return stream.ToArray();
    }
}
