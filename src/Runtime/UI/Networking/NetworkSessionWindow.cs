using Avalonia.Controls;

namespace Runtime.UI.Networking;

public class NetworkSessionWindow : Window
{
    public NetworkSessionWindow()
    {
        Title = "ZoneReborn · Network Play · изолированная сессия";
        Width = 1000;
        Height = 700;
        MinWidth = 700;
        MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var session = new NetworkSessionPanel();
        Content = session;
        Closed += (_, _) => session.Dispose();
    }
}
