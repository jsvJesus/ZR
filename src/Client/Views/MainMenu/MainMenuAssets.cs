using Avalonia.Media.Imaging;
using ZoneReborn.World.Assets;

namespace Client.Views.MainMenu
{
    internal sealed class MainMenuAssets : IDisposable
    {
        private readonly string _packsRoot;
        private readonly string _root;

        private readonly Dictionary<string, Bitmap> _cache =
            new(StringComparer.OrdinalIgnoreCase);

        private bool _disposed;

        public MainMenuAssets(AssetPaths assets)
        {
            _packsRoot = assets.Root;

            _root = Path.Combine(
                _packsRoot,
                "ui",
                "mainmenu");
        }

        public Bitmap Get(string relativePath)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            return Read(Path.Combine(_root, relativePath));
        }

        public Bitmap? GetBackground()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            string[] paths =
            [
                Path.Combine(_root, "background.png"),

                Path.Combine(
                    _packsRoot,
                    "ui",
                    "loading",
                    "background.png"),

                Path.Combine(
                    _packsRoot,
                    "ui",
                    "launcher",
                    "background.png")
            ];

            foreach (string path in paths)
            {
                if (File.Exists(path))
                {
                    return Read(path);
                }
            }

            return null;
        }

        private Bitmap Read(string path)
        {
            if (_cache.TryGetValue(path, out Bitmap? cached))
            {
                return cached;
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Main menu texture was not found.",
                    path);
            }

            Bitmap bitmap = new(path);

            _cache.Add(path, bitmap);

            return bitmap;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            foreach (Bitmap bitmap in _cache.Values)
            {
                bitmap.Dispose();
            }

            _cache.Clear();
        }
    }
}
