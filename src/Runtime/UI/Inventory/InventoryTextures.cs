using ZoneReborn.World.Items;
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

                ["metal"] = Get(
                    "textures/materials/metal/metal_scrath_tile.dds"),

                ["creditsIcon"] = Get(
                    "soGUI/frame/inventory/moneyIcon.dds"),

                ["goldIcon"] = Get(
                    "soGUI/frame/inventory/gold.dds"),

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

                ["storage"] = Get("soGUI/frame/inventory/storage.dds"),
                ["trash"] = Get("soGUI/frame/inventory/trashcan.dds"),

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
                ["headphones"] = Get(
                    "soGUI/maps/Icons/clothing/headphones/gamma.dds"),
                ["vest"] = Get(
                    "soGUI/maps/Icons/clothing/vest/icon_chicom.dds"),
                ["melee"] = Get(
                    "soGUI/maps/Icons/gadjets/knifes/knife_m9.dds"),
                ["gadget"] = EquipmentIcon("add_gadget")
            };
        }

        private string? EquipmentIcon(string name)
        {
            return Get(
                $"soGUI/maps/Icons/equipment/icon_equip_{name}.dds");
        }

        public string? ItemIcon(ItemDefinition definition) =>
            Get($"ui/items/generated/item_{definition.TypeId}.png") ??
            Get($"items/item_{definition.TypeId}.png") ??
            Get(definition.IconPath, trimTransparent: true) ??
            Get(definition.ShopIconPath, trimTransparent: true);

        public string? Get(
            string relativePath,
            bool frame = false,
            bool firstSquare = false,
            bool trimTransparent = false)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            string key =
                $"{relativePath}|{frame}|{firstSquare}|{trimTransparent}";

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
                    if (!Path.GetExtension(path).Equals(
                            ".dds", StringComparison.OrdinalIgnoreCase))
                    {
                        using var bitmap = new Bitmap(path);
                        using var stream = new MemoryStream();
                        bitmap.Save(stream);
                        result = "data:image/png;base64," +
                            Convert.ToBase64String(stream.ToArray());
                        _cache[key] = result;
                        return result;
                    }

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

                    if (trimTransparent)
                    {
                        pixels = TrimTransparent(pixels, ref width, ref height);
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

        private static byte[] TrimTransparent(byte[] pixels, ref int width, ref int height)
        {
            int left = width;
            int top = height;
            int right = -1;
            int bottom = -1;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[(y * width + x) * 4 + 3] <= 8)
                        continue;

                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = Math.Max(bottom, y);
                }
            }

            if (right < left || bottom < top)
                return pixels;

            int croppedWidth = right - left + 1;
            int croppedHeight = bottom - top + 1;
            var cropped = new byte[croppedWidth * croppedHeight * 4];
            for (int y = 0; y < croppedHeight; y++)
            {
                Buffer.BlockCopy(pixels, ((top + y) * width + left) * 4,
                    cropped, y * croppedWidth * 4, croppedWidth * 4);
            }

            width = croppedWidth;
            height = croppedHeight;
            return cropped;
        }

        internal static string EncodePng(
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
