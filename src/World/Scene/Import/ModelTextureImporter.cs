using System.Buffers.Binary;
using System.Security.Cryptography;
using Assimp;
using StbImageSharp;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Textures.Dds;

namespace ZoneReborn.World.Scene.Import;

internal sealed partial class ModelTextureImporter
{
    private readonly string _destination;
    private readonly string[] _searchRoots;
    private readonly CancellationToken _token;
    private readonly Dictionary<string, string> _resolved = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _outputs = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, List<string>>? _fileIndex;

    public int TextureCount => _outputs.Count;

    public ModelTextureImporter(AssetPaths assets, IEnumerable<string> extraRoots, CancellationToken token,
        string? destination = null)
    {
        _destination = destination ?? Path.Combine(assets.Models2, "Tex");
        _token = token;
        _searchRoots = new[] { assets.ImportModels }.Concat(extraRoots)
            .Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public string Import(Assimp.Scene scene, string model, string reference)
    {
        _token.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(reference)) throw new InvalidDataException("Пустая ссылка на текстуру FBX.");
        string key = model + "\n" + reference;
        if (_resolved.TryGetValue(key, out string? cached)) return cached;
        EmbeddedTexture? embedded = scene.GetEmbeddedTexture(reference);
        byte[] bytes;
        string name;
        if (embedded != null)
        {
            name = string.IsNullOrWhiteSpace(embedded.Filename) ? "embedded" + reference.TrimStart('*') : embedded.Filename;
            if (embedded.IsCompressed)
                bytes = ToDds(embedded.CompressedData);
            else
            {
                var rgba = new byte[checked(embedded.Width * embedded.Height * 4)];
                if (embedded.NonCompressedData.Length != rgba.Length / 4)
                    throw new InvalidDataException("Некорректная встроенная текстура FBX.");
                for (int index = 0; index < embedded.NonCompressedData.Length; index++)
                {
                    if ((index & 4095) == 0) _token.ThrowIfCancellationRequested();
                    var pixel = embedded.NonCompressedData[index];
                    rgba[index * 4] = pixel.R; rgba[index * 4 + 1] = pixel.G;
                    rgba[index * 4 + 2] = pixel.B; rgba[index * 4 + 3] = pixel.A;
                }
                bytes = RgbaDds(embedded.Width, embedded.Height, rgba);
            }
        }
        else
        {
            string source = Resolve(model, reference);
            name = source;
            bytes = ToDds(File.ReadAllBytes(source));
        }
        _token.ThrowIfCancellationRequested();
        string basename = Path.GetFileNameWithoutExtension(name.Replace('\\', '/'));
        var invalid = Path.GetInvalidFileNameChars();
        basename = new string(basename.Select(character => invalid.Contains(character) ? '_' : character).ToArray());
        if (string.IsNullOrWhiteSpace(basename)) basename = "texture";
        if (basename.Length > 80) basename = basename[..80];
        string hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        string destination = AssetPathResolver.Resolve(_destination, $"{basename}-{hash}.dds");
        Publish(destination, bytes);
        _outputs.Add(destination);
        _resolved.Add(key, destination);
        return destination;
    }

    internal string ImportWhite()
    {
        _token.ThrowIfCancellationRequested();
        string destination = AssetPathResolver.Resolve(_destination, "white.dds");
        Publish(destination, RgbaDds(1, 1, [255, 255, 255, 255]));
        _outputs.Add(destination);
        return destination;
    }

