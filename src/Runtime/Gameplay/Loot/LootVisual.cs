using System.Numerics;
using ZoneReborn.World.Scene;

namespace Runtime.Gameplay.Loot
{
    internal sealed record LootVisual(
        Guid Id,
        string ModelPath,
        Vector3 Position,
        float Yaw)
    {
        public SceneModel? WeaponBody { get; init; }
        public (string Model, Matrix4x4 Transform)[] Modules { get; init; } = [];
    }
}
