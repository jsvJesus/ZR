namespace Runtime.UI.Widgets;

internal sealed class GameWidget(string id, bool movable, bool persistent)
{
    public string Id { get; } = id;
    public bool IsMovable { get; } = movable;
    public bool IsPersistent { get; } = persistent;
    public bool IsOpen { get; internal set; } = persistent;
    public (int X, int Y)? Position { get; internal set; }
    public (int Width, int Height) Size { get; internal set; }
    public int ZIndex { get; internal set; } = persistent ? 50 : 40;
}

internal sealed class WidgetManager
{
    private readonly Dictionary<string, GameWidget> _widgets = new();

    public GameWidget Register(string id, bool movable = true, bool persistent = false)
    {
        var widget = new GameWidget(id, movable, persistent);
        _widgets.Add(id, widget);
        return widget;
    }

    public GameWidget? Find(string id) => _widgets.GetValueOrDefault(id);

    public bool HasInteractiveWidgets =>
        _widgets.Values.Any(widget => widget.IsOpen && !widget.IsPersistent);

    public void Open(GameWidget widget)
    {
        if (widget.IsPersistent)
            return;

        widget.IsOpen = true;
        BringToFront(widget);
    }

    public void Close(GameWidget widget)
    {
        if (!widget.IsPersistent)
            widget.IsOpen = false;
    }

    public void Toggle(GameWidget widget)
    {
        if (widget.IsOpen)
            Close(widget);
        else
            Open(widget);
    }

    public void BringToFront(GameWidget widget)
    {
        if (!widget.IsOpen || widget.IsPersistent)
            return;

        var others = _widgets.Values
            .Where(other => other != widget && other.IsOpen && !other.IsPersistent)
            .OrderBy(other => other.ZIndex);

        int z = 40;
        foreach (var other in others)
            other.ZIndex = z++;

        widget.ZIndex = z;
        Version++;
    }

    public void CloseAll()
    {
        foreach (var widget in _widgets.Values)
            Close(widget);
    }

    public void UpdateLayout(string id, int x, int y, int width, int height)
    {
        if (!_widgets.TryGetValue(id, out var widget) || width <= 0 || height <= 0)
            return;

        widget.Position = (x, y);
        widget.Size = (width, height);
    }

    public int Version { get; private set; }

    public object Layout => _widgets.Values.Select(widget => new
    {
        widget.Id, widget.IsMovable, widget.ZIndex,
        X = widget.Position?.X, Y = widget.Position?.Y
    }).ToArray();
}

internal sealed record WidgetEvent(string Id, string Action, int X, int Y, int Width, int Height);
