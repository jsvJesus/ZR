using System.Globalization;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items
{
    public sealed record ItemPropertyField(
        string Path,
        string Label,
        string Value,
        string ValueType);

    internal static class ItemPropertyFields
    {
        private sealed record Binding(
            ItemPropertyField Field,
            object? OriginalValue,
            object? DefaultValue,
            Action<object?> Write,
            string Root);

        public static IReadOnlyList<ItemPropertyField> Read(
            ItemDefinition item)
        {
            return Build(
                    Copy(item.Source),
                    item.Class,
                    item.IsCustom,
                    item.GetEffectName)
                .Select(binding => binding.Field)
                .ToArray();
        }

        public static Dictionary<object, object?> Apply(
            Dictionary<object, object?> source,
            ItemClass itemClass,
            bool isCustom,
            Dictionary<string, string>? changes,
            AssetPaths assets,
            bool allowIncompleteResources = false)
        {
            if (changes == null || changes.Count == 0)
            {
                return source;
            }

            Dictionary<object, object?> result = Copy(source);

            Dictionary<string, Binding> bindings = Build(
                    result,
                    itemClass,
                    isCustom,
                    null)
                .ToDictionary(
                    binding => binding.Field.Path,
                    StringComparer.Ordinal);

            foreach (var change in changes)
            {
                if (!bindings.TryGetValue(
                        change.Key,
                        out Binding? binding))
                {
                    throw new InvalidDataException(
                        $"Неизвестное свойство: {change.Key}");
                }

                if (binding.Field.Value == change.Value.Trim()) continue;

                object? value = ParseValue(
                    binding,
                    change.Value);

                ValidateValue(
                    binding,
                    value,
                    assets,
                    itemClass,
                    allowIncompleteResources);

                binding.Write(value);
            }

            ValidateDamageRanges(
                result,
                changes.Keys);

            return result;
        }

        public static Dictionary<object, object?> Copy(
            Dictionary<object, object?> source)
        {
            return source.ToDictionary(
                pair => pair.Key,
                pair => CopyValue(pair.Value));
        }

        private static object? CopyValue(object? value)
        {
            return value switch
            {
                Dictionary<object, object?> map => Copy(map),

                TypedJsonTuple tuple => new TypedJsonTuple(tuple.Select(CopyValue)),

                List<object?> list =>
                    list.Select(CopyValue).ToList(),

                _ => value
            };
        }

        private static List<Binding> Build(
            Dictionary<object, object?> data,
            ItemClass itemClass,
            bool isCustom,
            Func<int, string>? effectName)
        {
            var result = new List<Binding>();

            // Display subcategories are independent from the source gameplay category.
            if (!data.ContainsKey("GameplayCategory") && data.GetValueOrDefault("Category") is long gameplayCategory)
                data["GameplayCategory"] = gameplayCategory;

            void AddScalar(
                string key,
                string label,
                object fallback)
            {
                data.TryGetValue(key, out object? value);

                Add(
                    result,
                    key,
                    label,
                    value,
                    fallback,
                    updated => data[key] = updated,
                    key);
            }

            void AddTree(
                string key,
                string label)
            {
                if (!data.TryGetValue(key, out object? value) ||
                    value == null)
                {
                    return;
                }

                Walk(
                    result,
                    key,
                    key,
                    label,
                    value,
                    updated => data[key] = updated,
                    effectName,
                    []);
            }

            AddScalar("Weight", "Вес, кг", 0d);

            AddScalar("Cost", "Базовая стоимость", 0L);

            AddScalar(
                "MaxCondition",
                "Максимальная прочность",
                0L);

            AddScalar(
                "Category",
                "ID подкатегории",
                42L);

            AddScalar("GameplayCategory", "Gameplay category ID", 42L);

            AddScalar(
                "RepairDifficulty",
                "Сложность ремонта",
                0d);

            AddScalar(
                "exp_Level",
                "Требуемый уровень",
                0L);

            switch (itemClass)
            {
                case ItemClass.Weapon:
                    AddScalar("GunType", "Weapon type", 1L);
                    AddScalar("weaponSlot", "Weapon slot (1/2)", 2L);
                    AddScalar("BuiltinMagazine", "Built-in magazine TypeID (0 = detachable)", 0L);
                    AddScalar("AttachShopBB", "Default component profile", "");
                    AddTree("MagazineClassList", "Compatible magazine classes");
                    AddScalar(
                        "rateOfFireSM",
                        "Скорострельность (SO)",
                        0d);

                    AddScalar(
                        "gun_bulletSpreadGrad",
                        "Разброс (SO)",
                        0d);

                    AddScalar(
                        "Penetration",
                        "Пробитие",
                        0d);

                    AddTree(
                        "DamageMain",
                        "Основной урон");

                    AddTree(
                        "DamageAdditional",
                        "Дополнительный урон");

                    break;

                case ItemClass.Cloth:
                    AddScalar("UseBaseModelOnly", "Использовать только базовые модели (без альтернатив)", false);
                    AddTree("SlotType", "Equipment slots (101–133)");
                    AddScalar(
                        "SupportsHeadDevice",
                        "Поддержка ПНВ и налобного фонаря",
                        false);

                    AddScalar(
                        "SupportsVisor",
                        "Поддержка съёмного забрала",
                        false);

                    AddScalar(
                        "SupportsArmorPlate",
                        "Поддержка бронепластин",
                        false);

                    AddScalar(
                        "EquipmentModule",
                        "Тип модуля: None / HeadDevice / Visor",
                        "None");

                    AddScalar(
                        "GadjetSlots",
                        "Слоты устройств",
                        0L);

                    AddScalar(
                        "WearableCategory",
                        "Назначение: Auto / Equipment / None",
                        "Auto");

                    AddTree(
                        "Defence",
                        "Защита");

                    AddTree(
                        "EquipEffect",
                        "Эффекты экипировки");

                    break;

                case ItemClass.Buff:
                    AddScalar(
                        "CanUse",
                        "Можно использовать",
                        true);

                    AddScalar(
                        "PackageSize",
                        "Размер упаковки",
                        1L);

                    if (data.TryGetValue(
                            "InconstantProperties",
                            out object? rawProperties) &&
                        rawProperties is Dictionary<object, object?> properties)
                    {
                        properties.TryGetValue(
                            0L,
                            out object? uses);

                        Add(
                            result,
                            "InconstantProperties/#0",
                            "Начальное количество использований",
                            uses,
                            1L,
                            updated => properties[0L] = updated,
                            "InconstantProperties");
                    }

                    AddScalar(
                        "Action_use_time",
                        "Время использования, сек.",
                        0d);

                    AddTree(
                        "Effect",
                        "Основной эффект");

                    AddTree(
                        "SubEffects",
                        "Дополнительные эффекты");

                    break;

                case ItemClass.Ammo:
                case ItemClass.Explosion:
                    AddScalar(
                        "Penetration",
                        "Пробитие",
                        0d);

                    AddTree(
                        "DamageMain",
                        "Основной урон");

                    AddTree(
                        "DamageAdditional",
                        "Дополнительный урон");

                    AddTree(
                        "DamageKinetic",
                        "Кинетический урон");

                    break;

                default:
                    AddTree(
                        "Effect",
                        "Основной эффект");

                    AddTree(
                        "SubEffects",
                        "Дополнительные эффекты");

                    AddTree(
                        "EquipEffect",
                        "Эффекты экипировки");

                    break;
            }

            if (itemClass == ItemClass.Loot)
            {
                AddScalar(
                    "EquipmentModule",
                    "Тип модуля: None / ArmorPlate",
                    "None");
            }

            AddScalar(
                "IconName",
                "Путь DDS-иконки",
                "");

            AddScalar(
                "OnFlorModel",
                "Модель предмета на земле",
                "");

            AddScalar("IconShopItem", "Shop DDS icon", "");

            {
                if ((isCustom || itemClass == ItemClass.Cloth) && (!data.TryGetValue("ModelNames", out object? existingModels) || existingModels is Dictionary<object, object?> { Count: 0 }))
                    data["ModelNames"] = new Dictionary<object, object?> { [0L] = "" };
                AddScalar(
                    "ModelPath",
                    "Основная модель",
                    "");

                AddTree(
                    "ModelNames",
                    "Дополнительные модели");
            }

            return result;
        }

        private static void Walk(
            List<Binding> result,
            string root,
            string path,
            string label,
            object? value,
            Action<object?> write,
            Func<int, string>? effectName,
            string[] segments)
        {
            if (value is Dictionary<object, object?> map)
            {
                foreach (var pair in map.ToArray())
                {
                    object key = pair.Key;

                    string keyText = Convert.ToString(
                        key,
                        CultureInfo.InvariantCulture) ?? "";

                    string keyPath = key is long
                        ? $"#{keyText}"
                        : $"@{Uri.EscapeDataString(keyText)}";

                    string childLabel = ChildLabel(
                        root,
                        segments,
                        keyText);

                    if (root == "SubEffects" &&
                        keyText == "Effect" &&
                        pair.Value is long effectId &&
                        effectId is >= 0 and <= int.MaxValue &&
                        effectName != null)
                    {
                        childLabel +=
                            $" — {effectName((int)effectId)}";
                    }

                    Walk(
                        result,
                        root,
                        $"{path}/{keyPath}",
                        $"{label} / {childLabel}",
                        pair.Value,
                        updated => map[key] = updated,
                        effectName,
                        [.. segments, keyText]);
                }

                return;
            }

            if (value is List<object?> list)
            {
                for (int index = 0; index < list.Count; index++)
                {
                    int captured = index;

                    string indexText = index.ToString(
                        CultureInfo.InvariantCulture);

                    string childLabel =
                        root is "DamageMain" or
                            "DamageAdditional" or
                            "DamageKinetic"
                        ? index switch
                        {
                            0 => "Минимум",
                            1 => "Максимум",
                            _ => $"Значение {index + 1}"
                        }
                        : $"Запись {index + 1}";

                    Walk(
                        result,
                        root,
                        $"{path}/[{indexText}]",
                        $"{label} / {childLabel}",
                        list[index],
                        updated => list[captured] = updated,
                        effectName,
                        [.. segments, indexText]);
                }

                return;
            }

            if (root == "ModelNames" && value is not string)
            {
                return;
            }

            Add(
                result,
                path,
                label,
                value,
                value,
                write,
                root);
        }

        private static string ChildLabel(
            string root,
            string[] segments,
            string key)
        {
            if (root is "DamageMain" or
                "DamageAdditional" or
                "DamageKinetic")
            {
                return segments.Length == 0
                    ? ItemStatNames.Damage(key)
                    : key;
            }

            if (root == "Defence")
            {
                return segments.Length switch
                {
                    0 => ItemStatNames.BodyZone(key),

                    1 => key == "1"
                        ? ItemStatNames.Damage(key) + " (ед. SO)"
                        : ItemStatNames.Damage(key) + " (10 ед. SO = 1%)",

                    _ => key
                };
            }

            if (root is "Effect" or "SubEffects")
            {
                return ItemStatNames.EffectProperty(key);
            }

            return key;
        }

        private static void Add(
            List<Binding> result,
            string path,
            string label,
            object? value,
            object? fallback,
            Action<object?> write,
            string root)
        {
            object? typeValue = value ?? fallback;

            string valueType = typeValue switch
            {
                bool => "Boolean",
                long => "Integer",
                double => "Number",
                string => "Text",
                _ => ""
            };

            if (valueType.Length == 0)
            {
                return;
            }

            string text = value switch
            {
                bool boolean => boolean ? "true" : "false",

                double number => number.ToString(
                    "R",
                    CultureInfo.InvariantCulture),

                null => "",

                _ => Convert.ToString(
                    value,
                    CultureInfo.InvariantCulture) ?? ""
            };

            result.Add(new Binding(
                new ItemPropertyField(
                    path,
                    label,
                    text,
                    valueType),
                value,
                fallback,
                write,
                root));
        }

        private static object ParseValue(
            Binding binding,
            string text)
        {
            text = text.Trim();

            object? typeValue =
                binding.OriginalValue ??
                binding.DefaultValue;

            if (typeValue is string)
            {
                return text;
            }

            if (typeValue is bool)
            {
                if (bool.TryParse(text, out bool boolean))
                {
                    return boolean;
                }

                if (text == "1") return true;
                if (text == "0") return false;
            }

            if (typeValue is long &&
                long.TryParse(
                    text,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out long integer))
            {
                return integer;
            }

            if (typeValue is double &&
                double.TryParse(
                    text.Replace(',', '.'),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double number) &&
                double.IsFinite(number))
            {
                return number;
            }

            throw new InvalidDataException(
                $"Некорректное значение: {binding.Field.Label}");
        }

        private static void ValidateValue(
            Binding binding,
            object? value,
            AssetPaths assets,
            ItemClass itemClass,
            bool allowIncompleteResources)
        {
            string path = binding.Field.Path;

            if (path == "weaponSlot" && value is long slot && slot is not (1 or 2))
                throw new InvalidDataException("Weapon slot must be 1 or 2.");
            if (path == "GunType" && value is long gunType && gunType is < 1 or > 12)
                throw new InvalidDataException("Weapon type must be between 1 and 12.");
            if (path.StartsWith("SlotType/", StringComparison.Ordinal) && value is long clothSlot && clothSlot is < 101 or > 133)
                throw new InvalidDataException("Clothing slot must be between 101 and 133.");

            if (path == "WearableCategory")
            {
                if (value is not string categoryName)
                {
                    throw new InvalidDataException(
                        "Некорректная категория одежды.");
                }

                bool valid =
                    string.IsNullOrWhiteSpace(categoryName) ||

                    categoryName.Equals(
                        "None",
                        StringComparison.OrdinalIgnoreCase) ||

                    categoryName.Equals(
                        "Auto",
                        StringComparison.OrdinalIgnoreCase) ||

                    categoryName.Equals(
                        "Equipment",
                        StringComparison.OrdinalIgnoreCase) ||

                    categoryName.Equals(
                        "Customization",
                        StringComparison.OrdinalIgnoreCase);

                if (!valid)
                {
                    throw new InvalidDataException(
                        "Допустимые категории: Auto, Equipment, Customization.");
                }
            }

            if (path == "InconstantProperties/#0" &&
                value is long uses &&
                uses is < 0 or > int.MaxValue)
            {
                throw new InvalidDataException(
                    "Некорректное количество использований.");
            }

            if (path == "CanUse" &&
                value is long canUse &&
                canUse is not (0 or 1))
            {
                throw new InvalidDataException(
                    "CanUse принимает значение 0 или 1.");
            }

            if (path is "Category" or "GameplayCategory" &&
                value is long category &&
                category is < 0 or > int.MaxValue)
            {
                throw new InvalidDataException(
                    "ID подкатегории должен быть от 0 до 70.");
            }

            if (path is "Weight" or
                "Cost" or
                "MaxCondition" or
                "RepairDifficulty" or
                "GadjetSlots" or
                "exp_Level" or
                "PackageSize" or
                "Action_use_time" or
                "rateOfFireSM" or
                "gun_bulletSpreadGrad" or
                "Penetration")
            {
                double number = Convert.ToDouble(
                    value,
                    CultureInfo.InvariantCulture);

                if (number < 0)
                {
                    throw new InvalidDataException(
                        $"{binding.Field.Label}: значение не может быть отрицательным.");
                }

                if (path == "Cost" &&
                    number >= (double)decimal.MaxValue)
                {
                    throw new InvalidDataException(
                        "Стоимость превышает допустимый предел.");
                }

                if (path == "PackageSize" &&
                    number > int.MaxValue)
                {
                    throw new InvalidDataException(
                        "Слишком большой размер упаковки.");
                }
            }

            if (path.EndsWith(
                    "/@chance",
                    StringComparison.Ordinal))
            {
                double chance = Convert.ToDouble(
                    value,
                    CultureInfo.InvariantCulture);

                if (chance is < 0 or > 1)
                {
                    throw new InvalidDataException(
                        "Вероятность эффекта должна быть от 0 до 1.");
                }
            }

            if (value is not string resource)
            {
                return;
            }

            if (binding.Root is "IconName" or "IconShopItem")
            {
                if (resource.Length == 0)
                {
                    return;
                }

                string iconPath = AssetPathResolver.Resolve(
                    assets.Root,
                    resource.Replace('\\', '/'));

                if (!iconPath.EndsWith(
                        ".dds",
                        StringComparison.OrdinalIgnoreCase) ||
                    (!allowIncompleteResources && !File.Exists(iconPath)))
                {
                    throw new InvalidDataException(
                        $"DDS-иконка не найдена: {resource}");
                }
            }

            if (binding.Root is
                "ModelPath" or
                "OnFlorModel" or
                "ModelNames")
            {
                bool equipmentModel =
                    itemClass is ItemClass.Weapon or ItemClass.Cloth
                    && binding.Root != "OnFlorModel";

                if (resource.Length == 0)
                {
                    // Empty optional entries are ignored by both clothing consumers.
                    // The integration audit still requires at least one clothing model.
                    if (equipmentModel && binding.Root != "ModelNames" && !allowIncompleteResources)
                    {
                        throw new InvalidDataException(
                            "Модель экипировки не может быть пустой.");
                    }

                    return;
                }

                string normalized =
                    SourceModelReader.Normalize(resource);

                if (!normalized.EndsWith(
                        ".model",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        "Ожидается модель формата .model.");
                }

                string modelPath = equipmentModel
                    ? AssetPathResolver.Resolve(
                        assets.Root,
                        normalized)
                    : SourceModelReader.Resolve(
                        assets,
                        normalized);

                if (!allowIncompleteResources && !File.Exists(modelPath))
                {
                    throw new FileNotFoundException(
                        "Модель предмета не найдена.",
                        modelPath);
                }
            }
        }

        private static void ValidateDamageRanges(
            Dictionary<object, object?> source,
            IEnumerable<string> changedPaths)
        {
            foreach (string root in new[]
            {
                "DamageMain",
                "DamageAdditional",
                "DamageKinetic"
            })
            {
                if (!changedPaths.Any(path =>
                        path.StartsWith(
                            root + "/",
                            StringComparison.Ordinal)))
                {
                    continue;
                }

                if (!source.TryGetValue(root, out object? value) ||
                    value is not Dictionary<object, object?> map)
                {
                    continue;
                }

                foreach (var pair in map)
                {
                    if (pair.Value is not List<object?> range ||
                        range.Count != 2 ||
                        range[0] is not (long or double) ||
                        range[1] is not (long or double))
                    {
                        continue;
                    }

                    double minimum = Convert.ToDouble(range[0]);

                    double maximum = Convert.ToDouble(range[1]);

                    if (minimum < 0 || maximum < minimum)
                    {
                        throw new InvalidDataException(
                            $"Некорректный диапазон урона: {root}, ID {pair.Key}");
                    }
                }
            }
        }
    }
}
