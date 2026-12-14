using System.Security.Cryptography;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Textures;

namespace ZoneReborn.World.Scene.Import;

internal sealed record ModelTextureSet(string Reference, string? Diffuse, bool Embedded,
    string? Thm, string? Bump, string? Correction, string? BumpThm,
    XRayTextureMetadata? Metadata, XRayTextureMetadata? BumpMetadata, string[] Messages, string? Error);

internal sealed partial class ModelTextureImporter
{
    private readonly Dictionary<string, ModelTextureSet> _sets = new(StringComparer.OrdinalIgnoreCase);

    internal static bool IsXRayBumpReference(string reference) =>
        Path.GetFileNameWithoutExtension(reference.Replace('\\', '/')).EndsWith("_bump", StringComparison.OrdinalIgnoreCase);

    internal ModelTextureSet InspectMaterial(Assimp.Scene scene, string model, string reference, string? normalReference = null)
    {
        _token.ThrowIfCancellationRequested();
        string key = model + "\n" + reference + "\n" + normalReference;
        if (_sets.TryGetValue(key, out var cached)) return cached;
        var messages = new List<string>();
        var embeddedTexture = scene.GetEmbeddedTexture(reference);
        bool embedded = embeddedTexture != null;
        string? diffuse = null, error = null;
        try { if (!embedded) diffuse = Resolve(model, reference); }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { error = e.Message; }

        // Discovery happens against original names, before Import adds content hashes.
        string relatedModel = diffuse ?? model;
        string baseName = diffuse ?? (string.IsNullOrWhiteSpace(embeddedTexture?.Filename) ? reference : embeddedTexture.Filename);
        if (embedded && baseName.StartsWith('*'))
        {
            var unnamed = new ModelTextureSet(reference, null, true, null, null, null, null, null, null,
                ["У встроенной текстуры нет исходного имени: автоматический поиск THM/Bump недоступен."], null);
            _sets.Add(key, unnamed);
            return unnamed;
        }
        string? thm = Optional(relatedModel, Path.ChangeExtension(baseName, ".thm"));
        var metadata = Metadata(thm);
        string bumpReference = metadata is { BumpName.Length: > 0 }
            ? DdsReference(metadata.BumpName)
            : Path.ChangeExtension(baseName, null) + "_bump.dds";
        string? bump = Optional(relatedModel, bumpReference);
        if (bump == null && metadata is not { BumpName.Length: > 0 }
            && normalReference != null && IsXRayBumpReference(normalReference))
            bump = Optional(model, normalReference);
        // A THM bump path is authoritative. Do not silently switch to a different map.
        string bumpBase = bump ?? bumpReference;
        string? correction = Optional(bump ?? relatedModel, Path.ChangeExtension(bumpBase, null) + "#.dds");
        string? bumpThm = Optional(bump ?? relatedModel, Path.ChangeExtension(bumpBase, ".thm"));
        var bumpMetadata = Metadata(bumpThm);
        if (metadata?.BumpMode is 0 or 1)
            messages.Add("THM отключает bump mapping; дополнительные карты будут сохранены без применения.");
        var result = new ModelTextureSet(reference, diffuse, embedded, thm, bump, correction, bumpThm,
            metadata, bumpMetadata, messages.ToArray(), error);
        _sets.Add(key, result);
        return result;

        string? Optional(string owner, string path)
        {
            try { return Resolve(owner, path); }
            catch (FileNotFoundException) { return null; }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException)
            {
                messages.Add($"{path}: {e.Message}");
                return null;
            }
        }

        XRayTextureMetadata? Metadata(string? path)
        {
            if (path == null) return null;
            try { return XRayTextureMetadata.Read(path); }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException)
            {
                messages.Add($"THM {path}: {e.Message} Используются доступные карты и параметры по умолчанию.");
                return null;
            }
        }
    }

    private static string DdsReference(string reference)
    {
        string extension = Path.GetExtension(reference);
        return new[] { ".dds", ".tga", ".bmp", ".png", ".thm" }.Contains(extension, StringComparer.OrdinalIgnoreCase)
            ? Path.ChangeExtension(reference, ".dds") : reference + ".dds";
    }

    internal (string Diffuse, XRayMaterial? XRay) ImportMaterial(Assimp.Scene scene, string model, string reference, string? normalReference = null)
    {
        var set = InspectMaterial(scene, model, reference, normalReference);
        if (set.Error != null) throw new InvalidDataException(set.Error);
        string diffuse = Import(scene, model, set.Diffuse ?? reference);
        if (set.Bump == null && set.Correction == null && set.Thm == null && set.BumpThm == null) return (diffuse, null);
        string bump = set.Bump == null ? "" : Import(scene, model, set.Bump);
        string correction = set.Correction == null ? "" : Import(scene, model, set.Correction);
        return (diffuse, new XRayMaterial
        {
            BumpPath = set.Metadata?.BumpMode is 0 or 1 ? "" : bump,
            CorrectionPath = correction,
            ThmPath = ImportMetadata(set.Thm),
            BumpThmPath = ImportMetadata(set.BumpThm),
            Material = set.Metadata?.Material ?? 1,
            VirtualHeight = set.BumpMetadata?.VirtualHeight ?? set.Metadata?.VirtualHeight ?? 0.05f,
            Parallax = set.Correction != null && (set.Metadata?.BumpMode is null or 3)
        });
    }

    private string ImportMetadata(string? source)
    {
        if (source == null) return "";
        _token.ThrowIfCancellationRequested();
        byte[] bytes = File.ReadAllBytes(source);
        string hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        string name = Path.GetFileNameWithoutExtension(source);
        if (name.Length > 80) name = name[..80];
        string destination = AssetPathResolver.Resolve(_destination, $"{name}-{hash}.thm");
        Publish(destination, bytes, validateDds: false);
        return destination;
    }
}
