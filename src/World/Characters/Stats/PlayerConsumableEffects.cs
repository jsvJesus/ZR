namespace ZoneReborn.World.Characters.Stats
{
    public sealed class PlayerConsumableEffects
    {
        private sealed record EffectRule(
            int MaxStacks,
            float Duration,
            float Interval,
            int OnReapply);

        private sealed class ActiveEffect
        {
            public int Id { get; init; }

            public int Stacks { get; set; }

            public float Remaining { get; set; }

            public float TickElapsed { get; set; }
        }

        private static readonly Dictionary<int, EffectRule> Rules = new()
        {
            [170] = new(5, 30f, 5f, 3),
            [214] = new(5, 60f, 5f, 3),
            [409] = new(100, 60f, 0f, 3),
            [417] = new(1, 180f, 0f, 3),
            [508] = new(2, 60f, 2f, 3),
            [515] = new(3, 15f, 0f, 2)
        };

        private readonly Dictionary<int, ActiveEffect> _effects = new();

        public StatModifier HealthRegeneration { get; } = new();

        public StatModifier StaminaRegeneration { get; } = new();

        public static bool Supports(int effectId)
        {
            return effectId is 801 or 807 ||
                   Rules.ContainsKey(effectId);
        }

        public int GetStacks(int effectId)
        {
            return _effects.TryGetValue(effectId, out var effect)
                ? effect.Stacks
                : 0;
        }

        public float GetRemaining(int effectId)
        {
            return _effects.TryGetValue(effectId, out var effect)
                ? effect.Remaining
                : 0f;
        }

        public bool Apply(
            PlayerStats stats,
            int effectId,
            int power)
        {
            if (!stats.IsAlive || power <= 0)
            {
                return false;
            }

            if (effectId == 801)
            {
                stats.RestoreSatiety(power / 1000f);

                return true;
            }

            if (effectId == 807)
            {
                stats.RestoreHydration(power / 1000f);

                return true;
            }

            if (!Rules.TryGetValue(effectId, out var rule))
            {
                return false;
            }

            if (_effects.TryGetValue(effectId, out var effect))
            {
                if (rule.OnReapply is 1 or 3)
                {
                    effect.Stacks = Math.Min(
                        rule.MaxStacks,
                        effect.Stacks + power);
                }

                if (rule.OnReapply is 2 or 3)
                {
                    effect.Remaining = rule.Duration;
                }
            }
            else
            {
                effect = new ActiveEffect
                {
                    Id = effectId,
                    Stacks = Math.Min(rule.MaxStacks, power),
                    Remaining = rule.Duration
                };

                _effects.Add(effectId, effect);
            }

            switch (effectId)
            {
                case 214:
                    ReduceIntoxication(stats, effect.Stacks);
                    break;

                case 409:
                    stats.SetIntoxicationStacks(
                        effect.Stacks);

                    break;

                case 508:
                    stats.SetRadiationStacks(
                        stats.RadiationStacks - 10);

                    break;
            }

            RebuildModifiers(stats);

            return true;
        }

        public void Update(
            PlayerStats stats,
            float deltaTime)
        {
            if (!stats.IsAlive)
            {
                Clear();

                return;
            }

            if (!float.IsFinite(deltaTime) ||
                deltaTime <= 0f)
            {
                return;
            }

            foreach (ActiveEffect effect in _effects.Values.ToArray())
            {
                if (!_effects.ContainsKey(effect.Id))
                {
                    continue;
                }

                EffectRule rule = Rules[effect.Id];

                float elapsed = deltaTime;

                while (elapsed > 0f &&
                       effect.Stacks > 0)
                {
                    float untilTick = rule.Interval > 0f
                        ? Math.Max(0f, rule.Interval - effect.TickElapsed)
                        : float.PositiveInfinity;

                    float step = Math.Min(
                        elapsed,
                        Math.Min(effect.Remaining, untilTick));

                    effect.Remaining -= step;
                    effect.TickElapsed += step;

                    elapsed -= step;

                    if (rule.Interval > 0f &&
                        effect.TickElapsed >= rule.Interval - 0.0001f)
                    {
                        effect.TickElapsed = 0f;

                        ApplyTick(stats, effect);
                    }

                    if (effect.Remaining <= 0.0001f)
                    {
                        effect.Stacks--;

                        effect.Remaining = rule.Duration;

                        if (effect.Id == 409)
                        {
                            stats.SetIntoxicationStacks(
                                Math.Min(
                                    stats.IntoxicationStacks,
                                    effect.Stacks));
                        }
                    }
                }

                if (effect.Stacks <= 0)
                {
                    _effects.Remove(effect.Id);
                }
            }

            RebuildModifiers(stats);
        }

        private void ApplyTick(
            PlayerStats stats,
            ActiveEffect effect)
        {
            switch (effect.Id)
            {
                case 170:
                    stats.SetBleedingStacks(
                        stats.BleedingStacks - 1);

                    if (stats.BleedingStacks == 0)
                    {
                        effect.Stacks = 0;
                    }

                    break;

                case 214:
                    ReduceIntoxication(
                        stats,
                        effect.Stacks);

                    break;

                case 508:
                    stats.SetRadiationStacks(
                        stats.RadiationStacks -
                        2 * effect.Stacks);

                    break;
            }
        }

        private void ReduceIntoxication(
            PlayerStats stats,
            int amount)
        {
            stats.SetIntoxicationStacks(
                stats.IntoxicationStacks - amount);

            if (_effects.TryGetValue(409, out var effect))
            {
                effect.Stacks = Math.Min(
                    effect.Stacks,
                    stats.IntoxicationStacks);

                if (effect.Stacks <= 0)
                {
                    _effects.Remove(409);
                }
            }
        }

        private void RebuildModifiers(
            PlayerStats stats)
        {
            HealthRegeneration.Clear();
            StaminaRegeneration.Clear();

            if (GetStacks(417) > 0)
            {
                HealthRegeneration.AddBefore(0.5f);
            }

            if (GetStacks(515) > 0)
            {
                HealthRegeneration.AddBefore(1f);
            }

            int intoxication = stats.IntoxicationStacks;

            if (intoxication > 0)
            {
                float penalty = intoxication <= 20
                    ? 1f
                    : 2f;

                HealthRegeneration.AddAfter(-penalty);
                StaminaRegeneration.AddBefore(-penalty);
            }
        }

        public void Clear()
        {
            _effects.Clear();

            HealthRegeneration.Clear();
            StaminaRegeneration.Clear();
        }
    }
}
