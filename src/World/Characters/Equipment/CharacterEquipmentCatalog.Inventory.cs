using System.Text.Json;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items;

namespace ZoneReborn.World.Characters
{
    public sealed partial class CharacterEquipmentCatalog
    {
        public CharacterPartSelection[] ComposeInventory(
            IReadOnlyList<int> clothing,
            IReadOnlyDictionary<EquipmentSlot, int> weapons,
            EquipmentSlot? activeWeapon,
            IReadOnlyDictionary<EquipmentSlot, ItemInstance>? weaponInstances = null)
        {
            ArgumentNullException.ThrowIfNull(clothing);
            ArgumentNullException.ThrowIfNull(weapons);

            ItemDatabase database = ItemDatabase.Read(_assets);

            int[] moduleTypes = clothing
                .Where(typeId =>
                {
                    ItemDefinition definition = database.Get(typeId);

                    return EquipmentModuleRules.IsHeadDevice(definition) ||
                           EquipmentModuleRules.IsVisor(definition);
                })
                .ToArray();

            var outfit = new CharacterOutfit(
                clothing.Except(moduleTypes).ToArray());

            var result = Compose(outfit).ToList();

            foreach (int typeId in moduleTypes)
            {
                CharacterEquipmentItem module = Find(typeId);

                foreach (string model in module.ModelNames)
                {
                    ValidateModel(
                        _assets,
                        model,
                        $"Модуль экипировки {typeId}");

                    result.Add(
                        new CharacterPartSelection(
                            model,
                            module.Tints)
                        {
                            FirstPersonVisible = false
                        });
                }
            }

            Dictionary<int, string>? attachmentNodes = null;

            var defaultTints = new Dictionary<string, string>();

            foreach (var pair in weapons.OrderBy(pair => (int)pair.Key))
            {
                CharacterEquipmentItem item = Find(pair.Value);

                if (!item.IsWeapon ||
                    item.Weapon == null ||
                    item.ModelNames.Length == 0)
                {
                    throw new InvalidDataException(
                        $"Предмет {pair.Value} не является оружейной моделью.");
                }

                string attachment = pair.Key switch
                {
                    EquipmentSlot.PrimaryWeapon => "HP_weaponback",

                    EquipmentSlot.SecondaryPrimaryWeapon => "HP_weaponback2",

                    EquipmentSlot.SecondaryWeapon => "HP_Pistol",

                    _ => throw new InvalidDataException(
                        $"Некорректный оружейный слот {pair.Key}.")
                };

                string origin =
                    pair.Key == EquipmentSlot.SecondaryWeapon
                        ? "HP_Pistol"
                        : "HP_weaponback";

                bool active = pair.Key == activeWeapon;

                string rootId = $"weapon:{(int)pair.Key}";

                bool firstModel = true;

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
                            VisualId = firstModel ? rootId : null,

                            Weapon = active
                                ? item.Weapon
                                : null,

                            FirstPersonVisible = active
                        });

                    firstModel = false;
                }

                if (weaponInstances == null ||
                    !weaponInstances.TryGetValue(
                        pair.Key,
                        out ItemInstance? weapon) ||
                    weapon.WeaponModules.Count == 0)
                {
                    continue;
                }

                var definitions = weapon.WeaponModules.ToDictionary(
                    module => module.Key,
                    module => database.Get(module.Value.TypeId));

                WeaponModulePlacement[] placements =
                    WeaponModuleRules.ResolvePlacements(
                        database.Get(weapon.TypeId),
                        definitions)
                    ?? throw new InvalidDataException(
                        $"Некорректная конфигурация оружия {weapon.TypeId}.");

                if (attachmentNodes == null)
                {
                    string nodesPath = Path.Combine(
                        _assets.Root,
                        "config",
                        "weapon-attachment-nodes.json");

                    attachmentNodes =
                        JsonSerializer.Deserialize<Dictionary<int, string>>(
                            File.ReadAllText(nodesPath))
                        ?? throw new InvalidDataException(
                            "Не удалось прочитать точки крепления оружия.");
                }

                foreach (WeaponModulePlacement placement in placements)
                {
                    ItemDefinition module = placement.Definition;

                    if (!attachmentNodes.TryGetValue(
                            placement.NodeId,
                            out string? parentNode))
                    {
                        throw new InvalidDataException(
                            $"Неизвестный оружейный узел {placement.NodeId}.");
                    }

                    string parentId = placement.ParentKind.HasValue
                        ? $"{rootId}:{(int)placement.ParentKind.Value}"
                        : rootId;

                    string visualId =
                        $"{rootId}:{(int)placement.Kind}";

                    if (string.IsNullOrWhiteSpace(module.ModelPath))
                    {
                        throw new InvalidDataException(
                            $"У модуля {module.TypeId} отсутствует модель.");
                    }

                    ValidateModel(
                        _assets,
                        module.ModelPath,
                        $"Оружейный модуль {module.TypeId}");

                    string moduleOrigin =
                        module.ReadText("ModelOrigin");

                    bool activeSight =
                        active &&
                        placement.Kind == WeaponModuleKind.Sight &&
                        !string.IsNullOrWhiteSpace(
                            module.ReadText("ScopeType"));

                    float scopeSightOffset = activeSight
                        ? (float)(database.Get(weapon.TypeId)
                            .ReadNumber("sight_offset_scope_add") ?? 0d)
                        : 0f;

                    result.Add(
                        new CharacterPartSelection(
                            module.ModelPath,
                            defaultTints,
                            attachment,
                            string.IsNullOrWhiteSpace(moduleOrigin)
                                ? null
                                : moduleOrigin)
                        {
                            VisualId = visualId,
                            ParentVisualId = parentId,
                            ParentVisualNode = parentNode,
                            FirstPersonVisible = active,

                            UseAsActiveSight = activeSight,
                            ScopeSightOffset = scopeSightOffset
                        });
                }
            }

            return result.ToArray();
        }
    }
}
