using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Customization;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Stats;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Usage;
using ZoneReborn.World.Scene;
using System.Collections.Concurrent;

namespace ZoneReborn.World.Items;

public sealed record ItemIntegrationStatus(
    bool IsReady,
    string Status,
    IReadOnlyList<string> Issues,
    IReadOnlyList<string> Slots,
    string? CustomizationGroup);

/// <summary>Checks current inventory/appearance consumers and their required resources; never executes source scripts.</summary>
public static class ItemIntegrationAudit
{
    public static ItemIntegrationStatus Inspect(ItemDefinition item, AssetPaths assets)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(assets);
        var issues = new SortedSet<string>(StringComparer.Ordinal);
        string? group = ItemAppearanceRules.GetGroup(item);
        EquipmentSlot[] slots = EquipmentRules.GetAllowedSlots(item);
        bool system = item.TypeId == 0 || item.TypeId is 11010 or 11020 or 11021 or 11025 or 11030 or 11031 or 11035;
        if (system) issues.Add("System/body/error template: retained by ID, not available for item grants.");
        if (!item.IsEnabled) issues.Add("Definition is disabled in the catalog.");
        if (item.Weight is double weight && (!double.IsFinite(weight) || weight < 0))
            issues.Add("Weight must be a finite nonnegative number.");
        foreach (string field in new[] { "Cost", "MaxCondition", "AmmoCapacity", "PackageSize", "Action_use_time" })
            if (item.Source.TryGetValue(field, out object? numeric) && numeric != null &&
                (item.ReadNumber(field) is not double number || !double.IsFinite(number) || number < 0))
                issues.Add($"{field} must be a finite nonnegative number when present.");
        if (item.IsCustom && item.Class == ItemClass.Weapon &&
            (item.GunType is not (>= 1 and <= 12) || item.WeaponSlot is not (1 or 2)))
            issues.Add("Custom weapon requires GunType 1..12 and weaponSlot 1 or 2.");
        if (item.Class == ItemClass.Weapon && slots.Length == 0)
            issues.Add($"Unsupported weaponSlot {item.WeaponSlot}; current weapon slots require 1 or 2.");
        if (item.Class == ItemClass.Cloth && !system && group == null && slots.Length == 0)
            issues.Add("Clothing has no supported equipment/module slots or compatible appearance group.");
        if (item.Class == ItemClass.Cloth && item.ModelNames.Count == 0 && !system)
            issues.Add("Clothing has no base ModelNames for the character composition consumer.");
        if (item.Class == ItemClass.Weapon && string.IsNullOrWhiteSpace(item.ModelPath))
            issues.Add("Weapon ModelPath is missing.");
        if (item.Class == ItemClass.Weapon)
        {
            try { _ = CharacterWeaponDefinition.Read(item.Source, item.TypeId, $"TypeID {item.TypeId}"); }
            catch (Exception error) when (error is InvalidDataException or ArgumentException or OverflowException)
            { issues.Add($"Weapon profile invalid: {error.Message}"); }
        }
        if (item.Class == ItemClass.Cloth && item.GetProperty("SlotType") is { } declaredSlots)
        {
            if (declaredSlots.ValueKind != System.Text.Json.JsonValueKind.Array ||
                declaredSlots.EnumerateArray().Any(value => value.ValueKind != System.Text.Json.JsonValueKind.Number || !value.TryGetInt32(out int slot) ||
                    slot < 101 || slot > 133 || !Enum.IsDefined(typeof(EquipmentSlot), slot)))
                issues.Add("SlotType must contain only known source clothing slot IDs 101..133.");
        }

        // Carrying a quest/crafting/gadget record is supported even when its later-stage action is not.
        // A declared consumable action, however, must have a current executable definition.
        if (item.CanUse && item.Class is (ItemClass.Buff or ItemClass.Loot) && ItemUseDefinition.Read(item) == null)
        {
            string reason = item.ReadBool("NY_teleport") || item.ReadBool("art_save_teleport")
                ? "teleport action requires the world-transition subsystem"
                : item.GetProperty("RandomEffect") is { ValueKind: System.Text.Json.JsonValueKind.Array } random && random.GetArrayLength() > 0
                    ? "RandomEffect has no current consumable executor"
                    : "Action_use_time/effects are absent, invalid or unsupported by ItemUseDefinition";
            issues.Add($"Declared use action unavailable: {reason}.");
        }
        if (item.CanUse && ItemUseDefinition.Read(item) is { } use)
            foreach (int effect in use.Effects.Select(effect => effect.EffectId).Distinct().Order())
                if (!PlayerConsumableEffects.Supports(effect))
                    issues.Add($"Declared use effect {effect} has no PlayerConsumableEffects executor.");

        if (!system && group == null && string.IsNullOrWhiteSpace(item.IconPath))
            issues.Add("Inventory IconName is missing.");
        if (group == null && !string.IsNullOrWhiteSpace(item.IconPath)) CheckFile(item.IconPath, "IconName", texture: true);

