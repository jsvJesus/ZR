using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Characters;

public sealed record CharacterEquipmentDiagnostic(int TypeId, string Name, string ModelPath,
    string FloorModelPath, IReadOnlyList<string> Reasons);

public sealed partial class CharacterEquipmentCatalog
{
    private IReadOnlyList<CharacterEquipmentDiagnostic> BuildDiagnostics(IReadOnlyDictionary<int, string> loadIssues)
    {
        var result = new List<CharacterEquipmentDiagnostic>();
        foreach (var definition in _database.AllItems.Where(item => item.Class is ItemClass.Weapon or ItemClass.Cloth))
        {
            var reasons = new List<string>();
            if (!definition.IsEnabled) reasons.Add("Предмет отключён. Включите его и сохраните изменения в Item Editor.");
            if (definition.Integration is not { IsReady: true })
            {
                if (definition.Integration == null) reasons.Add("Проверка готовности предмета отсутствует.");
                else
                {
                    reasons.AddRange(definition.Integration.Issues);
                    if (definition.Integration.Issues.Count == 0)
                        reasons.Add($"Предмет не готов: {definition.Integration.Status}.");
                }
            }
            reasons.AddRange(definition.ReferenceIssues);
            if (loadIssues.TryGetValue(definition.TypeId, out string? issue)) reasons.Add(issue);
            bool hasModels = definition.Class == ItemClass.Weapon
                ? !string.IsNullOrWhiteSpace(definition.ModelPath) : definition.ModelNames.Count > 0;
            if (!hasModels)
                reasons.Add(definition.Class == ItemClass.Weapon ? "Не назначен ModelPath оружия."
                    : "Не назначены ModelNames одежды. OnFlorModel используется для предмета в мире.");
            if (!IsInventoryEquipment(definition.TypeId))
            {
                reasons.Add(EquipmentRules.GetWearableCategory(definition) == WearableCategory.Customization
                    ? "Предмет относится к кастомизации внешности и не входит в список боевой экипировки Character Editor."
                    : "Нет поддерживаемого слота экипировки. Проверьте SlotType, weaponSlot и WearableCategory в Item Editor.");
            }
            if (!_byType.ContainsKey(definition.TypeId) && reasons.Count == 0)
                reasons.Add("Нет подходящей модели или слота для каталога персонажа.");
            if (reasons.Count > 0)
                result.Add(new(definition.TypeId, definition.Name, definition.ModelPath, definition.FloorModelPath,
                    Array.AsReadOnly(reasons.Distinct(StringComparer.Ordinal).ToArray())));
        }
        return Array.AsReadOnly(result.OrderBy(entry => entry.TypeId).ToArray());
    }

    private string UnavailableReason(int typeId)
    {
        var diagnostic = Diagnostics.FirstOrDefault(entry => entry.TypeId == typeId);
        return diagnostic == null ? $"Предмет {typeId} отсутствует в доступном каталоге экипировки."
            : $"Предмет {typeId}: {string.Join("; ", diagnostic.Reasons)}";
    }

    private void RequireAvailable(CharacterEquipmentItem item)
    {
        // Original body/default pieces remain available for composition. All
        // regular items retain readiness and cross-reference validation.
        if (!_database.Get(item.TypeId).IsProtected && !Items.Any(available => available.TypeId == item.TypeId))
            throw new InvalidDataException(UnavailableReason(item.TypeId));
    }
}
