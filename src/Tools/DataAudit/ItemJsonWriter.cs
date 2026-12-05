using System.Globalization;
using System.Numerics;
using System.Text.Encodings.Web;
using System.Text.Json;
using ZoneReborn.World.Characters;

namespace DataAudit
{
    internal static class ItemJsonWriter
    {
        private static readonly CultureInfo Culture =
            CultureInfo.InvariantCulture;

        internal static byte[] Write(PysonNode root)
        {
            using MemoryStream stream = new();

            using (Utf8JsonWriter writer = new(
                stream,
                new JsonWriterOptions
                {
                    Indented = true,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                }))
            {
                WriteNode(writer, root);
                writer.Flush();
            }

            byte[] bytes = stream.ToArray();

            using JsonDocument document = JsonDocument.Parse(
                bytes,
                new JsonDocumentOptions
                {
                    MaxDepth = 256
                });

            ValidateNode(root, document.RootElement);

            return bytes;
        }

        private static void WriteNode(
            Utf8JsonWriter writer,
            PysonNode node)
        {
            switch (node.Kind)
            {
                case "dictionary":
                    WriteDictionary(writer, node);
                    break;

                case "list":
                    WriteSequence(writer, node);
                    break;

                case "tuple":
                    writer.WriteStartObject();
                    writer.WritePropertyName("$tuple");
                    WriteSequence(writer, node);
                    writer.WriteEndObject();
                    break;

                case "string":
                    writer.WriteStringValue(
                        node.Text ?? throw InvalidNode(node));
                    break;

                case "integer":
                    writer.WriteRawValue(ReadBigInteger(node).ToString(Culture));
                    break;

                case "float":
                    writer.WriteRawValue(
                        NormalizeFloat(node),
                        skipInputValidation: false);
                    break;

                case "boolean":
                    writer.WriteBooleanValue(ReadBoolean(node));
                    break;

                case "null":
                    writer.WriteNullValue();
                    break;

                default:
                    throw InvalidNode(node);
            }
        }

        private static void WriteDictionary(
            Utf8JsonWriter writer,
            PysonNode node)
        {
            List<PysonPair> entries =
                node.Entries ?? throw InvalidNode(node);

            HashSet<string> keys = new(
                StringComparer.Ordinal);

            writer.WriteStartObject();

            foreach (PysonPair entry in entries)
            {
                string key = EncodeKey(entry.Key);

                if (!keys.Add(key))
                {
                    throw new InvalidDataException(
                        $"Duplicate dictionary key: {key}");
                }

                writer.WritePropertyName(key);

                WriteNode(writer, entry.Value);
            }

            writer.WriteEndObject();
        }

        private static void WriteSequence(
            Utf8JsonWriter writer,
            PysonNode node)
        {
            List<PysonNode> items =
                node.Items ?? throw InvalidNode(node);

            writer.WriteStartArray();

            foreach (PysonNode item in items)
            {
                WriteNode(writer, item);
            }

            writer.WriteEndArray();
        }

        internal static string EncodeKey(PysonNode node)
        {
            return node.Kind switch
            {
                "string" => EncodeStringKey(
                    node.Text ?? throw InvalidNode(node)),

                "integer" => "$i:" +
                    ReadBigInteger(node).ToString(Culture),

                "float" => "$f:" +
                    ReadFloatKey(node),

                "boolean" => "$b:" +
                    (ReadBoolean(node) ? "true" : "false"),

                "tuple" => "$t:" + WriteTupleKey(node),

                _ => throw new InvalidDataException(
                    $"Unsupported dictionary key: {node.Kind}")
            };
        }

        private static string EncodeStringKey(string value)
        {
            return value.StartsWith('$')
                ? "$s:" + value
                : value;
        }

        internal static long ReadInteger(PysonNode node)
        {
            BigInteger value = ReadBigInteger(node);
            if (value < long.MinValue || value > long.MaxValue)
            {
                throw new InvalidDataException(
                    $"Unsupported integer: {node.Literal}");
            }

            return (long)value;
        }

        private static BigInteger ReadBigInteger(PysonNode node)
        {
            if (node.Kind != "integer" || node.Literal == null)
                throw InvalidNode(node);
            string token = node.Literal.TrimEnd('l', 'L');
            bool negative = token.StartsWith('-');
            string unsigned = token.TrimStart('+', '-');
            int numberBase = unsigned.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? 16 :
                unsigned.StartsWith("0b", StringComparison.OrdinalIgnoreCase) ? 2 :
                unsigned.StartsWith("0o", StringComparison.OrdinalIgnoreCase) ? 8 : 10;
            if (numberBase == 10)
                return BigInteger.Parse(token, NumberStyles.AllowLeadingSign, Culture);
            BigInteger value = BigInteger.Zero;
            foreach (char digit in unsigned[2..])
            {
                int part = digit is >= '0' and <= '9' ? digit - '0' : char.ToLowerInvariant(digit) - 'a' + 10;
                if (part < 0 || part >= numberBase) throw InvalidNode(node);
                value = value * numberBase + part;
            }
            return negative ? -value : value;
        }

