using System.Security.Cryptography;
using System.Text.Json;
using ZoneReborn.World.Assets;

namespace ZoneReborn.World.Data;

/// <summary>Validated, explicitly approved public subsystem data. No SDK fallback.</summary>
public static class SubsystemData
{
    public static object? Read(AssetPaths assets, string relativePath, CancellationToken cancellationToken = default)
    {
        string root = Path.Combine(assets.Root, "data");
        string manifestPath = Path.Combine(root, "manifest.json");
        string path = TypedJson.ResolveChildPath(root, relativePath);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
            JsonElement header = manifest.RootElement;
            if (header.GetProperty("schemaVersion").GetInt32() != 1 ||
                header.GetProperty("format").GetString() != "typed-json-v1" ||
                header.GetProperty("audience").GetString() != "public" ||
                header.GetProperty("policy").GetString() != "explicit-public-allowlist-v1" ||
                header.GetProperty("dataVersion").GetString() is not { Length: 64 })
                throw new InvalidDataException("Unsupported public subsystem manifest.");

            JsonElement[] matches = header.GetProperty("files").EnumerateArray()
                .Where(file => file.GetProperty("path").GetString() == relativePath).ToArray();
            if (matches.Length != 1)
                throw new InvalidDataException($"Expected one manifest entry for {relativePath}.");
            JsonElement entry = matches[0];
            // An unreviewed SDK configuration must never become public merely
            // because someone added a manifest entry or renamed a source file.
            if (relativePath != "cameras/tracker_global.json" ||
                entry.GetProperty("sourcePath").GetString() != "sdk/scripts/common/data/items_pyson/tracker_global.pyson" ||
                entry.GetProperty("subsystem").GetString() != "cameras" ||
                entry.GetProperty("activation").GetString() != "runtime-camera")
                throw new InvalidDataException("Subsystem file is outside the approved public allowlist.");
            string expected = entry.GetProperty("sha256").GetString() ?? "";
            string actual = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new InvalidDataException($"Checksum mismatch; expected {expected}, found {actual}.");
            string schema = entry.GetProperty("schema").GetString() ?? "";
            if (schema != "schemas/cameras.schema.json")
                throw new InvalidDataException("Camera schema is outside the approved public allowlist.");
            string schemaPath = TypedJson.ResolveChildPath(root, schema);
            string schemaHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(schemaPath))).ToLowerInvariant();
            if (entry.GetProperty("schemaSha256").GetString() != schemaHash)
                throw new InvalidDataException($"{schemaPath}: schema checksum mismatch.");
            return TypedJson.Read(path, cancellationToken);
        }
        catch (Exception error) when (error is IOException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new InvalidDataException($"{path} (manifest {manifestPath}): {error.Message}", error);
        }
    }
}
