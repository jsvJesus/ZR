using Server.Data;
using ZoneReborn.World.Items;

/*
    * В дальнейшем здесь будут подключаться менеджеры миров, персонажей, NPC, лута и игровых событий.
 */

namespace Server.Simulation;

internal sealed class SimulationState
{
    private readonly int _simulationThreadId;

    public ServerData Data { get; }
    public ItemDatabase Items => Data.Items;

    public int TickRate { get; }
    public long TickNumber { get; private set; }

    public double DeltaSeconds =>
        1.0 / TickRate;

    public double SimulatedSeconds =>
        TickNumber * DeltaSeconds;

    public SimulationState(
        ServerData data,
        int tickRate)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tickRate);

        _simulationThreadId =
            Environment.CurrentManagedThreadId;

        Data = data;
        TickRate = tickRate;
    }

    internal void Advance()
    {
        EnsureSimulationThread();

        TickNumber = checked(TickNumber + 1);
    }

    public void EnsureSimulationThread()
    {
        if (Environment.CurrentManagedThreadId != _simulationThreadId)
        {
            throw new InvalidOperationException(
                "Simulation state can only be modified " +
                "from the simulation thread.");
        }
    }
}
