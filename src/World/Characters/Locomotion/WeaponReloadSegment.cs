namespace ZoneReborn.World.Characters.Locomotion;

internal sealed record WeaponReloadSegment(
    CharacterAction Action,
    float FirstFrame,
    float LastFrame,
    int InsertCount)
{
    public float Direction =>
        LastFrame >= FirstFrame ? 1f : -1f;

    public float Duration =>
        Math.Max(
            1f,
            Math.Abs(LastFrame - FirstFrame)) /
        Action.Clip.FrameRate;
}
