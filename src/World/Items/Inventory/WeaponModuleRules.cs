using System.Text.Json;

namespace ZoneReborn.World.Items.Inventory
{
    public static class WeaponModuleRules
    {
        public static WeaponModuleKind? GetKind(
            ItemDefinition definition)
        {
            if (definition.Class != ItemClass.Part ||
                !definition.IsEnabled ||
                !definition.ReadBool("CanDetach"))
            {
                return null;
            }

            int? partType = definition.ReadInt("PartType");

            return definition.CategoryId switch
            {
                54 or 55 => WeaponModuleKind.Sight,

                11 => WeaponModuleKind.Muzzle,

                9 when partType == 2 =>
                    WeaponModuleKind.Magazine,

                7 => WeaponModuleKind.Underbarrel,

                30 => WeaponModuleKind.Tactical,

                61 when partType == 7 =>
                    WeaponModuleKind.Sight,

                61 => WeaponModuleKind.Mount,

                _ => null
            };
        }

        public static bool CanFit(
            ItemDefinition weapon,
            IReadOnlyDictionary<WeaponModuleKind, ItemDefinition> modules)
        {
            return ResolvePlacements(weapon, modules) != null;
        }

        public static WeaponModulePlacement[]? ResolvePlacements(
            ItemDefinition weapon,
            IReadOnlyDictionary<WeaponModuleKind, ItemDefinition> modules)
        {
            if (weapon.Class != ItemClass.Weapon || !weapon.IsEnabled)
            {
                return null;
            }

            foreach (var pair in modules)
            {
                if (GetKind(pair.Value) != pair.Key)
                {
                    return null;
                }
            }

            var availableNodes = ReadChildrenNodes(weapon)
                .Select(node => (
                    Owner: (WeaponModuleKind?)null,
                    Node: node))
                .ToList();

            var remaining = modules
                .OrderBy(pair => pair.Key)
                .ToArray();

            var placements = new List<WeaponModulePlacement>();

            return ResolveGraph(availableNodes, remaining, placements)
                ? placements.ToArray()
                : null;
        }

        private static bool ResolveGraph(
            List<(WeaponModuleKind? Owner, int Node)> availableNodes,
            KeyValuePair<WeaponModuleKind, ItemDefinition>[] remaining,
            List<WeaponModulePlacement> placements)
        {
            if (remaining.Length == 0)
            {
                return true;
            }

            for (int index = 0; index < remaining.Length; index++)
            {
                var module = remaining[index];

                int[] parentNodes = ReadParentNodes(module.Value);

                for (int nodeIndex = 0;
                     nodeIndex < availableNodes.Count;
                     nodeIndex++)
                {
                    var target = availableNodes[nodeIndex];

                    if (!parentNodes.Contains(target.Node))
                    {
                        continue;
                    }

                    var nextNodes =
                        new List<(WeaponModuleKind? Owner, int Node)>(
                            availableNodes);

                    nextNodes.RemoveAt(nodeIndex);

                    foreach (int child in ReadChildrenNodes(module.Value))
                    {
                        nextNodes.Add((module.Key, child));
                    }

                    placements.Add(
                        new WeaponModulePlacement(
                            module.Key,
                            target.Owner,
                            target.Node,
                            module.Value));

                    var nextRemaining = remaining
                        .Where((_, i) => i != index)
                        .ToArray();

                    if (ResolveGraph(nextNodes, nextRemaining, placements))
                    {
                        return true;
                    }

                    placements.RemoveAt(placements.Count - 1);
                }
            }

            return false;
        }

        private static int[] ReadChildrenNodes(
            ItemDefinition definition)
        {
            JsonElement? property =
                definition.GetProperty("ChildrenNodes");

            if (property is not JsonElement value ||
                value.ValueKind != JsonValueKind.Object)
            {
                return Array.Empty<int>();
            }

            var result = new HashSet<int>();

            foreach (JsonProperty node in value.EnumerateObject())
            {
                if (int.TryParse(node.Name, out int id))
                {
                    result.Add(id);
                }
            }

            return result.ToArray();
        }

        private static int[] ReadParentNodes(
            ItemDefinition definition)
        {
            JsonElement? property =
                definition.GetProperty("ParentNodeIDs");

            if (property is not JsonElement value ||
                value.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<int>();
            }

            var result = new HashSet<int>();

            foreach (JsonElement node in value.EnumerateArray())
            {
                if (node.ValueKind == JsonValueKind.Number &&
                    node.TryGetInt32(out int id))
                {
                    result.Add(id);
                }
            }

            return result.ToArray();
        }
    }
}
