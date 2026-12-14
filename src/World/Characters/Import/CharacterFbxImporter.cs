using Assimp;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Formats;
using ZoneReborn.World.Items;
using ZoneReborn.World.Scene;
using ZoneReborn.World.Scene.Import;

namespace ZoneReborn.World.Characters.Import;

public sealed record CharacterFbxImportOptions(string? RigidBone = null, string? TextureFolder = null);
public sealed record CharacterFbxImportResult(string ModelPath, int Meshes, int Vertices, int Triangles);

/// <summary>Offline FBX conversion into the same resources used by original character equipment.</summary>
public static partial class CharacterFbxImporter
{
    private const string AvatarVisual = "characters2/basemodel/StalkerBase2.visual";

    public static string[] GetRigidBones(AssetPaths assets, ItemDefinition item)
    {
        if (item.Class is not (ItemClass.Weapon or ItemClass.Cloth)) return [];
        var rig = ReferenceRig(assets, item, CancellationToken.None);
        return rig.Nodes.Where(node => !node.Name.Contains("BlendBone", StringComparison.Ordinal))
            .Select(node => node.Name).Distinct(StringComparer.Ordinal).ToArray();
    }

    public static CharacterFbxImportResult Import(AssetPaths assets, ItemDefinition item, string source,
        CharacterFbxImportOptions options, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(options);
        if (item.IsProtected)
            throw new InvalidOperationException("Системные части тела нельзя заменять импортом FBX.");
        source = Path.GetFullPath(source);
        if (!Path.GetExtension(source).Equals(".fbx", StringComparison.OrdinalIgnoreCase) || !File.Exists(source))
            throw new FileNotFoundException("Выберите существующий FBX вещи.", source);
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report("Чтение FBX и скелета…");
        using var context = new AssimpContext();
        ConfigureContext(context);
        // PreTransformVertices would remove the hierarchy and skin that equipment needs.
        var flags = PostProcessSteps.Triangulate | PostProcessSteps.JoinIdenticalVertices
            | PostProcessSteps.GenerateSmoothNormals | PostProcessSteps.TransformUVCoords
            | PostProcessSteps.GlobalScale | PostProcessSteps.MakeLeftHanded
            | PostProcessSteps.FlipWindingOrder | PostProcessSteps.FlipUVs;
        var scene = context.ImportFile(source, flags);
        if (scene?.RootNode == null || !scene.HasMeshes)
            throw new InvalidDataException("В FBX нет геометрии вещи.");
        if (scene.MeshCount > 1024 || scene.Meshes.Sum(mesh => (long)mesh.VertexCount) > 1_000_000
            || scene.Meshes.Sum(mesh => (long)mesh.FaceCount) > 2_000_000)
            throw new InvalidDataException("FBX слишком велик: максимум 1024 меша, миллион вершин и два миллиона треугольников.");
        // Resolve all references against an isolated temporary packs root. The relative
        // paths remain valid when just the completed resource directory is published.
        string revision = Guid.NewGuid().ToString("N");
        string folder = item.Class switch
        {
            ItemClass.Weapon => "new_weapons",
            ItemClass.Cloth => "new_clothing",
            _ => "new_items"
        };
        string relativeDirectory = $"characters2/{folder}/item_{item.TypeId}";
        string resource = relativeDirectory + "/" + Path.GetFileNameWithoutExtension(source);
        string modelPath = resource + ".model";
        string stagingRoot = AssetPathResolver.Resolve(assets.Root, ".item-import-" + revision);
        var stagingAssets = new AssetPaths(stagingRoot);
        string stagingDirectory = AssetPathResolver.Resolve(stagingRoot, relativeDirectory);
        string destination = AssetPathResolver.Resolve(assets.Root, relativeDirectory);
        string previous = AssetPathResolver.Resolve(assets.Root, relativeDirectory + ".previous-import");
        using var importLock = new FileStream(AssetPathResolver.Resolve(assets.Root,
            $".item-import-{folder}-{item.TypeId}.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        try
        {
            RecoverResources(destination, previous);
            var skeleton = new ImportSkeleton(assets, item, scene, options.RigidBone, cancellationToken);
            Directory.CreateDirectory(stagingDirectory);
            CopyExistingResources(destination, stagingDirectory, cancellationToken);
            if (item.Class is ItemClass.Weapon or ItemClass.Cloth)
            {
                string baseVisual = AssetPathResolver.Resolve(stagingRoot, AvatarVisual);
                Directory.CreateDirectory(Path.GetDirectoryName(baseVisual)!);
                File.Copy(AssetPathResolver.Resolve(assets.Root, AvatarVisual), baseVisual);
            }
            var roots = new List<string> { Path.GetDirectoryName(source)!, assets.ImportModels };
            if (!string.IsNullOrWhiteSpace(options.TextureFolder)) roots.Add(options.TextureFolder);
            var textures = new ModelTextureImporter(stagingAssets, roots, cancellationToken, Path.Combine(stagingDirectory, "Tex"));
            var meshes = ConvertMeshes(scene, source, stagingAssets, skeleton, textures, progress, cancellationToken);
            progress?.Report("Сохранение модели и проверка ресурсов…");
            CharacterResourceWriter.Write(stagingDirectory, resource, skeleton.Nodes.ToArray(), meshes, cancellationToken);
            var selection = new CharacterPartSelection(modelPath, new Dictionary<string, string>());
            if (item.Class == ItemClass.Weapon)
            {
                string origin = item.WeaponSlot == 2 ? "HP_Pistol" : "HP_weaponback";
                selection = selection with
                {
                    AttachmentNode = origin,
                    OriginNode = origin,
                    Weapon = CharacterWeaponDefinition.Read(item.Source, item.TypeId, "Импорт FBX")
                };
            }
            // These are production import checks, using exactly the consumers that will
            // display the saved item in game and as dropped loot.
            if (item.Class is ItemClass.Weapon or ItemClass.Cloth)
                _ = CharacterLoader.LoadForExport(stagingAssets, [selection], item.Class != ItemClass.Weapon, cancellationToken);
            _ = SourceModelReader.Read(stagingAssets, modelPath, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            PublishResources(stagingDirectory, destination, previous);
            ItemDatabase.Invalidate(assets);
            return new(modelPath, meshes.Length, meshes.Sum(mesh => mesh.Vertices.Length), meshes.Sum(mesh => mesh.Indices.Length / 3));
        }
        finally
        {
            // Only this import's private directory may be removed, never source resources.
            string checkedRoot = Path.GetFullPath(stagingRoot);
            string packsRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(assets.Root)) + Path.DirectorySeparatorChar;
            if (checkedRoot.StartsWith(packsRoot, StringComparison.OrdinalIgnoreCase)
                && Path.GetFileName(checkedRoot) == ".item-import-" + revision && Directory.Exists(checkedRoot))
            {
                try { Directory.Delete(checkedRoot, recursive: true); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    // Cleanup must not replace the original import error or turn a
                    // completed publication into an apparent failed import.
                    System.Diagnostics.Trace.TraceWarning($"FBX import temporary cleanup: {checkedRoot}: {error.Message}");
                }
            }
        }
    }

    private static CharacterRig ReferenceRig(AssetPaths assets, ItemDefinition item, CancellationToken token)
    {
        if (item.Class != ItemClass.Weapon)
            return CharacterLoader.ReadRig(PackedSection.Read(AssetPathResolver.Resolve(assets.Root, AvatarVisual)), true, token);
        if (string.IsNullOrWhiteSpace(item.ModelPath))
            throw new InvalidDataException("Для жёсткой привязки оружия нужна текущая .model. Создайте копию подходящего оружия или импортируйте FBX со скелетом.");
        var model = PackedSection.Read(AssetPathResolver.Resolve(assets.Root, item.ModelPath));
        string visual = model.String("nodefullVisual");
        if (string.IsNullOrWhiteSpace(visual)) visual = model.String("nodelessVisual");
        if (!visual.EndsWith(".visual", StringComparison.OrdinalIgnoreCase)) visual += ".visual";
        return CharacterLoader.ReadRig(PackedSection.Read(AssetPathResolver.Resolve(assets.Root, visual)), false, token);
    }
}
