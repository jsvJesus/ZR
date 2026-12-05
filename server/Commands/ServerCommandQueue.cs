using System.Threading.Channels;
using Server.Simulation;

/*
    * Особенности очереди: ограниченная вместимость, поддержка нескольких потоков отправителей, один потребитель и ограничение количества команд за один Tick.
    * При переполнении TryEnqueue возвращает false, что на этапе Networking позволит отправлять отказ вместо бесконтрольного накопления запросов.
    * Исключение внутри выполнения команды пока считается ошибкой серверной симуляции и останавливает сервер.
    * Продолжать работу после неизвестного частичного изменения состояния небезопасно.
*/

namespace Server.Commands;

internal sealed class ServerCommandQueue
{
    private readonly Channel<IServerCommand> _channel;

    public int Count => _channel.Reader.Count;

    public ServerCommandQueue(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            capacity);

        BoundedChannelOptions options = new(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait,
            AllowSynchronousContinuations = false
        };

        _channel =
            Channel.CreateBounded<IServerCommand>(options);
    }

    public bool TryEnqueue(IServerCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        return _channel.Writer.TryWrite(command);
    }

    public int ExecutePending(
        SimulationState state,
        int maxCommands,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            maxCommands);

        state.EnsureSimulationThread();

        int executed = 0;

        while (executed < maxCommands &&
               !cancellationToken.IsCancellationRequested &&
               _channel.Reader.TryRead(out IServerCommand? command))
        {
            command.Execute(state);

            executed++;
        }

        return executed;
    }

    public int StopAndDiscardPending()
    {
        _channel.Writer.TryComplete();

        int discarded = 0;

        while (_channel.Reader.TryRead(out _))
        {
            discarded++;
        }

        return discarded;
    }
}
