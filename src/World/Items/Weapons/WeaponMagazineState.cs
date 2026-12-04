namespace ZoneReborn.World.Items.Weapons
{
    public sealed record WeaponMagazineState(
        int AmmoTypeId,
        int Count);

    public sealed record WeaponMagazineView(
        int Capacity,
        int Count,
        int? AmmoTypeId,
        string? AmmoName);
}
