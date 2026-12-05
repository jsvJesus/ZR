using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace ZoneReborn.World.Data;

/// <summary>A Python tuple, kept distinct from a list when writing typed-json-v1.</summary>
public sealed class TypedJsonTuple : List<object?>, IEquatable<TypedJsonTuple>
{
    public TypedJsonTuple(IEnumerable<object?> values) : base(values) { }
    public bool Equals(TypedJsonTuple? other) => other != null && this.SequenceEqual(other);
    public override bool Equals(object? other) => other is TypedJsonTuple tuple && Equals(tuple);
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (object? value in this) hash.Add(value);
        return hash.ToHashCode();
    }
}

/// <summary>Reversible typed-json-v1 data. Numeric keys never become string keys.</summary>
public static class TypedJson
{
    public static object? Read(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(path), new() { MaxDepth = 256 });
            return Decode(document.RootElement, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or FormatException or OverflowException)
        {
            throw new InvalidDataException($"Invalid typed JSON '{path}': {exception.Message}", exception);
        }
    }

    public static object? Decode(JsonElement element, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var properties = element.EnumerateObject().ToArray();
                if (properties.Length == 1 && properties[0].Name == "$tuple")
                {
                    if (properties[0].Value.ValueKind != JsonValueKind.Array)
                        throw new InvalidDataException("$tuple must contain an array.");
                    return new TypedJsonTuple(properties[0].Value.EnumerateArray().Select(value => Decode(value, cancellationToken)));
                }
                var dictionary = new Dictionary<object, object?>();
                foreach (JsonProperty property in properties)
                {
                    object key = DecodeKey(property.Name);
                    if (!dictionary.TryAdd(key, Decode(property.Value, cancellationToken)))
                        throw new InvalidDataException($"Duplicate dictionary key: {property.Name}");
                }
                return dictionary;
            case JsonValueKind.Array:
                return element.EnumerateArray().Select(value => Decode(value, cancellationToken)).ToList();
            case JsonValueKind.String: return element.GetString();
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            case JsonValueKind.Null: return null;
            case JsonValueKind.Number:
                string raw = element.GetRawText();
                if (!raw.Contains('.') && !raw.Contains('e') && !raw.Contains('E'))
                    return element.TryGetInt64(out long integer) ? (object)integer : BigInteger.Parse(raw, CultureInfo.InvariantCulture);
                double number = element.GetDouble();
                if (!double.IsFinite(number)) throw new InvalidDataException("Non-finite number.");
                return number;
            default: throw new InvalidDataException($"Unsupported JSON kind: {element.ValueKind}");
        }
    }

    private static object DecodeKey(string key)
    {
        if (!key.StartsWith('$')) return key;
        if (key.StartsWith("$s:", StringComparison.Ordinal)) return key[3..];
        if (key.StartsWith("$i:", StringComparison.Ordinal))
            return long.TryParse(key.AsSpan(3), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value)
                ? (object)value : BigInteger.Parse(key[3..], CultureInfo.InvariantCulture);
        if (key.StartsWith("$f:", StringComparison.Ordinal) &&
            double.TryParse(key.AsSpan(3), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number)) return number;
        if (key == "$b:true") return true;
        if (key == "$b:false") return false;
        if (key.StartsWith("$t:", StringComparison.Ordinal))
        {
            using var document = JsonDocument.Parse(Convert.FromBase64String(key[3..]));
            if (Decode(document.RootElement) is not List<object?> values)
                throw new InvalidDataException("Tuple dictionary key payload must be an array.");
            return new TypedJsonTuple(values);
        }
        throw new InvalidDataException($"Unknown typed dictionary key: {key}");
    }

    public static byte[] Write(object? value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new() { Indented = true, MaxDepth = 256 }))
            WriteValue(writer, value);
        return stream.ToArray();
    }

    private static void WriteValue(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null: writer.WriteNullValue(); break;
            case string text: writer.WriteStringValue(text); break;
            case bool boolean: writer.WriteBooleanValue(boolean); break;
            case long longInteger: writer.WriteNumberValue(longInteger); break;
            case int intInteger: writer.WriteNumberValue(intInteger); break;
            case BigInteger bigInteger: writer.WriteRawValue(bigInteger.ToString(CultureInfo.InvariantCulture)); break;
            case double number when double.IsFinite(number):
                string token = number.ToString("R", CultureInfo.InvariantCulture);
                writer.WriteRawValue(token.Contains('.') || token.Contains('E') || token.Contains('e') ? token : token + ".0");
                break;
            case Dictionary<object, object?> map:
                writer.WriteStartObject();
                foreach (var pair in map)
                {
                    writer.WritePropertyName(EncodeKey(pair.Key));
                    WriteValue(writer, pair.Value);
                }
                writer.WriteEndObject();
                break;
            case List<object?> list:
                if (list is TypedJsonTuple) { writer.WriteStartObject(); writer.WritePropertyName("$tuple"); }
                writer.WriteStartArray();
                foreach (object? child in list) WriteValue(writer, child);
                writer.WriteEndArray();
                if (list is TypedJsonTuple) writer.WriteEndObject();
                break;
            default: throw new InvalidDataException($"Unsupported typed JSON value: {value.GetType().Name}");
        }
    }

    public static string EncodeKey(object key) => key switch
    {
        string name => name.StartsWith('$') ? "$s:" + name : name,
        long integer => "$i:" + integer.ToString(CultureInfo.InvariantCulture),
        BigInteger integer => "$i:" + integer.ToString(CultureInfo.InvariantCulture),
        double number when double.IsFinite(number) => "$f:" + number.ToString("R", CultureInfo.InvariantCulture),
        bool boolean => "$b:" + (boolean ? "true" : "false"),
        TypedJsonTuple tuple => "$t:" + Convert.ToBase64String(CompactKey(tuple)),
        _ => throw new InvalidDataException($"Unsupported dictionary key: {key}")
    };

    private static byte[] CompactKey(TypedJsonTuple tuple)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            foreach (object? value in tuple) WriteValue(writer, value);
            writer.WriteEndArray();
        }
        return stream.ToArray();
    }

    public static string ResolveChildPath(string root, string relative)
    {
        string normalized = relative.Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(normalized) || Path.IsPathRooted(normalized) || normalized.Contains(':'))
            throw new InvalidDataException($"Expected a relative catalog path: {relative}");
        string directory = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string path = Path.GetFullPath(Path.Combine(directory, normalized));
        if (!path.StartsWith(directory, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidDataException($"Catalog path escapes its directory: {relative}");
        // A symlink/junction must not redirect a validated child outside the catalog.
        for (string? current = path; current != null && current.Length >= directory.Length; current = Path.GetDirectoryName(current))
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException($"Catalog path traverses a symbolic link: {relative}");
        return path;
    }

    public static void WriteAtomic(string path, byte[] bytes)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllBytes(temporary, bytes); File.Move(temporary, path, true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
