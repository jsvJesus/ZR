using System.Numerics;

namespace ZoneReborn.World.Characters.Export;

internal sealed record FbxBone(string Name, int Parent, Matrix4x4 Local, Matrix4x4 Global);
internal readonly record struct FbxInfluence(int Bone, double Weight);
internal sealed record FbxMesh(string Name, CharacterMesh Source, Vector3[] Positions, Vector3[] Normals,
    Vector2[] Uv, Vector2[] Uv2, int[] Indices, FbxInfluence[][] Influences);
internal sealed record CharacterFbxScene(FbxBone[] Bones, FbxMesh[] Meshes, string[] Warnings)
{
    // Game space is left-handed, Y up, meters. FBX uses right-handed Y up.
    private static readonly Matrix4x4 Mirror = Matrix4x4.CreateScale(1, 1, -1);
    internal static Matrix4x4 ToFbx(Matrix4x4 matrix) => Mirror * matrix * Mirror;

    public static CharacterFbxScene Prepare(CharacterAsset asset, bool includeSkeleton, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(asset);
        if (asset.Meshes.Length == 0) throw new InvalidDataException("Нет геометрии для экспорта.");
        var builder = new RigBuilder(asset.AvatarRig ?? asset.Meshes[0].Rig, token);
        var meshes = new List<FbxMesh>();
        foreach (var source in asset.Meshes)
        {
            token.ThrowIfCancellationRequested();
            if (source.Indices.Length == 0) continue;
            if (source.Indices.Length % 3 != 0) throw new InvalidDataException("Некорректные треугольники модели.");
            var mapping = builder.Map(source);
            var remap = new Dictionary<int, int>();
            var referenced = new List<int>();
            var indices = new int[source.Indices.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
                int index = source.Indices[i];
                if ((uint)index >= source.Vertices.Length) throw new InvalidDataException("Индекс вершины вне геометрии.");
                if (!remap.TryGetValue(index, out int target))
                {
                    target = referenced.Count;
                    remap.Add(index, target);
                    referenced.Add(index);
                }
                indices[i] = target;
            }
            // Reflection changes triangle winding. UV and normals use this same order.
            for (int i = 0; i < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
            int count = referenced.Count;
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var uv2 = new Vector2[count];
            var influences = new FbxInfluence[count][];
            for (int i = 0; i < count; i++)
            {
                if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
                var vertex = source.Vertices[referenced[i]];
                Vector3 position = Vector3.Zero, normal = Vector3.Zero;
                var weights = new Dictionary<int, double>();
                float sum = vertex.Weights.X + vertex.Weights.Y + vertex.Weights.Z;
                if (!float.IsFinite(sum) || sum <= 0 || !Finite(vertex.Position) || !Finite(vertex.Normal)
                    || !Finite(vertex.Uv) || !Finite(vertex.Uv2))
                    throw new InvalidDataException("Некорректные координаты или веса вершины.");
                Add(vertex.Bone0, vertex.Weights.X);
                Add(vertex.Bone1, vertex.Weights.Y);
                Add(vertex.Bone2, vertex.Weights.Z);
                if (!Finite(position) || !Finite(normal)) throw new InvalidDataException("Некорректная поза привязки модели.");
                position.Z = -position.Z;
                normal.Z = -normal.Z;
                positions[i] = position;
                normals[i] = normal.LengthSquared() > 1e-12f ? Vector3.Normalize(normal) : Vector3.UnitY;
                uv[i] = new(vertex.Uv.X, 1 - vertex.Uv.Y);
                uv2[i] = new(vertex.Uv2.X, 1 - vertex.Uv2.Y);
                influences[i] = weights.OrderBy(pair => pair.Key).Select(pair => new FbxInfluence(pair.Key, pair.Value)).ToArray();

                void Add(int paletteIndex, float weight)
                {
                    if (!float.IsFinite(weight) || weight < 0) throw new InvalidDataException("Некорректный вес кости.");
                    if (weight == 0) return;
                    if ((uint)paletteIndex >= source.Palette.Length) throw new InvalidDataException("Индекс вне палитры костей.");
                    int sourceIndex = source.Palette[paletteIndex];
                    if ((uint)sourceIndex >= mapping.Length) throw new InvalidDataException("Кость палитры отсутствует в скелете.");
                    var link = mapping[sourceIndex];
                    if (!Matrix4x4.Invert(link.Transform, out var inverse))
                        throw new InvalidDataException("Необратимая матрица привязки кости.");
                    float normalized = weight / sum;
                    // Bake each garment's inverse bind into the common avatar reference pose.
                    // BlendBone is an offset, not an extra deforming joint in the FBX.
                    position += Vector3.Transform(vertex.Position, link.Transform) * normalized;
                    normal += Vector3.TransformNormal(vertex.Normal, Matrix4x4.Transpose(inverse)) * normalized;
                    weights[link.Bone] = weights.GetValueOrDefault(link.Bone) + (double)weight / sum;
                }
            }
            string name = Path.GetFileNameWithoutExtension(source.SourceModel.Replace('\\', '/'));
            if (name.Length == 0) name = "Mesh";
            meshes.Add(new($"{name}_{meshes.Count + 1}", source, positions, normals, uv, uv2, indices, influences));
        }
        if (meshes.Count == 0) throw new InvalidDataException("В модели нет треугольных поверхностей.");
        var bones = builder.Bones.Select(bone => bone with { Local = ToFbx(bone.Local), Global = ToFbx(bone.Global) }).ToArray();
        var warnings = new List<string>();
        if (includeSkeleton)
        {
            var parents = bones.Select(bone => bone.Parent).ToHashSet();
            var weighted = meshes.SelectMany(mesh => mesh.Influences).SelectMany(values => values).Select(value => value.Bone).ToHashSet();
            for (int i = 0; i < bones.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                var bone = bones[i];
                if (FbxTransform.TryGetTrs(bone.Local, out _)) continue;
                // Some legacy weapons contain sheared, unweighted leaf sockets (TOZ HP_Pistol).
                // Only these markers may lose shear; deforming bones and ancestors must remain exact.
                if (weighted.Contains(i) || parents.Contains(i) || !bone.Name.Contains("HP_", StringComparison.Ordinal))
                    throw new InvalidDataException($"Кость {bone.Name} содержит сдвиг, не представимый как FBX TRS.");
                var local = FbxTransform.OrthogonalizeMarker(bone.Local);
                if (!FbxTransform.TryGetTrs(local, out _)) throw new InvalidDataException($"Некорректная матрица маркера {bone.Name}.");
                bones[i] = bone with { Local = local, Global = bone.Parent < 0 ? local : local * bones[bone.Parent].Global };
                warnings.Add($"У недеформирующего маркера {bone.Name} убран сдвиг осей; позиция сохранена.");
            }
        }
        return new(bones, meshes.ToArray(), warnings.ToArray());
    }

    private static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
    private static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);
    private static bool Blend(SkeletonNode node) => node.Name.Contains("BlendBone", StringComparison.Ordinal);
    private readonly record struct Link(int Bone, Matrix4x4 Transform);

