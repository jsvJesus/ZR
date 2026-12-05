using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Buffers;
using ZoneReborn.World.Characters;

namespace DataAudit
{
    internal static class PysonMigration
    {
        private const int MaximumFileSize = 32 * 1024 * 1024;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            MaxDepth = 512
        };

        public static int Run(string[] args)
        {
            Encoding.RegisterProvider(
                CodePagesEncodingProvider.Instance);

            string projectRoot = Path.GetFullPath(
                args.Length > 0 ? args[0] : ".");

            ValidateProjectRoot(projectRoot);

            Encoding? fallbackEncoding = null;

            List<string> additionalRoots = new();

            foreach (string argument in args.Skip(1))
            {
                const string prefix = "--fallback-encoding=";

                if (argument.StartsWith(
                        prefix,
                        StringComparison.OrdinalIgnoreCase))
                {
                    fallbackEncoding = Encoding.GetEncoding(
                        argument[prefix.Length..],
                        EncoderFallback.ExceptionFallback,
                        DecoderFallback.ExceptionFallback);
                }
                else
                {
                    additionalRoots.Add(argument);
                }
            }

            string outputDirectory = Path.Combine(
                projectRoot,
                "artifacts",
                "audit",
                "pyson-json-v2");

            string objectsDirectory = Path.Combine(
                outputDirectory,
                "objects");

            Directory.CreateDirectory(objectsDirectory);

            PysonScanner scanner = new(projectRoot);

            AuditReport inventory =
                scanner.Scan(additionalRoots);

            List<PysonMigrationEntry> entries = new();

            foreach (PysonFileEntry file in inventory.Files)
            {
                if (string.Equals(
                        file.Path.Replace('\\', '/'),
                        "sdk/scripts/common/data/items_pyson/removed.pyson",
                        StringComparison.OrdinalIgnoreCase))
                {
                    entries.Add(new PysonMigrationEntry(
                        file.Path,
                        file.Sha256,
                        null,
                        null,
                        "Excluded",
                        "Deprecated SO item catalog."));

                    Console.WriteLine(
                        $"[Excluded] {file.Path}");

                    continue;
                }

                try
                {
                    PysonMigrationEntry entry = ConvertFile(
                        projectRoot,
                        objectsDirectory,
                        file,
                        fallbackEncoding);

                    entries.Add(entry);

                    Console.WriteLine(
                        $"[Converted] {file.Path}");
                }
                catch (Exception exception)
                {
                    entries.Add(new PysonMigrationEntry(
                        file.Path,
                        file.Sha256,
                        null,
                        null,
                        "Blocked",
                        exception.Message));

                    Console.Error.WriteLine(
                        $"[Blocked] {file.Path}: {exception.Message}");
                }
            }

            int converted = entries.Count(
                entry => entry.Status == "Converted");

            int blocked = entries.Count(
                entry => entry.Status == "Blocked");

            int uniqueObjects = entries
                .Where(entry => entry.Status == "Converted")
                .Select(entry => entry.Sha256)
                .Distinct()
                .Count();

            var report = new PysonMigrationReport(
                SchemaVersion: 1,
                GeneratedAt: DateTimeOffset.UtcNow,
                TotalFiles: inventory.TotalFiles,
                ConvertedFiles: converted,
                BlockedFiles: blocked,
                UniqueObjects: uniqueObjects,
                IsComplete: inventory.IsComplete && blocked == 0,
                Files: entries,
                ScanIssues: inventory.Issues);

            string reportPath = Path.Combine(
                outputDirectory,
                "migration-report.json");

            WriteAtomic(
                reportPath,
                JsonSerializer.SerializeToUtf8Bytes(
                    report,
                    JsonOptions),
                overwrite: true);

            PrintSummary(report, reportPath);

            return report.IsComplete ? 0 : 2;
        }

