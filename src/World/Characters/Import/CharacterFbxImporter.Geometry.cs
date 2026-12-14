using System.Numerics;
using Assimp;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Formats;
using ZoneReborn.World.Scene.Import;
using static ZoneReborn.World.Characters.Import.CharacterResourceWriter;

namespace ZoneReborn.World.Characters.Import;

public static partial class CharacterFbxImporter
{
    private static ImportedCharacterMesh[] ConvertMeshes(Assimp.Scene scene, string source, AssetPaths stagingAssets,
        ImportSkeleton skeleton, ModelTextureImporter textures, IProgress<string>? progress, CancellationToken token)
    {
        var result = new List<ImportedCharacterMesh>();
        var skinnedInstances = new HashSet<int>();
        int totalVertices = 0, totalIndices = 0;
        foreach (var instance in skeleton.MeshInstances)
        {
            token.ThrowIfCancellationRequested();
            if ((uint)instance.Mesh >= scene.MeshCount) throw new InvalidDataException("Некорректный индекс меша FBX.");
            var mesh = scene.Meshes[instance.Mesh];
            if (mesh.VertexCount == 0 || mesh.FaceCount == 0) continue;
            progress?.Report($"Перенос геометрии и материалов: {result.Count + 1}/{skeleton.MeshInstances.Count}");
            if (mesh.Faces.Any(face => face.IndexCount != 3))
                throw new InvalidDataException($"Меш '{mesh.Name}' содержит линии или точки. Оставьте только треугольную геометрию.");
            totalVertices = checked(totalVertices + mesh.VertexCount);
            totalIndices = checked(totalIndices + mesh.FaceCount * 3);
            if (totalVertices > 1_000_000 || totalIndices > 6_000_000)
                throw new InvalidDataException("Превышен лимит геометрии вещи с учётом экземпляров.");
            if (mesh.HasBones && !skinnedInstances.Add(instance.Mesh))
                throw new InvalidDataException($"Skinned-меш '{mesh.Name}' используется несколько раз. Сделайте экземпляры независимыми перед экспортом.");
            if ((uint)mesh.MaterialIndex >= scene.MaterialCount) throw new InvalidDataException("Не найден материал FBX.");
            var (material, uvChannel, requiresUv) = ConvertMaterial(scene, scene.Materials[mesh.MaterialIndex], source, stagingAssets, textures);
            if (!mesh.HasTextureCoords(uvChannel) && requiresUv)
                throw new InvalidDataException($"У меша '{mesh.Name}' нет UV-канала {uvChannel}.");
            string[] palette = mesh.HasBones ? skeleton.SkinPalette(mesh) : skeleton.RigidPalette(instance.Node);
            var influences = Enumerable.Range(0, mesh.VertexCount).Select(_ => new Dictionary<int, float>()).ToArray();
            if (mesh.HasBones)
            {
                for (int b = 0; b < mesh.BoneCount; b++)
                foreach (var influence in mesh.Bones[b].VertexWeights)
                {
                    if ((uint)influence.VertexID >= mesh.VertexCount || !float.IsFinite(influence.Weight) || influence.Weight < 0)
                        throw new InvalidDataException($"Некорректные веса Skin в '{mesh.Name}'.");
                    if (influence.Weight > 0)
                        influences[influence.VertexID][b] = influences[influence.VertexID].GetValueOrDefault(b) + influence.Weight;
                }
            }
            var vertices = new SourceVertex[mesh.VertexCount];
            for (int i = 0; i < vertices.Length; i++)
            {
                if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
                Vector3 position = skeleton.Position(mesh.Vertices[i]);
                Vector3 normal = mesh.HasNormals ? mesh.Normals[i] : Vector3.UnitY;
                Vector3 uv = mesh.HasTextureCoords(uvChannel) ? mesh.TextureCoordinateChannels[uvChannel][i] : Vector3.Zero;
                Vector3 uv2 = mesh.HasTextureCoords(1) ? mesh.TextureCoordinateChannels[1][i] : uv;
                if (!Finite(new Vector4(position, 0)) || !Finite(new Vector4(normal, 0))
                    || !Finite(new Vector4(uv, 0)) || !Finite(new Vector4(uv2, 0))
                    || !float.IsFinite(normal.LengthSquared()) || normal.LengthSquared() < 1e-12f)
                    throw new InvalidDataException($"Некорректные координаты, нормали или UV в '{mesh.Name}'.");
                normal = Vector3.Normalize(normal);
                var weights = influences[i].OrderByDescending(pair => pair.Value).ToArray();
                if (mesh.HasBones && weights.Length == 0)
                    throw new InvalidDataException($"У вершины {i} меша '{mesh.Name}' нет весов Skin.");
                if (weights.Length > 3)
                    throw new InvalidDataException($"У вершины {i} меша '{mesh.Name}' больше трёх влияний. Ограничьте Skin тремя костями на вершину.");
                float sum = weights.Sum(pair => pair.Value);
                if (mesh.HasBones && (!float.IsFinite(sum) || sum <= 0))
                    throw new InvalidDataException($"Некорректная сумма весов в '{mesh.Name}'.");
                int a = weights.Length > 0 ? weights[0].Key : 0;
                int b = weights.Length > 1 ? weights[1].Key : a;
                int c = weights.Length > 2 ? weights[2].Key : a;
                var normalized = mesh.HasBones
                    ? new Vector3(weights[0].Value / sum, weights.Length > 1 ? weights[1].Value / sum : 0, weights.Length > 2 ? weights[2].Value / sum : 0)
                    : Vector3.UnitX;
                int byteA = Math.Clamp((int)MathF.Round(normalized.X * 255), 0, 255);
                int byteB = Math.Clamp((int)MathF.Round(normalized.Y * 255), 0, 255 - byteA);
                normalized = new Vector3(byteA, byteB, 255 - byteA - byteB) / 255f;
                vertices[i] = new(position, normal, new(uv.X, uv.Y), a, b, c, normalized) { Uv2 = new(uv2.X, uv2.Y) };
            }
            int[] indices = mesh.Faces.SelectMany(face => face.Indices).ToArray();
            if (indices.Any(index => (uint)index >= vertices.Length)) throw new InvalidDataException("Индекс вершины FBX вне геометрии.");
            result.Add(new(vertices, indices, palette, material));
        }
        if (result.Count == 0) throw new InvalidDataException("В FBX нет треугольных поверхностей вещи.");
        return result.ToArray();
    }

