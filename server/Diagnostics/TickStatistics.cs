using Serilog;

namespace Server.Diagnostics;

internal sealed class TickStatistics
{
    private readonly int _targetTickRate;
    private readonly double _budgetMilliseconds;
    private readonly double _intervalSeconds;

    private long _ticks;
    private long _commands;
    private long _overruns;
    private long _skippedSlots;

    private double _totalMilliseconds;
    private double _maximumMilliseconds;
    private double _windowStart;

    public TickStatistics(
        int tickRate,
        int intervalSeconds)
    {
        _targetTickRate = tickRate;
        _budgetMilliseconds = 1000.0 / tickRate;
        _intervalSeconds = intervalSeconds;
    }

    public void RecordTick(
        double durationMilliseconds,
        int executedCommands)
    {
        _ticks++;
        _commands += executedCommands;
        _totalMilliseconds += durationMilliseconds;

        _maximumMilliseconds = Math.Max(
            _maximumMilliseconds,
            durationMilliseconds);

        if (durationMilliseconds > _budgetMilliseconds)
        {
            _overruns++;
        }
    }

    public void RecordSkippedSlots(long count)
    {
        _skippedSlots += count;
    }

    public void ReportIfDue(
        double elapsedSeconds,
        long tickNumber,
        int queuedCommands)
    {
        double windowSeconds =
            elapsedSeconds - _windowStart;

        if (windowSeconds < _intervalSeconds)
        {
            return;
        }

        double ticksPerSecond =
            _ticks / windowSeconds;

        double averageMilliseconds = _ticks > 0
            ? _totalMilliseconds / _ticks
            : 0.0;

        double loadPercent =
            averageMilliseconds /
            _budgetMilliseconds * 100.0;

        bool overloaded =
            _overruns > 0 ||
            _skippedSlots > 0;

        string message =
            "Tick {TickNumber} | " +
            "TPS {ActualTps:F2}/{TargetTps} | " +
            "Avg {AverageMs:F3} ms | " +
            "Max {MaximumMs:F3} ms | " +
            "Load {Load:F1}% | " +
            "Commands {Commands} | " +
            "Queue {Queue} | " +
            "Overruns {Overruns} | " +
            "Skipped slots {SkippedSlots}";

        if (overloaded)
        {
            Log.Warning(
                message,
                tickNumber,
                ticksPerSecond,
                _targetTickRate,
                averageMilliseconds,
                _maximumMilliseconds,
                loadPercent,
                _commands,
                queuedCommands,
                _overruns,
                _skippedSlots);
        }
        else
        {
            Log.Information(
                message,
                tickNumber,
                ticksPerSecond,
                _targetTickRate,
                averageMilliseconds,
                _maximumMilliseconds,
                loadPercent,
                _commands,
                queuedCommands,
                _overruns,
                _skippedSlots);
        }

        Reset(elapsedSeconds);
    }

    private void Reset(double elapsedSeconds)
    {
        _windowStart = elapsedSeconds;

        _ticks = 0;
        _commands = 0;
        _overruns = 0;
        _skippedSlots = 0;
        _totalMilliseconds = 0.0;
        _maximumMilliseconds = 0.0;
    }
}
