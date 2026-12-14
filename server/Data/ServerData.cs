using System.Security.Cryptography;
using System.Text.Json;
using Serilog;
using Server.Configuration;
using Network.Data;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Data;

namespace Server.Data;

internal sealed class ServerData
{
    public string Root { get; }
    public string PrivateDataRoot { get; }
    public string DataVersion { get; }
    public string CatalogVersion { get; }
    public string PublicManifestSha256 { get; }
    public ItemDatabase Items { get; }

    private ServerData(
        string root,
        string dataVersion,
        string catalogVersion,
        string publicManifestSha256,
        ItemDatabase items)
    {
        Root = root;
        PrivateDataRoot = Path.Combine(root, "Data");

        DataVersion = dataVersion;
        CatalogVersion = catalogVersion;
        PublicManifestSha256 = publicManifestSha256;

        Items = items;
    }

    public static ServerData Load(
        ServerSettings settings,
        CancellationToken cancellationToken)
    {
        string root = CatalogPublication.ResolvePackageRoot(AssetPaths.FromApplication(), settings.GetDataRoot(), serverAudience: true);

        Log.Information(
            "Loading server data from {Root}",
            root);

        string manifestPath = Path.Combine(
            root,
            "manifest.json");

        if (!File.Exists(manifestPath))
        {
            throw new FileNotFoundException(
                "Published server data package was not found.",
                manifestPath);
        }

        using JsonDocument manifest =
            JsonDocument.Parse(File.ReadAllBytes(manifestPath));

        JsonElement document = manifest.RootElement;

        if (document.GetProperty("schemaVersion").GetInt32() != 1)
        {
            throw new InvalidDataException(
                "Unsupported server data schema.");
        }

        if (ReadString(document, "audience") != "server" ||
            ReadString(document, "format") != "typed-json-v2")
        {
            throw new InvalidDataException(
                "The supplied data package is not a server package.");
        }

        string dataVersion =
            ReadString(document, "dataVersion");

        string catalogVersion =
            ReadString(document, "catalogVersion");

        string publicManifestSha256 =
            ReadString(document, "publicManifestSha256");

        if (!PublicCatalogIdentity.IsSha256(publicManifestSha256))
        {
            throw new InvalidDataException(
                "Invalid public catalog manifest hash.");
        }

        HashSet<string> verifiedFiles = VerifyFiles(
            root,
            document.GetProperty("files"),
            cancellationToken);

        RequireFile(
            verifiedFiles,
            "packs/items/manifest.json");

        RequireFile(
            verifiedFiles,
            "packs/items/integration.json");

        RequireFile(
            verifiedFiles,
            "Data/manifest.json");

        string packsRoot = Path.Combine(
            root,
            "packs");

        ValidateItemManifest(
            packsRoot,
            catalogVersion);

        cancellationToken.ThrowIfCancellationRequested();

        AssetPaths assets = new(packsRoot);

        AssetPaths localizationAssets =
            AssetPaths.FromApplication();

        Log.Information(
            "Loading item localization from {Path}",
            Path.Combine(localizationAssets.Root, "local"));

        ItemDatabase database = ItemDatabase.ReadForServer(
            assets,
            localizationAssets,
            cancellationToken);

        if (database.AllItems.Count == 0)
        {
            throw new InvalidDataException(
                "The item catalog is empty.");
        }

        Log.Information(
            "Verified {FileCount} server data files",
            verifiedFiles.Count);

        Log.Information(
            "Data version: {DataVersion}",
            dataVersion);

        Log.Information(
            "Catalog version: {CatalogVersion}",
            catalogVersion);

        Log.Information(
            "Item catalog: {Total} total, {Spawnable} spawnable",
            database.AllItems.Count,
            database.Count);

        foreach (ItemClass itemClass in Enum.GetValues<ItemClass>())
        {
            int total = database.AllItems.Count(
                item => item.Class == itemClass);

            int spawnable =
                database.FindClass(itemClass).Count;

            Log.Information(
                "{ItemClass}: {Total} total, {Spawnable} spawnable",
                itemClass,
                total,
                spawnable);
        }

        foreach (string warning in database.Warnings)
        {
            Log.Warning(
                "Item catalog: {Warning}",
                warning);
        }

        Log.Information(
            "Catalog initialized with {WarningCount} warnings",
            database.Warnings.Count);

        Log.Information(
            "Expected public manifest SHA-256: {Hash}",
            publicManifestSha256);

        return new ServerData(
            root,
            dataVersion,
            catalogVersion,
            publicManifestSha256,
            database);
    }

