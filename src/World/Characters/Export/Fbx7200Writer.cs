using System.Text;

namespace ZoneReborn.World.Characters.Export;

/// <summary>FBX 2012 binary records (32-bit offsets, uncompressed typed arrays).</summary>
internal sealed class Fbx7200Writer : IDisposable
{
    private readonly BinaryWriter _writer;
    private readonly CancellationToken _token;
    private readonly Stack<(long Start, int Properties, uint PropertyBytes, long PropertiesEnd)> _nodes = [];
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
        if (_writer.BaseStream.Position > node.PropertiesEnd) _writer.Write(NullRecord);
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
            case string text:
                var bytes = Encoding.UTF8.GetBytes(text);
                _writer.Write((byte)'S'); _writer.Write(bytes.Length); _writer.Write(bytes); break;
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
        // Standard FBX binary footer; the first marker is the SDK's opaque file ID.
        _writer.Write(Convert.FromHexString("FABCAB00D9C1DD6DB875FD861FFE2F7B"));
        int padding = 16 - (int)(_writer.BaseStream.Position % 16);
        _writer.Write(new byte[padding]);
        _writer.Write(0);
        _writer.Write(7200);
        _writer.Write(new byte[120]);
        _writer.Write(Convert.FromHexString("F85A8C6ADEF5D97EECE90CE3758F290B"));
        _writer.Flush();
        _finished = true;
    }

    public void Dispose() => _writer.Dispose();
}
