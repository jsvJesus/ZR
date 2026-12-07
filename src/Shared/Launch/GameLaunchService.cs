using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using Shared.Launch;

namespace Launcher.Launch
{
    internal enum GameLaunchResult
    {
        Started,
        AlreadyRunning,
        Failed,
        TimedOut
    }

    internal static class GameLaunchService
    {
        public static bool IsClientRunning()
        {
            if (!Mutex.TryOpenExisting(
                    LaunchChannel.ClientMutexName,
                    out Mutex? mutex) ||
                mutex is null)
            {
                return false;
            }

            using (mutex)
            {
                bool acquired =
                    LaunchChannel.TryAcquireMutex(mutex);

                if (acquired)
                {
                    mutex.ReleaseMutex();
                }

                return !acquired;
            }
        }

        public static async Task<GameLaunchResult> StartAsync(
            string installationPath,
            LaunchRequest request,
            CancellationToken cancellationToken)
        {
            LaunchChannel.Validate(request);

            cancellationToken.ThrowIfCancellationRequested();

            if (IsClientRunning())
            {
                return GameLaunchResult.AlreadyRunning;
            }

            string executablePath = Path.Combine(
                installationPath,
                "Client.exe");

            if (!File.Exists(executablePath))
            {
                return GameLaunchResult.Failed;
            }

            Guid launchId = Guid.NewGuid();

            string pipeName =
                LaunchChannel.GetPipeName(launchId);

            using NamedPipeServerStream pipe = new(
                pipeName,
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous |
                PipeOptions.CurrentUserOnly);

            using CancellationTokenSource timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            TimeSpan remaining =
                request.ExpiresAtUtc - DateTimeOffset.UtcNow;

            if (remaining <= TimeSpan.Zero)
            {
                return GameLaunchResult.TimedOut;
            }

            timeout.CancelAfter(
                remaining < TimeSpan.FromSeconds(45)
                    ? remaining
                    : TimeSpan.FromSeconds(45));

            ProcessStartInfo startInfo = new()
            {
                FileName = executablePath,
                WorkingDirectory = installationPath,
                UseShellExecute = false
            };

            startInfo.ArgumentList.Add("--launch-pipe");
            startInfo.ArgumentList.Add(launchId.ToString("N"));

            startInfo.ArgumentList.Add("--launcher-pid");
            startInfo.ArgumentList.Add(
                Environment.ProcessId.ToString(
                    System.Globalization.CultureInfo.InvariantCulture));

            startInfo.Environment.Remove(
                "SERVER_DB_CONNECTION_STRING");

            startInfo.Environment.Remove(
                "SERVER_DB_MIGRATION_CONNECTION_STRING");

            startInfo.Environment.Remove(
                "ZONE_REBORN_DEV_KEY");

            using Process process =
                Process.Start(startInfo)
                ?? throw new InvalidOperationException(
                    "Unable to start game client.");

            bool started = false;

            try
            {
                Task connectionTask =
                    pipe.WaitForConnectionAsync(timeout.Token);

                Task exitTask =
                    process.WaitForExitAsync(timeout.Token);

                Task completed = await Task.WhenAny(
                    connectionTask,
                    exitTask);

                if (completed == exitTask &&
                    !connectionTask.IsCompletedSuccessfully)
                {
                    await exitTask;

                    return GameLaunchResult.Failed;
                }

                await connectionTask;

                if (!LaunchChannel.VerifyClientProcess(
                        pipe,
                        process.Id))
                {
                    return GameLaunchResult.Failed;
                }

                LaunchStatus readyStatus =
                    await LaunchChannel.ReadStatusAsync(
                        pipe,
                        timeout.Token);

                if (readyStatus == LaunchStatus.AlreadyRunning)
                {
                    return GameLaunchResult.AlreadyRunning;
                }

                if (readyStatus != LaunchStatus.Ready)
                {
                    return GameLaunchResult.Failed;
                }

                await LaunchChannel.WriteRequestAsync(
                    pipe,
                    request,
                    timeout.Token);

                LaunchStatus result =
                    await LaunchChannel.ReadStatusAsync(
                        pipe,
                        timeout.Token);

                if (result != LaunchStatus.Started ||
                    process.HasExited)
                {
                    return GameLaunchResult.Failed;
                }

                started = true;

                return GameLaunchResult.Started;
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                return GameLaunchResult.TimedOut;
            }
            catch (IOException)
            {
                return GameLaunchResult.Failed;
            }
            finally
            {
                timeout.Cancel();

                if (!started)
                {
                    await StopFailedClientAsync(process);
                }
            }
        }

        private static async Task StopFailedClientAsync(
            Process process)
        {
            try
            {
                if (process.HasExited)
                {
                    return;
                }

                process.Kill(entireProcessTree: true);

                using CancellationTokenSource timeout =
                    new(TimeSpan.FromSeconds(5));

                await process.WaitForExitAsync(timeout.Token);
            }
            catch (InvalidOperationException)
            {
            }
            catch (Win32Exception)
            {
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
