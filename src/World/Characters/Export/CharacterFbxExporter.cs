using ZoneReborn.World.Assets;

namespace ZoneReborn.World.Characters.Export;

public sealed record CharacterFbxExportOptions(bool IncludeSkeleton = true, bool IncludeWeights = true, bool CopyTextures = true);
public sealed record CharacterFbxExportResult(string FilePath, int Meshes, int Bones, int Vertices, int Triangles)
{
    public string[] Warnings { get; init; } = [];
}
internal sealed record FbxTexture(string AbsolutePath, string RelativePath);

/// <summary>Exports a reference-pose FBX 2012 scene without modifying game resources.</summary>
public static class CharacterFbxExporter
{
    public static CharacterFbxExportResult Export(AssetPaths assets, CharacterAsset asset, string outputPath,
        CharacterFbxExportOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        if (options.IncludeWeights && !options.IncludeSkeleton)
            throw new ArgumentException("Экспорт весов требует включённого скелета.", nameof(options));
        string destination = Path.GetFullPath(outputPath);
        if (!Path.GetExtension(destination).Equals(".fbx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Укажите файл с расширением .fbx.", nameof(outputPath));
        EnsureOutsidePacks(assets, destination);
        var scene = CharacterFbxScene.Prepare(asset, options.IncludeSkeleton, cancellationToken);
        string directory = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, $".fbx-{Guid.NewGuid():N}.tmp");
        string textureFolderName = $"fbx_textures_{Guid.NewGuid():N}";
        string textureFolder = Path.Combine(directory, textureFolderName);
        var createdTextures = new List<string>();
        bool createdFolder = false, createdTemporary = false, published = false;
        try
        {
            var textures = new Dictionary<string, FbxTexture>(StringComparer.OrdinalIgnoreCase);
            foreach (string source in scene.Meshes.Select(mesh => mesh.Source.DiffusePath).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(source)) continue;
                if (!File.Exists(source)) throw new FileNotFoundException("Не найдена текстура модели.", source);
                if (options.CopyTextures)
                {
                    if (!createdFolder)
                    {
                        if (Directory.Exists(textureFolder)) throw new IOException("Папка текстур уже существует.");
                        Directory.CreateDirectory(textureFolder);
                        createdFolder = true;
                    }
                    string name = $"texture_{textures.Count + 1:D3}" + Path.GetExtension(source);
                    string target = Path.Combine(textureFolder, name);
                    // CreateNew prevents overwriting another file even if the destination changes during export.
                    using (var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        createdTextures.Add(target);
                        using var input = File.OpenRead(source);
                        var buffer = new byte[128 * 1024];
                        int count;
                        while ((count = input.Read(buffer)) > 0)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            output.Write(buffer, 0, count);
                        }
                    }
                    textures.Add(source, new(target, textureFolderName + "/" + name));
                }
                else textures.Add(source, new(Path.GetFullPath(source), Path.GetRelativePath(directory, source).Replace('\\', '/')));
            }
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                createdTemporary = true;
                using var writer = new Fbx7200Writer(stream, cancellationToken);
                new CharacterFbxDocument(scene, options, textures, writer, cancellationToken).Write();
                stream.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: true);
            published = true;
            return new(destination, scene.Meshes.Length, options.IncludeSkeleton ? scene.Bones.Length : 0,
                scene.Meshes.Sum(mesh => mesh.Positions.Length), scene.Meshes.Sum(mesh => mesh.Indices.Length / 3)) { Warnings = scene.Warnings };
        }
        finally
        {
            if (createdTemporary) TryDeleteFile(temporary);
            if (!published)
            {
                foreach (string path in createdTextures) TryDeleteFile(path);
                if (createdFolder)
                {
                    try { Directory.Delete(textureFolder, recursive: false); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }

    private static void EnsureOutsidePacks(AssetPaths assets, string destination)
    {
        string relative = Path.GetRelativePath(assets.Root, destination);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new IOException("Сохраните FBX за пределами packs, чтобы сохранить исходные игровые ресурсы.");
    }

    private static void TryDeleteFile(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