    private string Resolve(string model, string reference)
    {
        _token.ThrowIfCancellationRequested();
        string path = reference.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        if (reference.StartsWith("file:", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(reference, UriKind.Absolute, out var uri) && uri.IsFile) path = uri.LocalPath;
        string directory = Path.GetDirectoryName(model)!;
        string name = Path.GetFileName(path);
        // An existing explicit path is authoritative. Stale authoring paths fall
        // through to suffix matching; never select the first basename match.
        string exact = Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(directory, path));
        if (File.Exists(exact)) return Path.GetFullPath(exact);
        var candidates = new List<string> { Path.Combine(directory, name), Path.Combine(directory, "Tex", name),
            Path.Combine(directory, "textures", name), Path.Combine(directory, Path.GetFileNameWithoutExtension(model) + ".fbm", name) };
        foreach (string root in _searchRoots)
        {
            if (!Path.IsPathRooted(path)) candidates.Add(Path.GetFullPath(Path.Combine(root, path)));
            candidates.Add(Path.Combine(root, name));
        }
        var matches = candidates.Where(File.Exists).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (matches.Count == 0 || !name.Equals(path, StringComparison.OrdinalIgnoreCase))
        {
            BuildIndex(directory);
            matches = matches.Concat(_fileIndex!.GetValueOrDefault(name) ?? [])
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        // FBX exporters often retain a TGA reference for a shipped DDS.
        string extension = Path.GetExtension(name);
        if (matches.Count == 0 && (extension.Length == 0 || new[] { ".tga", ".bmp", ".png", ".jpg", ".jpeg", ".tif", ".tiff" }
            .Contains(extension, StringComparer.OrdinalIgnoreCase)))
            return Resolve(model, Path.ChangeExtension(path, ".dds"));
        if (matches.Count > 0)
        {
            int best = matches.Max(candidate => MatchingSuffix(candidate, path));
            matches = matches.Where(candidate => MatchingSuffix(candidate, path) == best).ToList();
            if (matches.Count == 1) return matches[0];
            throw new InvalidDataException($"Неоднозначная текстура {reference}: {string.Join("; ", matches.Take(5))}. " +
                "Выберите более точную папку текстур.");
        }
        throw new FileNotFoundException($"Не найдена текстура {reference}. Выберите папку текстур и повторите импорт.", reference);
    }

    private static int MatchingSuffix(string candidate, string reference)
    {
        string[] a = candidate.Replace('\\', '/').Split('/'), b = reference.Replace('\\', '/').Split('/');
        int count = 0;
        while (count < Math.Min(a.Length, b.Length) && a[^(count + 1)].Equals(b[^(count + 1)], StringComparison.OrdinalIgnoreCase)) count++;
        return count;
    }

    private readonly HashSet<string> _indexedRoots = new(StringComparer.OrdinalIgnoreCase);

    private void BuildIndex(string modelDirectory)
    {
        _fileIndex ??= new(StringComparer.OrdinalIgnoreCase);
        foreach (string root in _searchRoots.Append(modelDirectory).Where(Directory.Exists))
        {
            if (!_indexedRoots.Add(root)) continue;
            foreach (string file in Directory.EnumerateFiles(root, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint
            }))
            {
                _token.ThrowIfCancellationRequested();
                string name = Path.GetFileName(file);
                if (!_fileIndex.TryGetValue(name, out var matches)) _fileIndex.Add(name, matches = []);
                if (!matches.Contains(file, StringComparer.OrdinalIgnoreCase)) matches.Add(file);
            }
        }
    }

    private void Publish(string destination, byte[] bytes, bool validateDds = true) =>
        PublishFile(destination, bytes, _token, validateDds);

    internal static void PublishFile(string destination, byte[] bytes, CancellationToken token, bool validateDds = true)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if (File.Exists(destination))
        {
            // Content-addressed files are immutable. Detect manually damaged assets.
            if (!SHA256.HashData(File.ReadAllBytes(destination)).AsSpan().SequenceEqual(SHA256.HashData(bytes)))
                throw new InvalidDataException($"Повреждена ранее импортированная текстура: {destination}");
            return;
        }
        string temporary = destination + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllBytes(temporary, bytes);
            if (validateDds) _ = DdsReader.Read(temporary); // Reject images the renderer cannot load before publishing the model.
            token.ThrowIfCancellationRequested();
            File.Move(temporary, destination);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    internal static byte[] ToDds(byte[] bytes)
    {
        if (bytes.Length >= 4 && BinaryPrimitives.ReadUInt32LittleEndian(bytes) == 0x20534444) return bytes;
        var image = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlueAlpha);
        return RgbaDds(image.Width, image.Height, image.Data);
    }

    internal static byte[] RgbaDds(int width, int height, byte[] rgba)
    {
        if (width <= 0 || height <= 0 || width > 16384 || height > 16384 || rgba.Length != checked(width * height * 4))
            throw new InvalidDataException("Некорректный размер текстуры.");
        var bytes = new byte[checked(128 + rgba.Length)];
        Put(0, 0x20534444); Put(4, 124); Put(8, 0x100F);
        Put(12, (uint)height); Put(16, (uint)width); Put(20, (uint)(width * 4));
        Put(76, 32); Put(80, 0x41); Put(88, 32);
        Put(92, 0x000000FF); Put(96, 0x0000FF00); Put(100, 0x00FF0000); Put(104, 0xFF000000);
        Put(108, 0x1000);
        rgba.CopyTo(bytes, 128);
        return bytes;

        void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset, 4), value);
    }
}
