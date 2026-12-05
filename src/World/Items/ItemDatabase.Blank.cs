namespace ZoneReborn.World.Items;

public sealed partial class ItemDatabase
{
        private static Dictionary<object, object?> CreateBlankSource(
            ItemClass itemClass)
        {
            var source = new Dictionary<object, object?>
            {
                ["Category"] = itemClass switch
                {
                    ItemClass.Weapon => 0L,
                    ItemClass.Cloth => 16L,
                    ItemClass.Ammo => 8L,
                    ItemClass.Artifact => 37L,
                    ItemClass.Buff => 35L,
                    ItemClass.Explosion => 33L,
                    _ => 42L
                },

                ["Weight"] = 0d,
                ["Cost"] = 0L,
                ["MaxCondition"] = 0L,
                ["IconName"] = "",
                ["ModelPath"] = "",
                ["OnFlorModel"] = "",

                ["ModelNames"] =
                    new Dictionary<object, object?> { [0L] = "" }
            };

            if (itemClass == ItemClass.Weapon)
            {
                source["GunType"] = 1L;
                source["weaponSlot"] = 2L;
                source["BuiltinMagazine"] = 0L;
                source["MagazineClassList"] = new List<object?> { "" };
                source["AttachShopBB"] = "";
            }
            if (itemClass == ItemClass.Cloth)
            {
                source["SlotType"] = new List<object?> { 105L };
                source["Defence"] = new Dictionary<object, object?>();
            }

            if (itemClass == ItemClass.Buff)
            {
                source["CanUse"] = true;

                source["PackageSize"] = 1L;

                source["InconstantProperties"] =
                    new Dictionary<object, object?>
                    {
                        [0L] = 1L
                    };

                source["Action_use_time"] = 0d;

                source["Effect"] = new Dictionary<object, object?>
                {
                    [0L] = 0L
                };

                source["SubEffects"] = new List<object?>();
            }

            if (itemClass is ItemClass.Ammo or ItemClass.Explosion)
            {
                long damageType =
                    itemClass == ItemClass.Ammo ? 1L : 2L;

                source["Penetration"] = 0d;

                source["DamageMain"] =
                    new Dictionary<object, object?>
                    {
                        [damageType] = new List<object?>
                        {
                            0d,
                            0d
                        }
                    };
            }

            return source;
        }

}
