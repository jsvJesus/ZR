using System.Text;

namespace ZoneReborn.World.Characters.Export;

/// <summary>FBX 2012 binary records (32-bit offsets, uncompressed typed arrays).</summary>
internal sealed class Fbx7200Writer : IDisposable
{
    public DateTime CreationTime { get; } = DateTime.UtcNow;
    // SDK 2012 stores the first timestamp-signing pass in FileId and all three in the footer.
    public byte[] FileId => TimestampSignature(passes: 1);
    private readonly BinaryWriter _writer;
    private readonly CancellationToken _token;
    private readonly Stack<(long Start, int Properties, uint PropertyBytes, long PropertiesEnd)> _nodes = new();
    private static readonly byte[] NullRecord = new byte[13];
    private bool _finished;

    public Fbx7200Writer(Stream stream, CancellationToken token)
    {
        _writer = new(stream, new UTF8Encoding(false, true), leaveOpen: true);
        _token = token;
        _writer.Write("Kaydara FBX Binary  \0\x1a\0"u8);
        _writer.Write(7200);
    }

    public void Node(string name, params object[] properties)
    {
        Begin(name, properties);
        End();
    }

    public void Begin(string name, params object[] properties)
    {
        _token.ThrowIfCancellationRequested();
        var bytes = Encoding.UTF8.GetBytes(name);
        if (bytes.Length > byte.MaxValue) throw new InvalidDataException("Слишком длинное имя FBX-записи.");
        long start = _writer.BaseStream.Position;
        _writer.Write(NullRecord);
        _writer.Write(bytes);
        foreach (var property in properties) WriteProperty(property);
        uint propertyBytes = checked((uint)(_writer.BaseStream.Position - start - 13 - bytes.Length));
        // The name length is part of the record header, not a property.
        long position = _writer.BaseStream.Position;
        _writer.BaseStream.Position = start + 12;
        _writer.Write((byte)bytes.Length);
        _writer.BaseStream.Position = position;
        _nodes.Push((start, properties.Length, propertyBytes, position));
    }

    public void End()
    {
        var node = _nodes.Pop();
        if (node.Properties == 0 || _writer.BaseStream.Position > node.PropertiesEnd) _writer.Write(NullRecord);
        uint end = checked((uint)_writer.BaseStream.Position);
        _writer.BaseStream.Position = node.Start;
        _writer.Write(end);
        _writer.Write(checked((uint)node.Properties));
        _writer.Write(node.PropertyBytes);
        _writer.BaseStream.Position = end;
    }

    private void WriteProperty(object value)
    {
        switch (value)
        {
            case int number: _writer.Write((byte)'I'); _writer.Write(number); break;
            case long number: _writer.Write((byte)'L'); _writer.Write(number); break;
            case double number:
                if (!double.IsFinite(number)) throw new InvalidDataException("Неконечное число в FBX.");
                _writer.Write((byte)'D'); _writer.Write(number); break;
            case bool flag: _writer.Write((byte)'C'); _writer.Write(flag); break;
            case char character:
                if (character > byte.MaxValue) throw new ArgumentException("FBX-символ должен занимать один байт.");
                _writer.Write((byte)'C'); _writer.Write((byte)character); break;
            case string text:
                var bytes = Encoding.UTF8.GetBytes(text);
                _writer.Write((byte)'S'); _writer.Write(bytes.Length); _writer.Write(bytes); break;
            case byte[] raw:
                _writer.Write((byte)'R'); _writer.Write(raw.Length); _writer.Write(raw); break;
            case int[] array:
                ArrayHeader('i', array.Length, sizeof(int));
                for (int i = 0; i < array.Length; i++) { Check(i); _writer.Write(array[i]); }
                break;
            case double[] array:
                ArrayHeader('d', array.Length, sizeof(double));
                for (int i = 0; i < array.Length; i++)
                {
                    Check(i);
                    if (!double.IsFinite(array[i])) throw new InvalidDataException("Неконечное число в FBX-массиве.");
                    _writer.Write(array[i]);
                }
                break;
            default: throw new ArgumentException("Неподдерживаемый тип FBX-свойства.", nameof(value));
        }
    }

    private void ArrayHeader(char type, int length, int stride)
    {
        _writer.Write((byte)type);
        _writer.Write(length);
        _writer.Write(0); // Encoding 0: uncompressed.
        _writer.Write(checked(length * stride));
    }

    private void Check(int index) { if ((index & 4095) == 0) _token.ThrowIfCancellationRequested(); }

    public void Finish()
    {
        if (_nodes.Count != 0) throw new InvalidOperationException("Незакрытая FBX-запись.");
        if (_finished) throw new InvalidOperationException("FBX уже завершён.");
        _writer.Write(NullRecord);
        _writer.Write(TimestampSignature(passes: 3));
        // FBX 7200 SDK layout: align after the signature, then a zero word and version.
        int padding = 16 - (int)(_writer.BaseStream.Position % 16);
        _writer.Write(new byte[padding]);
        _writer.Write(0);
        _writer.Write(7200);
        _writer.Write(new byte[120]);
        _writer.Write(Convert.FromHexString("F85A8C6ADEF5D97EECE90CE3758F290B"));
        _writer.Flush();
        _finished = true;
    }

    private byte[] TimestampSignature(int passes)
    {
        // FBX's 16-byte timestamp signature uses SSMMHHDDffYYYYmm and chained XOR.
        var date = CreationTime;
        int[] fields = [date.Second, date.Month, date.Hour, date.Day, date.Millisecond / 10,
            date.Year / 100, date.Year % 100, date.Minute];
        var digits = new byte[16];
        for (int i = 0; i < fields.Length; i++)
        {
            digits[i * 2] = (byte)('0' + fields[i] / 10);
            digits[i * 2 + 1] = (byte)('0' + fields[i] % 10);
        }
        var signature = Convert.FromHexString("58ABA9F06CA2D83F4D4749A3B4B2E73D");
        var key = Convert.FromHexString("E24F7B5FCDE4C86DDBD8FBD74058C678");
        for (int pass = 0; pass < passes; pass++)
        {
            byte previous = 64;
            for (int i = 0; i < signature.Length; i++)
            {
                signature[i] ^= (byte)(previous ^ (pass == 1 ? key[i] : digits[i]));
                previous = signature[i];
            }
        }
        return signature;
    }

    public void Dispose() => _writer.Dispose();
}