        private static string WriteTupleKey(PysonNode node)
        {
            using MemoryStream stream = new();
            using (Utf8JsonWriter writer = new(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                WriteSequence(writer, node);
                writer.Flush();
            }
            return Convert.ToBase64String(stream.ToArray());
        }

        private static string ReadFloatKey(PysonNode node)
        {
            string token = NormalizeFloat(node);

            double value = double.Parse(
                token,
                NumberStyles.Float,
                Culture);

            return value == 0
                ? "0"
                : value.ToString("R", Culture);
        }

        private static string NormalizeFloat(PysonNode node)
        {
            string token =
                node.Literal ?? throw InvalidNode(node);

            if (!double.TryParse(
                    token,
                    NumberStyles.Float,
                    Culture,
                    out double value) ||
                !double.IsFinite(value))
            {
                throw new InvalidDataException(
                    $"Unsupported float: {token}");
            }

            if (token.StartsWith('+'))
            {
                token = token[1..];
            }

            bool negative = token.StartsWith('-');

            if (negative)
            {
                token = token[1..];
            }

            int exponentIndex = token.IndexOfAny(
                ['e', 'E']);

            string exponent = exponentIndex >= 0
                ? token[exponentIndex..]
                : "";

            string mantissa = exponentIndex >= 0
                ? token[..exponentIndex]
                : token;

            int dot = mantissa.IndexOf('.');

            string whole = dot >= 0
                ? mantissa[..dot]
                : mantissa;

            string fraction = dot >= 0
                ? mantissa[(dot + 1)..]
                : "";

            whole = whole.TrimStart('0');

            if (whole.Length == 0)
            {
                whole = "0";
            }

            if (fraction.Length == 0)
            {
                fraction = "0";
            }

            return (negative ? "-" : "") +
                   whole + "." + fraction + exponent;
        }

        private static bool ReadBoolean(PysonNode node)
        {
            return node.Literal switch
            {
                "True" => true,
                "False" => false,
                _ => throw InvalidNode(node)
            };
        }

        private static void ValidateNode(
            PysonNode source,
            JsonElement target)
        {
            switch (source.Kind)
            {
                case "dictionary":
                    ValidateDictionary(source, target);
                    return;

                case "list":
                    ValidateSequence(source, target);
                    return;

                case "tuple":
                    if (target.ValueKind != JsonValueKind.Object ||
                        target.EnumerateObject().Count() != 1 ||
                        !target.TryGetProperty(
                            "$tuple",
                            out JsonElement tuple))
                    {
                        throw InvalidNode(source);
                    }

                    ValidateSequence(source, tuple);
                    return;

                case "string":
                    if (target.ValueKind != JsonValueKind.String ||
                        target.GetString() != source.Text)
                    {
                        throw InvalidNode(source);
                    }

                    return;

                case "integer":
                    if (target.ValueKind != JsonValueKind.Number ||
                        !BigInteger.TryParse(target.GetRawText(), NumberStyles.AllowLeadingSign, Culture, out BigInteger integer) ||
                        integer != ReadBigInteger(source))
                    {
                        throw InvalidNode(source);
                    }

                    return;

                case "float":
                    if (target.ValueKind != JsonValueKind.Number ||
                        target.GetRawText() != NormalizeFloat(source))
                    {
                        throw InvalidNode(source);
                    }

                    return;

                case "boolean":
                    JsonValueKind expected = ReadBoolean(source)
                        ? JsonValueKind.True
                        : JsonValueKind.False;

                    if (target.ValueKind != expected)
                    {
                        throw InvalidNode(source);
                    }

                    return;

                case "null":
                    if (target.ValueKind != JsonValueKind.Null)
                    {
                        throw InvalidNode(source);
                    }

                    return;

                default:
                    throw InvalidNode(source);
            }
        }

        private static void ValidateDictionary(
            PysonNode source,
            JsonElement target)
        {
            List<PysonPair> entries =
                source.Entries ?? throw InvalidNode(source);

            if (target.ValueKind != JsonValueKind.Object ||
                target.EnumerateObject().Count() != entries.Count)
            {
                throw InvalidNode(source);
            }

            foreach (PysonPair entry in entries)
            {
                string key = EncodeKey(entry.Key);

                if (!target.TryGetProperty(
                        key,
                        out JsonElement value))
                {
                    throw new InvalidDataException(
                        $"Missing dictionary key: {key}");
                }

                ValidateNode(entry.Value, value);
            }
        }

        private static void ValidateSequence(
            PysonNode source,
            JsonElement target)
        {
            List<PysonNode> items =
                source.Items ?? throw InvalidNode(source);

            if (target.ValueKind != JsonValueKind.Array ||
                target.GetArrayLength() != items.Count)
            {
                throw InvalidNode(source);
            }

            for (int i = 0; i < items.Count; i++)
            {
                ValidateNode(items[i], target[i]);
            }
        }

        private static InvalidDataException InvalidNode(
            PysonNode node)
        {
            return new InvalidDataException(
                $"Invalid JSON conversion: {node.Kind}, " +
                $"literal: {node.Literal}");
        }
    }
}
