namespace ZoneReborn.World.Characters.Export;

internal sealed partial class CharacterFbxDocument
{
    private void Geometry(MeshObject item)
    {
        var mesh = item.Mesh;
        var positions = new double[checked(mesh.Positions.Length * 3)];
        var normals = new double[checked(mesh.Indices.Length * 3)];
        var polygons = new int[mesh.Indices.Length];
        for (int i = 0; i < mesh.Positions.Length; i++)
        {
            if ((i & 4095) == 0) _token.ThrowIfCancellationRequested();
            var vertex = mesh.Positions[i];
            positions[i * 3] = vertex.X; positions[i * 3 + 1] = vertex.Y; positions[i * 3 + 2] = vertex.Z;
        }
        for (int i = 0; i < mesh.Indices.Length; i++)
        {
            if ((i & 4095) == 0) _token.ThrowIfCancellationRequested();
            int index = mesh.Indices[i];
            polygons[i] = i % 3 == 2 ? ~index : index;
            var normal = mesh.Normals[index];
            normals[i * 3] = normal.X; normals[i * 3 + 1] = normal.Y; normals[i * 3 + 2] = normal.Z;
        }
        _file.Begin("Geometry", item.GeometryId, Name(mesh.Name, "Geometry"), "Mesh");
        _file.Node("Properties70");
        _file.Node("Vertices", positions);
        _file.Node("PolygonVertexIndex", polygons);
        _file.Node("GeometryVersion", 124);
        _file.Begin("LayerElementNormal", 0);
        _file.Node("Version", 101);
        _file.Node("Name", "");
        _file.Node("MappingInformationType", "ByPolygonVertex");
        _file.Node("ReferenceInformationType", "Direct");
        _file.Node("Normals", normals);
        _file.End();
        for (int channel = 0; channel < 2; channel++)
        {
            var source = channel == 0 ? mesh.Uv : mesh.Uv2;
            var values = new double[checked(source.Length * 2)];
            for (int i = 0; i < source.Length; i++) { values[i * 2] = source[i].X; values[i * 2 + 1] = source[i].Y; }
            _file.Begin("LayerElementUV", channel);
            _file.Node("Version", 101);
            _file.Node("Name", "UVChannel_" + (channel + 1));
            _file.Node("MappingInformationType", "ByPolygonVertex");
            _file.Node("ReferenceInformationType", "IndexToDirect");
            _file.Node("UV", values);
            _file.Node("UVIndex", mesh.Indices);
            _file.End();
        }
        _file.Begin("LayerElementSmoothing", 0);
        _file.Node("Version", 102);
        _file.Node("Name", "");
        _file.Node("MappingInformationType", "ByPolygon");
        _file.Node("ReferenceInformationType", "Direct");
        _file.Node("Smoothing", Enumerable.Repeat(1, mesh.Indices.Length / 3).ToArray());
        _file.End();
        _file.Begin("LayerElementMaterial", 0);
        _file.Node("Version", 101);
        _file.Node("Name", "");
        _file.Node("MappingInformationType", "AllSame");
        _file.Node("ReferenceInformationType", "IndexToDirect");
        _file.Node("Materials", new int[] { 0 });
        _file.End();
        _file.Begin("Layer", 0);
        _file.Node("Version", 100);
        Layer("LayerElementNormal", 0);
        Layer("LayerElementUV", 0);
        Layer("LayerElementSmoothing", 0);
        Layer("LayerElementMaterial", 0);
        _file.End();
        _file.Begin("Layer", 1);
        _file.Node("Version", 100);
        Layer("LayerElementUV", 1);
        _file.End();
        _file.End();
    }

    private void Layer(string type, int index)
    {
        _file.Begin("LayerElement");
        _file.Node("Type", type);
        _file.Node("TypedIndex", index);
        _file.End();
    }

    private void Material(MeshObject mesh)
    {
        var color = mesh.Mesh.Source.DiffuseColor;
        string name = mesh.Mesh.Source.MaterialName;
        if (string.IsNullOrWhiteSpace(name)) name = mesh.Mesh.Name + "_Material";
        _file.Begin("Material", mesh.MaterialId, Name(name, "Material"), "");
        _file.Node("Version", 102);
        _file.Node("ShadingModel", "phong");
        _file.Node("MultiLayer", 0);
        _file.Begin("Properties70");
        Property("DiffuseColor", "Color", "", "A", (double)color.X, (double)color.Y, (double)color.Z);
        Property("DiffuseFactor", "Number", "", "A", 1d);
        Property("SpecularColor", "Color", "", "A", 0d, 0d, 0d);
        Property("SpecularFactor", "Number", "", "A", 0d);
        Property("TransparencyFactor", "Number", "", "A", 1d - Math.Clamp(color.W, 0f, 1f));
        Property("Opacity", "double", "Number", "", (double)Math.Clamp(color.W, 0f, 1f));
        _file.End();
        _file.End();
    }

    private void Texture(TextureObject texture)
    {
        string name = "Texture_" + texture.Id;
        _file.Begin("Video", texture.VideoId, Name(name, "Video"), "Clip");
        _file.Node("Type", "Clip");
        _file.Node("Properties70");
        _file.Node("UseMipMap", 0);
        _file.Node("Filename", texture.Path.AbsolutePath);
        _file.Node("RelativeFilename", texture.Path.RelativePath);
        _file.End();
        _file.Begin("Texture", texture.Id, Name(name, "Texture"), "");
        _file.Node("Type", "TextureVideoClip");
        _file.Node("Version", 202);
        _file.Node("TextureName", Name(name, "Texture"));
        _file.Begin("Properties70");
        Property("UVSet", "KString", "", "", "UVChannel_1");
        Property("UseMaterial", "bool", "", "", true);
        _file.End();
        _file.Node("Media", Name(name, "Video"));
        _file.Node("FileName", texture.Path.AbsolutePath);
        _file.Node("RelativeFilename", texture.Path.RelativePath);
        _file.Node("ModelUVTranslation", 0d, 0d);
        _file.Node("ModelUVScaling", 1d, 1d);
        _file.Node("Texture_Alpha_Source", "None");
        _file.Node("Cropping", 0, 0, 0, 0);
        _file.End();
    }
}