        var models = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string model in (group == null ? new[] { item.ModelPath, item.FloorModelPath } : Array.Empty<string>()).Concat(item.ModelNames))
            if (!string.IsNullOrWhiteSpace(model)) models.Add(model);
        if (!item.ReadBool("UseBaseModelOnly")) CollectAlternativeModels(item.Source.GetValueOrDefault("AlternativeModelsList"));
        foreach (string model in models)
        {
            try { ItemResourceAudit.InspectModel(assets, model, issues); }
            catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or NotSupportedException or OverflowException or System.Xml.XmlException)
            { issues.Add($"Model '{model}': {error.Message}"); }
        }
        string kind = system ? "system" : group != null ? "customization" :
            slots.Length != 0 ? "equipment" : WeaponModuleRules.GetKind(item) != null ? "weapon-module" : "inventory";
        return new(issues.Count == 0, issues.Count == 0 ? $"ready-{kind}" : $"blocked-{kind}",
            issues.ToArray(), slots.Select(slot => slot.ToString()).ToArray(), group);

        void CheckFile(string reference, string field, bool texture)
        {
            try
            {
                string path = AssetPathResolver.Resolve(assets.Root, reference);
                if (!File.Exists(path) && !(texture && File.Exists(Path.ChangeExtension(path, ".dds"))))
                    issues.Add($"{field} resource missing: '{reference}'.");
            }
            catch (Exception error) when (error is InvalidDataException or ArgumentException or NotSupportedException)
            { issues.Add($"{field} resource invalid '{reference}': {error.Message}"); }
        }
        void CollectAlternativeModels(object? value)
        {
            if (value is string text && text.EndsWith(".model", StringComparison.OrdinalIgnoreCase)) models.Add(text);
            else if (value is Dictionary<object, object?> map)
                foreach (object? child in map.Values) CollectAlternativeModels(child);
            else if (value is IEnumerable<object?> list)
                foreach (object? child in list) CollectAlternativeModels(child);
        }
    }
}

/// <summary>Metadata-only dependency inspection shared by runtime diagnostics; no mesh or animation playback.</summary>
internal static class ItemResourceAudit
{
    private static readonly ConcurrentDictionary<string, (long Stamp, long Length, BigWorldSection Section)> Metadata =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    internal static void Invalidate(AssetPaths assets)
    {
        string prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(assets.Root)) + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        foreach (string path in Metadata.Keys)
            if (path.StartsWith(prefix, comparison)) Metadata.TryRemove(path, out _);
    }

    private static BigWorldSection ReadMetadata(string path)
    {
        var file = new FileInfo(path);
        long stamp = file.LastWriteTimeUtc.Ticks;
        long length = file.Length;
        if (Metadata.TryGetValue(path, out var cached) && cached.Stamp == stamp && cached.Length == length)
            return cached.Section;
        var section = BigWorldSection.Read(path, default);
        Metadata[path] = (stamp, length, section);
        return section;
    }

    public static void InspectModel(AssetPaths assets, string model, ISet<string> issues)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Visit(model, "model", 0);

        void Visit(string reference, string kind, int depth)
        {
            if (depth > 32) { issues.Add($"Resource '{model}': dependency nesting exceeds 32 at '{reference}'."); return; }
            string path = kind == "model" ? SourceModelReader.Resolve(assets, reference)
                : SourceModelReader.ResolveBigWorldAsset(assets, reference);
            if (!visited.Add(path))
            {
                if (active.Contains(path)) issues.Add($"Resource '{model}': cyclic {kind} dependency at '{reference}'.");
                return;
            }
            if (!File.Exists(path))
            {
                if (kind == "texture" && File.Exists(Path.ChangeExtension(path, ".dds"))) return;
                issues.Add($"Resource '{model}': missing {kind} '{reference}'.");
                return;
            }
            if (kind is not ("model" or "visual" or "material")) return;
            active.Add(path);
            BigWorldSection section = ReadMetadata(path);
            if (kind == "model")
            {
                string visual = section.Child("nodefullVisual")?.Text ?? section.Child("nodelessVisual")?.Text ?? "";
                if (visual.Length > 0) Visit(WithExtension(visual, ".visual"), "visual", depth + 1);
                else if (section.Child("parent") is { } parent && parent.Text.Length > 0)
                    Visit(WithExtension(parent.Text, ".model"), "model", depth + 1);
                else issues.Add($"Resource '{model}': model '{reference}' has no visual or parent.");
            }
            if (kind == "visual") Visit(Path.ChangeExtension(reference, ".primitives"), "primitives", depth + 1);
            Walk(section);
            active.Remove(path);
            void Walk(BigWorldSection node)
            {
                string? dependency = node.Name is "mfm" or "Texture" ? node.Text.Trim() : null;
                if (!string.IsNullOrWhiteSpace(dependency))
                    Visit(dependency, node.Name == "mfm" ? "material" : "texture", depth + 1);
                foreach (BigWorldSection child in node.Children) Walk(child);
            }
        }
    }

    private static string WithExtension(string path, string extension) =>
        path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension;
}
