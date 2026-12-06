using System.Diagnostics;
using Network.Client;
using Network.Data;

namespace NetworkProbe;

internal static class ReconnectProbe
{
    private const int TestTimeoutSeconds = 120;
    private const uint RequiredHeartbeatResponses = 3;

    public static int Run(
        int port,
        PublicCatalogIdentity catalog)
    {
        using ClientConnection connection = new(
            port,
            catalog);

        ConnectionState? previousState = null;

        Guid? firstSessionId = null;
        Guid? observedSessionId = null;

        uint observedHeartbeat = 0;

        Stopwatch testClock = Stopwatch.StartNew();

        Console.WriteLine();
        Console.WriteLine("========== RECONNECT TEST ==========");
        Console.WriteLine($"Server: 127.0.0.1:{port}");
        Console.WriteLine($"Timeout: {TestTimeoutSeconds} seconds");
        Console.WriteLine("====================================");

        connection.Start();

        while (testClock.Elapsed.TotalSeconds < TestTimeoutSeconds)
        {
            connection.Poll();

            if (previousState != connection.State)
            {
                previousState = connection.State;

                PrintState(connection);
            }

            if (connection.State == ConnectionState.Failed)
            {
                Console.Error.WriteLine(
                    $"Reconnect test failed: {connection.LastError}");

                return 1;
            }

            if (connection.IsConnected &&
                connection.SessionId is Guid sessionId)
            {
                if (observedSessionId != sessionId)
                {
                    observedSessionId = sessionId;
                    observedHeartbeat = 0;

                    Console.WriteLine();
                    Console.WriteLine("========== SERVER SESSION ==========");
                    Console.WriteLine($"Session: {sessionId:N}");
                    Console.WriteLine($"Generation: {connection.ConnectionGeneration}");
                    Console.WriteLine($"TickRate: {connection.ServerTickRate}");
                    Console.WriteLine("====================================");
                }

                uint confirmed =
                    connection.LastConfirmedHeartbeatSequence;

                if (confirmed > observedHeartbeat)
                {
                    observedHeartbeat = confirmed;

                    Console.WriteLine(
                        $"Heartbeat {confirmed} | " +
                        $"RTT: {connection.RoundTripTimeMilliseconds:F1} ms | " +
                        $"Ping: {connection.Ping} ms");
                }

                if (firstSessionId == null && confirmed > 0)
                {
                    firstSessionId = sessionId;

                    Console.WriteLine();
                    Console.WriteLine("Initial session confirmed.");
                    Console.WriteLine("Stop and restart Server.exe now.");
                    Console.WriteLine("Do not close NetworkProbe.");
                    Console.WriteLine();
                }

                if (firstSessionId != null &&
                    firstSessionId.Value != sessionId &&
                    confirmed >= RequiredHeartbeatResponses)
                {
                    Console.WriteLine();
                    Console.WriteLine("========== RECONNECT SUCCESS ==========");
                    Console.WriteLine($"Old session: {firstSessionId.Value:N}");
                    Console.WriteLine($"New session: {sessionId:N}");
                    Console.WriteLine($"Confirmed heartbeats: {confirmed}");
                    Console.WriteLine("=======================================");

                    return 0;
                }
            }
            else
            {
                observedSessionId = null;
                observedHeartbeat = 0;
            }

            Thread.Sleep(10);
        }

        Console.Error.WriteLine(
            "Reconnect test exceeded its time limit.");

        return 1;
    }

    private static void PrintState(
        ClientConnection connection)
    {
        switch (connection.State)
        {
            case ConnectionState.Connecting:
                Console.WriteLine("Connecting...");
                break;

            case ConnectionState.Handshaking:
                Console.WriteLine("Performing handshake...");
                break;

            case ConnectionState.Connected:
                Console.WriteLine("Handshake accepted.");
                break;

            case ConnectionState.WaitingToReconnect:
                Console.WriteLine(
                    $"Connection lost: {connection.LastError}");

                Console.WriteLine(
                    $"Reconnect attempt: {connection.ReconnectAttempt}/10");

                Console.WriteLine(
                    $"Retry in {connection.ReconnectDelayMilliseconds} ms");

                break;

            case ConnectionState.Failed:
                Console.Error.WriteLine(
                    $"Connection failed: {connection.LastError}");

                break;
        }
    }
}