    private sealed class RigBuilder
    {
        public List<FbxBone> Bones { get; } = [];
        private readonly Dictionary<string, int> _canonical = new(StringComparer.Ordinal);
        private readonly HashSet<string> _names = new(StringComparer.Ordinal);
        private readonly Dictionary<(CharacterRig Rig, CharacterAttachment? Attachment), Link[]> _maps = [];
        private readonly CancellationToken _token;

        public RigBuilder(CharacterRig primary, CancellationToken token)
        {
            _token = token;
            var globals = Globals(primary);
            var joints = new int[primary.Nodes.Length];
            for (int i = 0; i < primary.Nodes.Length; i++)
            {
                var node = primary.Nodes[i];
                if (Blend(node))
                {
                    if (node.Parent < 0) throw new InvalidDataException("BlendBone без родительской кости.");
                    joints[i] = joints[node.Parent];
                    continue;
                }
                int parent = node.Parent < 0 ? -1 : joints[node.Parent];
                joints[i] = Add(node.Name, parent, globals[i]);
                if (!_canonical.TryAdd(node.Name, joints[i])) throw new InvalidDataException($"Повтор кости {node.Name}.");
            }
        }

        public Link[] Map(CharacterMesh mesh) => Map(mesh.Rig, mesh.Attachment, Path.GetFileNameWithoutExtension(mesh.SourceModel));

