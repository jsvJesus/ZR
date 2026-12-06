using System.Reflection;

namespace Launcher.Verification
{
    internal static class InstallationInfo
    {
        public static Task<string?> ReadVersionAsync(
            string installationPath,
            CancellationToken cancellationToken)
        {
            return Task.Run<string?>(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                string executablePath = Path.Combine(
                    installationPath,
                    "Client.exe");

                if (!File.Exists(executablePath))
                {
                    return null;
                }

                string assemblyPath = Path.Combine(
                    installationPath,
                    "dll",
                    "Client.dll");

                if (!File.Exists(assemblyPath))
                {
                    assemblyPath = Path.Combine(
                        installationPath,
                        "Client.dll");
                }

                if (!File.Exists(assemblyPath))
                {
                    return null;
                }

                try
                {
                    Version? version =
                        AssemblyName.GetAssemblyName(
                            assemblyPath).Version;

                    cancellationToken.ThrowIfCancellationRequested();

                    return version?.ToString();
                }
                catch (IOException)
                {
                    return null;
                }
                catch (BadImageFormatException)
                {
                    return null;
                }
                catch (UnauthorizedAccessException)
                {
                    return null;
                }
            }, cancellationToken);
        }
    }
}
