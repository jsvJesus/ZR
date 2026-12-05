using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ZoneReborn.World.Characters
{
    internal sealed record PysonNode(
        string Kind,
        string? Literal = null,
        string? Text = null,
        List<PysonNode>? Items = null,
        List<PysonPair>? Entries = null);

    internal sealed record PysonPair(
        PysonNode Key,
        PysonNode Value);

    internal sealed class PysonLiteralReader
    {
        private const int MaximumLength = 32 * 1024 * 1024;
        private const int MaximumDepth = 64;
        private const int MaximumValues = 2_000_000;

        private static readonly Regex NumberPattern = new(
            @"\G[+-]?(?:0[xX][0-9a-fA-F]+[lL]?|0[bB][01]+[lL]?|0[oO][0-7]+[lL]?|(?:[0-9]+\.[0-9]*|\.[0-9]+)(?:[eE][+-]?[0-9]+)?|[0-9]+[eE][+-]?[0-9]+|[0-9]+[lL]?)",
            RegexOptions.CultureInvariant);

        private static readonly Regex ResourcePathPattern = new(
            """\G(?<quote>["'])(?<path>soGUI[\\/][^"'\r\n]*?\.dds)\k<quote>""",
            RegexOptions.CultureInvariant |
            RegexOptions.IgnoreCase);

        private readonly string _text;
        private readonly string _source;
        private readonly bool _migration;
        private readonly CancellationToken _cancellationToken;

        private int _position;
        private int _valueCount;

        private PysonLiteralReader(
            string text,
            string source,
            bool migration,
            CancellationToken cancellationToken)
        {
            _text = text;
            _source = source;
            _migration = migration;
            _cancellationToken = cancellationToken;
        }

        internal static object? Read(
            string path,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    $"Не найден каталог PYSON: {path}",
                    path);
            }

            if (new FileInfo(path).Length > MaximumLength)
            {
                throw new InvalidDataException(
                    $"Слишком большой каталог PYSON: {path}");
            }

            var reader = new PysonLiteralReader(
                File.ReadAllText(path, Encoding.UTF8),
                path,
                false,
                cancellationToken);

            return reader.ReadRoot();
        }

        internal static PysonNode ReadMigration(
            string text,
            string source,
            CancellationToken cancellationToken = default)
        {
            if (text.Length > MaximumLength)
            {
                throw new InvalidDataException(
                    $"Слишком большой PYSON: {source}");
            }

            var reader = new PysonLiteralReader(
                text,
                source,
                true,
                cancellationToken);

            return (PysonNode)reader.ReadRoot()!;
        }

        private object? ReadRoot()
        {
            object? result = Value(0);

            Space();

            if (_position != _text.Length)
            {
                throw Error("Лишние данные после литерала");
            }

            return result;
        }

        private object? Value(int depth)
        {
            if ((++_valueCount & 255) == 0)
            {
                _cancellationToken.ThrowIfCancellationRequested();
            }

            if (depth > MaximumDepth ||
                _valueCount > MaximumValues)
            {
                throw Error("Превышен предел сложности PYSON");
            }

            Space();

            if (_position >= _text.Length)
            {
                throw Error("Неожиданный конец литерала");
            }

            char c = _text[_position];

            if (c == '{')
            {
                return Dictionary(depth + 1);
            }

            if (c == '[' || c == '(')
            {
                return Sequence(
                    depth + 1,
                    c == '[' ? ']' : ')');
            }

            if (TryString(out object? value))
            {
                return value;
            }

            if (c == '-' ||
                c == '+' ||
                c == '.' ||
                char.IsAsciiDigit(c))
            {
                return Number();
            }

            int start = _position;

            while (_position < _text.Length &&
                   (char.IsAsciiLetterOrDigit(_text[_position]) ||
                    _text[_position] == '_'))
            {
                _position++;
            }

            string token = _text[start.._position];

            if (_migration)
            {
                return token switch
                {
                    "True" => new PysonNode("boolean", token),
                    "False" => new PysonNode("boolean", token),
                    "None" => new PysonNode("null", token),
                    _ => throw Error($"Недопустимый литерал: {token}")
                };
            }

            return token switch
            {
                "True" => true,
                "False" => false,
                "None" => null,
                _ => throw Error($"Недопустимый литерал: {token}")
            };
        }

        private object Dictionary(int depth)
        {
            _position++;

            if (_migration)
            {
                List<PysonPair> entries = new();

                while (!Take('}'))
                {
                    var key = (PysonNode)Value(depth)!;

                    Require(':');

                    var value = (PysonNode)Value(depth)!;

                    entries.Add(new PysonPair(key, value));

                    FinishEntry('}', true);
                }

                return new PysonNode(
                    "dictionary",
                    Entries: entries);
            }

            var result = new Dictionary<object, object?>();

            while (!Take('}'))
            {
                object? key = Value(depth);

                if (key is not (string or long or double or bool))
                {
                    throw Error("Недопустимый ключ словаря");
                }

                Require(':');

                if (!result.TryAdd(key, Value(depth)))
                {
                    throw Error($"Повторный ключ словаря: {key}");
                }

                Take(',');
            }

            return result;
        }

        private object Sequence(int depth, char close)
        {
            _position++;

            if (_migration)
            {
                List<PysonNode> items = new();

                while (!Take(close))
                {
                    items.Add((PysonNode)Value(depth)!);

                    FinishEntry(close, false);
                }

                return new PysonNode(
                    close == ')' ? "tuple" : "list",
                    Items: items);
            }

            var result = new List<object?>();

            while (!Take(close))
            {
                result.Add(Value(depth));
                Take(',');
            }

            return result;
        }

        private void FinishEntry(
            char close,
            bool allowMissingComma)
        {
            int previousPosition = _position;

            Space();

            if (_position >= _text.Length)
            {
                throw Error("Незавершённая структура");
            }

            if (_text[_position] == close)
            {
                return;
            }

            if (_text[_position] == ',')
            {
                _position++;
                return;
            }

            if (allowMissingComma &&
                previousPosition != _position)
            {
                return;
            }

            throw Error("Ожидался разделитель элементов");
        }

        private bool TryString(out object? value)
        {
            value = null;

            int start = _position;
            int quotePosition = start;

            while (quotePosition < _text.Length &&
                   quotePosition - start < 2 &&
                   IsStringPrefix(_text[quotePosition]))
            {
                quotePosition++;
            }

            if (quotePosition >= _text.Length ||
                _text[quotePosition] is not ('"' or '\''))
            {
                return false;
            }

            string prefix = _text[start..quotePosition]
                .ToLowerInvariant();

            if (prefix is not (
                "" or "u" or "r" or "b" or
                "ur" or "ru" or "br" or "rb"))
            {
                throw Error("Недопустимый префикс строки");
            }

            _position = quotePosition;

            char quote = _text[_position];

            bool raw = prefix.Contains('r');

            bool triple =
                _position + 2 < _text.Length &&
                _text[_position + 1] == quote &&
                _text[_position + 2] == quote;

            string text;

            Match resourcePath = _migration && !triple && !raw
                ? ResourcePathPattern.Match(_text, _position)
                : Match.Empty;

            if (resourcePath.Success &&
                resourcePath.Index == _position)
            {
                text = resourcePath.Groups["path"].Value
                    .Replace(@"\\", @"\");

                _position += resourcePath.Length;
            }
            else
            {
                text = ReadString(
                    quote,
                    raw,
                    triple);
            }

            value = _migration
                ? new PysonNode(
                    "string",
                    Literal: _text[start.._position],
                    Text: text)
                : text;

            return true;
        }

        private static bool IsStringPrefix(char c)
        {
            return c is 'u' or 'U' or
                        'r' or 'R' or
                        'b' or 'B';
        }

        private string ReadString(
            char quote,
            bool raw,
            bool triple)
        {
            _position += triple ? 3 : 1;

            var result = new StringBuilder();

            while (_position < _text.Length)
            {
                char c = _text[_position++];

                if (c == quote)
                {
                    if (!triple)
                    {
                        return result.ToString();
                    }

                    if (_position + 1 < _text.Length &&
                        _text[_position] == quote &&
                        _text[_position + 1] == quote)
                    {
                        _position += 2;
                        return result.ToString();
                    }
                }

                // Some archived SO exports contain physical newlines inside
                // quoted values. Preserve these only in offline migration.
                if (!_migration && !triple && c is ('\r' or '\n'))
                {
                    throw Error("Перенос строки внутри литерала");
                }

                if (c != '\\')
                {
                    result.Append(c);
                    continue;
                }

                if (_position >= _text.Length)
                {
                    throw Error("Незавершённая escape-последовательность");
                }

                c = _text[_position++];

                if (raw)
                {
                    result.Append('\\').Append(c);
                    continue;
                }

                switch (c)
                {
                    case '\\':
                        result.Append('\\');
                        break;

                    case '"':
                        result.Append('"');
                        break;

                    case '\'':
                        result.Append('\'');
                        break;

                    case 'n':
                        result.Append('\n');
                        break;

                    case 'r':
                        result.Append('\r');
                        break;

                    case 't':
                        result.Append('\t');
                        break;

                    case 'a':
                        result.Append('\a');
                        break;

                    case 'b':
                        result.Append('\b');
                        break;

                    case 'f':
                        result.Append('\f');
                        break;

                    case 'v':
                        result.Append('\v');
                        break;

                    case 'x':
                        result.Append((char)Hex(2));
                        break;

                    case 'u':
                        result.Append((char)Hex(4));
                        break;

                    case 'U':
                        uint code = Hex(8);

                        if (code > 0x10ffff ||
                            code is >= 0xd800 and <= 0xdfff)
                        {
                            throw Error("Недопустимый Unicode-код");
                        }

                        result.Append(
                            char.ConvertFromUtf32((int)code));

                        break;

                    case '\n' when _migration:
                        break;

                    case '\r' when _migration:
                        if (_position < _text.Length &&
                            _text[_position] == '\n')
                        {
                            _position++;
                        }

                        break;

                    default:
                        if (_migration && c is >= '0' and <= '7')
                        {
                            result.Append(
                                ReadOctalEscape(c));
                        }
                        else
                        {
                            result.Append('\\').Append(c);
                        }

                        break;
                }
            }

            throw Error("Незавершённая строка");
        }

        private char ReadOctalEscape(char first)
        {
            int value = first - '0';

            for (int i = 0; i < 2; i++)
            {
                if (_position >= _text.Length ||
                    _text[_position] is < '0' or > '7')
                {
                    break;
                }

                value = value * 8 +
                    (_text[_position++] - '0');
            }

            return (char)value;
        }

        private uint Hex(int count)
        {
            if (_position + count > _text.Length ||
                !uint.TryParse(
                    _text.AsSpan(_position, count),
                    NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture,
                    out uint value))
            {
                throw Error("Недопустимая escape-последовательность");
            }

            _position += count;

            return value;
        }

        private object Number()
        {
            Match match = NumberPattern.Match(
                _text,
                _position);

            if (!match.Success ||
                match.Index != _position)
            {
                throw Error("Недопустимое число");
            }

            string token = match.Value;

            _position += match.Length;

            if (_migration)
            {
                if (_position < _text.Length &&
                    (char.IsAsciiLetterOrDigit(_text[_position]) ||
                     _text[_position] is '_' or '.'))
                {
                    throw Error("Недопустимое продолжение числа");
                }

                string unsignedToken =
                    token.TrimStart('+', '-');

                bool basedInteger =
                    unsignedToken.StartsWith(
                        "0x", StringComparison.OrdinalIgnoreCase) ||
                    unsignedToken.StartsWith(
                        "0b", StringComparison.OrdinalIgnoreCase) ||
                    unsignedToken.StartsWith(
                        "0o", StringComparison.OrdinalIgnoreCase);

                bool floating =
                    !basedInteger &&
                    (token.Contains('.') ||
                     token.Contains('e') ||
                     token.Contains('E'));

                return new PysonNode(
                    floating ? "float" : "integer",
                    Literal: token);
            }

            if (long.TryParse(
                    token,
                    NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture,
                    out long integer))
            {
                return integer;
            }

            if ((token.Contains('.') ||
                 token.Contains('e') ||
                 token.Contains('E')) &&
                double.TryParse(
                    token,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double number) &&
                double.IsFinite(number))
            {
                return number;
            }

            throw Error("Недопустимое число");
        }

        private bool Take(char c)
        {
            Space();

            if (_position >= _text.Length ||
                _text[_position] != c)
            {
                return false;
            }

            _position++;

            return true;
        }

        private void Require(char c)
        {
            if (!Take(c))
            {
                throw Error($"Ожидался символ '{c}'");
            }
        }

        private void Space()
        {
            _cancellationToken.ThrowIfCancellationRequested();

            while (_position < _text.Length)
            {
                char c = _text[_position];

                if (char.IsWhiteSpace(c) || c == '\ufeff')
                {
                    _position++;
                    continue;
                }

                if (c == '#')
                {
                    while (_position < _text.Length &&
                           _text[_position] is not ('\r' or '\n'))
                    {
                        _position++;
                    }

                    continue;
                }

                break;
            }
        }

        private InvalidDataException Error(string message)
        {
            int line = 1;
            int column = 1;

            for (int i = 0; i < _position; i++)
            {
                if (_text[i] == '\n')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }
            }

            return new InvalidDataException(
                $"{_source}:{line}:{column}: {message}.");
        }
    }
}