        private static PysonMigrationEntry ConvertFile(
            string projectRoot,
            string objectsDirectory,
            PysonFileEntry file,
            Encoding? fallbackEncoding)
        {
            string sourcePath = Path.IsPathRooted(file.Path)
                ? file.Path
                : Path.Combine(projectRoot, file.Path);

            var fileInfo = new FileInfo(sourcePath);

            if (fileInfo.Length > MaximumFileSize)
            {
                throw new InvalidDataException(
                    "PYSON exceeds the maximum supported file size.");
            }

            byte[] sourceBytes =
                File.ReadAllBytes(sourcePath);

            if (sourceBytes.Length > MaximumFileSize)
            {
                throw new InvalidDataException(
                    "PYSON exceeds the maximum supported file size.");
            }

            string sourceHash = Convert
                .ToHexString(SHA256.HashData(sourceBytes))
                .ToLowerInvariant();

            if (!string.Equals(
                    sourceHash,
                    file.Sha256,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "Source file changed after inventory scan.");
            }

            (string text, string encodingName) =
                Decode(sourceBytes, fallbackEncoding);

            PysonNode root =
                PysonLiteralReader.ReadMigration(
                    text,
                    sourcePath);

            var document = new PysonArchiveDocument(
                SchemaVersion: 1,
                SourceSha256: sourceHash,
                SourceEncoding: encodingName,
                Data: root);

            byte[] json =
                JsonSerializer.SerializeToUtf8Bytes(
                    document,
                    JsonOptions);

            ValidateRoundTrip(document, json);

            string outputPath = Path.Combine(
                objectsDirectory,
                $"{sourceHash}.json");

            if (File.Exists(outputPath))
            {
                byte[] existing = File.ReadAllBytes(outputPath);

                if (!existing.AsSpan().SequenceEqual(json))
                {
                    throw new InvalidDataException(
                        "Existing archive differs from generated JSON. " +
                        "The existing file was not overwritten.");
                }
            }
            else
            {
                WriteAtomic(
                    outputPath,
                    json,
                    overwrite: false);
            }

            return new PysonMigrationEntry(
                file.Path,
                sourceHash,
                Path.GetRelativePath(
                        projectRoot,
                        outputPath)
                    .Replace('\\', '/'),
                encodingName,
                "Converted",
                null);
        }

        internal static (string Text, string EncodingName) Decode(
            byte[] bytes,
            Encoding? fallbackEncoding)
        {
            ReadOnlySpan<byte> data = bytes;

            if (data.StartsWith(
                    new byte[] { 0xff, 0xfe, 0x00, 0x00 }))
            {
                Encoding encoding = new UTF32Encoding(
                    false,
                    false,
                    true);

                return (
                    encoding.GetString(data[4..]),
                    "utf-32le");
            }

            if (data.StartsWith(
                    new byte[] { 0x00, 0x00, 0xfe, 0xff }))
            {
                Encoding encoding = new UTF32Encoding(
                    true,
                    false,
                    true);

                return (
                    encoding.GetString(data[4..]),
                    "utf-32be");
            }

            if (data.StartsWith(
                    new byte[] { 0xef, 0xbb, 0xbf }))
            {
                Encoding encoding = new UTF8Encoding(
                    false,
                    true);

                return (
                    encoding.GetString(data[3..]),
                    "utf-8-bom");
            }

            if (data.StartsWith(
                    new byte[] { 0xff, 0xfe }))
            {
                Encoding encoding = new UnicodeEncoding(
                    false,
                    false,
                    true);

                return (
                    encoding.GetString(data[2..]),
                    "utf-16le");
            }

            if (data.StartsWith(
                    new byte[] { 0xfe, 0xff }))
            {
                Encoding encoding = new UnicodeEncoding(
                    true,
                    false,
                    true);

                return (
                    encoding.GetString(data[2..]),
                    "utf-16be");
            }

            try
            {
                Encoding utf8 = new UTF8Encoding(
                    false,
                    true);

                return (
                    utf8.GetString(data),
                    "utf-8");
            }
            catch (DecoderFallbackException)
            {
                if (fallbackEncoding == null)
                {
                    throw new InvalidDataException(
                        "Invalid UTF-8. Specify a confirmed " +
                        "fallback encoding for this source.");
                }

                if (fallbackEncoding.CodePage == 1251)
                {
                    return (
                        DecodeMixedUtf8(data, fallbackEncoding),
                        "utf-8+windows-1251");
                }

                return (
                    fallbackEncoding.GetString(data),
                    fallbackEncoding.WebName);
            }
        }

        private static string DecodeMixedUtf8(
            ReadOnlySpan<byte> data,
            Encoding fallbackEncoding)
        {
            StringBuilder result = new(data.Length);

            Span<char> characters = stackalloc char[2];

            int position = 0;
            int fallbackBytes = 0;

            while (position < data.Length)
            {
                if (data[position] < 0x80)
                {
                    result.Append((char)data[position]);

                    position++;

                    continue;
                }

                OperationStatus status = Rune.DecodeFromUtf8(
                    data[position..],
                    out Rune rune,
                    out int consumed);

                if (status == OperationStatus.Done)
                {
                    int written = rune.EncodeToUtf16(characters);

                    result.Append(characters[..written]);

                    position += consumed;

                    continue;
                }

                string fallback = fallbackEncoding.GetString(
                    data.Slice(position, 1));

                result.Append(fallback);

                position++;
                fallbackBytes++;
            }

            Console.WriteLine(
                $"[Encoding] Mixed UTF-8 and " +
                $"{fallbackEncoding.WebName}. " +
                $"Fallback bytes: {fallbackBytes}");

            return result.ToString();
        }

