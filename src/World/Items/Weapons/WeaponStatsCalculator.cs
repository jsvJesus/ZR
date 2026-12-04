using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Items.Weapons
{
    public static class WeaponStatsCalculator
    {
        public static WeaponEffectiveStats? Calculate(
            ItemDatabase database,
            ItemInstance weapon)
        {
            ItemDefinition definition =
                database.Get(weapon.TypeId);

            if (definition.Class != ItemClass.Weapon)
            {
                return null;
            }

            double recoilMultiplier = 1d;
            double spreadMultiplier = 1d;

            int? magazineCapacity =
                definition.ReadInt("AmmoCapacity");

            int? builtinMagazine =
                definition.ReadInt("BuiltinMagazine");

            if (builtinMagazine is > 0 &&
                database.TryGet(
                    builtinMagazine.Value,
                    out ItemDefinition? magazineDefinition))
            {
                magazineCapacity =
                    magazineDefinition?.ReadInt("AmmoCapacity")
                    ?? magazineCapacity;
            }

            string scopeType =
                definition.ReadText("ScopeType");

            bool disableStandardSight =
                definition.ReadBool("DisableStandardSight");

            string shotSfx =
                definition.ReadText("ShotSFX");

            string shotSmokeSfx =
                definition.ReadText("ShotSmokeSFX");

            foreach (var pair in weapon.WeaponModules.OrderBy(pair => pair.Key))
            {
                ItemDefinition module =
                    database.Get(pair.Value.TypeId);

                recoilMultiplier *= ReadMultiplier(
                    module,
                    "RecoilMod");

                spreadMultiplier *= ReadMultiplier(
                    module,
                    "SpreadMod");

                switch (pair.Key)
                {
                    case WeaponModuleKind.Magazine:
                        magazineCapacity =
                            module.ReadInt("AmmoCapacity")
                            ?? magazineCapacity;

                        break;

                    case WeaponModuleKind.Sight:
                        scopeType =
                            module.ReadText("ScopeType");

                        disableStandardSight =
                            module.ReadBool("DisableStandardSight");

                        break;

                    case WeaponModuleKind.Muzzle:
                        shotSfx = ReadText(
                            module,
                            "ShotSFX",
                            shotSfx);

                        shotSmokeSfx = ReadText(
                            module,
                            "ShotSmokeSFX",
                            shotSmokeSfx);

                        break;
                }
            }

            double? baseSpread = definition.Spread;

            return new WeaponEffectiveStats(
                baseSpread,
                baseSpread * spreadMultiplier,
                spreadMultiplier,
                recoilMultiplier,
                definition.RateOfFire,
                magazineCapacity,
                weapon.GetWeight(database),
                weapon.WeaponModules.Count,
                scopeType,
                disableStandardSight,
                shotSfx,
                shotSmokeSfx);
        }

        private static double ReadMultiplier(
            ItemDefinition definition,
            string key)
        {
            double value =
                definition.ReadNumber(key) ?? 1d;

            return double.IsFinite(value) && value > 0d
                ? value
                : 1d;
        }

        private static string ReadText(
            ItemDefinition definition,
            string key,
            string fallback)
        {
            string value = definition.ReadText(key);

            return string.IsNullOrWhiteSpace(value)
                ? fallback
                : value;
        }
    }
}
