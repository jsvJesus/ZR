using System.Globalization;
using System.Text.Json;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Items
{
    public sealed class ItemDefinition
    {
        internal Dictionary<object, object?> Source { get; }

        private readonly ItemLocalization _localization;

        public int TypeId { get; }

        public ItemClass Class { get; }

        public int CategoryId { get; }

        public string Category => Class.ToString().ToUpperInvariant();

        public string ScriptName { get; }

        public string Name { get; }

        public string ShortName { get; }

        public string Description { get; }

        public double? Weight { get; }

        public int AdditionalInventorySlots => Math.Max(0, ReadInt("AddInventorySlots") ?? 0);

        public float CarryWeightBonus { get; }

        public decimal? Cost { get; }

        public double? MaxCondition { get; }

        public double? OriginalDropPercent { get; }

        public bool DropOnDeath { get; }

        public int MaxStack { get; }

        public bool IsStackable => MaxStack > 1;

        public bool IsEnabled { get; }

        public bool IsCustom { get; }

        public int? TemplateTypeId { get; }

        public bool IsSpawnable =>
            TypeId > 0 &&
            IsEnabled &&
            !PlayerInventory.IsAppearanceOnly(this);

        public bool IsProtected =>
            !IsCustom &&
            (
                TypeId is 0 or 11010 or 11020 or 11025 or 11030 or 11035 ||
                ModelNames.Any(model =>
                    model.Equals(
                        "characters2/clothing/body/body_adidas/body_adidas.model",
                        StringComparison.OrdinalIgnoreCase) ||
                    model.Equals(
                        "characters2/clothing/legs/legs_adidas/legs_adidas.model",
                        StringComparison.OrdinalIgnoreCase) ||
                    model.Equals(
                        "characters2/clothing/boots/boots_adidas/boots_adidas.model",
                        StringComparison.OrdinalIgnoreCase))
            );

        public bool IsOldItem => ReadBool("isOldItem");

        public string IconPath { get; }

        public string ShopIconPath { get; }

        public string ModelPath { get; }

        public string FloorModelPath { get; }

        public IReadOnlyList<string> ModelNames { get; }

        public int? GunType => ReadInt("GunType");

        public int? WeaponSlot => ReadInt("weaponSlot");

        public double? RateOfFire => ReadNumber("rateOfFireSM");

        public double? Spread => ReadNumber("gun_bulletSpreadGrad");

        public double? Penetration => ReadNumber("Penetration");

        public double? RepairDifficulty => ReadNumber("RepairDifficulty");

        public int? PackageSize => ReadInt("PackageSize");

        public double? UseTime => ReadNumber("Action_use_time");

        public bool CanUse => ReadBool("CanUse");

        public int? InitialUses { get; }

        public JsonElement? Defence => GetProperty("Defence");
        public WearableCategory WearableCategory => EquipmentRules.GetWearableCategory(this);
        public bool IsCombatEquipment => WearableCategory == WearableCategory.Equipment;
        public bool IsCustomizationItem => WearableCategory == WearableCategory.Customization;

        public JsonElement? Effect => GetProperty("Effect");

        public JsonElement? SubEffects => GetProperty("SubEffects");

        public JsonElement? EquipEffect => GetProperty("EquipEffect");

        public JsonElement? DamageMain => GetProperty("DamageMain");

        public JsonElement? DamageAdditional => GetProperty("DamageAdditional");

        internal ItemDefinition(
            int typeId,
            ItemClass itemClass,
            Dictionary<object, object?> source,
            ItemOverride? itemOverride,
            ItemLocalization localization,
            IReadOnlyDictionary<long, float> carryWeightEffects)
        {
            TypeId = typeId;
            Class = itemClass;
            Source = source;
            _localization = localization;
            IsEnabled = itemOverride?.Enabled ?? true;
            IsCustom = itemOverride?.CustomClass != null;
            TemplateTypeId = itemOverride?.TemplateTypeId;
            CategoryId = ReadInt("Category") ?? 0;
            ScriptName = ReadText("_script_name_");

            string localizedName = FirstText(
                itemOverride?.Name,
                localization.GetName(TypeId),
                ReadText("nameRU"),
                ReadText("nameEN"),
                ScriptName.Replace('_', ' '),
                $"Item {TypeId}");

            string[] names = localizedName.Split(
                '|',
                StringSplitOptions.TrimEntries |
                StringSplitOptions.RemoveEmptyEntries);

            ShortName = names.FirstOrDefault() ?? localizedName;

            Name = names.Length > 1
                ? names[1]
                : ShortName;

            Description = FirstText(
                itemOverride?.Description,
                localization.GetDescription(TypeId),
                ReadText("descriptionRU"),
                ReadText("descriptionEN"));

            Weight = ReadNumber("Weight");
            if (Class == ItemClass.Cloth)
            {
                CarryWeightBonus = CarryWeightEffects.GetBonus(this, carryWeightEffects);
            }

            double? cost = ReadNumber("Cost");

            Cost = cost.HasValue
                ? (decimal)cost.Value
                : null;

            double? condition = ReadNumber("MaxCondition");

            MaxCondition = condition > 0
                ? condition
                : null;

            OriginalDropPercent = ReadNumber("DropPercent");

            DropOnDeath = itemOverride?.DropOnDeath ?? true;

            MaxStack = itemOverride?.MaxStack ??
                (Class is ItemClass.Ammo or
                    ItemClass.Explosion or
                    ItemClass.Loot
                    ? 1000
                    : 1);

            if (MaxStack < 1)
            {
                throw new InvalidDataException(
                    $"Item {TypeId}: invalid MaxStack.");
            }

            IconPath = NormalizePath(ReadText("IconName"));

            ShopIconPath = NormalizePath(ReadText("IconShopItem"));

            ModelPath = NormalizePath(ReadText("ModelPath"));

            FloorModelPath = NormalizePath(ReadText("OnFlorModel"));

            ModelNames = ReadModels();

            InitialUses = ReadInitialUses();

            if (IsProtected && !IsEnabled)
            {
                throw new InvalidDataException(
                    $"Системный предмет {TypeId} нельзя отключить.");
            }
        }

        public double? ReadNumber(string key)
        {
            if (!Source.TryGetValue(key, out object? value))
            {
                return null;
            }

            return value switch
            {
                long integer => integer,
                double number when double.IsFinite(number) => number,
                _ => null
            };
        }

        public int? ReadInt(string key)
        {
            double? value = ReadNumber(key);

            if (value == null ||
                value < int.MinValue ||
                value > int.MaxValue ||
                value.Value != Math.Truncate(value.Value))
            {
                return null;
            }

            return (int)value.Value;
        }

        public string ReadText(string key)
        {
            return Source.TryGetValue(key, out object? value) &&
                   value is string text
                ? text.Trim()
                : "";
        }

        public bool ReadBool(string key)
        {
            if (!Source.TryGetValue(key, out object? value))
            {
                return false;
            }

            return value switch
            {
                bool boolean => boolean,
                long integer => integer != 0,
                double number => number != 0,
                _ => false
            };
        }

        public JsonElement? GetProperty(string key)
        {
            if (!Source.TryGetValue(key, out object? value))
            {
                return null;
            }

            return JsonSerializer.SerializeToElement(
                ConvertValue(value));
        }

        public string ResolveIconPath(AssetPaths assets)
        {
            return string.IsNullOrWhiteSpace(IconPath)
                ? ""
                : AssetPathResolver.Resolve(
                    assets.Root,
                    IconPath);
        }

        public string ResolveWorldModel(AssetPaths assets)
        {
            IEnumerable<string> candidates =
                new[] { FloorModelPath, ModelPath }
                    .Concat(ModelNames);

            string fallback = "";

            foreach (string candidate in candidates)
            {
                if (string.IsNullOrWhiteSpace(candidate) ||
                    !candidate.EndsWith(
                        ".model",
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    string path =
                        SourceModelReader.Normalize(candidate);

                    string fullPath =
                        SourceModelReader.Resolve(assets, path);

                    if (fallback.Length == 0)
                    {
                        fallback = path;
                    }

                    if (File.Exists(fullPath))
                    {
                        return path;
                    }
                }
                catch (Exception exception) when (
                    exception is InvalidDataException ||
                    exception is ArgumentException ||
                    exception is NotSupportedException)
                {
                    continue;
                }
            }

            return fallback;
        }

        private IReadOnlyList<string> ReadModels()
        {
            if (!Source.TryGetValue(
                    "ModelNames",
                    out object? value) ||
                value is not Dictionary<object, object?> models)
            {
                return Array.Empty<string>();
            }

            string[] result = models
                .OrderBy(pair => Equals(pair.Key, 0L) ? 0 : 1)
                .Select(pair => pair.Value)
                .OfType<string>()
                .Select(NormalizePath)
                .Where(path => path.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return Array.AsReadOnly(result);
        }

        private int? ReadInitialUses()
        {
            if (Source.TryGetValue(
                    "InconstantProperties",
                    out object? value) &&
                value is Dictionary<object, object?> properties &&
                properties.TryGetValue(0L, out object? uses) &&
                uses is long count &&
                count >= 0 &&
                count <= int.MaxValue)
            {
                return (int)count;
            }

            return PackageSize is > 0
                ? PackageSize
                : null;
        }

        private static object? ConvertValue(object? value)
        {
            return value switch
            {
                Dictionary<object, object?> map =>
                    map.ToDictionary(
                        pair => Convert.ToString(
                            pair.Key,
                            CultureInfo.InvariantCulture) ?? "",
                        pair => ConvertValue(pair.Value)),

                List<object?> list =>
                    list.Select(ConvertValue).ToArray(),

                _ => value
            };
        }

        private static string NormalizePath(string path)
        {
            return path.Trim().Replace('\\', '/');
        }

        private static string FirstText(params string?[] values)
        {
            return values.FirstOrDefault(
                value => !string.IsNullOrWhiteSpace(value))
                ?.Trim() ?? "";
        }

        public IReadOnlyList<ItemPropertyField> GetEditableFields()
        {
            return ItemPropertyFields.Read(this);
        }

        public string GetEffectName(int effectId)
        {
            return _localization.GetEffectName(effectId);
        }

        public override string ToString()
        {
            string prefix = !IsEnabled
                ? "[OFF] "
                : IsCustom
                    ? "[NEW] "
                    : "";

            return $"{prefix}[{TypeId}] {Name}";
        }
    }
}
