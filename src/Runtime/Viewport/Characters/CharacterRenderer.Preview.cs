using System.Numerics;
using ZoneReborn.World.Characters;

namespace Runtime.Viewport.Characters
{
    internal sealed partial class CharacterRenderer
    {
        public CharacterAsset Asset => _asset;

        public (
            float MinY,
            float MaxY,
            float Radius)
            GetInventoryPreviewBounds()
        {
            float minimumY = float.PositiveInfinity;
            float maximumY = float.NegativeInfinity;
            float radiusSquared = 0f;

            foreach (SkinnedVertex[] mesh in _pose.Vertices)
            {
                foreach (SkinnedVertex vertex in mesh)
                {
                    Vector3 position = vertex.Position;

                    if (!float.IsFinite(position.X) ||
                        !float.IsFinite(position.Y) ||
                        !float.IsFinite(position.Z))
                    {
                        continue;
                    }

                    float y =
                        position.Y + _pose.FloorOffset;

                    minimumY = MathF.Min(
                        minimumY,
                        y);

                    maximumY = MathF.Max(
                        maximumY,
                        y);

                    float horizontalDistance =
                        position.X * position.X +
                        position.Z * position.Z;

                    radiusSquared = MathF.Max(
                        radiusSquared,
                        horizontalDistance);
                }
            }

            if (!float.IsFinite(minimumY) ||
                !float.IsFinite(maximumY) ||
                maximumY - minimumY < 0.1f)
            {
                return (0f, 1.8f, 0.4f);
            }

            return (
                minimumY,
                maximumY,
                MathF.Max(
                    0.25f,
                    MathF.Sqrt(radiusSquared)));
        }

        public void RenderInventoryPreview(
            Matrix4x4 relativeViewProjection,
            Vector3 cameraPosition)
        {
            RenderMeshes(
                relativeViewProjection,
                cameraPosition,
                visibility: 1f,
                firstPerson: false,
                preview: true);
        }
    }
}
