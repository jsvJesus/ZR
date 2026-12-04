using System.Globalization;
using System.Text.Json;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Items.Weapons
{
    public static class WeaponMagazineRules
    {
        public static ItemDefinition? GetMagazineDefinition(
            ItemDatabase database,
            ItemInstance item)
        {
            ItemDefinition definition =
                database.Get(item.TypeId);

            if (WeaponModuleRules.IsMagazine(definition))
            {
                return definition;
            }

            if (definition.Class != ItemClass.Weapon)
            {
                return null;
            }

            int? builtinMagazine =
                definition.ReadInt("BuiltinMagazine");

            if (builtinMagazine is > 0 &&
                database.TryGet(
                    builtinMagazine.Value,
                    out ItemDefinition? magazine))
            {
                return magazine;
            }

            return null;
        }

        public static bool CanLoadAmmo(
            ItemDefinition magazine,
            ItemDefinition ammo)
        {
            if (!ammo.IsEnabled ||
                ammo.Class != ItemClass.Ammo)
            {
                return false;
            }

            int? ammoClass = ammo.ReadInt("AmmoClass");

            if (!ammoClass.HasValue)
            {
                return false;
            }

            if (magazine.ReadInt("AmmoClass") == ammoClass)
            {
                return true;
            }

            return ReadAdditionalMultiplier(
                magazine,
                ammoClass.Value) is > 0d;
        }

        public static int GetCapacity(
            ItemDefinition magazine,
            ItemDefinition? ammo = null)
        {
            int capacity = Math.Max(
                0,
                magazine.ReadInt("AmmoCapacity") ?? 0);

            if (ammo == null)
            {
                return capacity;
            }

            if (!CanLoadAmmo(magazine, ammo))
            {
                return 0;
            }

            int? ammoClass = ammo.ReadInt("AmmoClass");

            if (!ammoClass.HasValue ||
                magazine.ReadInt("AmmoClass") == ammoClass)
            {
                return capacity;
            }

            double multiplier =
                ReadAdditionalMultiplier(
                    magazine,
                    ammoClass.Value) ?? 1d;

            return (int)Math.Clamp(
                capacity * multiplier,
                0d,
                int.MaxValue);
        }

        private static double? ReadAdditionalMultiplier(
            ItemDefinition magazine,
            int ammoClass)
        {
            JsonElement? property =
                magazine.GetProperty("AmmoClassAdditional");

            if (property is not JsonElement classes ||
                classes.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            string key = ammoClass.ToString(
                CultureInfo.InvariantCulture);

            if (!classes.TryGetProperty(
                    key,
                    out JsonElement value) ||
                value.ValueKind != JsonValueKind.Number ||
                !value.TryGetDouble(out double multiplier) ||
                !double.IsFinite(multiplier) ||
                multiplier <= 0d)
            {
                return null;
            }

            return multiplier;
        }
    }
}
