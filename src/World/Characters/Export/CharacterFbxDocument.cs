using System.Numerics;

namespace ZoneReborn.World.Characters.Export;

internal sealed partial class CharacterFbxDocument
{
    private readonly CharacterFbxScene _scene;
    private readonly Fbx7200Writer _file;
    private readonly CancellationToken _token;
    private readonly long[] _bones, _attributes;
    private readonly MeshObject[] _meshes;
    private readonly TextureObject[] _textures;
    private readonly long _pose;
    private long _nextId = 1000;

    private sealed record Cluster(long Id, int Bone, int[] Indices, double[] Weights);
    private sealed record TextureObject(long Id, long VideoId, FbxTexture Path);
    private sealed record MeshObject(FbxMesh Mesh, long ModelId, long GeometryId, long MaterialId,
        long SkinId, Cluster[] Clusters, TextureObject? Texture);

    public CharacterFbxDocument(CharacterFbxScene scene, CharacterFbxExportOptions options,
        IReadOnlyDictionary<string, FbxTexture> textures, Fbx7200Writer file, CancellationToken token)
    {
        _scene = scene;
        _file = file;
        _token = token;
        _bones = options.IncludeSkeleton ? scene.Bones.Select(_ => Next()).ToArray() : [];
        _attributes = _bones.Select(_ => Next()).ToArray();
        var textureObjects = textures.ToDictionary(pair => pair.Key,
            pair => new TextureObject(Next(), Next(), pair.Value), StringComparer.OrdinalIgnoreCase);
        _textures = textureObjects.Values.ToArray();
        _meshes = scene.Meshes.Select(mesh =>
        {
            token.ThrowIfCancellationRequested();
            var weights = new SortedDictionary<int, (List<int> Indices, List<double> Weights)>();
            if (options.IncludeWeights)
                for (int vertex = 0; vertex < mesh.Influences.Length; vertex++)
                {
                    if ((vertex & 1023) == 0) token.ThrowIfCancellationRequested();
                    foreach (var influence in mesh.Influences[vertex])
                    {
                        if (!weights.TryGetValue(influence.Bone, out var values))
                            weights.Add(influence.Bone, values = ([], []));
                        values.Indices.Add(vertex);
                        values.Weights.Add(influence.Weight);
                    }
                }
            var clusters = weights.Select(pair => new Cluster(Next(), pair.Key, pair.Value.Indices.ToArray(), pair.Value.Weights.ToArray())).ToArray();
            textureObjects.TryGetValue(mesh.Source.DiffusePath, out var texture);
            return new MeshObject(mesh, Next(), Next(), Next(), options.IncludeWeights ? Next() : 0, clusters, texture);
        }).ToArray();
        _pose = options.IncludeWeights ? Next() : 0;
    }

    private long Next() => _nextId++;
    private static string Name(string name, string type) => name + "\0\u0001" + type;

    public void Write()
    {
        Header();
        _file.Begin("Documents");
        _file.Node("Count", 1);
        _file.Begin("Document", 1L, "ZoneReborn", "Scene");
        _file.Node("Properties70");
        _file.Node("RootNode", 0L);
        _file.End();
        _file.End();
        _file.Node("References");
        Definitions();
        _file.Begin("Objects");
        for (int i = 0; i < _bones.Length; i++) WriteBone(i);
        foreach (var mesh in _meshes)
        {
            _token.ThrowIfCancellationRequested();
            Model(mesh.ModelId, mesh.Mesh.Name, "Mesh", Matrix4x4.Identity);
            Geometry(mesh);
            Material(mesh);
            if (mesh.SkinId != 0) Skin(mesh);
        }
        foreach (var texture in _textures) Texture(texture);
        if (_pose != 0) Pose();
        _file.End();
        Connections();
        _file.Begin("Takes");
        _file.Node("Current", "");
        _file.End();
        _file.Finish();
    }

