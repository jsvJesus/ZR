using System.Globalization;
using System.IO.Pipes;
using Shared.Launch;

namespace Client.Launch
{
    internal sealed class LaunchReceiver : IDisposable
    {
        private NamedPipeClientStream? _pipe;

        private LaunchRequest? _request;
        public string Language { get; }

        private LaunchReceiver(
            NamedPipeClientStream pipe,
            LaunchRequest request)
        {
            _pipe = pipe;
            _request = request;

            Language = request.Language;
        }

        public static async Task<LaunchReceiver?> ReceiveAsync(
            string[] args,
            bool clientMutexAcquired)
        {
            if (args.Length != 4 ||
                args[0] != "--launch-pipe" ||
                args[2] != "--launcher-pid" ||
                !Guid.TryParseExact(
                    args[1],
                    "N",
                    out Guid launchId) ||
                launchId == Guid.Empty ||
                !int.TryParse(
                    args[3],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out int launcherProcessId) ||
                launcherProcessId <= 0)
            {
                throw new InvalidDataException(
                    "Invalid launcher arguments.");
            }

            string pipeName =
                LaunchChannel.GetPipeName(launchId);

            NamedPipeClientStream pipe = new(
                ".",
                pipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous |
                PipeOptions.CurrentUserOnly);

            bool transferred = false;

            using CancellationTokenSource timeout =
                new(TimeSpan.FromSeconds(15));

            try
            {
                await pipe.ConnectAsync(timeout.Token);

                if (!LaunchChannel.VerifyServerProcess(
                        pipe,
                        launcherProcessId))
                {
                    throw new InvalidDataException(
                        "Invalid launcher process.");
                }

                if (!clientMutexAcquired)
                {
                    await LaunchChannel.WriteStatusAsync(
                        pipe,
                        LaunchStatus.AlreadyRunning,
                        timeout.Token);

                    return null;
                }

                await LaunchChannel.WriteStatusAsync(
                    pipe,
                    LaunchStatus.Ready,
                    timeout.Token);

                LaunchRequest request =
                    await LaunchChannel.ReadRequestAsync(
                        pipe,
                        timeout.Token);

                LaunchReceiver receiver = new(
                    pipe,
                    request);

                transferred = true;

                return receiver;
            }
            finally
            {
                if (!transferred)
                {
                    pipe.Dispose();
                }
            }
        }

        public LaunchRequest TakeRequest()
        {
            return Interlocked.Exchange(
                       ref _request,
                       null)
                   ?? throw new InvalidOperationException(
                       "Launch request has already been consumed.");
        }

        public async Task ReportAsync(
            LaunchStatus status,
            CancellationToken cancellationToken)
        {
            NamedPipeClientStream? pipe =
                Interlocked.Exchange(ref _pipe, null);

            if (pipe is null)
            {
                return;
            }

            using (pipe)
            {
                await LaunchChannel.WriteStatusAsync(
                    pipe,
                    status,
                    cancellationToken);
            }
        }

        public void Dispose()
        {
            Interlocked.Exchange(
                ref _request,
                null);

            Interlocked.Exchange(
                ref _pipe,
                null)?.Dispose();
        }
    }
}
