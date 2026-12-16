using System.Text.Json;
using ZoneReborn.World.Characters.Stats;

namespace ZoneReborn.World.Items.Usage
{
    public sealed record ItemUseEffect(
        int EffectId,
        int Power,
        float Chance);

    public sealed record ItemUseDefinition(
        float Duration,
        bool BlocksMovement,
        float Healing,
        float Food,
        float Water,
        ItemUseEffect[] Effects)
    {
        public static ItemUseDefinition? Read(
            ItemDefinition item)
        {
            bool flask = item.FlaskCapacity.HasValue;
            if (!item.IsEnabled ||
                (!flask && (!item.CanUse || item.Class is not (ItemClass.Buff or ItemClass.Loot))) ||
                item.ReadBool("NY_teleport") ||
                item.ReadBool("art_save_teleport"))
            {
                return null;
            }

            if (item.UseTime is not double duration ||
                duration < 0 ||
                duration > 300)
            {
                return null;
            }

            if (item.GetProperty("RandomEffect") is JsonElement random &&
                random.ValueKind == JsonValueKind.Array &&
                random.GetArrayLength() > 0)
            {
                return null;
            }

            float healing = 0f;
            float food = 0f;
            float water = 0f;

            var effects = new List<ItemUseEffect>();

            void AddEffect(ItemUseEffect effect)
            {
                switch (effect.EffectId)
                {
                    case 801:
                        food += effect.Power / 1000f;
                        break;

                    case 807:
                        water += effect.Power / 1000f;
                        break;

                    default:
                        effects.Add(effect);
                        break;
                }
            }

            if (item.Effect is JsonElement primary &&
                primary.ValueKind == JsonValueKind.Object)
            {
                if (primary.TryGetProperty("0", out var health) &&
                    health.TryGetSingle(out float value) &&
                    float.IsFinite(value))
                {
                    healing = Math.Max(0f, value);
                }

                ItemUseEffect? effect = ReadEffect(primary);

                if (effect != null)
                {
                    AddEffect(effect);
                }
            }

            // Terrain water is untreated. Use only the effects authored for the flask.
            if (flask && item.GetProperty("EffectDirty") is { ValueKind: JsonValueKind.Array } dirty)
            {
                foreach (var entry in dirty.EnumerateArray())
                    if (ReadEffect(entry) is { } effect)
                        effects.Add(effect);
            }

            if (item.SubEffects is JsonElement secondary &&
                secondary.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement entry in secondary.EnumerateArray())
                {
                    ItemUseEffect? effect = ReadEffect(entry);

                    if (effect != null)
                    {
                        effects.Add(effect);
                    }
                }
            }

            bool hasSupportedEffect = effects.Any(effect =>
                PlayerConsumableEffects.Supports(effect.EffectId));

            if (healing <= 0f &&
                food <= 0f &&
                water <= 0f &&
                !hasSupportedEffect)
            {
                return null;
            }

            return new ItemUseDefinition(
                (float)duration,
                item.ReadBool("Action_movement_block"),
                healing,
                food,
                water,
                effects.ToArray());
        }

        private static ItemUseEffect? ReadEffect(
            JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.Object ||
                !value.TryGetProperty("Effect", out var id) ||
                !id.TryGetInt32(out int effectId) ||
                effectId <= 0)
            {
                return null;
            }

            int power = 1;
            float chance = 1f;

            if (value.TryGetProperty("EffectPower", out var powerValue) &&
                !powerValue.TryGetInt32(out power))
            {
                return null;
            }

            if (value.TryGetProperty("chance", out var chanceValue) &&
                !chanceValue.TryGetSingle(out chance))
            {
                return null;
            }

            if (power <= 0 ||
                power > 100000 ||
                !float.IsFinite(chance))
            {
                return null;
            }

            return new ItemUseEffect(
                effectId,
                power,
                Math.Clamp(chance, 0f, 1f));
        }
    }
}