    private void Header()
    {
        var now = DateTime.UtcNow;
        _file.Begin("FBXHeaderExtension");
        _file.Node("FBXHeaderVersion", 1003);
        _file.Node("FBXVersion", 7200);
        _file.Node("EncryptionType", 0);
        _file.Begin("CreationTimeStamp");
        _file.Node("Version", 1000);
        _file.Node("Year", now.Year); _file.Node("Month", now.Month); _file.Node("Day", now.Day);
        _file.Node("Hour", now.Hour); _file.Node("Minute", now.Minute); _file.Node("Second", now.Second);
        _file.Node("Millisecond", now.Millisecond);
        _file.End();
        _file.Node("Creator", "ZoneReborn Character Exporter");
        _file.End();
        _file.Node("Creator", "ZoneReborn Character Exporter");
        _file.Begin("GlobalSettings");
        _file.Node("Version", 1000);
        _file.Begin("Properties70");
        Property("UpAxis", "int", "Integer", "", 1);
        Property("UpAxisSign", "int", "Integer", "", 1);
        Property("FrontAxis", "int", "Integer", "", 2);
        Property("FrontAxisSign", "int", "Integer", "", 1);
        Property("CoordAxis", "int", "Integer", "", 0);
        Property("CoordAxisSign", "int", "Integer", "", 1);
        Property("OriginalUpAxis", "int", "Integer", "", 1);
        Property("OriginalUpAxisSign", "int", "Integer", "", 1);
        Property("UnitScaleFactor", "double", "Number", "", 100d);
        Property("OriginalUnitScaleFactor", "double", "Number", "", 100d);
        Property("TimeMode", "enum", "", "", 6);
        Property("TimeSpanStart", "KTime", "Time", "", 0L);
        Property("TimeSpanStop", "KTime", "Time", "", 0L);
        _file.End();
        _file.End();
    }

    private void Definitions()
    {
        var counts = new (string Type, int Count)[]
        {
            ("GlobalSettings", 1), ("Model", _bones.Length + _meshes.Length), ("NodeAttribute", _attributes.Length),
            ("Geometry", _meshes.Length), ("Material", _meshes.Length), ("Texture", _textures.Length), ("Video", _textures.Length),
            ("Deformer", _meshes.Count(mesh => mesh.SkinId != 0) + _meshes.Sum(mesh => mesh.Clusters.Length)), ("Pose", _pose == 0 ? 0 : 1)
        };
        _file.Begin("Definitions");
        _file.Node("Version", 100);
        _file.Node("Count", counts.Sum(value => value.Count));
        foreach (var value in counts.Where(value => value.Count > 0))
        {
            _file.Begin("ObjectType", value.Type);
            _file.Node("Count", value.Count);
            _file.End();
        }
        _file.End();
    }

    private void WriteBone(int index)
    {
        var bone = _scene.Bones[index];
        Model(_bones[index], bone.Name, "LimbNode", bone.Local);
        _file.Begin("NodeAttribute", _attributes[index], Name(bone.Name, "NodeAttribute"), "LimbNode");
        _file.Node("TypeFlags", "Skeleton");
        _file.Begin("Properties70");
        Property("Size", "double", "Number", "", 0.02d);
        _file.End();
        _file.End();
    }

