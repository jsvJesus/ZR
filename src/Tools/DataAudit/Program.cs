using System.Text.Json;

namespace DataAudit
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.WriteLine("SO Data Audit");
            Console.WriteLine();

            try
            {
                if (args.Length > 0 &&
                    string.Equals(
                        args[0],
                        "--export-items",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ItemCatalogExporter.Run(
                        args.Skip(1).ToArray());
                }

                if (args.Length > 0 &&
                    string.Equals(
                        args[0],
                        "--convert",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return PysonMigration.Run(
                        args.Skip(1).ToArray());
                }

                string projectRoot = args.Length > 0
                    ? Path.GetFullPath(args[0])
                    : Directory.GetCurrentDirectory();

                ValidateProjectRoot(projectRoot);

                string[] additionalRoots = args
                    .Skip(1)
                    .ToArray();

                string outputDirectory = Path.Combine(
                    projectRoot,
                    "artifacts",
                    "audit");

                Directory.CreateDirectory(outputDirectory);

                PysonScanner pysonScanner = new(projectRoot);

                AuditReport pysonReport =
                    pysonScanner.Scan(additionalRoots);

                string pysonOutputPath = Path.Combine(
                    outputDirectory,
                    "pyson-inventory.json");

                WriteReport(pysonOutputPath, pysonReport);

                SourceAudit sourceAudit = new(projectRoot);

                SourceAuditReport sourceReport =
                    sourceAudit.Scan(additionalRoots);

                string sourceOutputPath = Path.Combine(
                    outputDirectory,
                    "source-inventory.json");

                WriteReport(sourceOutputPath, sourceReport);

                PrintPysonSummary(
                    pysonReport,
                    pysonOutputPath);

                PrintSourceSummary(
                    sourceReport,
                    sourceOutputPath);

                return pysonReport.IsComplete &&
                       sourceReport.IsComplete
                    ? 0
                    : 2;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"[Error] {exception}");

                return 1;
            }
        }

        private static void ValidateProjectRoot(string projectRoot)
        {
            string sdkPath = Path.Combine(projectRoot, "sdk");

            string packsPath = Path.Combine(
                projectRoot,
                "bin",
                "packs");

            string buildPropsPath = Path.Combine(
                projectRoot,
                "Directory.Build.props");

            if (!Directory.Exists(sdkPath) ||
                !Directory.Exists(packsPath) ||
                !File.Exists(buildPropsPath))
            {
                throw new DirectoryNotFoundException(
                    $"Invalid project root: {projectRoot}");
            }
        }

        private static void WriteReport<T>(
            string outputPath,
            T report)
        {
            JsonSerializerOptions options = new()
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            string temporaryPath =
                $"{outputPath}.{Guid.NewGuid():N}.tmp";

            try
            {
                using (FileStream stream = File.Create(temporaryPath))
                {
                    JsonSerializer.Serialize(
                        stream,
                        report,
                        options);
                }

                File.Move(
                    temporaryPath,
                    outputPath,
                    overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static void PrintPysonSummary(
            AuditReport report,
            string outputPath)
        {
            Console.WriteLine();
            Console.WriteLine("========== PYSON AUDIT ==========");
            Console.WriteLine($"Total files:       {report.TotalFiles}");
            Console.WriteLine($"Unique contents:   {report.UniqueContents}");
            Console.WriteLine($"Duplicate copies:  {report.DuplicateCopies}");
            Console.WriteLine($"Conflicting names: {report.ConflictingNames}");
            Console.WriteLine($"Issues:            {report.Issues.Count}");
            Console.WriteLine($"Scan complete:     {report.IsComplete}");
            Console.WriteLine($"Report: {outputPath}");

            foreach (ConflictGroup conflict in report.Conflicts)
            {
                Console.WriteLine();
                Console.WriteLine($"[Conflict] {conflict.FileName}");

                foreach (PysonFileEntry version in conflict.Versions)
                {
                    Console.WriteLine($"    {version.Path}");
                    Console.WriteLine($"    SHA256: {version.Sha256}");
                }
            }
        }

        private static void PrintSourceSummary(
            SourceAuditReport report,
            string outputPath)
        {
            Console.WriteLine();
            Console.WriteLine("========== SOURCE AUDIT ==========");
            Console.WriteLine($"Total files:       {report.TotalFiles}");
            Console.WriteLine($"Issues:            {report.Issues.Count}");
            Console.WriteLine($"Scan complete:     {report.IsComplete}");

            foreach (KeyValuePair<string, int> entry in report.Counts)
            {
                Console.WriteLine($"{entry.Key,-20} {entry.Value}");
            }

            Console.WriteLine();
            Console.WriteLine(
                $"Unresolved bytecode: {report.UnresolvedBytecode.Count}");

            foreach (SourceFileEntry file in report.UnresolvedBytecode)
            {
                Console.WriteLine(
                    $"[{file.RecoveryStatus}] {file.Path}");
            }

            Console.WriteLine();
            Console.WriteLine($"Report: {outputPath}");
            Console.WriteLine("==================================");
        }
    }
}
