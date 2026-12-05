using System.Security.Cryptography;

namespace DataAudit
{
    public sealed class SourceAudit
    {
        private static readonly StringComparer PathComparer =
            OperatingSystem.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;

        private static readonly HashSet<string> Extensions = new(
            StringComparer.OrdinalIgnoreCase)
        {
            ".py",
            ".pyc",
            ".pyc_dis",
            ".pyc_dis_failed",
            ".pyson",
            ".json",
            ".xml",
            ".def",
            ".as",
            ".fla"
        };

        private readonly string _projectRoot;

        private readonly List<AuditIssue> _issues = new();

        private readonly List<SourceFileEntry> _files = new();

        private readonly HashSet<string> _visitedDirectories =
            new(PathComparer);

        public SourceAudit(string projectRoot)
        {
            _projectRoot = Path.GetFullPath(projectRoot);
        }

        public SourceAuditReport Scan(IEnumerable<string> additionalRoots)
        {
            _issues.Clear();
            _files.Clear();
            _visitedDirectories.Clear();

            List<string> roots = new()
            {
                Path.Combine(_projectRoot, "sdk", "scripts"),
                Path.Combine(_projectRoot, "sdk", "extendedGUI")
            };

            roots.AddRange(
                additionalRoots.Select(root => Path.GetFullPath(root)));

            foreach (string root in roots.Distinct(PathComparer))
            {
                Console.WriteLine($"[Source Audit] {root}");

                ScanDirectory(root);
            }

            List<SourceFileEntry> files = _files
                .OrderBy(file => file.Path, StringComparer.Ordinal)
                .ToList();

            Dictionary<string, int> counts = files
                .GroupBy(file => file.Extension)
                .OrderBy(group => group.Key)
                .ToDictionary(
                    group => group.Key,
                    group => group.Count());

            List<SourceFileEntry> unresolvedBytecode = files
                .Where(file =>
                    file.Extension == ".pyc" &&
                    file.RecoveryStatus != "RecoveredTextAvailable" &&
                    file.RecoveryStatus != "SourceAvailable")
                .ToList();

            return new SourceAuditReport
            {
                ScanRoots = roots.Distinct(PathComparer).ToList(),
                TotalFiles = files.Count,
                Counts = counts,
                UnresolvedBytecode = unresolvedBytecode,
                Files = files,
                Issues = _issues.ToList(),
                IsComplete = _issues.Count == 0
            };
        }

        private void ScanDirectory(string root)
        {
            if (!Directory.Exists(root))
            {
                AddIssue(root, "Directory does not exist.");
                return;
            }

            Stack<string> directories = new();

            directories.Push(Path.GetFullPath(root));

            while (directories.Count > 0)
            {
                string directory = directories.Pop();

                if (!_visitedDirectories.Add(directory))
                {
                    continue;
                }

                try
                {
                    FileAttributes attributes =
                        File.GetAttributes(directory);

                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        AddIssue(directory, "Linked directory skipped.");
                        continue;
                    }

                    foreach (string file in Directory.GetFiles(directory))
                    {
                        string extension = Path
                            .GetExtension(file)
                            .ToLowerInvariant();

                        if (!Extensions.Contains(extension))
                        {
                            continue;
                        }

                        ReadFile(file, extension);
                    }

                    foreach (string child in Directory.GetDirectories(directory))
                    {
                        if (Path.GetFileName(child).Equals(
                                ".git",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        directories.Push(child);
                    }
                }
                catch (Exception exception) when (
                    exception is IOException or UnauthorizedAccessException)
                {
                    AddIssue(directory, exception.Message);
                }
            }
        }

        private void ReadFile(string filePath, string extension)
        {
            try
            {
                FileAttributes attributes =
                    File.GetAttributes(filePath);

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    AddIssue(filePath, "Linked file skipped.");
                    return;
                }

                using FileStream stream = File.OpenRead(filePath);

                long size = stream.Length;

                string hash = Convert
                    .ToHexString(SHA256.HashData(stream))
                    .ToLowerInvariant();

                string path = GetReportPath(filePath);

                _files.Add(new SourceFileEntry
                {
                    Path = path,
                    Extension = extension,
                    Area = GetArea(path),
                    SizeBytes = size,
                    Sha256 = hash,
                    RecoveryStatus = GetRecoveryStatus(filePath, extension),
                    ReviewStatus = "PendingReview"
                });
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                AddIssue(filePath, exception.Message);
            }
        }

        private static string GetRecoveryStatus(
            string path,
            string extension)
        {
            if (extension == ".pyc_dis_failed")
            {
                return "RecoveryFailed";
            }

            if (extension == ".pyc_dis")
            {
                return "RecoveredTextAvailable";
            }

            if (extension == ".py")
            {
                return "SourceAvailable";
            }

            if (extension != ".pyc")
            {
                return "NotApplicable";
            }

            if (File.Exists(Path.ChangeExtension(path, ".py")))
            {
                return "SourceAvailable";
            }

            if (File.Exists(Path.ChangeExtension(path, ".pyc_dis")))
            {
                return "RecoveredTextAvailable";
            }

            if (File.Exists(Path.ChangeExtension(path, ".pyc_dis_failed")))
            {
                return "RecoveryFailed";
            }

            return "BytecodeOnly";
        }

        private static string GetArea(string path)
        {
            if (path.StartsWith(
                    "sdk/scripts/common/Lib/",
                    StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(
                    "sdk/scripts/common/lib-dynload64/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "PythonLibrary";
            }

            if (path.StartsWith(
                    "sdk/scripts/client/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Client";
            }

            if (path.StartsWith(
                    "sdk/scripts/common/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Common";
            }

            if (path.StartsWith(
                    "sdk/scripts/entity_defs/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "EntityDefinitions";
            }

            if (path.StartsWith(
                    "sdk/scripts/user_data_object_defs/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "UserDataObjects";
            }

            if (path.StartsWith(
                    "sdk/extendedGUI/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Interface";
            }

            if (path.StartsWith(
                    "sdk/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "OtherSDK";
            }

            return "AdditionalSource";
        }

        private string GetReportPath(string path)
        {
            string relativePath = Path.GetRelativePath(
                _projectRoot,
                path);

            if (Path.IsPathRooted(relativePath) ||
                relativePath == ".." ||
                relativePath.StartsWith(
                    $"..{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal))
            {
                return Path.GetFullPath(path).Replace('\\', '/');
            }

            return relativePath.Replace('\\', '/');
        }

        private void AddIssue(string path, string message)
        {
            _issues.Add(new AuditIssue
            {
                Path = GetReportPath(path),
                Message = message
            });

            Console.Error.WriteLine(
                $"[Warning] {path}: {message}");
        }
    }

    public sealed class SourceAuditReport
    {
        public int SchemaVersion { get; init; } = 1;

        public DateTimeOffset GeneratedAt { get; init; } =
            DateTimeOffset.UtcNow;

        public List<string> ScanRoots { get; init; } = new();

        public int TotalFiles { get; init; }

        public bool IsComplete { get; init; }

        public Dictionary<string, int> Counts { get; init; } = new();

        public List<SourceFileEntry> Files { get; init; } = new();

        public List<SourceFileEntry> UnresolvedBytecode { get; init; } = new();

        public List<AuditIssue> Issues { get; init; } = new();
    }

    public sealed class SourceFileEntry
    {
        public required string Path { get; init; }

        public required string Extension { get; init; }

        public required string Area { get; init; }

        public long SizeBytes { get; init; }

        public required string Sha256 { get; init; }

        public required string RecoveryStatus { get; init; }

        public required string ReviewStatus { get; init; }
    }
}
