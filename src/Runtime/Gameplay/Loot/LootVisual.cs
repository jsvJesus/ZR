using System.Numerics;

namespace Runtime.Gameplay.Loot
{
    internal sealed record LootVisual(
        Guid Id,
        string ModelPath,
        Vector3 Position,
        float Yaw);
}
