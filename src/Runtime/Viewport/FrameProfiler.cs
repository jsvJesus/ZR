using System.Diagnostics;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Device = SharpDX.Direct3D11.Device;
using Query = SharpDX.Direct3D11.Query;

namespace Runtime.Viewport;

internal sealed class FrameProfiler : IDisposable
{
    private static readonly string[] Passes =
        ["Setup", "Shadows", "Sky", "World", "Trees", "Grass", "Actors/FX", "Post", "UI"];

    private readonly Adapter3? _adapter;
    private readonly Frame[] _frames = new Frame[6];
    private int _next;
    private long _lastFrame;
    private readonly List<double> _frameTimes = [];
    private double _frameTime;
    private string _gpu = "GPU —";

    internal string? Report { get; private set; }

    internal FrameProfiler(Device device, DeviceContext context)
    {
        try
        {
            using var dxgi = device.QueryInterface<SharpDX.DXGI.Device>();
            using var adapter = dxgi.Adapter;
            _adapter = adapter.QueryInterfaceOrNull<Adapter3>();
            for (int i = 0; i < _frames.Length; i++)
            {
                _frames[i] = new Frame(device, context);
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal Frame? Begin(int width, int height)
    {
        long now = Stopwatch.GetTimestamp();
        if (_lastFrame != 0)
        {
            double elapsed = Stopwatch.GetElapsedTime(_lastFrame, now).TotalMilliseconds;
            _frameTime += elapsed;
            _frameTimes.Add(elapsed);
        }
        _lastFrame = now;

        var frame = _frames[_next];
        if (frame.Pending)
        {
            if (!frame.TryRead(out string report)) return null;
            _gpu = report;
        }

        if (_frameTime >= 500 && _frameTimes.Count > 0)
        {
            string memory = "VRAM —";
            if (_adapter != null)
            {
                try
                {
                    var info = _adapter.QueryVideoMemoryInfo(0, MemorySegmentGroup.Local);
                    memory = $"VRAM {info.CurrentUsage / 1048576}/{info.Budget / 1048576} MiB";
                }
                catch (SharpDX.SharpDXException)
                {
                    // DXGI memory reporting is optional on older drivers.
                }
            }
            _frameTimes.Sort();
            int count = _frameTimes.Count;
            double p95 = _frameTimes[(int)Math.Ceiling(count * 0.95) - 1];
            Report = $"{width}×{height} | {1000 * count / _frameTime:F1} FPS " +
                $"{_frameTime / count:F1} ms | P95 {p95:F1} ms | {memory} | {_gpu}";
            _frameTime = 0;
            _frameTimes.Clear();
        }

        _next = (_next + 1) % _frames.Length;
        frame.Start();
        return frame;
    }

    public void Dispose()
    {
        foreach (var frame in _frames) frame?.Release();
        _adapter?.Dispose();
    }

    internal sealed class Frame : IDisposable
    {
        private readonly DeviceContext _context;
        private readonly Query _disjoint;
        private readonly Query[] _timestamps = new Query[Passes.Length + 1];
        private readonly long[] _cpu = new long[Passes.Length + 1];
        private int _index;
        private int _draws;
        private long _triangles;
        private int _shadowDraws;
        private long _shadowTriangles;
        private int _objects;
        internal bool Pending { get; private set; }

        [ThreadStatic]
        private static Frame? _active;

        internal Frame(Device device, DeviceContext context)
        {
            _context = context;
            _disjoint = new Query(device, new QueryDescription { Type = QueryType.TimestampDisjoint });
            try
            {
                for (int i = 0; i < _timestamps.Length; i++)
                {
                    _timestamps[i] = new Query(device, new QueryDescription { Type = QueryType.Timestamp });
                }
            }
            catch
            {
                Release();
                throw;
            }
        }

        internal static void Count(int triangles, int instances = 1)
        {
            if (_active is { } frame)
            {
                frame._draws++;
                frame._triangles += (long)triangles * instances;
            }
        }

        internal static void Objects(int count)
        {
            if (_active != null) _active._objects += count;
        }

        internal void Start()
        {
            _index = 0;
            _draws = 0;
            _triangles = 0;
            _objects = 0;
            _context.Begin(_disjoint);
            _active = this;
            Mark();
        }

        internal void Mark()
        {
            // Setup ends at marker 1, the shadow pass ends at marker 2.
            if (_index == 1)
            {
                _shadowDraws = _draws;
                _shadowTriangles = _triangles;
            }
            else if (_index == 2)
            {
                _shadowDraws = _draws - _shadowDraws;
                _shadowTriangles = _triangles - _shadowTriangles;
            }
            _cpu[_index] = Stopwatch.GetTimestamp();
            _context.End(_timestamps[_index++]);
        }

        public void Dispose()
        {
            if (_active != this) return;
            _active = null;
            _context.End(_disjoint);
            Pending = _index == _timestamps.Length;
        }

        internal bool TryRead(out string result)
        {
            result = "GPU —";
            const AsynchronousFlags flags = AsynchronousFlags.DoNotFlush;
            if (!_context.GetData(_disjoint, flags, out QueryDataTimestampDisjoint timing))
            {
                return false;
            }

            if (timing.Disjoint || timing.Frequency == 0)
            {
                Pending = false;
                return true;
            }

            Span<long> stamps = stackalloc long[_timestamps.Length];
            for (int i = 0; i < stamps.Length; i++)
            {
                if (!_context.GetData(_timestamps[i], flags, out long stamp)) return false;
                stamps[i] = stamp;
            }

            Pending = false;
            double scale = 1000.0 / timing.Frequency;
            double cpu = Stopwatch.GetElapsedTime(_cpu[0], _cpu[^1]).TotalMilliseconds;
            double gpu = (stamps[^1] - stamps[0]) * scale;
            var text = new System.Text.StringBuilder(
                $"CPU/GPU {cpu:F1}/{gpu:F1} ms | {_draws} draws | {_triangles:N0} tris | {_objects} obj");
            for (int i = 0; i < Passes.Length; i++)
            {
                cpu = Stopwatch.GetElapsedTime(_cpu[i], _cpu[i + 1]).TotalMilliseconds;
                gpu = (stamps[i + 1] - stamps[i]) * scale;
                text.Append($" | {Passes[i]} {cpu:F1}/{gpu:F1}");
                if (i == 1)
                {
                    text.Append($" ({_shadowDraws} draws, {_shadowTriangles:N0} tris)");
                }
            }
            result = text.ToString();
            return true;
        }

        internal void Release()
        {
            foreach (var query in _timestamps) query?.Dispose();
            _disjoint.Dispose();
        }
    }
}
