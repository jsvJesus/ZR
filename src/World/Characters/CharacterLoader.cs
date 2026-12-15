using System.Numerics;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Formats;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Weapons;
using ZoneReborn.World.Scene;
using ZoneReborn.World.Textures.Dds;

namespace ZoneReborn.World.Characters;

public static class CharacterLoader
{
    private const string BaseModel = "characters2/basemodel/StalkerBase2";
    private static readonly IReadOnlyDictionary<string, string> DefaultTints = new Dictionary<string, string>();
    private static readonly CharacterPartSelection[] DefaultParts =
    [
        new("characters2/clothing/body/body_adidas/body_adidas", DefaultTints),
        new("characters2/clothing/legs/legs_adidas/legs_adidas", DefaultTints),
        new("characters2/clothing/boots/boots_adidas/boots_adidas", DefaultTints),
        new("characters2/clothing/ManNude/ManHead", DefaultTints) { FirstPersonVisible = false },
        new("characters2/clothing/ManNude/ManHands", DefaultTints),
        new("characters2/clothing/ManNude/ManTeeth", DefaultTints) { FirstPersonVisible = false }
    ];

    public static CharacterAsset Load(AssetPaths assets) => Load(assets, CancellationToken.None);

    /// <summary>Reads reference geometry without loading or sampling animation clips.</summary>
    public static CharacterAsset LoadForExport(AssetPaths assets, IReadOnlyList<CharacterPartSelection> selections,
        bool includeAvatarRig = true, CancellationToken cancellationToken = default)
    {
        var asset = Build(assets, selections, new SourceAnimation(1, new(StringComparer.Ordinal)), 1, cancellationToken, allowUntextured: true);
        return includeAvatarRig ? asset : asset with { AvatarRig = null };
    }

    public static CharacterAsset Load(AssetPaths assets, CancellationToken cancellationToken) =>
        Load(assets, DefaultParts, cancellationToken);

    public static CharacterAsset Load(AssetPaths assets, IReadOnlyList<CharacterPartSelection> selections, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assets);
        cancellationToken.ThrowIfCancellationRequested();
        var model = PackedSection.Read(AssetPathResolver.Resolve(assets.Root, BaseModel + ".model"));
        var idle = model.All("animation").Single(a => a.String("name") == "idle_unarmed");
        var animation = AnimationReader.Read(AssetPathResolver.Resolve(assets.Root, WithExtension(idle.String("nodes"), ".animation")));
        float frameRate = idle.Find("frameRate")?.Floats.Single() ?? 0;
        if (frameRate <= 0) throw new InvalidDataException("Invalid animation frame rate.");
        var asset = Build(assets, selections, animation, frameRate, cancellationToken);
        var locomotion = LocomotionLibrary.Read(assets, model, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return asset with { Locomotion = locomotion };
    }

    public static CharacterAsset Rebuild(AssetPaths assets, IReadOnlyList<CharacterPartSelection> selections, CharacterAsset template, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(template);
        return Build(assets, selections, template.Animation, template.FrameRate, cancellationToken)
            with { Locomotion = template.Locomotion };
    }

    public static CharacterAsset LoadIdle(
        AssetPaths assets,
        IReadOnlyList<CharacterPartSelection>? selections,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assets);

        cancellationToken.ThrowIfCancellationRequested();

        var model = PackedSection.Read(
            AssetPathResolver.Resolve(
                assets.Root,
                BaseModel + ".model"));

        var idle = model.All("animation")
            .Single(animation =>
                animation.String("name") == "idle_unarmed");

        var animation = AnimationReader.Read(
            AssetPathResolver.Resolve(
                assets.Root,
                WithExtension(
                    idle.String("nodes"),
                    ".animation")));

        float frameRate =
            idle.Find("frameRate")?.Floats.Single() ?? 0;

        if (frameRate <= 0)
        {
            throw new InvalidDataException(
                "Invalid NPC animation frame rate.");
        }

