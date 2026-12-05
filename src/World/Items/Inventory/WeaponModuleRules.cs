using System.Text.Json;

namespace ZoneReborn.World.Items.Inventory
{
    public static class WeaponModuleRules
    {
        private const int MagazineNodeId = 1;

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

            return definition.GameplayCategoryId switch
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

        public static bool IsMagazine(
            ItemDefinition definition)
        {
            return definition.Class == ItemClass.Part &&
                   definition.ReadInt("PartType") == 2 &&
                   definition.GameplayCategoryId == 9;
        }

        public static bool CanUseMagazine(
            ItemDefinition weapon,
            ItemDefinition magazine)
        {
            if (weapon.Class != ItemClass.Weapon ||
                !IsMagazine(magazine) ||
                !weapon.IsEnabled ||
                !magazine.IsEnabled)
            {
                return false;
            }

            if (weapon.ReadInt("BuiltinMagazine") is > 0)
            {
                return false;
            }

            string magazineClass =
                magazine.ReadText("MagazineClass");

            if (string.IsNullOrWhiteSpace(magazineClass))
            {
                return false;
            }

            JsonElement? property =
                weapon.GetProperty("MagazineClassList");

            if (property is not JsonElement classes ||
                classes.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (JsonElement value in
                     classes.EnumerateArray())
            {
                if (value.ValueKind == JsonValueKind.String &&
                    string.Equals(
                        value.GetString(),
                        magazineClass,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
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
            if (weapon.Class != ItemClass.Weapon ||
                !weapon.IsEnabled)
            {
                return null;
            }

            foreach (var pair in modules)
            {
                if (GetKind(pair.Value) != pair.Key)
                {
                    return null;
                }

                if (pair.Key == WeaponModuleKind.Magazine &&
                    !CanUseMagazine(weapon, pair.Value))
                {
                    return null;
                }
            }

            var availableNodes = ReadChildrenNodes(weapon)
                .Select(node => (
                    Owner: (WeaponModuleKind?)null,
                    Node: node))
                .ToList();

            if (modules.ContainsKey(WeaponModuleKind.Magazine) &&
                !availableNodes.Any(
                    node => node.Node == MagazineNodeId))
            {
                availableNodes.Add(
                    (null, MagazineNodeId));
            }

            var remaining = modules
                .OrderBy(pair => pair.Key)
                .ToArray();

            var placements =
                new List<WeaponModulePlacement>();

            return ResolveGraph(
                availableNodes,
                remaining,
                placements)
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

            for (int index = 0;
                 index < remaining.Length;
                 index++)
            {
                var module = remaining[index];

                bool isMagazine =
                    module.Key == WeaponModuleKind.Magazine;

                int[] parentNodes = isMagazine
                    ? new[] { MagazineNodeId }
                    : ReadParentNodes(module.Value);

                for (int nodeIndex = 0;
                     nodeIndex < availableNodes.Count;
                     nodeIndex++)
                {
                    var target =
                        availableNodes[nodeIndex];

                    if (!parentNodes.Contains(target.Node))
                    {
                        continue;
                    }

                    if (isMagazine &&
                        target.Owner.HasValue)
                    {
                        continue;
                    }

                    var nextNodes =
                        new List<(WeaponModuleKind? Owner, int Node)>(
                            availableNodes);

                    nextNodes.RemoveAt(nodeIndex);

                    foreach (int child in
                             ReadChildrenNodes(module.Value))
                    {
                        nextNodes.Add(
                            (module.Key, child));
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

                    if (ResolveGraph(
                            nextNodes,
                            nextRemaining,
                            placements))
                    {
                        return true;
                    }

                    placements.RemoveAt(
                        placements.Count - 1);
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

            foreach (JsonProperty node in
                     value.EnumerateObject())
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

            foreach (JsonElement node in
                     value.EnumerateArray())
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
