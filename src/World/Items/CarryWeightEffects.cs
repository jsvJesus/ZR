using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

internal static class CarryWeightEffects
{
    // SO Stats.ch_MaxWeight and StatChanges.ADD_AFTER_MULT.
    private const long MaxWeightStat = 11;
    private const long AddAfterMultiply = 3;

    internal static Dictionary<long, float> Read(string path, CancellationToken cancellationToken)
    {
        if (TypedJson.Read(path, cancellationToken) is not List<object?> entries)
            throw new InvalidDataException($"Invalid effects catalog: {path}");

        return Read(entries);
    }

    internal static Dictionary<long, float> Read(List<object?> entries)
    {

        var bonuses = new Dictionary<long, float>();
        foreach (var effect in entries.OfType<Dictionary<object, object?>>())
        {
            if (effect.GetValueOrDefault("EffectID") is not long id ||
                effect.GetValueOrDefault("passive") is not List<object?> passive)
                continue;

            foreach (var modifier in passive.OfType<Dictionary<object, object?>>())
            {
                if (!Equals(modifier.GetValueOrDefault("className"), "StatChangeEff") ||
                    !Equals(modifier.GetValueOrDefault("formula"), "F.Value") ||
                    !Equals(modifier.GetValueOrDefault("stat_index"), MaxWeightStat) ||
                    !Equals(modifier.GetValueOrDefault("statChangeType"), AddAfterMultiply))
                    continue;

                float value = modifier.GetValueOrDefault("value") switch
                {
                    long integer => integer,
                    double number => (float)number,
                    _ => 0f
                };
                bonuses[id] = bonuses.GetValueOrDefault(id) + value;
            }
        }
        return bonuses;
    }

    internal static float GetBonus(ItemDefinition definition, IReadOnlyDictionary<long, float> bonuses)
    {
        // EquipEffect is a single dictionary or a list depending on the source item.
        IEnumerable<object?> effects = definition.Source.GetValueOrDefault("EquipEffect") switch
        {
            Dictionary<object, object?> single => [single],
            List<object?> list => list,
            _ => []
        };
        float? result = null;
        foreach (var effect in effects.OfType<Dictionary<object, object?>>())
        {
            if (effect.GetValueOrDefault("Effect") is long id && bonuses.TryGetValue(id, out float value))
                result = (result ?? 0f) + value;
        }
        return Math.Max(0f, result ?? (float)(definition.ReadNumber("WeightModifyer") ?? 0d));
    }
}
