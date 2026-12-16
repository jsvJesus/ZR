using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Runtime.UI.Items;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.UI.Inventory;

// The browser supplies only an owned instance ID and camera coordinates. All
// models, attachments and texture paths come from the active catalog snapshot.
internal sealed class InventoryVisuals(AssetPaths assets) : IDisposable
{
    private sealed record Request(Guid Id, long Revision, bool Inspect, float Yaw, float Pitch, float Zoom);
    private sealed record Result(Guid Id, long Revision, bool Inspect, string? Image, string? Key);

    private readonly ConcurrentQueue<Request> _icons = new();
    private Request? _inspection;
    private Result? _ready;
    private CancellationTokenSource? _stop;
    private Task? _job;
    private Request? _active;
    private ItemDatabase? _catalog;
    private long _nextIcon;
    private readonly Dictionary<string, string?> _cache = new();
    private readonly LinkedList<string> _recent = new();

    public void Receive(string message, JsonSerializerOptions options)
    {
        if (message.Length > 512) return;
        try
        {
            var request = JsonSerializer.Deserialize<Request>(message, options);
            if (request == null) return;
            if (request.Inspect)
            {
                if (float.IsFinite(request.Yaw) && float.IsFinite(request.Pitch) && float.IsFinite(request.Zoom))
                    Volatile.Write(ref _inspection, request.Id == Guid.Empty ? null : request);
            }
            else if (_icons.Count < 32)
                _icons.Enqueue(request);
        }
        catch (JsonException) { }
    }

    public void Stop()
    {
        Volatile.Write(ref _inspection, null);
        _icons.Clear();
        _stop?.Cancel();
        Interlocked.Exchange(ref _ready, null);
    }

    public void Update(PlayerInventory inventory, Action<Guid, bool, string?> publish)
    {
        if (_catalog != inventory.Database)
        {
            if (_catalog != null) Stop();
            _catalog = inventory.Database;
            _recent.Clear();
            _cache.Clear();
        }

        var inspect = Volatile.Read(ref _inspection);
        if (inspect?.Revision != inventory.Revision) inspect = null;
        if (_active != null && (_active.Revision != inventory.Revision ||
            (_active.Inspect ? _active.Id != inspect?.Id : inspect != null)))
            _stop?.Cancel();

        if (Interlocked.Exchange(ref _ready, null) is { } result &&
            result.Revision == inventory.Revision && (!result.Inspect || result.Id == inspect?.Id))
        {
            if (result.Key is { } cacheKey)
            {
                _cache[cacheKey] = result.Image;
                _recent.Remove(cacheKey);
                _recent.AddFirst(cacheKey);
                if (_recent.Count > 32)
                {
                    _cache.Remove(_recent.Last!.Value);
                    _recent.RemoveLast();
                }
            }
            else if (result.Image == null)
                Volatile.Write(ref _inspection, null);
            publish(result.Id, result.Inspect, result.Image);
        }

        if (_job is { IsCompleted: false } || Volatile.Read(ref _ready) != null) return;
        if (inspect != null && Volatile.Read(ref _inspection) == null) inspect = null;
        _stop?.Dispose();
        _stop = null;
        _job = null;
        _active = null;

        var request = inspect;
        if (request == null && (System.Environment.TickCount64 < _nextIcon || !_icons.TryDequeue(out request)))
            return;
        if (request.Revision != inventory.Revision || inventory.Find(request.Id) is not { } item)
            return;

        var database = inventory.Database;
        var definition = database.Get(item.TypeId);
        string? key = null;
        if (!request.Inspect)
        {
            if (item.WeaponModules.Count == 0) return;
            // Resolution and camera are fixed for thumbnails. The cache lifetime is
            // one catalog/browser session. Condition, ammo and instance IDs do not
            // affect the visible assembly.
            key = item.TypeId + "/" + string.Join(",", item.WeaponModules.OrderBy(p => p.Key)
                .Select(p => $"{(int)p.Key}:{p.Value.TypeId}"));
            if (_cache.TryGetValue(key, out var hit))
            {
                _recent.Remove(key);
                _recent.AddFirst(key);
                if (hit != null) publish(item.InstanceId, false, hit);
                return;
            }
            _nextIcon = System.Environment.TickCount64 + 250;
        }

        _active = request;
        _stop = new CancellationTokenSource();
        var token = _stop.Token;
        _job = Task.Run(() =>
        {
            try
            {
                var path = definition.ResolveWorldModel(assets);
                int width = request.Inspect ? 560 : 256;
                int height = request.Inspect ? 350 : 128;
                ItemIconRenderer.RenderViews(assets, path, width, height, token,
                    Views(request, token), frame =>
                    {
                        string png = InventoryTextures.EncodePng(frame.Pixels, frame.Width, frame.Height);
                        token.ThrowIfCancellationRequested();
                        Interlocked.Exchange(ref _ready, new Result(request.Id, request.Revision, request.Inspect, png, key));
                    }, database, item);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception ex)
            {
                Trace.TraceWarning($"Inventory preview {item.TypeId}: {ex.Message}");
                if (!token.IsCancellationRequested)
                    Interlocked.Exchange(ref _ready, new Result(request.Id, request.Revision, request.Inspect, null, key));
            }
        });
    }

    private IEnumerable<ItemIconSettings> Views(Request request, CancellationToken token)
    {
        if (!request.Inspect)
        {
            yield return ItemIconSettings.Default;
            yield break;
        }

        Request? last = null;
        while (!token.IsCancellationRequested &&
               Volatile.Read(ref _inspection) is { } view &&
               view.Id == request.Id && view.Revision == request.Revision)
        {
            if (last != view)
            {
                last = view;
                yield return new ItemIconSettings(Math.Clamp(view.Pitch, -90, 90),
                    Math.Clamp(view.Yaw, -180, 180), Scale: Math.Clamp(view.Zoom, 0.5f, 2f));
            }
            token.WaitHandle.WaitOne(50);
        }
    }

    public void Dispose()
    {
        Stop();
        if (_stop is { } stop && _job is { } job)
            _ = job.ContinueWith(_ => stop.Dispose(), TaskScheduler.Default);
    }
}
