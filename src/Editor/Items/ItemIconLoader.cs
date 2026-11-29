using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Runtime.Viewport.Scene;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Textures.Dds;

namespace Editor.Items
{
    internal static class ItemIconLoader
    {
        public static WriteableBitmap? Load(
            AssetPaths assets,
            ItemDefinition item)
        {
            string path = item.ResolveIconPath(assets);

            if (string.IsNullOrWhiteSpace(path) ||
                !File.Exists(path))
            {
                return null;
            }

            DdsImage image = DdsReader.Read(path);

            byte[] pixels =
                SceneTextureMips.DecodeTopLevel(image);

            var bitmap = new WriteableBitmap(
                new PixelSize(
                    image.Width,
                    image.Height),
                new Vector(96, 96),
                PixelFormat.Rgba8888,
                AlphaFormat.Unpremul);

            try
            {
                using var framebuffer = bitmap.Lock();

                int sourceStride = image.Width * 4;

                for (int y = 0; y < image.Height; y++)
                {
                    IntPtr destination = IntPtr.Add(
                        framebuffer.Address,
                        y * framebuffer.RowBytes);

                    Marshal.Copy(
                        pixels,
                        y * sourceStride,
                        destination,
                        sourceStride);
                }

                return bitmap;
            }
            catch
            {
                bitmap.Dispose();

                throw;
            }
        }
    }
}
