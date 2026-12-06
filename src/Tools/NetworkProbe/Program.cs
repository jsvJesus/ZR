using System.Diagnostics;
using System.Net;
using System.Text;
using LiteNetLib;
using MessagePack;
using Network.Data;
using Network.Messages;
using Network.Protocol;

namespace NetworkProbe;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return 1;
        }
    }

    private static int Run(string[] args)
    {
        const string host = "127.0.0.1";

        int port = 27015;

        bool portSpecified = false;
        bool badCatalog = false;
        bool badProtocol = false;
        bool noHeartbeat = false;
        bool reconnect = false;

        foreach (string argument in args)
        {
            switch (argument)
            {
                case "--bad-catalog":
                    badCatalog = true;
                    break;

                case "--bad-protocol":
                    badProtocol = true;
                    break;

                case "--no-heartbeat":
                    noHeartbeat = true;
                    break;

                case "--reconnect":
                    reconnect = true;
                    break;

                default:
                    if (portSpecified ||
                        !int.TryParse(argument, out port) ||
                        port is < 1 or > 65535)
                    {
                        Console.Error.WriteLine(
                            "Usage: NetworkProbe [port] " +
                            "[--bad-catalog] [--bad-protocol] " +
                            "[--no-heartbeat] [--reconnect]");

                        return 1;
                    }

                    portSpecified = true;

                    break;
            }
        }

        string publicDataRoot = Path.Combine(
            AppContext.BaseDirectory,
            "public-data");

        PublicCatalogIdentity catalog =
            PublicCatalogIdentity.Read(publicDataRoot);

        Console.WriteLine(
            $"Catalog: {catalog.CatalogVersion}");

        Console.WriteLine(
            $"Public manifest: {catalog.ManifestSha256}");

        if (reconnect)
        {
            if (badCatalog || badProtocol || noHeartbeat)
            {
                Console.Error.WriteLine(
                    "--reconnect cannot be combined with negative test options.");

                return 1;
            }

            return ReconnectProbe.Run(
                port,
                catalog);
        }

        bool handshakeCompleted = false;
        bool connectionFailed = false;

        uint sequence = 0;

        uint? pendingSequence = null;

        long heartbeatSentTimestamp = 0;

        double nextHeartbeatMilliseconds = 0;

        Stopwatch sessionClock = new();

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

            string manifestHash =
                catalog.ManifestSha256;

            if (badCatalog)
            {
                manifestHash =
                    (manifestHash[0] == '0' ? "1" : "0") +
                    manifestHash[1..];
            }

            ClientHello message = new()
            {
                ProtocolVersion = badProtocol
                    ? NetworkProtocol.Version + 1
                    : NetworkProtocol.Version,

                CatalogVersion =
                    catalog.CatalogVersion,

                PublicManifestSha256 =
                    manifestHash
            };

            peer.Send(
                PacketCodec.Encode(message),
                NetworkProtocol.ReliableChannel,
                DeliveryMethod.ReliableOrdered);

            Console.WriteLine(
                "ClientHello sent");
        };

        listener.PeerDisconnectedEvent +=
            (_, disconnectInfo) =>
            {
                connectionFailed = true;

                string reason =
                    disconnectInfo.Reason.ToString();

                if (disconnectInfo.Reason ==
                    DisconnectReason.RemoteConnectionClose &&
                    disconnectInfo.AdditionalData is
                    {
                        AvailableBytes: > 0 and <= 512
                    } additionalData)
                {
                    reason = Encoding.UTF8.GetString(
                        additionalData.GetRemainingBytes());
                }

                Console.WriteLine(
                    $"Disconnected: {reason}");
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
                    if (channel !=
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

                    PacketType packetType =
                        PacketCodec.GetPacketType(packet);

                    switch (packetType)
                    {
                        case PacketType.ServerHello:
                        {
                            if (handshakeCompleted)
                            {
                                throw new InvalidDataException(
                                    "Duplicate ServerHello.");
                            }

                            ServerHello response =
                                PacketCodec.DecodeServerHello(packet);

                            ValidateServerHello(
                                response,
                                catalog);

                            handshakeCompleted = true;

                            sessionClock.Start();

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

                            Console.WriteLine(
                                "Handshake completed successfully.");

                            break;
                        }

                        case PacketType.HeartbeatResponse:
                        {
                            HeartbeatResponse response =
                                PacketCodec.DecodeHeartbeatResponse(packet);

                            if (!handshakeCompleted ||
                                pendingSequence == null ||
                                response.Sequence != pendingSequence.Value)
                            {
                                throw new InvalidDataException(
                                    "Unexpected heartbeat response.");
                            }

                            double rtt =
                                Stopwatch.GetElapsedTime(
                                    heartbeatSentTimestamp)
                                    .TotalMilliseconds;

                            pendingSequence = null;

                            Console.WriteLine(
                                $"Heartbeat {response.Sequence} | " +
                                $"RTT: {rtt:F1} ms | " +
                                $"Transport ping: {connectedPeer?.Ping ?? 0} ms");

                            break;
                        }

                        default:
                            throw new InvalidDataException(
                                $"Unexpected packet: {packetType}");
                    }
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
                throw new InvalidOperationException(
                    "Failed to initialize network probe.");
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
                   NetworkProtocol.ConnectionTimeoutMilliseconds)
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
                "Keeping session active for 30 seconds.");

            while (!connectionFailed &&
                   sessionClock.Elapsed.TotalSeconds < 30)
            {
                manager.PollEvents();

                if (connectionFailed)
                {
                    break;
                }

                if (!noHeartbeat)
                {
                    if (pendingSequence != null &&
                        Stopwatch.GetElapsedTime(
                            heartbeatSentTimestamp).TotalMilliseconds >=
                        NetworkProtocol.HeartbeatTimeoutMilliseconds)
                    {
                        Console.Error.WriteLine(
                            "Server heartbeat timeout.");

                        return 1;
                    }

                    if (pendingSequence == null &&
                        sessionClock.Elapsed.TotalMilliseconds >=
                        nextHeartbeatMilliseconds)
                    {
                        sequence++;

                        HeartbeatRequest request = new()
                        {
                            Sequence = sequence
                        };

                        pendingSequence = sequence;

                        heartbeatSentTimestamp =
                            Stopwatch.GetTimestamp();

                        connectedPeer!.Send(
                            PacketCodec.Encode(request),
                            NetworkProtocol.ReliableChannel,
                            DeliveryMethod.ReliableOrdered);

                        nextHeartbeatMilliseconds =
                            sessionClock.Elapsed.TotalMilliseconds +
                            NetworkProtocol.HeartbeatIntervalMilliseconds;
                    }
                }

                Thread.Sleep(10);
            }

            if (connectionFailed)
            {
                return 1;
            }

            if (noHeartbeat)
            {
                Console.Error.WriteLine(
                    "Expected heartbeat timeout did not occur.");

                return 1;
            }

            if (pendingSequence != null)
            {
                Stopwatch finalResponseClock =
                    Stopwatch.StartNew();

                while (pendingSequence != null &&
                       !connectionFailed &&
                       finalResponseClock.ElapsedMilliseconds <
                       NetworkProtocol.HeartbeatTimeoutMilliseconds)
                {
                    manager.PollEvents();

                    Thread.Sleep(10);
                }

                if (pendingSequence != null ||
                    connectionFailed)
                {
                    Console.Error.WriteLine(
                        "Final heartbeat was not confirmed.");

                    return 1;
                }
            }

            Console.WriteLine(
                "Network test completed successfully.");

            return 0;
        }
        finally
        {
            manager.Stop();
        }
    }

    private static void ValidateServerHello(
        ServerHello response,
        PublicCatalogIdentity catalog)
    {
        if (response.ProtocolVersion != NetworkProtocol.Version)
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

        if (response.TickRate is < 1 or > 128)
        {
            throw new InvalidDataException(
                "Invalid server tick rate.");
        }

        if (!string.Equals(
                response.CatalogVersion,
                catalog.CatalogVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Server catalog version mismatch.");
        }

        if (!string.Equals(
                response.PublicManifestSha256,
                catalog.ManifestSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Server public catalog checksum mismatch.");
        }
    }
}
