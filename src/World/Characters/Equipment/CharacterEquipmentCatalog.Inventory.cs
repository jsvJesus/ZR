using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Characters
{
    public sealed partial class CharacterEquipmentCatalog
    {
        public CharacterPartSelection[] ComposeInventory(
            IReadOnlyList<int> clothing,
            IReadOnlyDictionary<EquipmentSlot, int> weapons,
            EquipmentSlot? activeWeapon)
        {
            ArgumentNullException.ThrowIfNull(clothing);
            ArgumentNullException.ThrowIfNull(weapons);

            var outfit = new CharacterOutfit(
                clothing.ToArray());

            var result = Compose(outfit).ToList();

            foreach (var pair in weapons.OrderBy(
                         pair => (int)pair.Key))
            {
                CharacterEquipmentItem item =
                    Find(pair.Value);

                if (!item.IsWeapon ||
                    item.Weapon == null ||
                    item.ModelNames.Length == 0)
                {
                    throw new InvalidDataException(
                        $"Предмет {pair.Value} не является оружейной моделью.");
                }

                string attachment = pair.Key switch
                {
                    EquipmentSlot.PrimaryWeapon =>
                        "HP_weaponback",

                    EquipmentSlot.SecondaryPrimaryWeapon =>
                        "HP_weaponback2",

                    EquipmentSlot.SecondaryWeapon =>
                        "HP_Pistol",

                    _ => throw new InvalidDataException(
                        $"Некорректный оружейный слот {pair.Key}.")
                };

                string origin =
                    pair.Key == EquipmentSlot.SecondaryWeapon
                        ? "HP_Pistol"
                        : "HP_weaponback";

                bool active = pair.Key == activeWeapon;

                foreach (string model in item.ModelNames)
                {
                    ValidateModel(
                        _assets,
                        model,
                        $"Оружие {item.TypeId}");

                    result.Add(
                        new CharacterPartSelection(
                            model,
                            item.Tints,
                            attachment,
                            origin)
                        {
                            Weapon = active
                                ? item.Weapon
                                : null,

                            FirstPersonVisible = active
                        });
                }
            }

            return result.ToArray();
        }
    }
}
