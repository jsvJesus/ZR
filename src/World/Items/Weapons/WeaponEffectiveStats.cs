namespace ZoneReborn.World.Items.Weapons
{
    public sealed record WeaponEffectiveStats(
        double? BaseSpread,
        double? EffectiveSpread,
        double SpreadMultiplier,
        double RecoilMultiplier,
        double? RateOfFire,
        int? MagazineCapacity,
        double? TotalWeight,
        int ModuleCount,
        string ScopeType,
        bool DisableStandardSight,
        string ShotSfx,
        string ShotSmokeSfx);
}
