using System.Diagnostics;

namespace Network.Protocol;

public sealed class PacketRateLimiter
{
    private readonly double _perSecond;
    private readonly double _capacity;
    private double _available;
    private long _timestamp = Stopwatch.GetTimestamp();

    public PacketRateLimiter(double perSecond, int capacity)
    {
        if (!double.IsFinite(perSecond) || perSecond <= 0 || capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(perSecond));
        _perSecond = perSecond;
        _capacity = capacity;
        _available = capacity;
    }

    public bool TryAccept()
    {
        long now = Stopwatch.GetTimestamp();
        _available = Math.Min(_capacity, _available + Stopwatch.GetElapsedTime(_timestamp, now).TotalSeconds * _perSecond);
        _timestamp = now;
        if (_available < 1) return false;
        _available--;
        return true;
    }
}
