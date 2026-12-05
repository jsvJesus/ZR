namespace DataAudit
{
    public sealed class AuditReport
    {
        public int SchemaVersion { get; init; } = 1;

        public DateTimeOffset GeneratedAt { get; init; } =
            DateTimeOffset.UtcNow;

        public List<string> ScanRoots { get; init; } = new();

        public int TotalFiles { get; init; }

        public int UniqueContents { get; init; }

        public int DuplicateCopies { get; init; }

        public int ConflictingNames { get; init; }

        public bool IsComplete { get; init; }

        public List<PysonFileEntry> Files { get; init; } = new();

        public List<DuplicateGroup> Duplicates { get; init; } = new();

        public List<ConflictGroup> Conflicts { get; init; } = new();

        public List<AuditIssue> Issues { get; init; } = new();
    }

    public sealed class PysonFileEntry
    {
        public required string Path { get; init; }

        public required string FileName { get; init; }

        public required string Source { get; init; }

        public string FileType { get; init; } = "pyson";

        public long SizeBytes { get; init; }

        public required string Sha256 { get; init; }

        public string? Purpose { get; init; }

        public string? TargetJson { get; init; }

        public int? TargetSchemaVersion { get; init; }

        public List<string>? Dependencies { get; init; }

        public List<string>? Consumers { get; init; }

        public string MigrationStatus { get; init; } =
            "PendingReview";

        public string? BlockReason { get; init; }
    }

    public sealed class DuplicateGroup
    {
        public required string Sha256 { get; init; }

        public List<string> Paths { get; init; } = new();
    }

    public sealed class ConflictGroup
    {
        public required string FileName { get; init; }

        public List<PysonFileEntry> Versions { get; init; } = new();
    }

    public sealed class AuditIssue
    {
        public required string Path { get; init; }

        public required string Message { get; init; }
    }
}
