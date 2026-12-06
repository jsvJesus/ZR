using System.Security.Cryptography;
using System.Text.Json;

namespace Network.Data;

public sealed record PublicCatalogIdentity(
    string DataVersion,
    string CatalogVersion,
    string ManifestSha256)
{
    public static PublicCatalogIdentity Read(
        string root,
        CancellationToken cancellationToken = default)
    {
        root = Path.GetFullPath(root);

        string manifestPath = Path.Combine(
            root,
            "manifest.json");

        byte[] manifestBytes = File.ReadAllBytes(
            manifestPath);

        using JsonDocument manifest =
            JsonDocument.Parse(manifestBytes);

        JsonElement document = manifest.RootElement;

        if (document.GetProperty("schemaVersion").GetInt32() != 1 ||
            ReadString(document, "audience") != "public-display" ||
            ReadString(document, "format") != "display-json-v1")
        {
            throw new InvalidDataException(
                "Invalid public data manifest.");
        }

        string dataVersion =
            ReadString(document, "dataVersion");

        string catalogVersion =
            ReadString(document, "catalogVersion");

        if (!IsSha256(dataVersion))
        {
            throw new InvalidDataException(
                "Invalid public data version.");
        }

        HashSet<string> verifiedFiles = new(
            StringComparer.OrdinalIgnoreCase);

        foreach (JsonElement entry in
                 document.GetProperty("files").EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relativePath = ReadString(
                entry,
                "path");

            string expectedHash = ReadString(
                entry,
                "sha256");

            if (!verifiedFiles.Add(relativePath))
            {
                throw new InvalidDataException(
                    $"Duplicate public file: {relativePath}");
            }

            if (!IsSha256(expectedHash))
            {
                throw new InvalidDataException(
                    $"Invalid file hash: {relativePath}");
            }

            string path = ResolvePath(
                root,
                relativePath);

            using FileStream stream =
                File.OpenRead(path);

            string actualHash = Convert.ToHexString(
                SHA256.HashData(stream));

            if (!actualHash.Equals(
                    expectedHash,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    $"Public file checksum mismatch: {relativePath}");
            }
        }

        if (!verifiedFiles.Contains("packs/display/items.json") ||
            !verifiedFiles.Contains("packs/display/categories.json"))
        {
            throw new InvalidDataException(
                "The public item catalog is incomplete.");
        }

        string manifestHash = Convert.ToHexString(
            SHA256.HashData(manifestBytes))
            .ToLowerInvariant();

        return new PublicCatalogIdentity(
            dataVersion,
            catalogVersion,
            manifestHash);
    }

    public static bool IsSha256(string? value)
    {
        return value != null &&
               value.Length == 64 &&
               value.All(Uri.IsHexDigit);
    }

    private static string ResolvePath(
        string root,
        string relativePath)
    {
        if (Path.IsPathRooted(relativePath) ||
            relativePath.Contains('\\') ||
            relativePath.Contains(':'))
        {
            throw new InvalidDataException(
                $"Invalid public file path: {relativePath}");
        }

        string path = root;

        foreach (string segment in relativePath.Split('/'))
        {
            if (string.IsNullOrWhiteSpace(segment) ||
                segment is "." or ".." ||
                segment.EndsWith('.') ||
                segment.EndsWith(' ') ||
                segment.IndexOfAny(
                    Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new InvalidDataException(
                    $"Invalid public file path: {relativePath}");
            }

            path = Path.Combine(path, segment);

            FileAttributes attributes =
                File.GetAttributes(path);

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(
                    $"Public data links are not allowed: {relativePath}");
            }
        }

        return Path.GetFullPath(path);
    }

    private static string ReadString(
        JsonElement element,
        string property)
    {
        string? value =
            element.GetProperty(property).GetString();

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException(
                $"Invalid manifest property: {property}");
        }

        return value;
    }
}