        return Build(
            assets,
            selections ?? DefaultParts,
            animation,
            frameRate,
            cancellationToken);
    }

    private static CharacterAsset Build(AssetPaths assets, IReadOnlyList<CharacterPartSelection> selections, SourceAnimation animation, float frameRate, CancellationToken cancellationToken,
        bool allowUntextured = false)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(selections);
        cancellationToken.ThrowIfCancellationRequested();
        string Resolve(string path) => AssetPathResolver.Resolve(assets.Root, path);

        // Anchors belong to the avatar, even if no garment exports their skeleton branch.
        var avatarRig = ReadRig(PackedSection.Read(Resolve(BaseModel + ".visual")), true, cancellationToken);
        var avatarNodes = NodeIndices(avatarRig);
        var meshes = new List<CharacterMesh>();
        Matrix4x4? activeScopeSight = null;

        var visualParts =
            new Dictionary<string, (
                CharacterRig Rig,
                CharacterAttachment Attachment, string Model)>(
                StringComparer.Ordinal);

        var validatedTextures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var selection in selections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(selection);
            ArgumentNullException.ThrowIfNull(selection.Tints);
            string modelPath = WithExtension(selection.Model, ".model");
            var model = PackedSection.Read(Resolve(modelPath));
            var bodyType = model.Find("bodyType");

            bool headOnly =
                bodyType?.Find("head")?.Value is true &&
                bodyType.Find("torso")?.Value is not true &&
                bodyType.Find("foot")?.Value is not true;

            bool torsoOnly =
                bodyType?.Find("torso")?.Value is true &&
                bodyType.Find("foot")?.Value is not true;

            bool clothingTorso = selection.Model
                .Replace('\\', '/')
                .StartsWith(
                    "characters2/clothing/body/",
                    StringComparison.OrdinalIgnoreCase
                );

            bool firstPersonVisible = selection.Weapon != null || (selection.FirstPersonVisible && !headOnly);

            string visualPath = model.String("nodefullVisual");
            if (string.IsNullOrWhiteSpace(visualPath)) visualPath = model.String("nodelessVisual");
            if (string.IsNullOrWhiteSpace(visualPath)) throw new InvalidDataException($"Missing visual in character model: {modelPath}");
            var visual = PackedSection.Read(Resolve(WithExtension(visualPath, ".visual")));
            bool attached = !string.IsNullOrWhiteSpace(selection.AttachmentNode);
            if (!attached && selection.OriginNode != null) throw new InvalidDataException($"Attachment node is missing for {modelPath}.");
            var rig = ReadRig(visual, !attached, cancellationToken);
            var nodeIndices = NodeIndices(rig);

            CharacterAttachment? attachment = null;

            if (selection.ParentVisualId is string parentId)
            {
                if (!visualParts.TryGetValue(parentId, out var parent))
                {
                    throw new InvalidDataException(
                        $"Не найдена родительская модель {parentId}.");
                }

                Matrix4x4 localTransform = ModuleTransform(selection, rig, nodeIndices,
                    parent.Rig, parent.Model, parent.Attachment.LocalTransform);

                attachment = parent.Attachment with
                {
                    LocalTransform = localTransform
                };

                if (selection.UseAsActiveSight &&
                    attachment.Weapon is { } weaponAnchors)
                {
                    var moduleGlobals = BindGlobals(rig);

                    int sightIndex = -1;

                    if (nodeIndices.TryGetValue(
                            "HP_SIGHT",
                            out int scopeSight))
                    {
                        sightIndex = scopeSight;
                    }
                    else if (nodeIndices.TryGetValue(
                                 "HP_LENS_BACK",
                                 out int lensBack))
                    {
                        sightIndex = lensBack;
                    }

                    if (sightIndex >= 0)
                    {
                        Matrix4x4 moduleSight =
                            moduleGlobals[sightIndex] *
                            localTransform;

                        if (weaponAnchors.Sight is { } standardSight &&
                            Matrix4x4.Invert(
                                weaponAnchors.InverseGun,
                                out Matrix4x4 gunOrigin))
                        {
                            Vector3 primaryPoint = Vector3.Transform(
                                standardSight.Translation,
                                weaponAnchors.InverseGun);

                            Vector3 scopePoint = Vector3.Transform(
                                moduleSight.Translation,
                                weaponAnchors.InverseGun);

                            float scopeOffset =
                                float.IsFinite(selection.ScopeSightOffset)
                                    ? selection.ScopeSightOffset
                                    : 0f;

                            scopePoint.Z =
                                primaryPoint.Z +
                                (scopePoint.Z - primaryPoint.Z) * 0.05f +
                                scopeOffset;

                            moduleSight.Translation =
                                Vector3.Transform(
                                    scopePoint,
                                    gunOrigin);
                        }

                        activeScopeSight = moduleSight;
                    }
                    else
                    {
                        System.Diagnostics.Trace.TraceWarning(
                            $"Scope sight node not found: {modelPath}");
                    }
                }
            }
            else if (attached)
            {
                if (!avatarNodes.TryGetValue(selection.AttachmentNode!, out int anchor))
                    throw new InvalidDataException($"Unknown avatar attachment node '{selection.AttachmentNode}' for {modelPath}.");
                string originName = selection.OriginNode ?? rig.Nodes[0].Name;
                if (!nodeIndices.TryGetValue(originName, out int origin))
                    throw new InvalidDataException($"Unknown model origin node '{originName}' in {modelPath}.");
                if (!Matrix4x4.Invert(BindGlobals(rig)[origin], out var inverseOrigin))
                    throw new InvalidDataException($"Non-invertible attachment origin '{originName}' in {modelPath}.");
                attachment = new(avatarRig, anchor, inverseOrigin);
                if (selection.Weapon != null)
                {
                    var globals = BindGlobals(rig);
                    bool legacy = !nodeIndices.ContainsKey("HP_Rhand");
                    string rightName = legacy ? "HP_effectorright" : "HP_Rhand";
                    if (!nodeIndices.TryGetValue(rightName, out int right))
                        throw new InvalidDataException($"Missing weapon hand target in {modelPath}.");
                    var rightHand = globals[right];
                    var gunOrigin = nodeIndices.TryGetValue("HP_GUNR", out int gun) ? globals[gun] : rightHand;
                    var pivot = nodeIndices.TryGetValue("HP_GUNRW", out int gunPivot) ? globals[gunPivot] : gunOrigin;
                    string leftName = legacy ? "HP_effectorleft" : "HP_Lhand";
                    Matrix4x4? leftHand = nodeIndices.TryGetValue(leftName, out int left) ? globals[left] : null;
                    Matrix4x4? sight = nodeIndices.TryGetValue("HP_SIGHT", out int sightNode) ? globals[sightNode] : null;
                    if (sight is { } cameraNode)
                    {
                        cameraNode.Translation += Vector3.TransformNormal(
                            new Vector3(0, 0, selection.Weapon.SightOffset), gunOrigin);
                        sight = cameraNode;
                    }
                    if (!Matrix4x4.Invert(rightHand, out var inverseHand) || !Matrix4x4.Invert(gunOrigin, out var inverseGun))
                        throw new InvalidDataException($"Non-invertible weapon hand target in {modelPath}.");
                    attachment = attachment with { Weapon = new(avatarNodes["HP_Rhand"], avatarNodes["HP_GUNR"],
                        inverseHand, inverseGun, pivot, rightHand, leftHand, legacy)
                    {
                        Aim = nodeIndices.TryGetValue("HP_AIMSYS", out int aimNode) ? globals[aimNode] : null,
                        Sight = sight,
                        Barrel = nodeIndices.TryGetValue("HP_barrel", out int barrelNode) ? globals[barrelNode] : null
                    } };
                }
            }

            if (selection.VisualId is string visualId &&
                attachment != null)
            {
                visualParts.Add(
                    visualId,
                    (rig, attachment, modelPath));
            }

            // Parent normally names the next LOD; never append its geometry.
            string primitivesPath = Path.ChangeExtension(WithExtension(visualPath, ".visual"), ".primitives");
            var primitives = PrimitiveReader.Read(Resolve(primitivesPath));
            var hidden = selection.WeaponSource is { } source
                ? EmbeddedMagazineNodes(assets, rig, source.Database, source.Definition)
                : null;
            foreach (var renderSet in visual.All("renderSet"))
            {
                if (hidden != null && renderSet.Find("treatAsWorldSpaceObject")?.Value is false &&
                    renderSet.All("node").ToArray() is [var node] && hidden.Contains(node.Text))
                    continue;

                int[]? palette = null;
                foreach (var geometry in renderSet.All("geometry"))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var materials = geometry.All("primitiveGroup")
                        .Select(group => (Group: group, Material: SelectMaterial(model, group, selection.Tints)))
                        .Where(pair => IsRendered(pair.Material)).ToArray();
                    // Hidden groups can also have empty palettes.
                    if (materials.Length == 0) continue;
                    palette ??= renderSet.All("node").Select(n => nodeIndices.TryGetValue(n.Text, out int i)
                        ? i : throw new InvalidDataException($"Unknown palette node '{n.Text}' in {modelPath}.")).ToArray();
                    if (palette.Length == 0) throw new InvalidDataException($"Empty skin palette in {modelPath}.");
                    var vertices = PrimitiveReader.Vertices(Section(geometry.String("vertices")), out bool rigid);
                    var uv2 = geometry.All("stream").FirstOrDefault(stream => stream.Text.EndsWith(".uv2", StringComparison.OrdinalIgnoreCase));
                    if (uv2 != null) PrimitiveReader.ApplySecondaryUv(vertices, Section(uv2.Text));
                    if (rigid && palette.Length != 1) throw new InvalidDataException($"Rigid geometry requires one palette node in {modelPath}.");
                    foreach (var vertex in vertices)
                        if ((uint)vertex.Bone0 >= palette.Length || (uint)vertex.Bone1 >= palette.Length || (uint)vertex.Bone2 >= palette.Length)
                            throw new InvalidDataException($"Bone index exceeds renderSet palette in {modelPath}.");
                    var (indices, groups) = PrimitiveReader.Indices(Section(geometry.String("primitive")));
                    if (indices.Any(i => (uint)i >= vertices.Length)) throw new InvalidDataException($"Vertex index out of range in {modelPath}.");
                    foreach (var (groupSection, material) in materials)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        int groupIndex = Convert.ToInt32(groupSection.Value);
                        if ((uint)groupIndex >= groups.Length) throw new InvalidDataException($"Invalid material group in {modelPath}.");
                        string diffuse = Diffuse(material);
                        bool hasDiffuse = !string.IsNullOrWhiteSpace(diffuse);
                        if (!hasDiffuse && !allowUntextured)
                            throw new InvalidDataException($"Missing diffuse map for '{material.String("identifier")}' in {modelPath}.");
                        string diffusePath = hasDiffuse ? Resolve(diffuse) : "";
                        if (hasDiffuse && validatedTextures.Add(diffusePath)) DdsReader.Read(diffusePath);
                        var group = groups[groupIndex];
                        if ((long)group.StartVertex + group.VertexCount > vertices.Length)
                            throw new InvalidDataException($"Primitive vertex range exceeds geometry in {modelPath}.");

                        var surface = ReadSurface(material);

                        string materialIdentifier =
                            material.String("identifier");

                        string materialShader =
                            material.String("fx");

                        if (uv2 is not null &&
                            materialShader.Contains(
                                "colourise_diffuse_two_masks_uv2",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            surface = surface with
                            {
                                ColourByUv2 = true
                            };
                        }

                        bool isScopeModel = selection.Model
                            .Replace('\\', '/')
                            .StartsWith(
                                "characters2/weapons/scope/",
                                StringComparison.OrdinalIgnoreCase);

                        bool isScopeLens =
                            isScopeModel &&
                            (
                                materialIdentifier.Contains(
                                    "lens",
                                    StringComparison.OrdinalIgnoreCase) ||

                                materialIdentifier.Contains(
                                    "glass",
                                    StringComparison.OrdinalIgnoreCase) ||

                                materialShader.Contains(
                                    "lens",
                                    StringComparison.OrdinalIgnoreCase) ||

                                materialShader.Contains(
                                    "glass",
                                    StringComparison.OrdinalIgnoreCase)
                            );

                        if (isScopeLens)
                        {
                            surface = surface with
                            {
                                UsesAlpha = true,
                                AlphaCutoff = 0f,
                                DoubleSided = true
                            };
                        }

                        foreach (string texture in new[] { surface.ColourMaskPath, surface.DiffuseMaskPath, surface.OpacityMaskPath,
                            surface.NormalPath, surface.XRay?.BumpPath, surface.XRay?.CorrectionPath }.OfType<string>().Where(path => path.Length > 0))
                            if (validatedTextures.Add(texture)) DdsReader.Read(texture);

                        bool alpha =
                            isScopeLens ||
                            (surface.UsesAlpha &&
                             !Boolean(material, "alphaTestEnable", false));

                        meshes.Add(new(vertices, indices.AsSpan(group.StartIndex, checked(group.TriangleCount * 3)).ToArray(), diffusePath, rig, palette, alpha)
                        {
                            SourceModel = modelPath,
                            MaterialName = materialIdentifier,
                            Attachment = attachment,
                            FirstPersonVisible = firstPersonVisible,
                            DiffuseColor = isScopeLens
                                ? new Vector4(0.85f, 0.95f, 1f, 0.12f)
                                : BaseColour(material),
                            Surface = surface
                        });
                    }
                }
            }
            byte[] Section(string name) => primitives.TryGetValue(name, out var data) ? data
                : throw new InvalidDataException($"Missing primitive section '{name}' in {primitivesPath}.");
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (meshes.Count == 0) throw new InvalidDataException("The character selection has no visible geometry.");

        CharacterPartSelection? activeWeapon =
            selections.FirstOrDefault(
                part => part.Weapon != null);

        string? holsterNode = null;

        if (activeWeapon?.AttachmentNode is string attachmentNode &&
            attachmentNode.StartsWith(
                "HP_",
                StringComparison.Ordinal))
        {
            holsterNode = attachmentNode[3..];
        }

        return new CharacterAsset(
            meshes.ToArray(),
            animation,
            frameRate)
        {
            AvatarRig = avatarRig,

            Weapon = activeWeapon?.Weapon,

            WeaponHolsterNode = holsterNode,

            ActiveScopeSight = activeScopeSight
        };

        CharacterSurfaceMaterial ReadSurface(PackedSection material)
        {
            string fx = material.String("fx");
            bool colourise = fx.Contains("colourise", StringComparison.OrdinalIgnoreCase);
            bool hair = fx.Contains("/hair_", StringComparison.OrdinalIgnoreCase);
            bool alpha = fx.Contains("alpha", StringComparison.OrdinalIgnoreCase);
            bool alphaTest = Boolean(material, "alphaTestEnable", false);
            float scale = Scalar(material, "gScale", 1);
            float rotation = Scalar(material, "gRotateMask", 0) * MathF.PI / 180f;
            string? Texture(string name)
            {
                string path = Property(material, name)?.String("Texture") ?? "";
                return string.IsNullOrWhiteSpace(path) ? null : Resolve(path);
            }
            return new()
            {
                // Preserve SO's existing material behavior; standard normals are enabled
                // for imported character materials, X-Ray uses its own explicit encoding.
                NormalPath = fx.StartsWith("imported/", StringComparison.OrdinalIgnoreCase) ? Texture("normalMap") : null,
                XRay = Property(material, "xrayMaterial") == null ? null : new ZoneReborn.World.Textures.XRayMaterial
                {
                    BumpPath = Texture("xrayBumpMap") ?? "",
                    CorrectionPath = Texture("xrayCorrectionMap") ?? "",
                    ThmPath = Texture("xrayThm") ?? "",
                    BumpThmPath = Texture("xrayBumpThm") ?? "",
                    Material = Colour(material, "xrayMaterial").X,
                    VirtualHeight = Colour(material, "xrayMaterial").Y,
                    Parallax = Colour(material, "xrayMaterial").Z > 0.5f
                },
                ColourMaskPath = colourise ? Texture("MaskForColourise") : null,
                DiffuseMaskPath = colourise ? Texture("MaskForDiffuse") : null,
                OpacityMaskPath = hair ? Texture("hairMask") : null,
                ColourR = Colour(material, "colouriseR"), ColourG = Colour(material, "colouriseG"),
                ColourB = Colour(material, "colouriseB"), ColourA = Colour(material, "colouriseA"),
                PatternScaleShift = new(scale * Scalar(material, "gScaleU", 1), scale * Scalar(material, "gScaleV", 1), Scalar(material, "gShiftMaskU", 0), Scalar(material, "gShiftMaskV", 0)),
                PatternRotation = new(MathF.Cos(rotation), MathF.Sin(rotation)),
                ColourByUv2 = fx.Contains("colourise_by_uv2", StringComparison.OrdinalIgnoreCase),
                OpacityScaleShift = new(Scalar(material, "hairScaleU", 1), 1, 0, Scalar(material, "hairShiftV", 0)),
                DoubleSided = Boolean(material, "doubleSided", false),
                UsesAlpha = alpha || alphaTest,
                AlphaCutoff = alphaTest ? Math.Clamp(Scalar(material, "alphaReference", 128) / 255f, 0, 1) : alpha ? 0.001f : 0,
                UsesSkinTint = fx.Contains("/head_", StringComparison.OrdinalIgnoreCase) && Property( material, "skinColour") is not null,
            };
        }
    }

    private static Matrix4x4 ModuleTransform(CharacterPartSelection selection, CharacterRig rig,
        Dictionary<string, int> nodeIndices, CharacterRig parent, string parentModel, Matrix4x4 parentTransform)
    {
        string Context() => $"Оружие {selection.WeaponTypeId}, родитель {parentModel}, " +
                            $"модуль {selection.ModuleTypeId} ({selection.Model})";
        if (string.IsNullOrWhiteSpace(selection.ParentVisualNode) ||
            !NodeIndices(parent).TryGetValue(selection.ParentVisualNode, out int socket))
            throw new InvalidDataException($"{Context()}: отсутствует узел крепления '{selection.ParentVisualNode}'.");

        Matrix4x4 inverseOrigin = Matrix4x4.Identity;
        if (!string.IsNullOrWhiteSpace(selection.OriginNode) &&
            (!nodeIndices.TryGetValue(selection.OriginNode, out int origin) ||
             !Matrix4x4.Invert(BindGlobals(rig)[origin], out inverseOrigin)))
            throw new InvalidDataException($"{Context()}: некорректный ModelOrigin '{selection.OriginNode}'.");

        return inverseOrigin * BindGlobals(parent)[socket] * parentTransform;
    }

    private static CharacterRig ReadMarkers(AssetPaths assets, string path)
    {
        var model = PackedSection.Read(AssetPathResolver.Resolve(assets.Root, WithExtension(path, ".model")));
        string visual = model.String("nodefullVisual");
        if (string.IsNullOrWhiteSpace(visual)) visual = model.String("nodelessVisual");
        return ReadRig(PackedSection.Read(AssetPathResolver.Resolve(assets.Root, WithExtension(visual, ".visual"))),
            false, CancellationToken.None);
    }

    // Some legacy exports retain the detachable magazine as rigid render sets
    // alongside the skinned body. Only suppress a complete, identical set of
    // root children from the authored magazine, never the socket or skin.
    private static HashSet<string>? EmbeddedMagazineNodes(AssetPaths assets, CharacterRig rig,
        ItemDatabase database, ItemDefinition weapon)
    {
        if (weapon.ReadInt("BuiltinMagazine") is > 0 ||
            !rig.Nodes.Any(IsPart) || !rig.Nodes.Any(n => n.Name == "HP_magazine"))
            return null;

        if (!WeaponDefaultComponents.Resolve(database, weapon).TryGetValue(WeaponModuleKind.Magazine, out var part) ||
            string.IsNullOrWhiteSpace(part.ModelPath))
            return null;

        CharacterRig magazine;
        try
        {
            magazine = ReadMarkers(assets, part.ModelPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            System.Diagnostics.Trace.TraceWarning(
                $"Оружие {weapon.TypeId} ({weapon.ModelPath}), магазин {part.TypeId} ({part.ModelPath}): {ex.Message}");
            return null;
        }

        var pieces = magazine.Nodes.Where(IsPart).ToArray();
        if (pieces.Length == 0 || !pieces.All(n => rig.Nodes.Contains(n)) ||
            !magazine.Nodes.Any(n => n.Name == "HP_magazine" && rig.Nodes.Contains(n)))
            return null;

        return pieces.Select(n => n.Name).ToHashSet(StringComparer.Ordinal);

        static bool IsPart(SkeletonNode node) => node.Parent == 0 &&
            !node.Name.StartsWith("HP_", StringComparison.Ordinal) &&
            !node.Name.Contains("BlendBone", StringComparison.Ordinal);
    }

    public static SceneModel? ReadWorldWeaponBody(AssetPaths assets, ItemDatabase database,
        ItemDefinition weapon, string model)
    {
        if (weapon.Class != ItemClass.Weapon || weapon.ReadInt("BuiltinMagazine") is > 0 ||
            !string.Equals(weapon.ModelPath, model, StringComparison.OrdinalIgnoreCase))
            return null;

        var hidden = EmbeddedMagazineNodes(assets, ReadMarkers(assets, model), database, weapon);
        if (hidden == null) return null;

        var body = BigWorldModelReader.Read(assets, model, excludedRigidNodes: hidden);
        return body with { File = $"{body.File}#body-{weapon.TypeId}" };
    }

    // Static world meshes are already in bind space. Read only their marker hierarchy.
    public static (string Model, Matrix4x4 Transform)[] ReadWorldModules(
        AssetPaths assets, ItemDatabase database, ItemInstance weapon, string worldModel)
    {
        if (weapon.WeaponModules.Count == 0) return [];

        const string root = "world";
        var parents = new Dictionary<string, (CharacterRig Rig, string Model, Matrix4x4 Transform)>
        {
            [root] = (ReadMarkers(assets, worldModel), worldModel, Matrix4x4.Identity)
        };
        var modules = weapon.WeaponModules.ToDictionary(p => p.Key, p => database.Get(p.Value.TypeId));
        var result = new List<(string, Matrix4x4)>();
        foreach (var part in CharacterEquipmentCatalog.ComposeModules(assets, database.Get(weapon.TypeId),
                     modules, root, null, false))
        {
            var parent = parents[part.ParentVisualId!];
            var rig = ReadMarkers(assets, part.Model);
            var transform = ModuleTransform(part, rig, NodeIndices(rig), parent.Rig, parent.Model, parent.Transform);
            parents.Add(part.VisualId!, (rig, part.Model, transform));
            result.Add((part.Model, transform));
        }
        return result.ToArray();
    }

    private static string WithExtension(string path, string extension)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new InvalidDataException($"Missing resource path ({extension}).");
        return path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension;
    }

    private static Dictionary<string, int> NodeIndices(CharacterRig rig)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < rig.Nodes.Length; i++)
            if (!result.TryAdd(rig.Nodes[i].Name, i)) throw new InvalidDataException($"Duplicate skeleton node '{rig.Nodes[i].Name}'.");
        return result;
    }

    internal static CharacterRig ReadRig(PackedSection visual, bool animate, CancellationToken cancellationToken)
    {
        var nodes = new List<SkeletonNode>();
        foreach (var root in visual.All("node")) AddNode(root, -1);
        if (nodes.Count == 0) throw new InvalidDataException("Missing character skeleton.");
        return new(nodes.ToArray()) { Animate = animate };
        void AddNode(PackedSection node, int parent)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var t = node.Find("transform")?.Floats ?? throw new InvalidDataException("Missing node transform.");
            if (t.Length != 12) throw new InvalidDataException("Invalid node matrix.");
            string name = node.String("identifier");
            if (string.IsNullOrEmpty(name)) throw new InvalidDataException("Missing skeleton node name.");
            int index = nodes.Count;
            nodes.Add(new(name, parent,
                new Matrix4x4(t[0], t[1], t[2], 0, t[3], t[4], t[5], 0, t[6], t[7], t[8], 0, t[9], t[10], t[11], 1)));
            foreach (var child in node.All("node")) AddNode(child, index);
        }
    }

    internal static Matrix4x4[] BindGlobals(CharacterRig rig)
    {
        var matrices = new Matrix4x4[rig.Nodes.Length];
        for (int i = 0; i < matrices.Length; i++)
        {
            var node = rig.Nodes[i];
            matrices[i] = node.Parent < 0 ? node.Local : node.Local * matrices[node.Parent];
        }
        return matrices;
    }

    private static PackedSection SelectMaterial(PackedSection model, PackedSection group, IReadOnlyDictionary<string, string> tints)
    {
        var material = group.Find("material") ?? throw new InvalidDataException("Missing character material.");
        string identifier = material.String("identifier");
        foreach (var dye in model.All("dye"))
        {
            if (!dye.All("replaces").Any(replaces => replaces.Text == identifier)) continue;
            string matter = dye.String("matter");
            bool explicitTint = tints.TryGetValue(matter, out string? selected);
            string tintName = explicitTint ? selected! : "stock";
            var tint = dye.All("tint").FirstOrDefault(candidate => candidate.String("name") == tintName);
            if (explicitTint && tint == null)
                throw new InvalidDataException($"Unknown tint '{tintName}' for matter '{matter}'.");
            var replacement = tint?.Find("material");
            if (replacement == null) continue;
            // Merge named properties with the visual's defaults.
            var children = material.Children.ToList();
            foreach (var child in replacement.Children)
            {
                children.RemoveAll(old => old.Name == child.Name && (child.Name != "property" || old.Text == child.Text));
                children.Add(child);
            }
            material = material with { Children = children.ToArray() };
        }
        return material;
    }

    private static string Diffuse(PackedSection material) =>
        material.All("property").FirstOrDefault(property => property.Text == "diffuseMap")?.String("Texture") ?? "";

    private static PackedSection? Property(PackedSection material, string name) =>
        material.All("property").FirstOrDefault(property => property.Text == name);

    private static bool Boolean(PackedSection material, string name, bool fallback) =>
        Property(material, name)?.Find("Bool")?.Value is bool value ? value : fallback;

    private static float Scalar(PackedSection material, string name, float fallback)
    {
        var property = Property(material, name);
        if (property?.Find("Float")?.Value is float[] values) return values.Single();
        return property?.Find("Int") is { } integer ? Convert.ToSingle(integer.Value) : fallback;
    }

    private static Vector4 Colour(PackedSection material, string name)
    {
        var color = Property(material, name)?.Find("Vector4")?.Floats;
        if (color == null) return Vector4.One;
        if (color.Length != 4) throw new InvalidDataException($"Invalid material {name} vector.");
        return new(color[0], color[1], color[2], color[3]);
    }

    private static Vector4 BaseColour(PackedSection material) =>
        material.String("fx").Contains("/hair_", StringComparison.OrdinalIgnoreCase) ? Colour(material, "hairColour")
        : material.String("fx").Contains("/head_", StringComparison.OrdinalIgnoreCase) ? Colour(material, "skinColour") : Colour(material, "diffuseColour");

    private static bool IsRendered(PackedSection material) =>
        !material.String("identifier").Contains("NoRender", StringComparison.OrdinalIgnoreCase)
        && !material.String("fx").Contains("NoRender", StringComparison.OrdinalIgnoreCase)
        && !(string.IsNullOrWhiteSpace(material.String("fx")) && string.IsNullOrWhiteSpace(Diffuse(material)));
}
