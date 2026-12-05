using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using ZoneReborn.World.Characters;

namespace DataAudit
{
    internal static class ItemCatalogExporter
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            MaxDepth = 512
        };

        private static readonly CatalogSource[] Sources =
        [
            new("AMMO", "definitions/ammo.json"),
            new("ARTIFACT", "definitions/artifacts.json"),
            new("BUFF", "definitions/consumables.json"),
            new("CLOTH", "definitions/clothing.json"),
            new("EXPLOSION", "definitions/explosives.json"),
            new("GADGET", "definitions/gadgets.json"),
            new("LOOT", "definitions/loot.json"),
            new("PART", "definitions/parts.json"),
            new("WEAPON", "definitions/weapons.json")
        ];

        public static int Run(string[] args)
        {
            Encoding.RegisterProvider(
                CodePagesEncodingProvider.Instance);

            string projectRoot = Path.GetFullPath(
                args.Length > 0 ? args[0] : ".");

            string itemsDirectory = Path.Combine(
                projectRoot,
                "bin",
                "packs",
                "items");

            string archiveDirectory = Path.Combine(
                projectRoot,
                "artifacts",
                "audit",
                "pyson-json-v2");

            string reportPath = Path.Combine(
                archiveDirectory,
                "migration-report.json");

            PysonMigrationReport report =
                ReadJson<PysonMigrationReport>(reportPath);

            if (report.SchemaVersion != 1 ||
                !report.IsComplete ||
                report.BlockedFiles != 0)
            {
                throw new InvalidDataException(
                    "PYSON migration is not complete.");
            }

            if (!Directory.Exists(itemsDirectory))
            {
                throw new DirectoryNotFoundException(
                    itemsDirectory);
            }

            Dictionary<long, string> itemIds = new();

            HashSet<long> effectIds = new();

            List<PendingCatalogFile> pending = new();

            List<CatalogManifestEntry> manifestEntries = new();

            foreach (CatalogSource source in Sources)
            {
                string sourceName =
                    $"bin/packs/items/{source.Name}.pyson";

                PysonArchiveDocument archive = ReadArchive(
                    projectRoot,
                    archiveDirectory,
                    report,
                    sourceName);

                int count = ValidateItems(
                    archive.Data,
                    source.Name,
                    itemIds);

                byte[] json = ItemJsonWriter.Write(
                    archive.Data);

                pending.Add(new PendingCatalogFile(
                    source.Target,
                    json));

                manifestEntries.Add(new CatalogManifestEntry(
                    source.Name,
                    source.Target,
                    sourceName,
                    archive.SourceSha256,
                    ComputeHash(json),
                    count));

                Console.WriteLine(
                    $"[Items] {source.Name,-12} {count}");
            }

            const string effectsSource =
                "bin/packs/items/effects.pyson";

            PysonArchiveDocument effects = ReadArchive(
                projectRoot,
                archiveDirectory,
                report,
                effectsSource);

            int effectsCount = ValidateEffects(
                effects.Data,
                effectIds);

            byte[] effectsJson = ItemJsonWriter.Write(
                effects.Data);

            pending.Add(new PendingCatalogFile(
                "effects.json",
                effectsJson));

            manifestEntries.Add(new CatalogManifestEntry(
                "EFFECTS",
                "effects.json",
                effectsSource,
                effects.SourceSha256,
                ComputeHash(effectsJson),
                effectsCount));

            byte[] manifestJson = CreateManifest(itemsDirectory, itemIds.Count, effectsCount, manifestEntries);

            pending.Add(new PendingCatalogFile(
                "manifest.json",
                manifestJson));

            ValidateOutputFiles(
                itemsDirectory,
                pending);

            BackupOverrides(
                projectRoot,
                itemsDirectory);

            foreach (PendingCatalogFile file in pending)
            {
                string target = Path.Combine(
                    itemsDirectory,
                    file.RelativePath);

                WriteNewFile(target, file.Content);

                Console.WriteLine(
                    $"[Exported] {file.RelativePath}");
            }

            Console.WriteLine();
            Console.WriteLine("========== ITEM CATALOG ==========");
            Console.WriteLine($"Item classes:      {Sources.Length}");
            Console.WriteLine($"Original items:    {itemIds.Count}");
            Console.WriteLine($"Effects:           {effectsCount}");
            Console.WriteLine($"System TypeID 0:   {itemIds.ContainsKey(0)}");
            Console.WriteLine($"Generated files:   {pending.Count}");
            Console.WriteLine("Validation:        Passed");
            Console.WriteLine("Complete:          True");
            Console.WriteLine("==================================");
            Console.WriteLine($"Catalog: {itemsDirectory}");

            return 0;
        }

        private static PysonArchiveDocument ReadArchive(
            string projectRoot,
            string archiveDirectory,
            PysonMigrationReport report,
            string sourcePath)
        {
            PysonMigrationEntry entry = report.Files.Single(
                file => string.Equals(
                    file.SourcePath.Replace('\\', '/'),
                    sourcePath,
                    StringComparison.OrdinalIgnoreCase));

            if (entry.Status != "Converted" ||
                entry.JsonPath == null)
            {
                throw new InvalidDataException(
                    $"Source was not converted: {sourcePath}");
            }

            string originalPath = Path.Combine(
                projectRoot,
                sourcePath);

            byte[] originalBytes =
                File.ReadAllBytes(originalPath);

            string originalHash =
                ComputeHash(originalBytes);

            if (!string.Equals(
                    originalHash,
                    entry.Sha256,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    $"Source has changed: {sourcePath}. " +
                    "Run PYSON migration again.");
            }

            string archivePath = Path.Combine(
                archiveDirectory,
                "objects",
                $"{originalHash}.json");

            PysonArchiveDocument archive =
                ReadJson<PysonArchiveDocument>(archivePath);

            if (archive.SchemaVersion != 1 ||
                archive.SourceSha256 != originalHash ||
                archive.SourceEncoding != entry.Encoding)
            {
                throw new InvalidDataException(
                    $"Invalid archive: {archivePath}");
            }

            Encoding fallback = Encoding.GetEncoding(
                1251,
                EncoderFallback.ExceptionFallback,
                DecoderFallback.ExceptionFallback);

            (string text, string encodingName) =
                PysonMigration.Decode(
                    originalBytes,
                    fallback);

            PysonNode original =
                PysonLiteralReader.ReadMigration(
                    text,
                    originalPath);

            if (encodingName != archive.SourceEncoding ||
                !PysonMigration.AreEqual(
                    original,
                    archive.Data))
            {
                throw new InvalidDataException(
                    $"Archive differs from source: {sourcePath}");
            }

            return archive;
        }

        private static byte[] CreateManifest(string directory, int originalItems, int effects, List<CatalogManifestEntry> entries)
        {
            string manifestPath = Path.Combine(directory, "manifest.json");
            JsonObject manifest = File.Exists(manifestPath)
                ? JsonNode.Parse(File.ReadAllBytes(manifestPath))?.AsObject() ?? throw new InvalidDataException($"Invalid JSON: {manifestPath}")
                : new JsonObject();
            manifest["schemaVersion"] = 1;
            manifest["catalogFormat"] = "typed-json-v1";
            manifest["catalogVersion"] ??= Guid.NewGuid().ToString("N");
            manifest["originalItems"] = originalItems;
            if (!File.Exists(manifestPath) || manifest.ContainsKey("totalItems")) manifest["totalItems"] = originalItems;
            manifest["effects"] = effects;
            var files = new JsonArray();
            foreach (CatalogManifestEntry entry in entries)
            {
                JsonObject row = manifest["files"]?.AsArray().OfType<JsonObject>()
                    .SingleOrDefault(file => file["class"]?.GetValue<string>() == entry.Class)?.DeepClone().AsObject() ?? new JsonObject();
                row["class"] = entry.Class;
                row["path"] = entry.Path;
                row["sourcePath"] = entry.SourcePath;
                row["sourceSha256"] = entry.SourceSha256;
                row["sha256"] = entry.Sha256;
                row["count"] = entry.Count;
                files.Add(row);
            }
            manifest["files"] = files;
            manifest["categoriesPath"] = "categories.json";
            manifest["categoriesSha256"] = DependencyHash("categories.json");
            manifest["attachmentsPath"] = "shopAttaches.json";
            manifest["attachmentsSha256"] = DependencyHash("shopAttaches.json");
            var schemas = new JsonArray();
            foreach (string name in new[] { "typed-json", "item", "manifest", "categories", "effects", "integration" }.OrderBy(name => name, StringComparer.Ordinal))
            {
                string relative = $"schemas/{name}.schema.json";
                JsonObject row = manifest["schemaFiles"]?.AsArray().OfType<JsonObject>()
                    .SingleOrDefault(schema => schema["path"]?.GetValue<string>() == relative)?.DeepClone().AsObject() ?? new JsonObject();
                row["path"] = relative;
                row["sha256"] = DependencyHash(relative);
                schemas.Add(row);
            }
            manifest["schemaFiles"] = schemas;
            return JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions);

            string DependencyHash(string relative)
            {
                string path = Path.Combine(directory, relative);
                if (!File.Exists(path))
                    throw new InvalidDataException($"Catalog import prerequisite is missing: {path}. Restore the project category catalog, confirmed attachment profiles and six item schemas before exporting. Existing definitions were retained.");
                return ComputeHash(File.ReadAllBytes(path));
            }
        }

        private static int ValidateItems(
            PysonNode root,
            string itemClass,
            Dictionary<long, string> itemIds)
        {
            List<PysonNode> items =
                RequireList(root, itemClass);

            foreach (PysonNode item in items)
            {
                long typeId = ReadId(
                    item,
                    "TypeID");

                if (typeId < 0 ||
                    typeId > int.MaxValue ||
                    (typeId == 0 && itemClass != "WEAPON"))
                {
                    throw new InvalidDataException(
                        $"Invalid TypeID {typeId} in {itemClass}");
                }

                if (!itemIds.TryAdd(typeId, itemClass))
                {
                    throw new InvalidDataException(
                        $"Duplicate TypeID {typeId}: " +
                        $"{itemIds[typeId]} and {itemClass}");
                }
            }

            return items.Count;
        }

        private static int ValidateEffects(
            PysonNode root,
            HashSet<long> effectIds)
        {
            List<PysonNode> effects =
                RequireList(root, "EFFECTS");

            foreach (PysonNode effect in effects)
            {
                long id = ReadId(
                    effect,
                    "EffectID");

                if (id < 0 || !effectIds.Add(id))
                {
                    throw new InvalidDataException(
                        $"Invalid or duplicate EffectID: {id}");
                }
            }

            return effects.Count;
        }

        private static List<PysonNode> RequireList(
            PysonNode root,
            string name)
        {
            if (root.Kind != "list" ||
                root.Items == null)
            {
                throw new InvalidDataException(
                    $"Invalid catalog structure: {name}");
            }

            return root.Items;
        }

        private static long ReadId(
            PysonNode node,
            string name)
        {
            if (node.Kind != "dictionary" ||
                node.Entries == null)
            {
                throw new InvalidDataException(
                    $"Invalid entry for {name}");
            }

            PysonPair[] matches = node.Entries
                .Where(entry =>
                    entry.Key.Kind == "string" &&
                    entry.Key.Text == name)
                .ToArray();

            if (matches.Length != 1)
            {
                throw new InvalidDataException(
                    $"Missing or duplicate field: {name}");
            }

            return ItemJsonWriter.ReadInteger(
                matches[0].Value);
        }

        private static void ValidateOutputFiles(
            string directory,
            IEnumerable<PendingCatalogFile> files)
        {
            foreach (PendingCatalogFile file in files)
            {
                string path = Path.Combine(
                    directory,
                    file.RelativePath);

                if (!File.Exists(path))
                {
                    continue;
                }

                byte[] existing =
                    File.ReadAllBytes(path);

                if (!SameContent(path, existing, file.Content))
                {
                    throw new InvalidDataException(
                        $"Catalog file already exists and differs: {path}. " +
                        "Existing data will not be overwritten.");
                }
            }
        }

        private static void BackupOverrides(
            string projectRoot,
            string itemsDirectory)
        {
            string path = Path.Combine(
                itemsDirectory,
                "overrides.json");

            if (!File.Exists(path))
            {
                Console.WriteLine(
                    "[Overrides] File not present.");

                return;
            }

            byte[] content = File.ReadAllBytes(path);

            using JsonDocument document =
                JsonDocument.Parse(content);

            if (document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                throw new InvalidDataException(
                    "Invalid overrides.json.");
            }

            string hash = ComputeHash(content);

            string backupPath = Path.Combine(
                projectRoot,
                "artifacts",
                "audit",
                "backups",
                $"overrides-{hash}.json");

            WriteNewFile(
                backupPath,
                content);

            Console.WriteLine(
                $"[Backup] {backupPath}");
        }

        private static T ReadJson<T>(string path)
            where T : class
        {
            return JsonSerializer.Deserialize<T>(
                       File.ReadAllBytes(path),
                       JsonOptions)
                   ?? throw new InvalidDataException(
                       $"Invalid JSON: {path}");
        }

        private static string ComputeHash(byte[] content)
        {
            return Convert
                .ToHexString(SHA256.HashData(content))
                .ToLowerInvariant();
        }

        private static void WriteNewFile(
            string path,
            byte[] content)
        {
            if (File.Exists(path))
            {
                if (!SameContent(path, File.ReadAllBytes(path), content))
                {
                    throw new InvalidDataException(
                        $"File already exists and differs: {path}");
                }

                return;
            }

            Directory.CreateDirectory(
                Path.GetDirectoryName(path)!);

            string temporaryPath =
                $"{path}.{Guid.NewGuid():N}.tmp";

            try
            {
                File.WriteAllBytes(
                    temporaryPath,
                    content);

                File.Move(
                    temporaryPath,
                    path,
                    overwrite: false);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private sealed record CatalogSource(
            string Name,
            string Target);

        private sealed record PendingCatalogFile(
            string RelativePath,
            byte[] Content);

        private static bool SameContent(string path, byte[] left, byte[] right) =>
            left.AsSpan().SequenceEqual(right) ||
            (Path.GetFileName(path) == "manifest.json" && JsonNode.DeepEquals(JsonNode.Parse(left), JsonNode.Parse(right)));

        private sealed record CatalogManifestEntry(
            string Class,
            string Path,
            string SourcePath,
            string SourceSha256,
            string Sha256,
            int Count);
    }
}
