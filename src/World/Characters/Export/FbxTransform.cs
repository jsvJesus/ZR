using System.Numerics;

namespace ZoneReborn.World.Characters.Export;

internal readonly record struct FbxTrs(Vector3 Position, Vector3 Scale, double X, double Y, double Z);

internal static class FbxTransform
{
    public static bool TryGetTrs(Matrix4x4 local, out FbxTrs trs)
    {
        trs = default;
        if (!Matrix4x4.Decompose(local, out var scale, out var orientation, out var position)) return false;
        var rotation = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(orientation));
        double cosineY = Math.Sqrt((double)rotation.M11 * rotation.M11 + (double)rotation.M12 * rotation.M12);
        double y = Math.Atan2(-rotation.M13, cosineY);
        bool gimbal = cosineY < 1e-4;
        double x = gimbal ? Math.Atan2(-rotation.M32, rotation.M22) : Math.Atan2(rotation.M23, rotation.M33);
        double z = gimbal ? 0 : Math.Atan2(rotation.M12, rotation.M11);
        var reconstructed = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationX((float)x)
            * Matrix4x4.CreateRotationY((float)y) * Matrix4x4.CreateRotationZ((float)z) * Matrix4x4.CreateTranslation(position);
        var original = Values(local);
        var result = Values(reconstructed);
        for (int i = 0; i < original.Length; i++)
            if (!float.IsFinite(original[i]) || !float.IsFinite(result[i])
                || Math.Abs(original[i] - result[i]) > 0.0005f * Math.Max(1, Math.Abs(original[i]))) return false;
        trs = new(position, scale, x, y, z);
        return true;
    }

    public static Matrix4x4 OrthogonalizeMarker(Matrix4x4 matrix)
    {
        var originalX = new Vector3(matrix.M11, matrix.M12, matrix.M13);
        var originalY = new Vector3(matrix.M21, matrix.M22, matrix.M23);
        var originalZ = new Vector3(matrix.M31, matrix.M32, matrix.M33);
        var x = Vector3.Normalize(originalX);
        var y = Vector3.Normalize(originalY - x * Vector3.Dot(originalY, x));
        var z = Vector3.Cross(x, y);
        x *= originalX.Length();
        y *= originalY.Length();
        z *= Vector3.Dot(originalZ, z);
        return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0,
            matrix.M41, matrix.M42, matrix.M43, 1);
    }

    private static float[] Values(Matrix4x4 m) =>
    [
        m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
        m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44
    ];
}
