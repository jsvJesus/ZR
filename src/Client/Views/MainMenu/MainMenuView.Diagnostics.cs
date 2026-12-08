using System.Diagnostics;
using System.Text;

namespace Client.Views.MainMenu
{
    internal sealed partial class MainMenuView
    {
        private void LogAppearanceError(Exception exception)
        {
            var message = new StringBuilder();

            message.AppendLine(
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Character appearance failed");

            message.AppendLine(
                $"Appearance key: {_appearanceKey ?? "None"}");

            message.AppendLine(
                $"Asset root: {_resources.Assets.Root}");

            message.AppendLine(exception.ToString());
            message.AppendLine(new string('-', 80));

            string content = message.ToString();

            Trace.TraceError(content);

            try
            {
                string directory = Path.Combine(
                    AppContext.BaseDirectory,
                    "logs");

                Directory.CreateDirectory(directory);

                string path = Path.Combine(
                    directory,
                    "character-preview.log");

                File.AppendAllText(
                    path,
                    content,
                    Encoding.UTF8);
            }
            catch (IOException logException)
            {
                Trace.TraceError(logException.ToString());
            }
            catch (UnauthorizedAccessException logException)
            {
                Trace.TraceError(logException.ToString());
            }
        }
    }
}
