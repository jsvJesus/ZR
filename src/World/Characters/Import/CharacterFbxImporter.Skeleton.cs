using System.Numerics;
using Assimp;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;

namespace ZoneReborn.World.Characters.Import;

public static partial class CharacterFbxImporter
{
    private sealed record ImportedNode(Node Source, int Parent, Matrix4x4 Local, Matrix4x4 Global);

    private sealed class ImportSkeleton
    {
        public List<SkeletonNode> Nodes { get; } = [];
        public List<(int Mesh, int Node)> MeshInstances { get; } = [];
        private readonly List<ImportedNode> _source = [];
        private readonly Dictionary<string, int> _sourceNames = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _targetNames = new(StringComparer.Ordinal);
        private readonly Dictionary<int, int> _mapping = [];
        private readonly List<Matrix4x4> _globals = [];
        private readonly bool _weapon;
        private readonly bool _looseItem;
        private readonly string? _rigidBone;
        private readonly CancellationToken _token;
        private readonly Matrix4x4 _toGameUnits;
        private readonly Matrix4x4 _fromGameUnits;

        public ImportSkeleton(AssetPaths assets, ItemDefinition item, Assimp.Scene scene, string? rigidBone, CancellationToken token)
        {
            _weapon = item.Class == ItemClass.Weapon;
            _looseItem = item.Class is not (ItemClass.Weapon or ItemClass.Cloth);
            _rigidBone = string.IsNullOrWhiteSpace(rigidBone) ? null : rigidBone;
            _token = token;
            // FBX's synthetic scene root carries axis/unit conversion. GlobalScale
            // scales translations but can leave this basis at 100 (centimeters).
            // A socket inverse would then shrink an attached weapon by 100 again.
            var root = Matrix4x4.Transpose(scene.RootNode.Transform);
            ValidateTransform(root);
            float scaleX = new Vector3(root.M11, root.M12, root.M13).Length();
            float scaleY = new Vector3(root.M21, root.M22, root.M23).Length();
            float scaleZ = new Vector3(root.M31, root.M32, root.M33).Length();
            var axisX = new Vector3(root.M11, root.M12, root.M13) / scaleX;
            var axisY = new Vector3(root.M21, root.M22, root.M23) / scaleY;
            var axisZ = new Vector3(root.M31, root.M32, root.M33) / scaleZ;
            if (!float.IsFinite(scaleX) || scaleX < 1e-8f || Math.Abs(scaleX - scaleY) > scaleX * 1e-4f
                || Math.Abs(scaleX - scaleZ) > scaleX * 1e-4f
                || Math.Abs(Vector3.Dot(axisX, axisY)) > 1e-4f || Math.Abs(Vector3.Dot(axisX, axisZ)) > 1e-4f
                || Math.Abs(Vector3.Dot(axisY, axisZ)) > 1e-4f)
                throw new InvalidDataException("Корень FBX должен иметь одинаковый масштаб по трём осям и не содержать shear.");
            _toGameUnits = Matrix4x4.CreateScale(scaleX);
            _fromGameUnits = Matrix4x4.CreateScale(1 / scaleX);
            Read(scene.RootNode, -1, 0);
            if (MeshInstances.Count == 0) throw new InvalidDataException("Геометрия FBX не связана с иерархией сцены.");
            if (MeshInstances.Count > 1024) throw new InvalidDataException("Слишком много экземпляров геометрии в FBX.");
            bool hasSkin = scene.Meshes.Any(mesh => mesh.HasBones);
            string origin = item.WeaponSlot == 2 ? "HP_Pistol" : "HP_weaponback";
            bool ownWeaponRig = _sourceNames.ContainsKey(origin)
                && (_sourceNames.ContainsKey("HP_Rhand") || _sourceNames.ContainsKey("HP_effectorright"));
            if (_looseItem || (_weapon && (hasSkin || ownWeaponRig)))
            {
                for (int i = 0; i < _source.Count; i++)
                {
                    var node = _source[i];
                    _mapping.Add(i, Add(node.Source.Name, node.Parent < 0 ? -1 : _mapping[node.Parent], node.Local));
                }
            }
            else
            {
                if (_weapon && _rigidBone == null)
                    throw new InvalidDataException("В FBX нет Skin и точек крепления оружия. Выберите кость жёсткой привязки из текущей модели.");
                var reference = ReferenceRig(assets, item, token);
                foreach (var node in reference.Nodes) Add(node.Name, node.Parent, node.Local);
                if (_weapon)
                    foreach (var pair in _sourceNames)
                        if (_targetNames.TryGetValue(pair.Key, out int target)) _mapping.Add(pair.Value, target);
            }
            if (_rigidBone != null && !_targetNames.ContainsKey(_rigidBone))
                throw new InvalidDataException($"В скелете импортируемой вещи нет кости '{_rigidBone}'.");
            if (_weapon)
            {
                Require(origin);
                if (!_targetNames.ContainsKey("HP_Rhand")) Require("HP_effectorright");
                // Left hand and sight are optional in the legacy loader. Preserve them
                // whenever present, including unweighted markers, rather than inventing positions.
            }

            void Require(string name)
            {
                if (!_targetNames.ContainsKey(name))
                    throw new InvalidDataException($"В FBX оружия отсутствует узел {name}. Экспортируйте исходную вещь со скелетом и сохраните её HP-узлы.");
            }
        }

