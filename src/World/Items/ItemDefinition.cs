using System.Globalization;
using System.Text.Json;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Data;
using System.Numerics;

namespace ZoneReborn.World.Items
{
    public sealed class ItemDefinition
    {
        internal Dictionary<object, object?> Source { get; }

        private readonly ItemLocalization _localization;

        private readonly ItemOverride _editorMetadata;

        public ItemOverride EditorMetadata => _editorMetadata with
        {
            Properties = _editorMetadata.Properties == null ? null : new(_editorMetadata.Properties, StringComparer.Ordinal),
            AdditionalData = _editorMetadata.AdditionalData == null ? null : new(_editorMetadata.AdditionalData)
        };

        public ItemIntegrationStatus? Integration { get; internal set; }

        public IReadOnlyList<string> ReferenceIssues { get; internal set; } = Array.Empty<string>();

        public string CategoryName { get; internal set; } = "";

        public int TypeId { get; }

        public ItemClass Class { get; }

        public int CategoryId { get; }
        public int CatalogCategoryId { get; internal set; }
        public string CatalogCategoryName { get; internal set; } = "";
        public CatalogV2Grid? Grid { get; internal set; }

        public int GameplayCategoryId => ReadInt("GameplayCategory") ?? CategoryId;

        public string Category => Class.ToString().ToUpperInvariant();

        public string ScriptName { get; }

        public string Name { get; }

        public string ShortName { get; }

        public string Description { get; }

        public double? Weight { get; }

        public int AdditionalInventorySlots => Math.Max(0, ReadInt("AddInventorySlots") ?? 0);

        public float CarryWeightBonus { get; }

        public BackpackCapacity? BackpackCapacity => _editorMetadata.BackpackCapacity;

        public bool IsBackpack => BackpackCapacityRules.IsBackpack(this);

        public bool HasBackpackCapacity => BackpackCapacity != null;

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
            Integration?.IsReady != false &&
            ReferenceIssues.Count == 0 &&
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

        public int? FlaskCapacity => Class == ItemClass.Gadget &&
            ReadInt("waterNumberOfSips") is > 0 and var capacity ? capacity : null;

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
            _editorMetadata = itemOverride ?? new();
            IsEnabled = itemOverride?.Enabled ?? true;
            IsCustom = itemOverride?.CustomClass != null;
            TemplateTypeId = itemOverride?.TemplateTypeId;
            CategoryId = ReadInt("Category") ?? 0;
            ScriptName = ReadText("_script_name_");

            string localizedName = FirstText(
                itemOverride?.Name,
                localization.GetName(TypeId),
                localization.Language == "ru"
                    ? ReadText("nameRU")
                    : ReadText("nameEN"),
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
                localization.Language == "ru"
                    ? ReadText("descriptionRU")
                    : ReadText("descriptionEN"),
                ReadText("descriptionEN"));

            Weight = ReadNumber("Weight");
            if (Class == ItemClass.Cloth)
            {
                CarryWeightBonus = CarryWeightEffects.GetBonus(this, carryWeightEffects);
            }

            Cost = Source.GetValueOrDefault("Cost") switch
            {
                long integer => (decimal)integer,
                BigInteger integer => (decimal)integer,
                double number when double.IsFinite(number) => (decimal)number,
                _ => null
            };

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

            if (BackpackCapacity is { } backpackCapacity)
            {
                BackpackCapacityRules.Validate(
                    this,
                    backpackCapacity);
            }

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
                        pair => ProjectionKey(map, pair.Key),
                        pair => ConvertValue(pair.Value)),

                List<object?> list =>
                    list.Select(ConvertValue).ToArray(),

                BigInteger integer => JsonSerializer.Deserialize<JsonElement>(integer.ToString(CultureInfo.InvariantCulture)),

                _ => value
            };
        }

        // Preserve legacy numeric property names for combat consumers while keeping
        // an actual string key distinct when both 1 and "1" occur in source data.
        private static string ProjectionKey(Dictionary<object, object?> map, object key)
        {
            if (key is TypedJsonTuple) return TypedJson.EncodeKey(key);
            string text = Convert.ToString(key, CultureInfo.InvariantCulture) ?? "";
            if (key is string name)
            {
                bool collision = map.Keys.Any(other => other is not string &&
                    string.Equals(Convert.ToString(other, CultureInfo.InvariantCulture), name, StringComparison.Ordinal));
                return collision || name.StartsWith('$') ? "$s:" + name : name;
            }
            if (key is not long && map.Keys.Any(other => other is long &&
                string.Equals(Convert.ToString(other, CultureInfo.InvariantCulture), text, StringComparison.Ordinal)))
                return TypedJson.EncodeKey(key);
            return text;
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
