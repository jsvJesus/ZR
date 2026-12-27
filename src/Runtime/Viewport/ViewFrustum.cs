using System.Numerics;
using ZoneReborn.World.Scene;

namespace Runtime.Viewport;

internal static class ViewFrustum
{
    internal static Vector4[] FrustumPlanes(Matrix4x4 m) =>
        [new(m.M14 + m.M11, m.M24 + m.M21, m.M34 + m.M31, m.M44 + m.M41),
         new(m.M14 - m.M11, m.M24 - m.M21, m.M34 - m.M31, m.M44 - m.M41),
         new(m.M14 + m.M12, m.M24 + m.M22, m.M34 + m.M32, m.M44 + m.M42),
         new(m.M14 - m.M12, m.M24 - m.M22, m.M34 - m.M32, m.M44 - m.M42),
         new(m.M13, m.M23, m.M33, m.M43),
         new(m.M14 - m.M13, m.M24 - m.M23, m.M34 - m.M33, m.M44 - m.M43)];

    internal static bool Visible(SceneBounds bounds, Vector4[] planes)
    {
        // Positive AABB vertex against each clip plane: works without normalizing planes.
        foreach (var p in planes)
            if (p.X * (p.X >= 0 ? bounds.Maximum.X : bounds.Minimum.X)
                + p.Y * (p.Y >= 0 ? bounds.Maximum.Y : bounds.Minimum.Y)
                + p.Z * (p.Z >= 0 ? bounds.Maximum.Z : bounds.Minimum.Z) + p.W < 0) return false;
        return true;
    }
}
