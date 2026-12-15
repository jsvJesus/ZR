using System.Diagnostics;
using System.Text.Json;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Items.Weapons
{
    public static class WeaponDefaultComponents
    {
        public static ItemInstance Initialize(
            ItemDatabase database,
            ItemInstance weapon)
        {
            ItemDefinition definition =
                database.Get(weapon.TypeId);

            if (definition.Class != ItemClass.Weapon ||
                weapon.Quantity != 1 ||
                weapon.WeaponModules.Count != 0)
            {
                return weapon;
            }

            var installed = Resolve(database, definition);
            if (installed.Count == 0)
            {
                return weapon;
            }

            var modules =
                new Dictionary<WeaponModuleKind, ItemInstance>();

            foreach (var component in installed)
            {
                modules.Add(
                    component.Key,
                    ItemInstance.Create(
                        database,
                        component.Value.TypeId));
            }

            return weapon.WithWeaponModules(modules);
        }

        internal static IReadOnlyDictionary<WeaponModuleKind, ItemDefinition> Resolve(
            ItemDatabase database,
            ItemDefinition definition)
        {
            string profileName =
                definition.ReadText("AttachShopBB");

            if (string.IsNullOrWhiteSpace(profileName))
            {
                return new Dictionary<WeaponModuleKind, ItemDefinition>();
            }

            string path = Path.Combine(
                database.SourceDirectory,
                "shopAttaches.json");

            if (!File.Exists(path))
            {
                Trace.TraceWarning(
                    $"Weapon configuration not found: {path}");

                return new Dictionary<WeaponModuleKind, ItemDefinition>();
            }

            using JsonDocument document =
                JsonDocument.Parse(File.ReadAllText(path));

            var definitions =
                new Dictionary<WeaponModuleKind, ItemDefinition>();

            foreach (JsonElement profile in
                     document.RootElement.EnumerateArray())
            {
                if (!string.Equals(
                        profile.GetProperty("Name").GetString(),
                        profileName,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                ReadComponents(
                    database,
                    profile,
                    definitions);

                break;
            }

            var installed =
                new Dictionary<WeaponModuleKind, ItemDefinition>();

            var remaining = definitions.ToList();

            bool changed;

            do
            {
                changed = false;

                foreach (var component in remaining.ToArray())
                {
                    var candidate =
                        new Dictionary<WeaponModuleKind, ItemDefinition>(
                            installed)
                        {
                            [component.Key] = component.Value
                        };

                    if (!WeaponModuleRules.CanFit(
                            definition,
                            candidate))
                    {
                        continue;
                    }

                    installed.Add(
                        component.Key,
                        component.Value);

                    remaining.Remove(component);

                    changed = true;
                }
            }
            while (changed && remaining.Count > 0);

            foreach (var component in remaining)
            {
                Trace.TraceWarning(
                    $"Default component {component.Value.TypeId} " +
                    $"cannot be attached to weapon {definition.TypeId}.");
            }

            return installed;
        }

        private static void ReadComponents(
            ItemDatabase database,
            JsonElement profile,
            Dictionary<WeaponModuleKind, ItemDefinition> result)
        {
            foreach (JsonElement group in
                     profile.GetProperty("groups").EnumerateArray())
            {
                if (group.GetProperty("chance").GetDouble() < 100 ||
                    group.GetProperty("rangeFrom").GetInt32() != 1 ||
                    group.GetProperty("rangeTo").GetInt32() != 1)
                {
                    continue;
                }

                JsonElement items = group.GetProperty("items");

                if (items.GetArrayLength() != 1)
                {
                    continue;
                }

                JsonElement item = items[0];

                if (item.GetProperty("dropChance").GetDouble() < 100 ||
                    item.GetProperty("rangeFrom").GetInt32() != 1 ||
                    item.GetProperty("rangeTo").GetInt32() != 1)
                {
                    continue;
                }

                int typeId =
                    item.GetProperty("itemID").GetInt32();

                if (!database.TryGet(
                        typeId,
                        out ItemDefinition? definition) ||
                    definition == null ||
                    !definition.IsSpawnable)
                {
                    Trace.TraceWarning(
                        $"Default component {typeId} is unavailable.");

                    continue;
                }

                WeaponModuleKind? kind =
                    WeaponModuleRules.GetKind(definition);

                if (kind == null)
                {
                    Trace.TraceWarning(
                        $"Unsupported default component {typeId}.");

                    continue;
                }

                // Shop profiles also describe optional muzzle accessories.
                if (kind == WeaponModuleKind.Muzzle)
                {
                    continue;
                }

                if (!result.TryAdd(kind.Value, definition))
                {
                    Trace.TraceWarning(
                        $"Duplicate default component slot: {kind.Value}.");
                }
            }
        }
    }
}
