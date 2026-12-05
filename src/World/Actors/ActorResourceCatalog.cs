using System.Text.Json;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;

namespace ZoneReborn.World.Actors;

public sealed record ActorResourceDefinition(
    ActorKind Kind,
    string Name,
    string ModelPath,
    string Source,
    int? TypeId,
    bool IsReady,
    IReadOnlyList<string> Issues)
{
    public override string ToString() => Name;
}

/// <summary>Confirmed source associations for existing actor model selection. Mob entries are static visuals, not AI.</summary>
public sealed class ActorResourceCatalog
{
    public IReadOnlyList<ActorResourceDefinition> Items { get; }

    private ActorResourceCatalog(ActorResourceDefinition[] items) => Items = Array.AsReadOnly(items);

    public IReadOnlyList<ActorResourceDefinition> Find(ActorKind kind) =>
        Items.Where(item => item.Kind == kind && item.IsReady).ToArray();

    public static ActorResourceCatalog Read(AssetPaths assets)
    {
        string path = AssetPathResolver.Resolve(assets.Root, "config/actor-resources.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = document.RootElement;
        if (root.GetProperty("schemaVersion").GetInt32() != 1)
            throw new InvalidDataException($"{path}: unsupported actor resource schema.");
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var records = root.GetProperty("items").Deserialize<ActorResourceDefinition[]>(options)
            ?? throw new InvalidDataException($"{path}: missing actor resource records.");
        var result = new List<ActorResourceDefinition>();
        foreach (ActorResourceDefinition item in records)
        {
            if (!Enum.IsDefined(item.Kind) || string.IsNullOrWhiteSpace(item.Name) ||
                string.IsNullOrWhiteSpace(item.Source) || item.Issues == null)
                throw new InvalidDataException($"{path}: malformed actor resource record.");
            var issues = new SortedSet<string>(item.Issues, StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(item.ModelPath)) issues.Add("No resolved model resource.");
            else
            {
                try { ItemResourceAudit.InspectModel(assets, item.ModelPath, issues); }
                catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or NotSupportedException or OverflowException or System.Xml.XmlException)
                { issues.Add(error.Message); }
            }
            result.Add(item with { IsReady = item.IsReady && issues.Count == 0, Issues = issues.ToArray() });
        }
        return new ActorResourceCatalog(result.OrderBy(item => item.Kind).ThenBy(item => item.Name, StringComparer.Ordinal).ToArray());
    }
}
