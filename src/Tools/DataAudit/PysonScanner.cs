using System.Security.Cryptography;

namespace DataAudit
{
    public sealed class PysonScanner
    {
        private readonly string _projectRoot;

        private readonly List<PysonFileEntry> _files = new();

        private readonly List<AuditIssue> _issues = new();

        private readonly HashSet<string> _visitedDirectories = new(
            OperatingSystem.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal);

        public PysonScanner(string projectRoot)
        {
            _projectRoot = Path.GetFullPath(projectRoot);
        }

        public AuditReport Scan(IEnumerable<string> additionalRoots)
        {
            _files.Clear();
            _issues.Clear();
            _visitedDirectories.Clear();

            List<string> roots = new()
            {
                _projectRoot
            };

            foreach (string root in additionalRoots)
            {
                roots.Add(Path.GetFullPath(root));
            }

            foreach (string root in roots)
            {
                Console.WriteLine($"[Scan] {root}");

                ScanDirectory(root);
            }

            List<PysonFileEntry> files = _files
                .OrderBy(file => file.Path, StringComparer.Ordinal)
                .ToList();

            List<DuplicateGroup> duplicates = files
                .GroupBy(file => file.Sha256)
                .Where(group => group.Count() > 1)
                .Select(group => new DuplicateGroup
                {
                    Sha256 = group.Key,
                    Paths = group
                        .Select(file => file.Path)
                        .ToList()
                })
                .OrderBy(group => group.Sha256)
                .ToList();

            List<ConflictGroup> conflicts = files
                .GroupBy(
                    file => file.FileName,
                    StringComparer.OrdinalIgnoreCase)
                .Where(group => group
                    .Select(file => file.Sha256)
                    .Distinct()
                    .Count() > 1)
                .Select(group => new ConflictGroup
                {
                    FileName = group.Key,
                    Versions = group.ToList()
                })
                .OrderBy(group => group.FileName)
                .ToList();

            int uniqueContents = files
                .Select(file => file.Sha256)
                .Distinct()
                .Count();

            return new AuditReport
            {
                ScanRoots = roots,
                TotalFiles = files.Count,
                UniqueContents = uniqueContents,
                DuplicateCopies = files.Count - uniqueContents,
                ConflictingNames = conflicts.Count,
                IsComplete = _issues.Count == 0,
                Files = files,
                Duplicates = duplicates,
                Conflicts = conflicts,
                Issues = _issues.ToList()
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

            directories.Push(root);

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
                        AddIssue(
                            directory,
                            "Linked directory was not scanned.");

                        continue;
                    }

                    foreach (string file in Directory.GetFiles(directory))
                    {
                        if (!string.Equals(
                                Path.GetExtension(file),
                                ".pyson",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        ReadFile(file);
                    }

                    foreach (string child in Directory.GetDirectories(directory))
                    {
                        if (ShouldSkipDirectory(child))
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

        private void ReadFile(string filePath)
        {
            try
            {
                FileAttributes attributes =
                    File.GetAttributes(filePath);

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    AddIssue(filePath, "Linked file was not scanned.");
                    return;
                }

                using FileStream stream = File.OpenRead(filePath);

                long size = stream.Length;

                string hash = Convert
                    .ToHexString(SHA256.HashData(stream))
                    .ToLowerInvariant();

                string path = GetReportPath(filePath);

                PysonFileEntry entry = new()
                {
                    Path = path,
                    FileName = Path.GetFileName(filePath),
                    Source = GetSource(path),
                    SizeBytes = size,
                    Sha256 = hash
                };

                _files.Add(entry);

                Console.WriteLine($"[Found] {entry.Path}");
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                AddIssue(filePath, exception.Message);
            }
        }

        private static bool ShouldSkipDirectory(string directory)
        {
            return string.Equals(
                Path.GetFileName(directory),
                ".git",
                StringComparison.OrdinalIgnoreCase);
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

        private static string GetSource(string path)
        {
            if (path.StartsWith(
                    "sdk/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "SDK";
            }

            if (path.StartsWith(
                    "bin/packs/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "GamePacks";
            }

            if (Path.IsPathRooted(path))
            {
                return "External";
            }

            return "Project";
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
}
