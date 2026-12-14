namespace ZoneReborn.World.Characters.Import;

public static partial class CharacterFbxImporter
{
    private static void CopyExistingResources(string source, string destination, CancellationToken token)
    {
        if (!Directory.Exists(source)) return;
        foreach (string entry in Directory.EnumerateFileSystemEntries(source))
        {
            token.ThrowIfCancellationRequested();
            FileAttributes attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"FBX import cannot replace linked resources: {entry}");
            string target = Path.Combine(destination, Path.GetFileName(entry));
            if ((attributes & FileAttributes.Directory) != 0)
            {
                Directory.CreateDirectory(target);
                CopyExistingResources(entry, target, token);
            }
            else File.Copy(entry, target);
        }
    }

    private static void RecoverResources(string destination, string previous)
    {
        // A process interrupted between the two directory renames leaves its previous
        // complete resource set beside the item. Never delete the only complete set.
        RejectLinkedDirectory(destination);
        RejectLinkedDirectory(previous);
        if (!Directory.Exists(previous)) return;
        if (!Directory.Exists(destination)) Directory.Move(previous, destination);
        else Directory.Delete(previous, recursive: true);
    }

    private static void RejectLinkedDirectory(string directory)
    {
        for (DirectoryInfo? current = new(directory); current != null; current = current.Parent)
            if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"FBX import cannot replace linked resources: {current.FullName}");
    }

    private static void PublishResources(string staging, string destination, string previous)
    {
        bool replacing = Directory.Exists(destination);
        if (replacing) Directory.Move(destination, previous);
        try
        {
            Directory.Move(staging, destination);
        }
        catch
        {
            if (replacing) Directory.Move(previous, destination);
            throw;
        }
        if (!replacing) return;
        try { Directory.Delete(previous, recursive: true); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Publication already succeeded. Keep the recoverable copy if an old
            // resource is still open; cleanup can be retried by the next import.
            System.Diagnostics.Trace.TraceWarning($"FBX import previous resources: {previous}: {error.Message}");
        }
    }
}
