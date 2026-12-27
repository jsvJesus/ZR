using ZoneReborn.World.Characters;
using System.Numerics;
using System.Runtime.InteropServices;
using Runtime.Viewport.Characters;
using Runtime.Viewport.Scene;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Scene;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.UI.Items;

public static class ItemIconRenderer
{
    public const int PixelsPerCell = 128;

    public const int MaximumResolution = 2048;

    private const float Padding = 1.15f;

    private const float MinimumRadius = 0.01f;

    public static ItemIconFrame Render(
        AssetPaths assets,
        string modelPath,
        int width,
        int height,
        CancellationToken cancellationToken = default,
        ItemIconSettings? settings = null,
        ItemDefinition? definition = null)
    {
        ItemIconFrame? result = null;
        RenderViews(assets, modelPath, width, height, cancellationToken,
            [settings ?? ItemIconSettings.Default], frame => result = frame, definition: definition);
        return result!;
    }

    // One D3D device and one set of targets for the lifetime of an open inspection.
    internal static void RenderViews(AssetPaths assets, string modelPath, int width, int height,
        CancellationToken cancellationToken, IEnumerable<ItemIconSettings> views,
        Action<ItemIconFrame> publish, ItemDatabase? database = null, ItemInstance? item = null,
        ItemDefinition? definition = null)
    {
        ArgumentNullException.ThrowIfNull(assets);

        ValidateResolution(
            width,
            height);

        cancellationToken.ThrowIfCancellationRequested();

        string normalizedPath =
            SourceModelReader.Normalize(modelPath);

        string fullPath =
            SourceModelReader.Resolve(
                assets,
                normalizedPath);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                "Item model was not found.",
                fullPath);
        }

        var scene = new SceneData(
            assets,
            Array.Empty<SceneInstance>());

        if (item != null && database != null)
            definition ??= database.Get(item.TypeId);

        CharacterAsset? clothing = null;
        if (definition?.Class == ItemClass.Cloth &&
            normalizedPath.EndsWith(".model", StringComparison.OrdinalIgnoreCase) &&
            definition.ModelNames.Contains(normalizedPath, StringComparer.OrdinalIgnoreCase))
        {
            var tints = new Dictionary<string, string>(StringComparer.Ordinal);
            if (definition.GetProperty("Tint") is { ValueKind: System.Text.Json.JsonValueKind.Object } tintMap)
            {
                foreach (var tint in tintMap.EnumerateObject())
                    tints.Add(tint.Name, tint.Value.GetString()!);
            }

            clothing = CharacterLoader.LoadForExport(assets,
                [new CharacterPartSelection(normalizedPath, tints)],
                includeAvatarRig: false, cancellationToken: cancellationToken);
        }

        SceneModel? model = clothing != null ? null :
            scene.Models.Get(normalizedPath)
            ?? throw new InvalidDataException(
                $"Cannot load model: {normalizedPath}\n" +
                string.Join("\n", scene.Warnings));

        var parts = new List<(SceneModel Model, Matrix4x4 Transform)>();
        SceneBounds bounds = model?.Bounds ?? default;
        if (item != null && database != null && database.Get(item.TypeId).Class == ItemClass.Weapon)
        {
            model = CharacterLoader.ReadWorldWeaponBody(assets, database,
                database.Get(item.TypeId), normalizedPath) ?? model;
            bounds = model.Bounds;
            foreach (var (path, transform) in CharacterLoader.ReadWorldModules(assets, database, item, normalizedPath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var part = scene.Models.Get(path) ?? throw new InvalidDataException($"Missing module: {path}");
                parts.Add((part, transform));
                var box = part.Bounds.Transform(transform);
                bounds = new SceneBounds(Vector3.Min(bounds.Minimum, box.Minimum),
                    Vector3.Max(bounds.Maximum, box.Maximum));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        using var device = new Device(
            DriverType.Hardware,
            DeviceCreationFlags.BgraSupport);

        using DeviceContext context =
            device.ImmediateContext;

        var colorDescription = new Texture2DDescription
        {
            Width = width,
            Height = height,

            ArraySize = 1,
            MipLevels = 1,

            Format = Format.R8G8B8A8_UNorm,

            SampleDescription =
                new SampleDescription(1, 0),

            Usage = ResourceUsage.Default,

            BindFlags =
                BindFlags.RenderTarget,

            CpuAccessFlags =
                CpuAccessFlags.None,

            OptionFlags =
                ResourceOptionFlags.None
        };

        using var color = new Texture2D(
            device,
            colorDescription);

        using var target = new RenderTargetView(
            device,
            color);

        var depthDescription = new Texture2DDescription
        {
            Width = width,
            Height = height,

            ArraySize = 1,
            MipLevels = 1,

            Format = Format.D24_UNorm_S8_UInt,

            SampleDescription =
                new SampleDescription(1, 0),

            Usage = ResourceUsage.Default,

            BindFlags =
                BindFlags.DepthStencil,

            CpuAccessFlags =
                CpuAccessFlags.None,

            OptionFlags =
                ResourceOptionFlags.None
        };

        using var depth = new Texture2D(
            device,
            depthDescription);

        using var depthTarget = new DepthStencilView(
            device,
            depth);

        var stagingDescription = colorDescription;

        stagingDescription.Usage =
            ResourceUsage.Staging;

        stagingDescription.BindFlags =
            BindFlags.None;

        stagingDescription.CpuAccessFlags =
            CpuAccessFlags.Read;

        using var staging = new Texture2D(
            device,
            stagingDescription);

        using var character = clothing == null ? null : new CharacterRenderer(device, context, assets, clothing);
        if (character != null)
            bounds = character.GetItemIconBounds();

        using var renderer = character != null ? null : new SceneRenderer(
            device,
            context,
            assets,
            scene,
            objectPreview: true,
            itemIconMode: true);

        foreach (var settings in views)
        {
            cancellationToken.ThrowIfCancellationRequested();
            settings.Validate();
            Matrix4x4 modelTransform = CreateModelTransform(
                bounds,
                settings);

            var camera = CreateCamera(
                bounds,
                modelTransform,
                width,
                height,
                settings);

            byte[] pixels;

            try
            {
                context.ClearState();

                context.OutputMerger.SetRenderTargets(
                    depthTarget,
                    target);

                context.ClearRenderTargetView(
                    target,
                    new RawColor4(
                        0f,
                        0f,
                        0f,
                        0f));

                context.ClearDepthStencilView(
                    depthTarget,
                    DepthStencilClearFlags.Depth |
                    DepthStencilClearFlags.Stencil,
                    1f,
                    0);

                context.Rasterizer.SetViewport(
                    0,
                    0,
                    width,
                    height);

                if (character != null)
                {
                    character.RenderItemIcon(camera.Position, camera.ViewProjection,
                        modelTransform, settings.Exposure);
                }
                else
                {
                    renderer!.RenderItemIcon(model!, camera.Position, camera.ViewProjection,
                        cancellationToken, modelTransform, settings.Exposure);

                    foreach (var part in parts)
                        renderer.RenderItemIcon(part.Model, camera.Position, camera.ViewProjection,
                            cancellationToken, part.Transform * modelTransform, settings.Exposure);
                }

                context.ClearState();

                cancellationToken.ThrowIfCancellationRequested();

                context.CopyResource(
                    color,
                    staging);

                pixels = ReadPixels(
                    context,
                    staging,
                    width,
                    height);
            }
            finally
            {
                context.ClearState();
            }

            cancellationToken.ThrowIfCancellationRequested();

            ConvertToStraightAlpha(pixels);

            bool hasVisiblePixels = false;

            for (int i = 3; i < pixels.Length; i += 4)
            {
                if (pixels[i] == 0)
                {
                    continue;
                }

                hasVisiblePixels = true;

                break;
            }

            if (!hasVisiblePixels)
            {
                throw new InvalidDataException(
                    $"The rendered item icon is empty: {normalizedPath}");
            }

            publish(new ItemIconFrame(
                width,
                height,
                pixels,
                normalizedPath,
                scene.Warnings.Distinct().ToArray()));
        }
    }

    public static (int Width, int Height)
        GetResolution(CatalogV2Grid? grid)
    {
        if (grid == null)
        {
            return (256, 256);
        }

        CatalogV2GridRules.Validate(grid);

        int width = checked(
            grid.Width * PixelsPerCell);

        int height = checked(
            grid.Height * PixelsPerCell);

        ValidateResolution(
            width,
            height);

        return (width, height);
    }

    private static void ValidateResolution(
        int width,
        int height)
    {
        if (width is < 1 or > MaximumResolution ||
            height is < 1 or > MaximumResolution)
        {
            throw new ArgumentOutOfRangeException(
                nameof(width),
                $"Icon resolution must not exceed " +
                $"{MaximumResolution} x {MaximumResolution}.");
        }
    }

    private static Matrix4x4 CreateModelTransform(
        SceneBounds bounds,
        ItemIconSettings settings)
    {
        const float degreesToRadians = MathF.PI / 180f;

        Vector3 center = bounds.Center;

        Matrix4x4 rotation =
            Matrix4x4.CreateRotationX(
                settings.RotationX * degreesToRadians) *
            Matrix4x4.CreateRotationY(
                settings.RotationY * degreesToRadians) *
            Matrix4x4.CreateRotationZ(
                settings.RotationZ * degreesToRadians);

        return Matrix4x4.CreateTranslation(-center) *
               rotation *
               Matrix4x4.CreateTranslation(center);
    }

    private static IconCamera CreateCamera(
        SceneBounds bounds,
        Matrix4x4 modelTransform,
        int width,
        int height,
        ItemIconSettings settings)
    {
        Vector3 size = bounds.Maximum - bounds.Minimum;
        Vector3 center = bounds.Center;

        float radius = bounds.Radius;

        if (!float.IsFinite(radius) ||
            !float.IsFinite(center.X) ||
            !float.IsFinite(center.Y) ||
            !float.IsFinite(center.Z) ||
            radius <= 0f ||
            size.X < 0f ||
            size.Y < 0f ||
            size.Z < 0f)
        {
            throw new InvalidDataException(
                "Invalid item model bounds.");
        }

        radius = Math.Max(radius, MinimumRadius);

        float yaw = size.X >= size.Z
            ? 0.18f
            : MathF.PI * 0.5f - 0.18f;

        const float pitch = -0.16f;

        var forward = new Vector3(
            MathF.Sin(yaw) * MathF.Cos(pitch),
            MathF.Sin(pitch),
            MathF.Cos(yaw) * MathF.Cos(pitch));

        float distance = radius * 3f + 0.05f;

        Vector3 position = center - forward * distance;

        Matrix4x4 view = Matrix4x4.CreateLookAtLeftHanded(
            position,
            center,
            Vector3.UnitY);

        SceneBounds projected = bounds.Transform(
            modelTransform * view);

        Vector3 projectedSize =
            projected.Maximum - projected.Minimum;

        float aspect = width / (float)height;

        float viewHeight = Math.Max(
            projectedSize.Y,
            projectedSize.X / aspect);

        viewHeight = Math.Max(
            viewHeight * Padding / settings.Scale,
            0.001f);

        float viewWidth = viewHeight * aspect;

        float near = Math.Max(
            0.001f,
            distance - radius * 1.5f);

        float far = distance + radius * 1.5f + 0.1f;

        Matrix4x4 projection =
            Matrix4x4.CreateOrthographicLeftHanded(
                viewWidth,
                viewHeight,
                near,
                far);

        Matrix4x4 offset = Matrix4x4.CreateTranslation(
            settings.OffsetX * 2f,
            settings.OffsetY * 2f,
            0f);

        return new IconCamera(
            position,
            view * projection * offset);
    }

    private static byte[] ReadPixels(
        DeviceContext context,
        Texture2D staging,
        int width,
        int height)
    {
        int stride = checked(width * 4);

        byte[] pixels = new byte[
            checked(stride * height)];

        var mapped = context.MapSubresource(
            staging,
            0,
            MapMode.Read,
            SharpDX.Direct3D11.MapFlags.None);

        try
        {
            if (mapped.RowPitch < stride)
            {
                throw new InvalidDataException(
                    "Invalid icon readback row pitch.");
            }

            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(
                    IntPtr.Add(
                        mapped.DataPointer,
                        y * mapped.RowPitch),

                    pixels,
                    y * stride,
                    stride);
            }
        }
        finally
        {
            context.UnmapSubresource(
                staging,
                0);
        }

        return pixels;
    }

    private static void ConvertToStraightAlpha(
        byte[] pixels)
    {
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int alpha = pixels[i + 3];

            if (alpha == 255)
            {
                continue;
            }

            if (alpha == 0)
            {
                pixels[i] = 0;
                pixels[i + 1] = 0;
                pixels[i + 2] = 0;

                continue;
            }

            pixels[i] = Unpremultiply(
                pixels[i],
                alpha);

            pixels[i + 1] = Unpremultiply(
                pixels[i + 1],
                alpha);

            pixels[i + 2] = Unpremultiply(
                pixels[i + 2],
                alpha);
        }

        static byte Unpremultiply(
            byte value,
            int alpha)
        {
            return (byte)Math.Min(
                255,
                (value * 255 + alpha / 2) / alpha);
        }
    }

    private sealed record IconCamera(
        Vector3 Position,
        Matrix4x4 ViewProjection);
}
