using Assimp;
using Assimp.Configs;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene.Import;

namespace ZoneReborn.World.Characters.Import;

public sealed record CharacterFbxTextureReport(string Material, string Details, bool CanImport);

public static partial class CharacterFbxImporter
{
    /// <summary>Read-only discovery using exactly the resolver used during import.</summary>
    public static CharacterFbxTextureReport[] InspectTextures(AssetPaths assets, string source,
        CharacterFbxImportOptions options, CancellationToken token = default)
    {
        source = Path.GetFullPath(source);
        using var context = new AssimpContext();
        ConfigureContext(context);
        var scene = context.ImportFile(source, PostProcessSteps.Triangulate);
        if (scene?.RootNode == null || !scene.HasMeshes) throw new InvalidDataException("В FBX нет геометрии вещи.");
        var roots = new List<string> { Path.GetDirectoryName(source)!, assets.ImportModels };
        if (!string.IsNullOrWhiteSpace(options.TextureFolder)) roots.Add(options.TextureFolder);
        var importer = new ModelTextureImporter(assets, roots, token);
        var reports = new List<CharacterFbxTextureReport>();
        foreach (int index in scene.Meshes.Select(mesh => mesh.MaterialIndex).Distinct())
        {
            token.ThrowIfCancellationRequested();
            if ((uint)index >= scene.MaterialCount) throw new InvalidDataException("Не найден материал FBX.");
            var material = scene.Materials[index];
            TextureSlot? diffuse = Slot(TextureType.BaseColor) ?? Slot(TextureType.Diffuse);
            TextureSlot? normal = Slot(TextureType.Normals) ?? Slot(TextureType.NormalCamera);
            var lines = new List<string>();
            bool valid = true;
            if (diffuse.HasValue)
            {
                var set = importer.InspectMaterial(scene, source, diffuse.Value.FilePath, normal?.FilePath);
                lines.Add($"FBX Diffuse: {set.Reference}");
                lines.Add($"Diffuse: {(set.Embedded ? "встроена в FBX" : set.Diffuse ?? "НЕ НАЙДЕНА")}");
                lines.Add($"THM: {set.Thm ?? "отсутствует (необязательно)"}");
                lines.Add($"Bump: {set.Bump ?? "отсутствует (необязательно)"}");
                lines.Add($"Bump#: {set.Correction ?? "отсутствует (необязательно)"}");
                lines.Add($"Bump THM: {set.BumpThm ?? "отсутствует (необязательно)"}");
                lines.AddRange(set.Messages);
                if (set.Error != null) { valid = false; lines.Add(set.Error); }
            }
            else lines.Add("Diffuse не назначена: цвет материала FBX.");
            if (normal.HasValue && !ModelTextureImporter.IsXRayBumpReference(normal.Value.FilePath)
                && (diffuse == null || importer.InspectMaterial(scene, source, diffuse.Value.FilePath, normal?.FilePath) is { Bump: null }
                    or { Metadata.BumpMode: 0 or 1 }))
            {
                var set = importer.InspectMaterial(scene, source, normal.Value.FilePath);
                lines.Add($"Normal: {(set.Embedded ? "встроена в FBX" : set.Diffuse ?? "НЕ НАЙДЕНА")}");
                if (set.Error != null) { valid = false; lines.Add(set.Error); }
            }
            reports.Add(new(material.Name, string.Join("\n", lines), valid));
            TextureSlot? Slot(TextureType type) => material.GetMaterialTexture(type, 0, out var slot) ? slot : null;
        }
        return reports.ToArray();
    }

    private static void ConfigureContext(AssimpContext context)
    {
        context.SetConfig(new FBXPreservePivotsConfig(false));
        context.SetConfig(new FBXImportAnimationsConfig(false));
        context.SetConfig(new FBXImportCamerasConfig(false));
        context.SetConfig(new FBXImportLightsConfig(false));
    }
}