    private void Model(long id, string name, string type, Matrix4x4 local)
    {
        if (!Matrix4x4.Decompose(local, out var scale, out var orientation, out var position))
            throw new InvalidDataException($"Не удалось разложить матрицу {name} для FBX.");
        var rotation = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(orientation));
        double y = Math.Asin(Math.Clamp(-rotation.M13, -1f, 1f));
        bool gimbal = Math.Abs(Math.Cos(y)) < 1e-6;
        double x = gimbal ? Math.Atan2(-rotation.M32, rotation.M22) : Math.Atan2(rotation.M23, rotation.M33);
        double z = gimbal ? 0 : Math.Atan2(rotation.M12, rotation.M11);
        var reconstructed = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationX((float)x)
            * Matrix4x4.CreateRotationY((float)y) * Matrix4x4.CreateRotationZ((float)z) * Matrix4x4.CreateTranslation(position);
        var originalValues = Matrix(local);
        var reconstructedValues = Matrix(reconstructed);
        if (originalValues.Zip(reconstructedValues).Any(pair => Math.Abs(pair.First - pair.Second) > 0.0005 * Math.Max(1, Math.Abs(pair.First))))
            throw new InvalidDataException($"Матрица {name} содержит сдвиг или деформацию, не представимую как FBX TRS.");
        const double degrees = 180 / Math.PI;
        _file.Begin("Model", id, Name(name, "Model"), type);
        _file.Node("Version", 232);
        _file.Begin("Properties70");
        Property("Lcl Translation", "Lcl Translation", "", "A", (double)position.X, (double)position.Y, (double)position.Z);
        Property("Lcl Rotation", "Lcl Rotation", "", "A", x * degrees, y * degrees, z * degrees);
        Property("Lcl Scaling", "Lcl Scaling", "", "A", (double)scale.X, (double)scale.Y, (double)scale.Z);
        Property("RotationOrder", "enum", "", "", 0);
        Property("RotationActive", "bool", "", "", true);
        Property("InheritType", "enum", "", "", 1);
        Property("DefaultAttributeIndex", "int", "Integer", "", 0);
        Property("Visibility", "Visibility", "", "A", 1d);
        _file.End();
        _file.Node("MultiLayer", 0);
        _file.Node("MultiTake", 0);
        _file.Node("Shading", true);
        _file.Node("Culling", "CullingOff");
        _file.End();
    }

    private void Skin(MeshObject mesh)
    {
        _file.Begin("Deformer", mesh.SkinId, Name(mesh.Mesh.Name, "Deformer"), "Skin");
        _file.Node("Version", 101);
        _file.Node("Link_DeformAcuracy", 50d);
        _file.Node("SkinningType", "Linear");
        _file.End();
        foreach (var cluster in mesh.Clusters)
        {
            var bone = _scene.Bones[cluster.Bone];
            if (!Matrix4x4.Invert(bone.Global, out var inverse)) throw new InvalidDataException("Необратимая матрица кости FBX.");
            _file.Begin("Deformer", cluster.Id, Name(mesh.Mesh.Name + "_" + bone.Name, "SubDeformer"), "Cluster");
            _file.Node("Version", 100);
            _file.Node("UserData", "", "");
            _file.Node("Indexes", cluster.Indices);
            _file.Node("Weights", cluster.Weights);
            // In the file (unlike the FBX SDK API), Transform is mesh-to-bone.
            // Mesh models are identity; TransformLink and BindPose are bone-to-world.
            _file.Node("Transform", Matrix(inverse));
            _file.Node("TransformLink", Matrix(bone.Global));
            _file.End();
        }
    }

    private void Pose()
    {
        _file.Begin("Pose", _pose, Name("BindPose", "Pose"), "BindPose");
        _file.Node("Type", "BindPose");
        _file.Node("Version", 100);
        _file.Node("NbPoseNodes", _bones.Length + _meshes.Length);
        for (int i = 0; i < _bones.Length; i++) PoseNode(_bones[i], _scene.Bones[i].Global);
        foreach (var mesh in _meshes) PoseNode(mesh.ModelId, Matrix4x4.Identity);
        _file.End();
    }

    private void PoseNode(long model, Matrix4x4 matrix)
    {
        _file.Begin("PoseNode");
        _file.Node("Node", model);
        _file.Node("Matrix", Matrix(matrix));
        _file.End();
    }

    private void Connections()
    {
        _file.Begin("Connections");
        for (int i = 0; i < _bones.Length; i++)
        {
            int parent = _scene.Bones[i].Parent;
            Connect(_bones[i], parent < 0 ? 0 : _bones[parent]);
            Connect(_attributes[i], _bones[i]);
        }
        foreach (var mesh in _meshes)
        {
            Connect(mesh.ModelId, 0);
            Connect(mesh.GeometryId, mesh.ModelId);
            Connect(mesh.MaterialId, mesh.ModelId);
            if (mesh.Texture != null) _file.Node("C", "OP", mesh.Texture.Id, mesh.MaterialId, "DiffuseColor");
            if (mesh.SkinId == 0) continue;
            Connect(mesh.SkinId, mesh.GeometryId);
            foreach (var cluster in mesh.Clusters)
            {
                Connect(cluster.Id, mesh.SkinId);
                Connect(_bones[cluster.Bone], cluster.Id);
            }
        }
        foreach (var texture in _textures) Connect(texture.VideoId, texture.Id);
        _file.End();
    }

    private void Connect(long child, long parent) => _file.Node("C", "OO", child, parent);
    private void Property(string name, string type, string label, string flags, params object[] values) =>
        _file.Node("P", new object[] { name, type, label, flags }.Concat(values).ToArray());
    private static double[] Matrix(Matrix4x4 m) =>
    [
        m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24,
        m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44
    ];
}