        public string[] SkinPalette(Mesh mesh)
        {
            if (mesh.BoneCount > 86)
                throw new InvalidDataException($"Меш '{mesh.Name}': больше 86 костей. Разделите геометрию на несколько мешей.");
            var names = new string[mesh.BoneCount];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < mesh.BoneCount; i++)
            {
                _token.ThrowIfCancellationRequested();
                var bone = mesh.Bones[i];
                if (!seen.Add(bone.Name) || !_sourceNames.TryGetValue(bone.Name, out int source))
                    throw new InvalidDataException($"Не найдена однозначная кость '{bone.Name}' меша '{mesh.Name}'.");
                int target = Map(source, 0);
                // Assimp stores native column-vector matrices in System.Numerics fields.
                // Transpose once on entry; the game composes row-vector transforms.
                var importedOffset = _fromGameUnits * Matrix4x4.Transpose(bone.OffsetMatrix) * _toGameUnits;
                var offset = importedOffset * _source[source].Global * Inverse(_globals[target]);
                names[i] = AddBind(target, offset);
            }
            return names;
        }

        public string[] RigidPalette(int sourceNode)
        {
            if (_looseItem) return [AddBind(_mapping[sourceNode], Matrix4x4.Identity)];
            if (_rigidBone == null)
                throw new InvalidDataException($"У меша '{_source[sourceNode].Source.Name}' нет Skin. Выберите кость жёсткой привязки в настройках импорта.");
            int target = _targetNames[_rigidBone];
            return [AddBind(target, _source[sourceNode].Global * Inverse(_globals[target]))];
        }

        public Vector3 Position(Vector3 position) => Vector3.Transform(position, _toGameUnits);

        private int Map(int sourceIndex, int depth)
        {
            _token.ThrowIfCancellationRequested();
            if (depth > 120) throw new InvalidDataException("Слишком глубокая иерархия костей FBX.");
            if (_mapping.TryGetValue(sourceIndex, out int mapped)) return mapped;
            var source = _source[sourceIndex];
            if (_targetNames.TryGetValue(source.Source.Name, out int canonical))
            {
                _mapping.Add(sourceIndex, canonical);
                return canonical;
            }
            if (_weapon || source.Parent < 0)
                throw new InvalidDataException($"Кость '{source.Source.Name}' не связана со скелетом персонажа. Сохраните имена и иерархию костей исходной вещи.");
            int parent = Map(source.Parent, depth + 1);
            // Extra cloth/face joints retain their local relation to the nearest
            // canonical avatar joint; wrapper transforms above canonical joints disappear.
            int index = Add(source.Source.Name, parent, source.Local);
            _mapping.Add(sourceIndex, index);
            return index;
        }

        private string AddBind(int parent, Matrix4x4 offset)
        {
            string name = $"__import_BlendBone_{Nodes.Count}";
            while (_targetNames.ContainsKey(name)) name += "_";
            Add(name, parent, offset);
            return name;
        }

        private int Add(string name, int parent, Matrix4x4 local)
        {
            ValidateTransform(local);
            if (parent < -1 || parent >= Nodes.Count || Nodes.Count >= 8192)
                throw new InvalidDataException("Некорректная или слишком большая иерархия скелета.");
            int index = Nodes.Count;
            if (!_targetNames.TryAdd(name, index)) throw new InvalidDataException($"Повтор имени кости '{name}'.");
            Nodes.Add(new(name, parent, local));
            var global = parent < 0 ? local : local * _globals[parent];
            ValidateTransform(global);
            _globals.Add(global);
            return index;
        }

        private void Read(Node node, int parent, int depth)
        {
            _token.ThrowIfCancellationRequested();
            if (depth > 120 || _source.Count >= 4096)
                throw new InvalidDataException("Слишком большая или глубокая иерархия FBX.");
            if (string.IsNullOrWhiteSpace(node.Name) || node.Name.IndexOf('\0') >= 0 || !_sourceNames.TryAdd(node.Name, _source.Count))
                throw new InvalidDataException($"Пустое или неоднозначное имя узла FBX: '{node.Name}'. Имена должны быть уникальными.");
            int index = _source.Count;
            var sourceLocal = Matrix4x4.Transpose(node.Transform);
            // p'=p*S, O'=inv(S)*O*S, global'=inv(S)*global, so
            // p'*O'*global' == p*O*global without a scaled socket basis.
            var local = parent < 0 ? _fromGameUnits * sourceLocal
                : _fromGameUnits * sourceLocal * _toGameUnits;
            ValidateTransform(local);
            var global = parent < 0 ? local : local * _source[parent].Global;
            ValidateTransform(global);
            _source.Add(new(node, parent, local, global));
            foreach (int mesh in node.MeshIndices) MeshInstances.Add((mesh, index));
            foreach (var child in node.Children) Read(child, index, depth + 1);
        }
    }

    private static Matrix4x4 Inverse(Matrix4x4 matrix)
    {
        ValidateTransform(matrix);
        return Matrix4x4.Invert(matrix, out var inverse) ? inverse : throw new InvalidDataException("Необратимая матрица привязки FBX.");
    }

    private static void ValidateTransform(Matrix4x4 matrix)
    {
        if (!Finite(new Vector4(matrix.M11, matrix.M12, matrix.M13, matrix.M14))
            || !Finite(new Vector4(matrix.M21, matrix.M22, matrix.M23, matrix.M24))
            || !Finite(new Vector4(matrix.M31, matrix.M32, matrix.M33, matrix.M34))
            || !Finite(new Vector4(matrix.M41, matrix.M42, matrix.M43, matrix.M44))
            || Math.Abs(matrix.M14) > 1e-5f || Math.Abs(matrix.M24) > 1e-5f || Math.Abs(matrix.M34) > 1e-5f
            || Math.Abs(matrix.M44 - 1) > 1e-5f || !float.IsFinite(matrix.GetDeterminant()) || !Matrix4x4.Invert(matrix, out _))
            throw new InvalidDataException("Некорректная матрица FBX: проверьте масштаб и трансформации костей.");
    }

    private static bool Finite(Vector4 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z) && float.IsFinite(value.W);
}
