using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Client.Configuration;
using Runtime.UI.Networking;

namespace Client;

// Network Play owns the client lifetime. LocalGameSession is editor tooling only.
public sealed class GameHost : NetworkSessionWindow
{
    public GameHost()
    {
        Opened += (_, _) =>
        {
            try
            {
                ClientSettings settings = ClientSettings.Load();
                Width = settings.WindowWidth;
                Height = settings.WindowHeight;
            }
            catch (Exception exception)
            {
                Title = "ZoneReborn · Ошибка конфигурации";
                var close = new Button { Content = "Закрыть" };
                close.Click += (_, _) => Close();
                Content = new StackPanel
                {
                    Margin = new Thickness(40), Spacing = 20,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = exception.Message, Foreground = Brushes.IndianRed, TextWrapping = TextWrapping.Wrap },
                        close
                    }
                };
            }
        };
    }
}
