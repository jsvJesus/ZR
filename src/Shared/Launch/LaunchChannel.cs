using System.Buffers.Binary;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace Shared.Launch
{
    internal enum LaunchStatus : byte
    {
        Ready = 1,
        Started = 2,
        AlreadyRunning = 3,
        Failed = 4
    }

    internal sealed record LaunchRequest(
        int Version,
        string? GameTicket,
        string Host,
        int Port,
        DateTimeOffset ExpiresAtUtc,
        string Language,
        DateTimeOffset? TicketExpiresAtUtc = null)
    {
        public override string ToString()
        {
            return $"LaunchRequest: {Host}:{Port}";
        }
    }

    internal static class LaunchChannel
    {
        public const int ProtocolVersion = 3;

        public const string ClientMutexName =
            @"Local\ZoneReborn.Client";

        private const int MaxPayloadSize = 4096;

        public static string GetPipeName(Guid id)
        {
            return $"GameLaunch-{id:N}";
        }

        public static bool IsLocalHost(string? host)
        {
            return string.Equals(
                       host,
                       "127.0.0.1",
                       StringComparison.Ordinal) ||
                   string.Equals(
                       host,
                       "localhost",
                       StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryAcquireMutex(Mutex mutex)
        {
            try
            {
                return mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }

        public static void Validate(LaunchRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.Version != ProtocolVersion)
            {
                throw new InvalidDataException(
                    "Unsupported launch protocol.");
            }

            if (!IsLocalHost(request.Host) ||
                request.Port is < 1 or > 65535)
            {
                throw new InvalidDataException(
                    "Invalid game server endpoint.");
            }

            if (request.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                throw new InvalidDataException(
                    "Launch request has expired.");
            }

            if (request.Language is not ("en" or "ru"))
            {
                throw new InvalidDataException(
                    "Unsupported client language.");
            }

            if (request.GameTicket is null)
            {
                if (request.TicketExpiresAtUtc.HasValue)
                {
                    throw new InvalidDataException(
                        "Invalid offline launch request.");
                }

                return;
            }

            if (!request.TicketExpiresAtUtc.HasValue)
            {
                throw new InvalidDataException(
                    "Game ticket expiration is missing.");
            }

            string ticket = request.GameTicket;

            if (ticket.Length != 101 ||
                ticket[36] != '.' ||
                !Guid.TryParseExact(ticket[..36], "D", out Guid id) ||
                id == Guid.Empty)
            {
                throw new InvalidDataException(
                    "Invalid game ticket.");
            }

            for (int i = 37; i < ticket.Length; i++)
            {
                if (!Uri.IsHexDigit(ticket[i]))
                {
                    throw new InvalidDataException(
                        "Invalid game ticket.");
                }
            }
        }

        public static async Task WriteRequestAsync(
            PipeStream pipe,
            LaunchRequest request,
            CancellationToken cancellationToken)
        {
            Validate(request);

            byte[] payload =
                JsonSerializer.SerializeToUtf8Bytes(request);

            try
            {
                if (payload.Length > MaxPayloadSize)
                {
                    throw new InvalidDataException(
                        "Launch payload is too large.");
                }

                byte[] header = new byte[sizeof(int)];

                BinaryPrimitives.WriteInt32LittleEndian(
                    header,
                    payload.Length);

                await pipe.WriteAsync(
                    header,
                    cancellationToken);

                await pipe.WriteAsync(
                    payload,
                    cancellationToken);

                await pipe.FlushAsync(cancellationToken);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(payload);
            }
        }

        public static async Task<LaunchRequest> ReadRequestAsync(
            PipeStream pipe,
            CancellationToken cancellationToken)
        {
            byte[] header = new byte[sizeof(int)];

            await pipe.ReadExactlyAsync(
                header,
                cancellationToken);

            int length =
                BinaryPrimitives.ReadInt32LittleEndian(header);

            if (length is < 1 or > MaxPayloadSize)
            {
                throw new InvalidDataException(
                    "Invalid launch payload size.");
            }

            byte[] payload = new byte[length];

            try
            {
                await pipe.ReadExactlyAsync(
                    payload,
                    cancellationToken);

                LaunchRequest request =
                    JsonSerializer.Deserialize<LaunchRequest>(payload)
                    ?? throw new InvalidDataException(
                        "Launch payload is empty.");

                Validate(request);

                return request;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(payload);
            }
        }

        public static async Task WriteStatusAsync(
            PipeStream pipe,
            LaunchStatus status,
            CancellationToken cancellationToken)
        {
            byte[] payload = [(byte)status];

            await pipe.WriteAsync(
                payload,
                cancellationToken);

            await pipe.FlushAsync(cancellationToken);
        }

        public static async Task<LaunchStatus> ReadStatusAsync(
            PipeStream pipe,
            CancellationToken cancellationToken)
        {
            byte[] payload = new byte[1];

            await pipe.ReadExactlyAsync(
                payload,
                cancellationToken);

            LaunchStatus status = (LaunchStatus)payload[0];

            if (!Enum.IsDefined(status))
            {
                throw new InvalidDataException(
                    "Invalid launch status.");
            }

            return status;
        }

        public static bool VerifyClientProcess(
            NamedPipeServerStream pipe,
            int expectedProcessId)
        {
            return GetNamedPipeClientProcessId(
                       pipe.SafePipeHandle,
                       out uint processId) &&
                   processId == (uint)expectedProcessId;
        }

        public static bool VerifyServerProcess(
            NamedPipeClientStream pipe,
            int expectedProcessId)
        {
            return GetNamedPipeServerProcessId(
                       pipe.SafePipeHandle,
                       out uint processId) &&
                   processId == (uint)expectedProcessId;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetNamedPipeClientProcessId(
            SafePipeHandle pipe,
            out uint clientProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetNamedPipeServerProcessId(
            SafePipeHandle pipe,
            out uint serverProcessId);
    }
}