        private static void ValidateRoundTrip(
            PysonArchiveDocument original,
            byte[] json)
        {
            PysonArchiveDocument restored =
                JsonSerializer.Deserialize<PysonArchiveDocument>(
                    json,
                    JsonOptions)
                ?? throw new InvalidDataException(
                    "Unable to restore archived JSON.");

            if (original.SchemaVersion != restored.SchemaVersion ||
                original.SourceSha256 != restored.SourceSha256 ||
                original.SourceEncoding != restored.SourceEncoding ||
                !AreEqual(original.Data, restored.Data))
            {
                throw new InvalidDataException(
                    "JSON round-trip validation failed.");
            }
        }

        internal static bool AreEqual(
            PysonNode original,
            PysonNode restored)
        {
            if (original.Kind != restored.Kind ||
                original.Literal != restored.Literal ||
                original.Text != restored.Text)
            {
                return false;
            }

            if ((original.Items == null) !=
                (restored.Items == null))
            {
                return false;
            }

            if (original.Items != null)
            {
                if (original.Items.Count != restored.Items!.Count)
                {
                    return false;
                }

                for (int i = 0; i < original.Items.Count; i++)
                {
                    if (!AreEqual(
                            original.Items[i],
                            restored.Items[i]))
                    {
                        return false;
                    }
                }
            }

            if ((original.Entries == null) !=
                (restored.Entries == null))
            {
                return false;
            }

            if (original.Entries != null)
            {
                if (original.Entries.Count !=
                    restored.Entries!.Count)
                {
                    return false;
                }

                for (int i = 0; i < original.Entries.Count; i++)
                {
                    PysonPair originalEntry =
                        original.Entries[i];

                    PysonPair restoredEntry =
                        restored.Entries[i];

                    if (!AreEqual(
                            originalEntry.Key,
                            restoredEntry.Key) ||
                        !AreEqual(
                            originalEntry.Value,
                            restoredEntry.Value))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void ValidateProjectRoot(string projectRoot)
        {
            if (!Directory.Exists(
                    Path.Combine(projectRoot, "sdk")) ||
                !Directory.Exists(
                    Path.Combine(projectRoot, "bin", "packs")) ||
                !File.Exists(
                    Path.Combine(projectRoot, "Directory.Build.props")))
            {
                throw new DirectoryNotFoundException(
                    $"Invalid project root: {projectRoot}");
            }
        }

        private static void WriteAtomic(
            string path,
            byte[] bytes,
            bool overwrite)
        {
            string temporaryPath =
                $"{path}.{Guid.NewGuid():N}.tmp";

            try
            {
                File.WriteAllBytes(
                    temporaryPath,
                    bytes);

                File.Move(
                    temporaryPath,
                    path,
                    overwrite);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static void PrintSummary(
            PysonMigrationReport report,
            string reportPath)
        {
            Console.WriteLine();
            Console.WriteLine("========== PYSON MIGRATION ==========");
            Console.WriteLine($"Total files:       {report.TotalFiles}");
            Console.WriteLine($"Converted files:   {report.ConvertedFiles}");
            Console.WriteLine($"Blocked files:     {report.BlockedFiles}");
            Console.WriteLine($"Excluded files:    {report.Files.Count(file => file.Status == "Excluded")}");
            Console.WriteLine($"Unique objects:    {report.UniqueObjects}");
            Console.WriteLine($"Scan issues:       {report.ScanIssues.Count}");
            Console.WriteLine($"Complete:          {report.IsComplete}");
            Console.WriteLine("=====================================");
            Console.WriteLine($"Report: {reportPath}");
        }
    }

    internal sealed record PysonArchiveDocument(
        int SchemaVersion,
        string SourceSha256,
        string SourceEncoding,
        PysonNode Data);

    internal sealed record PysonMigrationEntry(
        string SourcePath,
        string Sha256,
        string? JsonPath,
        string? Encoding,
        string Status,
        string? Error);

    internal sealed record PysonMigrationReport(
        int SchemaVersion,
        DateTimeOffset GeneratedAt,
        int TotalFiles,
        int ConvertedFiles,
        int BlockedFiles,
        int UniqueObjects,
        bool IsComplete,
        List<PysonMigrationEntry> Files,
        List<AuditIssue> ScanIssues);
}
