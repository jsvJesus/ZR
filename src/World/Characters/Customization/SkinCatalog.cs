using System.Text.Json;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Characters.Customization
{
    public sealed class SkinCatalog
    {
        private readonly Dictionary<int, SkinDefinition> _skins;

        public IReadOnlyList<SkinDefinition> Skins =>
            _skins.Values
                .OrderBy(skin => skin.Id)
                .ToArray();

        private SkinCatalog(
            IEnumerable<SkinDefinition> skins)
        {
            _skins = skins.ToDictionary(
                skin => skin.Id);
        }

        public SkinDefinition? Find(int id)
        {
            return _skins.GetValueOrDefault(id);
        }

        public static SkinCatalog Read(
            ItemDatabase database,
            CharacterEquipmentCatalog characterCatalog,
            string packsRoot)
        {
            var skins = new List<SkinDefinition>();

            AddDefault(
                skins,
                database,
                characterCatalog,
                1,
                "Базовая куртка",
                "Jacket",
                "characters2/clothing/body/body_adidas/body_adidas.model");

            AddDefault(
                skins,
                database,
                characterCatalog,
                2,
                "Базовые штаны",
                "Pants",
                "characters2/clothing/legs/legs_adidas/legs_adidas.model");

            AddDefault(
                skins,
                database,
                characterCatalog,
                3,
                "Базовая обувь",
                "Shoes",
                "characters2/clothing/boots/boots_adidas/boots_adidas.model");

            string path = Path.Combine(
                packsRoot,
                "customization",
                "skins.json");

            if (File.Exists(path))
            {
                SkinDefinition[] additional =
                    JsonSerializer.Deserialize<SkinDefinition[]>(
                        File.ReadAllText(path),
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        })
                    ?? Array.Empty<SkinDefinition>();

                foreach (SkinDefinition skin in additional)
                {
                    ValidateSkin(
                        database,
                        characterCatalog,
                        skin);

                    if (skins.Any(item => item.Id == skin.Id))
                    {
                        throw new InvalidDataException(
                            $"Повторный ID скина: {skin.Id}.");
                    }

                    skins.Add(skin);
                }
            }

            return new SkinCatalog(skins);
        }

        private static void AddDefault(
            List<SkinDefinition> skins,
            ItemDatabase database,
            CharacterEquipmentCatalog catalog,
            int id,
            string name,
            string group,
            string model)
        {
            ItemDefinition? definition =
                catalog.DefaultOutfit.ItemTypes
                    .Select(database.Get)
                    .SingleOrDefault(item =>
                        item.ModelNames.Contains(
                            model,
                            StringComparer.OrdinalIgnoreCase));

            if (definition == null)
            {
                throw new InvalidDataException(
                    $"Не найдена базовая модель скина: {model}.");
            }

            skins.Add(
                new SkinDefinition(
                    id,
                    name,
                    group,
                    definition.TypeId,
                    true));
        }

        private static void ValidateSkin(
            ItemDatabase database,
            CharacterEquipmentCatalog catalog,
            SkinDefinition skin)
        {
            if (skin.Id < 1000 ||
                skin.IsDefault ||
                string.IsNullOrWhiteSpace(skin.Name) ||
                skin.Group is not (
                    "Jacket" or
                    "Pants" or
                    "Shoes"))
            {
                throw new InvalidDataException(
                    $"Некорректный скин: {skin.Id}.");
            }

            if (!database.TryGet(
                    skin.ModelTypeId,
                    out ItemDefinition? definition) ||
                definition == null ||
                !definition.IsEnabled ||
                definition.Class != ItemClass.Cloth ||
                definition.ModelNames.Count == 0 ||
                !catalog.Items.Any(item =>
                    item.TypeId == skin.ModelTypeId &&
                    !item.IsWeapon))
            {
                throw new InvalidDataException(
                    $"Не найдена модель скина {skin.Id}.");
            }

            EquipmentSlot[] slots =
                EquipmentRules.GetOriginalClothingSlots(
                    definition);

            if (slots.Length == 0 ||
                slots.Any(slot =>
                    !IsAllowedSlot(skin.Group, slot)))
            {
                throw new InvalidDataException(
                    $"Модель скина {skin.Id} не соответствует группе {skin.Group}.");
            }
        }

        private static bool IsAllowedSlot(
            string group,
            EquipmentSlot slot)
        {
            return group switch
            {
                "Jacket" => slot is
                    EquipmentSlot.Body or
                    EquipmentSlot.UnderwearBody or
                    EquipmentSlot.Undershirt or
                    EquipmentSlot.MiddleShirt or
                    EquipmentSlot.Jacket or
                    EquipmentSlot.CosmeticBody,

                "Pants" => slot is
                    EquipmentSlot.Legs or
                    EquipmentSlot.UnderwearLegs or
                    EquipmentSlot.Underpants or
                    EquipmentSlot.Pants or
                    EquipmentSlot.CosmeticPants,

                "Shoes" => slot is
                    EquipmentSlot.Feet or
                    EquipmentSlot.UnderwearFoot or
                    EquipmentSlot.Shoes or
                    EquipmentSlot.CosmeticShoes,

                _ => false
            };
        }
    }
}
