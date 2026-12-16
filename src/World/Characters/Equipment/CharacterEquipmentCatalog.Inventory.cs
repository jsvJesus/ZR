using System.Text.Json;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Characters
{
    public sealed partial class CharacterEquipmentCatalog
    {
        public CharacterPartSelection[] ComposeInventory(
            IReadOnlyList<int> clothing,
            IReadOnlyDictionary<EquipmentSlot, int> weapons,
            EquipmentSlot? activeWeapon,
            IReadOnlyDictionary<EquipmentSlot, ItemInstance>? weaponInstances = null,
            int? raisedHoodType = null)
        {
            ArgumentNullException.ThrowIfNull(clothing);
            ArgumentNullException.ThrowIfNull(weapons);

            ItemDatabase database = _database;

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

            var result = Compose(outfit, raisedHoodType).ToList();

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

            foreach (var pair in weapons.OrderBy(pair => (int)pair.Key))
            {
                ItemInstance? instance = weaponInstances?.GetValueOrDefault(pair.Key);
                if (instance != null && instance.TypeId != pair.Value)
                {
                    throw new InvalidDataException($"Ожидалось оружие {pair.Value}, получено {instance.TypeId}.");
                }

                AddWeapon(result, Find(pair.Value), pair.Key, pair.Key == activeWeapon,
                    instance?.WeaponModules.ToDictionary(
                        module => module.Key,
                        module => database.Get(module.Value.TypeId)));
            }

            return result.ToArray();
        }

        private void AddWeapon(
            List<CharacterPartSelection> result,
            CharacterEquipmentItem item,
            EquipmentSlot slot,
            bool active,
            IReadOnlyDictionary<WeaponModuleKind, ItemDefinition>? definitions)
        {
            if (!item.IsWeapon ||
                item.Weapon == null ||
                item.ModelNames.Length == 0)
            {
                throw new InvalidDataException(
                    $"Предмет {item.TypeId} не является оружейной моделью.");
            }

            string attachment = slot switch
            {
                EquipmentSlot.PrimaryWeapon => "HP_weaponback",

                EquipmentSlot.SecondaryPrimaryWeapon => "HP_weaponback2",

                EquipmentSlot.SecondaryWeapon => "HP_Pistol",

                _ => throw new InvalidDataException(
                    $"Некорректный оружейный слот {slot}.")
            };

            string origin =
                slot == EquipmentSlot.SecondaryWeapon
                    ? "HP_Pistol"
                    : "HP_weaponback";

            string rootId = $"weapon:{(int)slot}";

            ItemDefinition definition = _database.Get(item.TypeId);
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
                        WeaponSource = firstModel ? (_database, definition) : null,

                        Weapon = active
                            ? item.Weapon
                            : null,

                        FirstPersonVisible = active
                    });

                firstModel = false;
            }

            if (definitions is { Count: > 0 })
            {
                result.AddRange(ComposeModules(_assets, definition,
                    definitions, rootId, attachment, active));
            }
        }

        internal static IEnumerable<CharacterPartSelection> ComposeModules(
            AssetPaths assets,
            ItemDefinition weapon,
            IReadOnlyDictionary<WeaponModuleKind, ItemDefinition> definitions,
            string rootId,
            string? attachment,
            bool active)
        {
            WeaponModulePlacement[] placements =
                WeaponModuleRules.ResolvePlacements(
                    weapon,
                    definitions)
                ?? throw new InvalidDataException(
                    $"Некорректная конфигурация оружия {weapon.TypeId}.");

            string nodesPath = Path.Combine(assets.Root, "config", "weapon-attachment-nodes.json");
            var attachmentNodes = JsonSerializer.Deserialize<Dictionary<int, string>>(
                File.ReadAllText(nodesPath))
                ?? throw new InvalidDataException($"Не удалось прочитать точки крепления из {nodesPath}.");

            foreach (WeaponModulePlacement placement in placements)
            {
                ItemDefinition module = placement.Definition;

                if (!attachmentNodes.TryGetValue(
                        placement.NodeId,
                        out string? parentNode))
                {
                    throw new InvalidDataException(
                        $"Оружие {weapon.TypeId} ({weapon.ModelPath}), модуль {module.TypeId} ({module.ModelPath}): неизвестный узел {placement.NodeId} в {nodesPath}.");
                }

                string parentId = placement.ParentKind.HasValue
                    ? $"{rootId}:{(int)placement.ParentKind.Value}"
                    : rootId;

                string visualId =
                    $"{rootId}:{(int)placement.Kind}";

                if (string.IsNullOrWhiteSpace(module.ModelPath))
                {
                    throw new InvalidDataException(
                        $"Оружие {weapon.TypeId} ({weapon.ModelPath}): у модуля {module.TypeId} пустой ModelPath.");
                }

                ValidateModel(
                    assets,
                    module.ModelPath,
                    $"Оружие {weapon.TypeId} ({weapon.ModelPath}), модуль {module.TypeId}");

                string moduleOrigin =
                    module.ReadText("ModelOrigin");

                bool activeSight =
                    active &&
                    placement.Kind == WeaponModuleKind.Sight &&
                    !string.IsNullOrWhiteSpace(
                        module.ReadText("ScopeType"));

                float scopeSightOffset = activeSight
                    ? (float)(weapon.ReadNumber("sight_offset_scope_add") ?? 0d)
                    : 0f;

                yield return new CharacterPartSelection(
                    module.ModelPath,
                    NoTints,
                    attachment,
                    string.IsNullOrWhiteSpace(moduleOrigin)
                        ? null
                        : moduleOrigin)
                {
                    VisualId = visualId,
                    ModuleTypeId = module.TypeId,
                    WeaponTypeId = weapon.TypeId,
                    ParentVisualId = parentId,
                    ParentVisualNode = parentNode,
                    FirstPersonVisible = active,

                    UseAsActiveSight = activeSight,
                    ScopeSightOffset = scopeSightOffset
                };
            }
        }
    }
}