        private Link[] Map(CharacterRig rig, CharacterAttachment? attachment, string prefix)
        {
            if (_maps.TryGetValue((rig, attachment), out var cached)) return cached;
            var result = new Link[rig.Nodes.Length];
            int anchor = -1;
            Matrix4x4 placement = Matrix4x4.Identity;
            if (attachment != null)
            {
                var avatar = Map(attachment.AvatarRig, null, "Avatar");
                if ((uint)attachment.AvatarNode >= avatar.Length) throw new InvalidDataException("Не найден узел крепления модели.");
                anchor = avatar[attachment.AvatarNode].Bone;
                placement = attachment.LocalTransform * attachment.InverseOrigin * avatar[attachment.AvatarNode].Transform;
            }
            for (int i = 0; i < rig.Nodes.Length; i++)
            {
                _token.ThrowIfCancellationRequested();
                var node = rig.Nodes[i];
                ValidateParent(node, i);
                var parent = node.Parent < 0 ? new Link(anchor, placement) : result[node.Parent];
                if (Blend(node))
                {
                    if (parent.Bone < 0) throw new InvalidDataException("BlendBone без родительской кости.");
                    result[i] = new(parent.Bone, node.Local * parent.Transform);
                }
                else if (attachment == null && _canonical.TryGetValue(node.Name, out int existing))
                    result[i] = new(existing, Bones[existing].Global);
                else
                {
                    var global = node.Local * parent.Transform;
                    int joint = Add(attachment == null ? node.Name : $"{prefix}_{node.Name}", parent.Bone, global);
                    // Only primary-avatar joints are canonical. Different garments can
                    // have same-named face/cloth joints with different parents and bind poses.
                    result[i] = new(joint, global);
                }
            }
            _maps.Add((rig, attachment), result);
            return result;
        }

        private int Add(string requested, int parent, Matrix4x4 global)
        {
            if (string.IsNullOrWhiteSpace(requested) || !float.IsFinite(global.GetDeterminant()) || !Matrix4x4.Invert(global, out _))
                throw new InvalidDataException("Некорректная матрица или имя кости.");
            string name = requested;
            for (int suffix = 2; !_names.Add(name); suffix++) name = requested + "_" + suffix;
            Matrix4x4 local = global;
            if (parent >= 0)
            {
                if (!Matrix4x4.Invert(Bones[parent].Global, out var inverse)) throw new InvalidDataException("Необратимая матрица кости.");
                local *= inverse;
            }
            Bones.Add(new(name, parent, local, global));
            return Bones.Count - 1;
        }

        private static Matrix4x4[] Globals(CharacterRig rig)
        {
            var globals = new Matrix4x4[rig.Nodes.Length];
            for (int i = 0; i < globals.Length; i++)
            {
                var node = rig.Nodes[i];
                ValidateParent(node, i);
                globals[i] = node.Parent < 0 ? node.Local : node.Local * globals[node.Parent];
            }
            return globals;
        }

        private static void ValidateParent(SkeletonNode node, int index)
        {
            if (node.Parent < -1 || node.Parent >= index) throw new InvalidDataException("Некорректная иерархия скелета.");
        }
    }
}
