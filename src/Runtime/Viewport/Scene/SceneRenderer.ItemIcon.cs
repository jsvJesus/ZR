using System.Numerics;
using Runtime.Viewport.Terrain;
using SharpDX.Direct3D11;
using ZoneReborn.World.Scene;
using ZoneReborn.World.Textures.Dds;

namespace Runtime.Viewport.Scene;

internal sealed partial class SceneRenderer
{
    private const int ItemIconTextureLimit = 2048;

    internal void RenderItemIcon(
        SceneModel source,
        Vector3 cameraPosition,
        Matrix4x4 viewProjection,
        CancellationToken cancellationToken = default,
        Matrix4x4? modelTransform = null,
        float exposure = 1f)
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);

        if (!_itemIconMode)
        {
            throw new InvalidOperationException(
                "The scene renderer is not in item icon mode.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        using var resources = new ModelResources(
            _device,
            source,
            GeometryBytes(source));

        if (resources.Meshes.Count == 0)
        {
            throw new InvalidDataException(
                $"Model contains no renderable meshes: {source.File}");
        }

        foreach (var mesh in resources.Meshes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            LoadItemIconTexture(
                mesh.Material.Diffuse,
                cancellationToken);

            LoadItemIconTexture(
                mesh.Material.Normal,
                cancellationToken);
            LoadItemIconTexture(mesh.Material.XRay?.BumpPath ?? "", cancellationToken);
            LoadItemIconTexture(mesh.Material.XRay?.CorrectionPath ?? "", cancellationToken);
        }

        _context.MapSubresource(
            _instances,
            MapMode.WriteDiscard,
            SharpDX.Direct3D11.MapFlags.None,
            out SharpDX.DataStream stream);

        try
        {
            using (stream)
            {
                stream.WriteRange(
                    new[] { modelTransform ?? Matrix4x4.Identity });
            }
        }
        finally
        {
            _context.UnmapSubresource(
                _instances,
                0);
        }

        BindPipeline();

        try
        {
            _context.OutputMerger.SetDepthStencilState(
                _depth);

            _context.OutputMerger.SetBlendState(null);

            foreach (var mesh in resources.Meshes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (mesh.Material.Transparent)
                {
                    continue;
                }

                Draw(
                    mesh,
                    start: 0,
                    count: 1,
                    mirrored: false,
                    camera: cameraPosition,
                    viewProjection: viewProjection,
                    itemIconExposure: exposure);
            }

            _context.OutputMerger.SetDepthStencilState(
                _depthRead);

            _context.OutputMerger.SetBlendState(
                _alpha);

            foreach (var mesh in resources.Meshes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!mesh.Material.Transparent)
                {
                    continue;
                }

                Draw(
                    mesh,
                    start: 0,
                    count: 1,
                    mirrored: false,
                    camera: cameraPosition,
                    viewProjection: viewProjection,
                    itemIconExposure: exposure);
            }
        }
        finally
        {
            ResetBindings();
        }
    }

    private void LoadItemIconTexture(
        string path,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            _textures.ContainsKey(path))
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        TextureDecoder.Wait(cancellationToken);

        DdsImage image;

        try
        {
            image = SelectMips(
                DdsReader.Read(path),
                ItemIconTextureLimit);

            image = SceneTextureMips.Complete(
                image,
                cancellationToken);
        }
        finally
        {
            TextureDecoder.Release();
        }

        long bytes = image.MipLevels.Sum(
            mip => mip.Data.LongLength);

        if (bytes > TextureCacheBytes - _textureBytes)
        {
            throw new InvalidDataException(
                "Item icon texture memory budget exceeded.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var texture = new TerrainTexture(
            _device,
            image);

        try
        {
            _textures.Add(
                path,
                new TextureResources(
                    texture,
                    image,
                    bytes,
                    _frame));

            _textureBytes += bytes;
        }
        catch
        {
            texture.Dispose();

            throw;
        }
    }
}
