using System.Text.Json;
using ZoneReborn.World.Assets;

namespace ZoneReborn.World.Actors
{
    public sealed record ActorNpcDefinition(
        int NpcId,
        string TemplateId,
        string Name,
        string Profession,
        string HeadPreset,
        string BarterList,
        string SourceLocation,
        int FactionId,
        bool HasAutoQuests)
    {
        public bool IsTradeCandidate =>
            !string.IsNullOrWhiteSpace(BarterList) ||
            TemplateId.Contains(
                "trader",
                StringComparison.OrdinalIgnoreCase) ||
            Profession is "TRADER"
                or "WEAPONER"
                or "ARMORER"
                or "BARMAN";

        public override string ToString()
        {
            return $"{Name} [{NpcId}]";
        }
    }

    public sealed class ActorNpcCatalog
    {
        public IReadOnlyList<ActorNpcDefinition> Items { get; }

        private ActorNpcCatalog(
            IReadOnlyList<ActorNpcDefinition> items)
        {
            Items = items;
        }

        public static ActorNpcCatalog Read(AssetPaths assets)
        {
            string path = AssetPathResolver.Resolve(assets.Root, "config/npc-catalog.json");
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            JsonElement root = document.RootElement;
            if (!root.TryGetProperty("schemaVersion", out var version) || version.GetInt32() != 1 ||
                !root.TryGetProperty("records", out var records) || records.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("questers", out var questerList) || questerList.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException($"{path}: invalid NPC catalog schema; regenerate the data snapshot.");
            var questers = questerList.EnumerateArray().Select(value => value.GetString() ?? "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var items = new List<ActorNpcDefinition>();

            foreach (JsonProperty property in
                     records.EnumerateObject())
            {
                if (property.Name == "!!default")
                {
                    continue;
                }

                JsonElement data = property.Value;

                if (data.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                int id = ReadInt(data, "npcID");

                if (id <= 0)
                {
                    continue;
                }

                string name = ReadString(data, "ru_name");

                if (string.IsNullOrWhiteSpace(name))
                {
                    name = ReadString(data, "en_name");
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    name = property.Name;
                }

                items.Add(new ActorNpcDefinition(
                    id,
                    property.Name,
                    name,
                    ReadString(data, "prof_name"),
                    ReadString(data, "head_preset_name"),
                    ReadString(data, "BarterListName"),
                    ReadString(data, "space"),
                    ReadInt(data, "fractionID"),
                    questers.Contains(property.Name)));
            }

            return new ActorNpcCatalog(
                items.OrderBy(item => item.Name)
                    .ThenBy(item => item.NpcId)
                    .ToArray());
        }

        private static string ReadString(
            JsonElement data,
            string property)
        {
            return data.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : "";
        }

        private static int ReadInt(
            JsonElement data,
            string property)
        {
            return data.TryGetProperty(property, out var value) &&
                   value.ValueKind == JsonValueKind.Number &&
                   value.TryGetInt32(out int number)
                ? number
                : 0;
        }
    }
}
