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
            if (weapon.Class != ItemClass.Weapon ||
                !weapon.IsEnabled)
            {
                return false;
            }

            foreach (var pair in modules)
            {
                if (GetKind(pair.Value) != pair.Key)
                {
                    return false;
                }
            }

            var availableNodes = ReadChildrenNodes(weapon)
                .Select(node => (Owner: 0, Node: node))
                .ToList();

            ItemDefinition[] remaining = modules.Values.ToArray();

            return ValidateGraph(
                availableNodes,
                remaining,
                1);
        }

        private static bool ValidateGraph(
            List<(int Owner, int Node)> availableNodes,
            ItemDefinition[] remaining,
            int nextOwner)
        {
            if (remaining.Length == 0)
            {
                return true;
            }

            for (int index = 0; index < remaining.Length; index++)
            {
                ItemDefinition module = remaining[index];

                int[] parentNodes = ReadParentNodes(module);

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
                        new List<(int Owner, int Node)>(availableNodes);

                    nextNodes.RemoveAt(nodeIndex);

                    foreach (int child in ReadChildrenNodes(module))
                    {
                        nextNodes.Add((nextOwner, child));
                    }

                    ItemDefinition[] nextRemaining = remaining
                        .Where((_, i) => i != index)
                        .ToArray();

                    if (ValidateGraph(
                            nextNodes,
                            nextRemaining,
                            nextOwner + 1))
                    {
                        return true;
                    }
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
