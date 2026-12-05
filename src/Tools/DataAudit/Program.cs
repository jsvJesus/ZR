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
                string projectRoot = args.Length > 0
                    ? Path.GetFullPath(args[0])
                    : Directory.GetCurrentDirectory();

                ValidateProjectRoot(projectRoot);

                string[] additionalRoots = args
                    .Skip(1)
                    .ToArray();

                PysonScanner scanner = new(projectRoot);

                AuditReport report = scanner.Scan(additionalRoots);

                string outputDirectory = Path.Combine(
                    projectRoot,
                    "artifacts",
                    "audit");

                Directory.CreateDirectory(outputDirectory);

                string outputPath = Path.Combine(
                    outputDirectory,
                    "pyson-inventory.json");

                WriteReport(outputPath, report);

                PrintSummary(report, outputPath);

                return report.IsComplete ? 0 : 2;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"[Error] {exception}");

                return 1;
            }
        }

        private static void ValidateProjectRoot(string projectRoot)
        {
            string sdkPath = Path.Combine(
                projectRoot,
                "sdk");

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

        private static void WriteReport(
            string outputPath,
            AuditReport report)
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

        private static void PrintSummary(
            AuditReport report,
            string outputPath)
        {
            Console.WriteLine();
            Console.WriteLine("========== AUDIT SUMMARY ==========");
            Console.WriteLine($"Total files:        {report.TotalFiles}");
            Console.WriteLine($"Unique contents:    {report.UniqueContents}");
            Console.WriteLine($"Duplicate copies:   {report.DuplicateCopies}");
            Console.WriteLine($"Conflicting names:  {report.ConflictingNames}");
            Console.WriteLine($"Issues:             {report.Issues.Count}");
            Console.WriteLine($"Scan complete:      {report.IsComplete}");
            Console.WriteLine("===================================");

            foreach (ConflictGroup conflict in report.Conflicts)
            {
                Console.WriteLine();
                Console.WriteLine(
                    $"[Conflict] {conflict.FileName}");

                foreach (PysonFileEntry version in conflict.Versions)
                {
                    Console.WriteLine($"    {version.Path}");
                    Console.WriteLine($"    SHA256: {version.Sha256}");
                }
            }

            Console.WriteLine();
            Console.WriteLine($"Report: {outputPath}");

            if (!report.IsComplete)
            {
                Console.WriteLine(
                    "Audit completed with unresolved issues.");
            }
            else
            {
                Console.WriteLine(
                    "File inventory completed successfully.");
            }
        }
    }
}
