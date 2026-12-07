using Avalonia;
using Client.Launch;
using Client.Localization;
using Network.Client;
using Runtime.UI.Hud;
using Shared.Launch;

namespace Client
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            using Mutex mutex = new(
                false,
                LaunchChannel.ClientMutexName);

            ClientText.Initialize("en");

            bool acquired =
                LaunchChannel.TryAcquireMutex(mutex);

            LaunchReceiver? receiver = null;

            try
            {
                if (args.Length == 0)
                {
                    if (!acquired)
                    {
                        return 1;
                    }

                    try
                    {
                        NetworkClientSettings settings =
                            NetworkClientSettings.Load();

                        if (!settings.IsolatedDevelopment)
                        {
                            App.StartupError = "Launch the game using Launcher.exe.";

                            return RunApplication();
                        }
                    }
                    catch
                    {
                        App.StartupError = "Unable to read the client network configuration.";

                        return RunApplication();
                    }
                }
                else
                {
                    try
                    {
                        receiver =
                            LaunchReceiver.ReceiveAsync(
                                    args,
                                    acquired)
                                .GetAwaiter()
                                .GetResult();

                        if (receiver is null)
                        {
                            return 1;
                        }
                    }
                    catch
                    {
                        return 1;
                    }
                }

                ClientText.Initialize(
                    receiver?.Language ?? "en");
                App.Launch = receiver;

                try
                {
                    if (receiver is null)
                    {
                        HudEngine.Initialize();
                    }

                    return RunApplication();
                }
                catch
                {
                    if (receiver is not null)
                    {
                        TryReportFailure(receiver);
                    }

                    return 1;
                }
                finally
                {
                    HudEngine.Shutdown();
                }
            }
            finally
            {
                App.Launch = null;

                receiver?.Dispose();

                if (acquired)
                {
                    mutex.ReleaseMutex();
                }
            }
        }

        private static int RunApplication()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace()
                .StartWithClassicDesktopLifetime([]);
        }

        private static void TryReportFailure(
            LaunchReceiver receiver)
        {
            try
            {
                using CancellationTokenSource timeout =
                    new(TimeSpan.FromSeconds(2));

                receiver.ReportAsync(
                        LaunchStatus.Failed,
                        timeout.Token)
                    .GetAwaiter()
                    .GetResult();
            }
            catch
            {
            }
        }
    }
}
