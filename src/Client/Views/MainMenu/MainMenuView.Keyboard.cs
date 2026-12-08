using Avalonia.Input;

namespace Client.Views.MainMenu;

internal sealed partial class MainMenuView
{
    private void OnKeyUp(object? sender, KeyEventArgs e) => SendKeyboardEvent(e, released: true);

    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (_disposed || !_hasFrame || string.IsNullOrEmpty(e.Text)) return;
        _browser.SendText(e.Text);
        e.Handled = true;
    }

    private void SendKeyboardEvent(KeyEventArgs e, bool released)
    {
        if (_disposed || !_hasFrame) return;
        int virtualKey = e.Key switch
        {
            Key.Back => 8, Key.Tab => 9, Key.Return => 13, Key.Space => 32,
            Key.Home => 36, Key.End => 35, Key.Left => 37, Key.Up => 38,
            Key.Right => 39, Key.Down => 40, Key.Delete => 46,
            _ => 0
        };
        if (virtualKey == 0 && (int)e.Key >= (int)Key.A && (int)e.Key <= (int)Key.Z)
            virtualKey = 65 + (int)e.Key - (int)Key.A;
        if (virtualKey == 0 && (int)e.Key >= (int)Key.D0 && (int)e.Key <= (int)Key.D9)
            virtualKey = 48 + (int)e.Key - (int)Key.D0;
        if (virtualKey == 0) return;
        _browser.SendKey(virtualKey, released,
            e.KeyModifiers.HasFlag(KeyModifiers.Control),
            e.KeyModifiers.HasFlag(KeyModifiers.Shift),
            e.KeyModifiers.HasFlag(KeyModifiers.Alt));
        if (!released && e.Key == Key.Return) _browser.SendText("\r");
        // Leave text-producing key-downs available to Avalonia's text input pipeline.
        if (released || e.Key is Key.Back or Key.Tab or Key.Delete or Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.Return)
            e.Handled = true;
    }
}