    private static HashSet<string> VerifyFiles(
        string root,
        JsonElement files,
        CancellationToken cancellationToken)
    {
        HashSet<string> verifiedFiles = new(
            StringComparer.Ordinal);

        foreach (JsonElement entry in files.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relativePath =
                ReadString(entry, "path");

            string expectedHash =
                ReadString(entry, "sha256");

            if (!verifiedFiles.Add(relativePath))
            {
                throw new InvalidDataException(
                    $"Duplicate data file: {relativePath}");
            }

            if (expectedHash.Length != 64 ||
                !expectedHash.All(Uri.IsHexDigit))
            {
                throw new InvalidDataException(
                    $"Invalid SHA-256 hash: {relativePath}");
            }

            string fullPath = ResolvePackagePath(
                root,
                relativePath);

            using FileStream stream =
                File.OpenRead(fullPath);

            string actualHash = Convert.ToHexString(
                SHA256.HashData(stream));

            if (!actualHash.Equals(
                    expectedHash,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    $"Data file checksum mismatch: {relativePath}");
            }
        }

        return verifiedFiles;
    }

    private static string ResolvePackagePath(
        string root,
        string relativePath)
    {
        if (Path.IsPathRooted(relativePath) ||
            relativePath.Contains('\\') ||
            relativePath.Contains(':'))
        {
            throw new InvalidDataException(
                $"Invalid package path: {relativePath}");
        }

        string[] segments = relativePath.Split('/');

        if (segments.Any(segment =>
                segment.Length == 0 ||
                segment is "." or ".."))
        {
            throw new InvalidDataException(
                $"Invalid package path: {relativePath}");
        }

        string fullPath = root;

        foreach (string segment in segments)
        {
            fullPath = Path.Combine(
                fullPath,
                segment);

            FileAttributes attributes =
                File.GetAttributes(fullPath);

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(
                    $"Package links are not allowed: {relativePath}");
            }
        }

        return Path.GetFullPath(fullPath);
    }

    private static void ValidateItemManifest(
        string packsRoot,
        string expectedVersion)
    {
        string path = Path.Combine(
            packsRoot,
            "items",
            "manifest.json");

        using JsonDocument manifest =
            JsonDocument.Parse(File.ReadAllBytes(path));

        JsonElement document = manifest.RootElement;

        if (ReadString(document, "packageKind") != "server" ||
            document.GetProperty("schemaVersion").GetInt32() != 2 ||
            ReadString(document, "catalogFormat") != "typed-json-v2" ||
            ReadString(document, "status") != "active")
        {
            throw new InvalidDataException(
                "An authoritative server item catalog is required.");
        }

        if (ReadString(document, "catalogVersion") != expectedVersion)
        {
            throw new InvalidDataException(
                "Server data and item catalog versions do not match.");
        }
    }

    private static void RequireFile(
        HashSet<string> files,
        string path)
    {
        if (!files.Contains(path))
        {
            throw new InvalidDataException(
                $"Required server data file is missing: {path}");
        }
    }

    private static string ReadString(
        JsonElement element,
        string property)
    {
        if (!element.TryGetProperty(
                property,
                out JsonElement value))
        {
            throw new InvalidDataException(
                $"Required manifest property is missing: {property}. " +
                "Republish server and public data packages.");
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException(
                $"Invalid manifest property type: {property}");
        }

        string? result = value.GetString();

        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidDataException(
                $"Invalid manifest property: {property}");
        }

        return result;
    }
}
