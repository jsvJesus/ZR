using Server.Simulation;

namespace Server.Commands;

internal interface IServerCommand
{
    void Execute(SimulationState state);
}
