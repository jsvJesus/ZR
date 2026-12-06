using System.Diagnostics;
using System.Net;
using LiteNetLib;
using MessagePack;
using Network.Messages;
using Network.Protocol;

namespace NetworkProbe;

internal static class Program
{
    private static int Main(string[] args)
    {
        const string host = "127.0.0.1";

        int port = 27015;

        if (args.Length > 1 ||
            (args.Length == 1 &&
             (!int.TryParse(args[0], out port) ||
              port is < 1 or > 65535)))
        {
            Console.Error.WriteLine(
                "Usage: NetworkProbe [port]");

            return 1;
        }

        bool handshakeCompleted = false;
        bool connectionFailed = false;

        Stopwatch? sessionClock = null;

        NetPeer? connectedPeer = null;

        EventBasedNetListener listener = new();

        NetManager manager = new(listener)
        {
            AutoRecycle = true,
            UnsyncedEvents = false,
            IPv6Enabled = false,
            ChannelsCount = NetworkProtocol.ChannelCount,
            DisconnectTimeout =
                NetworkProtocol.ConnectionTimeoutMilliseconds,
            PingInterval =
                NetworkProtocol.PingIntervalMilliseconds
        };

        listener.PeerConnectedEvent += peer =>
        {
            connectedPeer = peer;

            Console.WriteLine(
                $"Connected to {host}:{port}");

            ClientHello message = new()
            {
                ProtocolVersion =
                    NetworkProtocol.Version
            };

            byte[] packet =
                PacketCodec.Encode(message);

            peer.Send(
                packet,
                NetworkProtocol.ReliableChannel,
                DeliveryMethod.ReliableOrdered);

            Console.WriteLine(
                "ClientHello sent");
        };

        listener.PeerDisconnectedEvent +=
            (_, disconnectInfo) =>
            {
                connectionFailed = true;

                Console.WriteLine(
                    $"Disconnected: {disconnectInfo.Reason}");
            };

        listener.NetworkErrorEvent +=
            (endpoint, socketError) =>
            {
                connectionFailed = true;

                Console.Error.WriteLine(
                    $"Network error: {endpoint}, {socketError}");
            };

        listener.NetworkReceiveEvent +=
            (_, reader, channel, deliveryMethod) =>
            {
                try
                {
                    if (handshakeCompleted ||
                        channel !=
                        NetworkProtocol.ReliableChannel ||
                        deliveryMethod !=
                        DeliveryMethod.ReliableOrdered ||
                        reader.AvailableBytes < 2 ||
                        reader.AvailableBytes >
                        NetworkProtocol.MaxPacketSize)
                    {
                        throw new InvalidDataException(
                            "Unexpected server packet.");
                    }

                    byte[] packet =
                        reader.GetRemainingBytes();

                    ServerHello response =
                        PacketCodec.DecodeServerHello(packet);

                    if (response.ProtocolVersion !=
                        NetworkProtocol.Version)
                    {
                        throw new InvalidDataException(
                            "Server protocol mismatch.");
                    }

                    if (!Guid.TryParseExact(
                            response.SessionId,
                            "N",
                            out Guid sessionId) ||
                        sessionId == Guid.Empty)
                    {
                        throw new InvalidDataException(
                            "Invalid session ID.");
                    }

                    if (response.TickRate is < 1 or > 128 ||
                        string.IsNullOrWhiteSpace(
                            response.CatalogVersion))
                    {
                        throw new InvalidDataException(
                            "Invalid server configuration.");
                    }

                    Console.WriteLine();
                    Console.WriteLine(
                        "========== SERVER SESSION ==========");

                    Console.WriteLine(
                        $"Protocol: {response.ProtocolVersion}");

                    Console.WriteLine(
                        $"Session:  {response.SessionId}");

                    Console.WriteLine(
                        $"TickRate: {response.TickRate}");

                    Console.WriteLine(
                        $"Catalog:  {response.CatalogVersion}");

                    Console.WriteLine(
                        "====================================");

                    handshakeCompleted = true;

                    sessionClock = Stopwatch.StartNew();
                }
                catch (MessagePackSerializationException exception)
                {
                    connectionFailed = true;

                    Console.Error.WriteLine(
                        exception.Message);
                }
                catch (InvalidDataException exception)
                {
                    connectionFailed = true;

                    Console.Error.WriteLine(
                        exception.Message);
                }
            };

        try
        {
            if (!manager.Start(
                    IPAddress.Loopback,
                    IPAddress.IPv6Any,
                    0))
            {
                Console.Error.WriteLine(
                    "Failed to initialize network probe.");

                return 1;
            }

            Console.WriteLine(
                $"Connecting to {host}:{port}...");

            manager.Connect(
                host,
                port,
                NetworkProtocol.ConnectionKey);

            Stopwatch connectionClock =
                Stopwatch.StartNew();

            while (!handshakeCompleted &&
                   !connectionFailed &&
                   connectionClock.ElapsedMilliseconds <
                   10000)
            {
                manager.PollEvents();

                Thread.Sleep(10);
            }

            if (!handshakeCompleted || connectionFailed)
            {
                Console.Error.WriteLine(
                    "Connection or handshake failed.");

                return 1;
            }

            Console.WriteLine(
                "Handshake completed successfully.");

            Console.WriteLine(
                "Keeping session active for 30 seconds.");

            while (!connectionFailed &&
                   sessionClock!.Elapsed.TotalSeconds < 30)
            {
                manager.PollEvents();

                Thread.Sleep(10);
            }

            if (connectionFailed)
            {
                return 1;
            }

            Console.WriteLine(
                $"Ping: {connectedPeer?.Ping ?? 0} ms");

            Console.WriteLine(
                "Network test completed successfully.");

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
        finally
        {
            manager.Stop();
        }
    }
}
