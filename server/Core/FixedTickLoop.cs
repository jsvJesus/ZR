using System.Diagnostics;
using Serilog;
using Server.Commands;
using Server.Configuration;
using Server.Diagnostics;
using Server.Simulation;

/*
    * Используем Stopwatch, а не DateTime.Now, чтобы изменение системных часов не влияло на серверную симуляцию.
    * При кратковременной перегрузке сервер может выполнить до четырёх накопившихся обновлений.
    * При более серьёзной перегрузке он отбрасывает просроченные временные интервалы и фиксирует это в статистике, не увеличивая DeltaSeconds игровых обновлений.
 */

namespace Server.Core;

internal sealed class FixedTickLoop
{
    private readonly SimulationSettings _settings;
    private readonly SimulationState _state;
    private readonly ServerCommandQueue _commands;
    private readonly TickStatistics _statistics;

    public FixedTickLoop(
        SimulationSettings settings,
        SimulationState state,
        ServerCommandQueue commands)
    {
        _settings = settings;
        _state = state;
        _commands = commands;

        _statistics = new TickStatistics(
            settings.TickRate,
            settings.StatisticsIntervalSeconds);
    }

    public void Run(CancellationToken cancellationToken)
    {
        _state.EnsureSimulationThread();

        double tickDuration =
            1.0 / _settings.TickRate;

        Stopwatch clock = Stopwatch.StartNew();

        double nextTick = tickDuration;

        Log.Information(
            "Simulation started at {TickRate} Hz",
            _settings.TickRate);

        Log.Information(
            "Tick time budget: {Budget:F3} ms",
            tickDuration * 1000.0);

        while (!cancellationToken.IsCancellationRequested)
        {
            double now = clock.Elapsed.TotalSeconds;

            if (now < nextTick)
            {
                WaitUntilNextTick(
                    nextTick - now,
                    cancellationToken);

                continue;
            }

            int catchUpTicks = 0;

            while (now >= nextTick &&
                   catchUpTicks < _settings.MaxCatchUpTicks &&
                   !cancellationToken.IsCancellationRequested)
            {
                long startedAt =
                    Stopwatch.GetTimestamp();

                int executedCommands =
                    ExecuteTick(cancellationToken);

                double durationMilliseconds =
                    Stopwatch.GetElapsedTime(startedAt)
                        .TotalMilliseconds;

                _statistics.RecordTick(
                    durationMilliseconds,
                    executedCommands);

                nextTick += tickDuration;
                catchUpTicks++;

                now = clock.Elapsed.TotalSeconds;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (now >= nextTick)
            {
                long skippedSlots = checked(
                    (long)Math.Floor(
                        (now - nextTick) / tickDuration) + 1);

                _statistics.RecordSkippedSlots(skippedSlots);

                nextTick += skippedSlots * tickDuration;
            }

            _statistics.ReportIfDue(
                now,
                _state.TickNumber,
                _commands.Count);
        }

        clock.Stop();

        Log.Information(
            "Simulation stopped at tick {TickNumber}. " +
            "Simulated time: {SimulatedSeconds:F2} seconds. " +
            "Uptime: {Uptime:F2} seconds",
            _state.TickNumber,
            _state.SimulatedSeconds,
            clock.Elapsed.TotalSeconds);
    }

    private int ExecuteTick(
        CancellationToken cancellationToken)
    {
        _state.Advance();

        return _commands.ExecutePending(
            _state,
            _settings.MaxCommandsPerTick,
            cancellationToken);
    }

    private static void WaitUntilNextTick(
        double remainingSeconds,
        CancellationToken cancellationToken)
    {
        int milliseconds = Math.Max(
            1,
            (int)Math.Ceiling(
                remainingSeconds * 1000.0));

        cancellationToken.WaitHandle.WaitOne(
            milliseconds);
    }
}
