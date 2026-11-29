using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Runtime.Viewport.Scene;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Textures.Dds;

namespace Runtime.UI.Inventory
{
    internal sealed class InventoryTextures
    {
        private readonly AssetPaths _assets;

        private readonly Dictionary<string, string?> _cache =
            new(StringComparer.OrdinalIgnoreCase);

        public InventoryTextures(AssetPaths assets)
        {
            _assets = assets;
        }

        public Dictionary<string, string?> ReadInterface()
        {
            return new Dictionary<string, string?>
            {
                ["frame"] = Get(
                    "soGUI/frame/tt_frame_2.dds", true),

                ["cell"] = Get(
                    "soGUI/items/cell.dds", true),

                ["background"] = Get(
                    "soGUI/frame/equipment/background.dds"),

                ["broken"] = Get(
                    "soGUI/items/broken.dds"),

                ["locked"] = Get(
                    "soGUI/maps/Icons/equipment/locked.dds"),

                ["close"] = Get(
                    "soGUI/elements/closeBox.dds", false, true),

                ["weight"] = Get(
                    "soGUI/frame/inventory/weight.dds"),

                ["slots"] = Get(
                    "soGUI/frame/inventory/slots.dds"),

                ["quickCell"] = Get(
                    "soGUI/frame/quick_access/cell.dds"),

                ["quickHover"] = Get(
                    "soGUI/frame/quick_access/cell_hover.dds"),

                ["quickShelf"] = Get(
                    "soGUI/frame/quick_access/shelf.dds"),

                ["helmet"] = EquipmentIcon("head"),
                ["mask"] = EquipmentIcon("mask"),
                ["shirt"] = EquipmentIcon("shirt"),
                ["pants"] = EquipmentIcon("pants"),
                ["boots"] = EquipmentIcon("boots"),
                ["hands"] = EquipmentIcon("hands"),
                ["armor"] = EquipmentIcon("armor"),
                ["backpack"] = EquipmentIcon("backpack"),
                ["primary"] = EquipmentIcon("weapon_main"),
                ["secondary"] = EquipmentIcon("weapon_pistol"),
                ["gadget"] = EquipmentIcon("add_gadget")
            };
        }

        private string? EquipmentIcon(string name)
        {
            return Get(
                $"soGUI/maps/Icons/equipment/icon_equip_{name}.dds");
        }

        public string? Get(
            string relativePath,
            bool frame = false,
            bool firstSquare = false)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            string key =
                $"{relativePath}|{frame}|{firstSquare}";

            if (_cache.TryGetValue(key, out string? cached))
            {
                return cached;
            }

            string? result = null;

            try
            {
                string path = AssetPathResolver.Resolve(
                    _assets.Root,
                    relativePath);

                if (File.Exists(path))
                {
                    DdsImage image = DdsReader.Read(path);

                    byte[] pixels =
                        SceneTextureMips.DecodeTopLevel(image);

                    int width = image.Width;
                    int height = image.Height;

                    if (frame && height == width * 8)
                    {
                        pixels = BuildFrame(pixels, width);

                        width *= 3;
                        height = width;
                    }
                    else if (firstSquare && height >= width)
                    {
                        Array.Resize(
                            ref pixels,
                            width * width * 4);

                        height = width;
                    }

                    result = EncodePng(
                        pixels,
                        width,
                        height);
                }
                else
                {
                    Trace.WriteLine(
                        $"Inventory texture not found: {path}");
                }
            }
            catch (Exception exception) when (
                exception is IOException or
                ArgumentException or
                NotSupportedException or
                InvalidDataException)
            {
                Trace.WriteLine(
                    $"Inventory texture {relativePath}: " +
                    exception.Message);
            }

            _cache[key] = result;

            return result;
        }

        private static byte[] BuildFrame(
            byte[] source,
            int size)
        {
            int width = size * 3;

            var result = new byte[
                width * width * 4];

            int[] tiles =
            [
                0, 4, 2,
                7, -1, 6,
                1, 5, 3
            ];

            int centerOffset =
                (size * size + size / 2) * 4;

            for (int index = 0;
                 index < tiles.Length;
                 index++)
            {
                int tile = tiles[index];

                int destinationX =
                    index % 3 * size;

                int destinationY =
                    index / 3 * size;

                for (int y = 0; y < size; y++)
                {
                    int destination =
                        ((destinationY + y) * width +
                         destinationX) * 4;

                    if (tile >= 0)
                    {
                        int sourceOffset =
                            (tile * size + y) * size * 4;

                        Buffer.BlockCopy(
                            source,
                            sourceOffset,
                            result,
                            destination,
                            size * 4);
                    }
                    else
                    {
                        for (int x = 0; x < size; x++)
                        {
                            Buffer.BlockCopy(
                                source,
                                centerOffset,
                                result,
                                destination + x * 4,
                                4);
                        }
                    }
                }
            }

            return result;
        }

        private static string EncodePng(
            byte[] pixels,
            int width,
            int height)
        {
            using var bitmap = new WriteableBitmap(
                new PixelSize(width, height),
                new Vector(96, 96),
                PixelFormat.Rgba8888,
                AlphaFormat.Unpremul);

            using (var framebuffer = bitmap.Lock())
            {
                int stride = width * 4;

                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(
                        pixels,
                        y * stride,
                        IntPtr.Add(
                            framebuffer.Address,
                            y * framebuffer.RowBytes),
                        stride);
                }
            }

            using var stream = new MemoryStream();

            bitmap.Save(stream);

            return "data:image/png;base64," +
                   Convert.ToBase64String(
                       stream.ToArray());
        }
    }
}