    private static (PackedSection Material, int Uv, bool RequiresUv) ConvertMaterial(Assimp.Scene scene, Material source,
        string model, AssetPaths stagingAssets, ModelTextureImporter textures)
    {
        TextureSlot? diffuse = Slot(TextureType.BaseColor) ?? Slot(TextureType.Diffuse);
        TextureSlot? normal = Slot(TextureType.Normals) ?? Slot(TextureType.NormalCamera);
        int uv = diffuse?.UVIndex ?? normal?.UVIndex ?? 0;
        if (uv < 0 || uv >= 8 || (diffuse is { } d && d.Mapping != TextureMapping.FromUV)
            || (normal is { } n && n.Mapping != TextureMapping.FromUV)
            || (diffuse.HasValue && normal.HasValue && diffuse.Value.UVIndex != normal.Value.UVIndex))
            throw new InvalidDataException($"Материал '{source.Name}' должен использовать один UV-канал для цвета и нормалей.");
        var imported = diffuse.HasValue ? textures.ImportMaterial(scene, model, diffuse.Value.FilePath, normal?.FilePath)
            : (Diffuse: textures.ImportWhite(), XRay: (ZoneReborn.World.Textures.XRayMaterial?)null);
        string diffusePath = imported.Diffuse;
        var color = source.HasColorDiffuse ? source.ColorDiffuse : Vector4.One;
        color.W = source.Opacity;
        if (!Finite(color)) throw new InvalidDataException($"Некорректный цвет материала '{source.Name}'.");
        color = Vector4.Clamp(color, Vector4.Zero, Vector4.One);
        bool transparent = color.W < 0.999f;
        var properties = new List<PackedSection>
        {
            Section("identifier", string.IsNullOrWhiteSpace(source.Name) ? "ImportedMaterial" : source.Name),
            Section("fx", transparent ? "imported/character_alpha.fx" : "imported/character.fx"),
            Property("diffuseMap", "Texture", Relative(diffusePath)),
            Property("diffuseColour", "Vector4", new[] { color.X, color.Y, color.Z, color.W }),
            Property("doubleSided", "Bool", source.IsTwoSided),
            Property("alphaTestEnable", "Bool", !transparent && diffuse.HasValue),
            Property("alphaReference", "Int", 1),
            Property("alphaBlendEnable", "Bool", transparent)
        };
        if (imported.XRay is { } xray)
        {
            AddTexture("xrayBumpMap", xray.BumpPath);
            AddTexture("xrayCorrectionMap", xray.CorrectionPath);
            AddTexture("xrayThm", xray.ThmPath);
            AddTexture("xrayBumpThm", xray.BumpThmPath);
            properties.Add(Property("xrayMaterial", "Vector4", new[] { xray.Material, xray.VirtualHeight, xray.Parallax ? 1f : 0f, 0f }));
        }
        if (normal.HasValue && imported.XRay is not { BumpPath.Length: > 0 }
            && !ModelTextureImporter.IsXRayBumpReference(normal.Value.FilePath))
            properties.Add(Property("normalMap", "Texture", Relative(textures.Import(scene, model, normal.Value.FilePath))));
        return (Section("material", "", properties.ToArray()), uv, diffuse.HasValue || normal.HasValue);

        TextureSlot? Slot(TextureType type) => source.GetMaterialTexture(type, 0, out var slot) ? slot : null;
        string Relative(string path) => Path.GetRelativePath(stagingAssets.Root, path).Replace('\\', '/');
        static PackedSection Property(string name, string type, object value) => Section("property", name, Section(type, value));
        void AddTexture(string name, string path) { if (path.Length > 0) properties.Add(Property(name, "Texture", Relative(path))); }
    }
}
