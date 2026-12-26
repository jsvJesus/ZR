using Runtime.UI.Widgets;
using ZoneReborn.World.Items.Inventory.Grid;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Collections.Concurrent;
using CefSharp;
using CefSharp.OffScreen;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Characters.Stats;
using ZoneReborn.World.Items.Weapons;
using Runtime.Gameplay.Loot;

namespace Runtime.UI.Inventory
{
    internal sealed class InventoryBrowser : IDisposable
    {
        public const int Width = 1280;
        public const int Height = 720;

        private static readonly JsonSerializerOptions JsonOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase
            };

        internal sealed record Region(int X, int Y, int Width, int Height);
        internal sealed record PreviewLayout(
            int ScreenWidth, int ScreenHeight, Region? Bounds, Region[] Visible);
        private PreviewLayout? _previewLayout;
        private readonly ConcurrentQueue<WidgetEvent> _widgetEvents = new();
        public PreviewLayout? LatestLayout => Volatile.Read(ref _previewLayout);
        public WidgetEvent? TakeWidgetEvent() =>
            _widgetEvents.TryDequeue(out var change) ? change : null;

        private readonly ChromiumWebBrowser _browser;
        private readonly InventoryTextures _textures;
        private readonly InventoryVisuals _visuals;
        private readonly Runtime.Gameplay.Player.LocalPlayerProfile _profile;
        private readonly PlayerStatsSettings _statsSettings;

        private sealed record BrowserFrame(int Width, int Height, byte[] Pixels, PreviewLayout? Layout);
        private BrowserFrame? _pendingFrame;
        private byte[]? _sparePixels;

        public void ReleaseFrame(byte[] pixels) =>
            Interlocked.Exchange(ref _sparePixels, pixels);

        public void Resize(int width, int height)
        {
            _browser.Size = new System.Drawing.Size(width, height);
        }

        private long _lastRevision = -1;
        private float _lastMaxWeight = -1;

        private int _pageVersion;
        private int _publishedPageVersion;
        private int _widgetVersion = -1;

        private InventoryUsageView? _lastUsage;
        private int _usagePageVersion = -1;
        private int _commandInputEnabled;

        private readonly ConcurrentQueue<InventoryCommand> _commands = new();
        private Task<InventoryCommandResult>? _pendingCommand;
        private int _pendingRequestId;

        private sealed record PreviewViewState( float Yaw, float Zoom);
        private PreviewViewState _previewView = new(0f, 1f);
        private int _previewPageVersion = -1;
        private bool _previewAvailable;

        private bool _disposed;

        private PlayerStatsSnapshot? _lastStats;
        private int _statsPageVersion = -1;
        private long _lastStatsPublish;

        private Guid? _publishedLootId;

        private long _publishedLootRevision = -1;

        private int _lootPageVersion = -1;

        public void PublishLoot(
            PlayerInventory inventory,
            LootNode? node)
        {
            int version = Volatile.Read(
                ref _pageVersion);

            if (_disposed ||
                version == 0 ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            Guid? id = node?.Id;

            long revision = node?.Revision ?? -1;

            if (_lootPageVersion == version &&
                _publishedLootId == id &&
                _publishedLootRevision == revision)
            {
                return;
            }

            object? snapshot = null;

            if (node != null)
            {
                snapshot = new
                {
                    Id = node.Id,
                    node.Revision,
                    node.Storage.Columns,

                    Name = node.Name,

                    Items = node.Items.Select(item =>
                    {
                        ItemDefinition definition =
                            inventory.GetDefinition(
                                item.TypeId);

                        return new
                        {
                            Id = item.InstanceId,
                            Grid = node.Storage.GetFootprint(item),
                            Position = node.Storage.GetPlacement(item.InstanceId)?.Position,

                            Name = definition.Name,
                            ItemClass = definition.Class.ToString(),
                            item.UsesRemaining,
                            InitialUses = definition.FlaskCapacity ?? definition.InitialUses,
                            definition.MaxStack,
                            Quantity = item.Quantity,

                            Icon = _textures.ItemIcon(definition),

                            Condition =
                                definition.MaxCondition is > 0 &&
                                item.Condition.HasValue
                                    ? (double?)Math.Clamp(
                                        item.Condition.Value /
                                        definition.MaxCondition.Value * 100d,
                                        0d,
                                        100d)
                                    : null
                        };
                    }).ToArray()
                };
            }

            string json = JsonSerializer.Serialize(
                snapshot,
                JsonOptions);

            _browser.ExecuteScriptAsync(
                $"window.updateLoot?.({json});");

            _publishedLootId = id;
            _publishedLootRevision = revision;
            _lootPageVersion = version;
        }

        public void PublishStats(PlayerStatsSnapshot? stats)
        {
            if (_disposed ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            int version =
                Volatile.Read(ref _pageVersion);

            if (version == 0)
            {
                return;
            }

            bool newPage =
                _statsPageVersion != version;

            if (!newPage && _lastStats == stats)
            {
                return;
            }

            long now = System.Environment.TickCount64;

            if (!newPage &&
                now - _lastStatsPublish < 100)
            {
                return;
            }

            string json =
                JsonSerializer.Serialize(
                    stats,
                    JsonOptions);

            _browser.ExecuteScriptAsync(
                $"window.updateInventoryStats?.({json});");

            _lastStats = stats;
            _statsPageVersion = version;
            _lastStatsPublish = now;
        }

        private static WeaponModuleInfoView? ReadWeaponModuleInfo(
            ItemDefinition definition)
        {
            if (definition.Class != ItemClass.Part)
            {
                return null;
            }

            WeaponModuleKind? kind =
                WeaponModuleRules.GetKind(definition);

            if (WeaponModuleRules.IsMagazine(definition))
            {
                kind = WeaponModuleKind.Magazine;
            }

            return new WeaponModuleInfoView(
                kind?.ToString(),
                definition.ReadBool("CanDetach"),
                definition.ReadNumber("RecoilMod"),
                definition.ReadNumber("SpreadMod"),
                definition.ReadInt("AmmoCapacity"),
                definition.ReadText("MagazineClass"),
                definition.ReadText("ScopeType"),
                definition.ReadBool("DisableStandardSight"));
        }

        internal InventoryBrowser(
            AssetPaths assets,
            Runtime.Gameplay.Player.LocalPlayerProfile profile)
        {
            ArgumentNullException.ThrowIfNull(assets);
            ArgumentNullException.ThrowIfNull(profile);

            _textures = new InventoryTextures(assets);
            _visuals = new InventoryVisuals(assets);
            _profile = profile;

            _statsSettings = PlayerStatsSettings.Load(
                Path.Combine(
                    assets.Root,
                    "ui",
                    "player-stats.json"));

            string path = Path.Combine(
                assets.Root,
                "ui",
                "inventory",
                "index.html");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Inventory HTML was not found.",
                    path);
            }

            _browser = new ChromiumWebBrowser(
                new Uri(Path.GetFullPath(path)).AbsoluteUri,
                automaticallyCreateBrowser: false);

            try
            {
                _browser.Size =
                    new System.Drawing.Size(
                        Width,
                        Height);

                _browser.DeviceScaleFactor = 1f;

                _browser.Paint += OnPaint;
                _browser.FrameLoadEnd += OnFrameLoadEnd;

                _browser.JavascriptMessageReceived +=
                    OnJavascriptMessage;

                _browser.CreateBrowser(
                    browserSettings: new BrowserSettings
                    {
                        BackgroundColor = 0x00000000,
                        WindowlessFrameRate = 30
                    });
            }
            catch
            {
                Dispose();

                throw;
            }
        }

        private void OnFrameLoadEnd(
            object? sender,
            FrameLoadEndEventArgs e)
        {
            if (e.Frame.IsMain)
            {
                _widgetEvents.Clear();
                Interlocked.Exchange(ref _previewLayout, null);
                Interlocked.Increment(
                    ref _pageVersion);
            }
        }

        private void OnJavascriptMessage(
            object? sender,
            JavascriptMessageReceivedEventArgs e)
        {
            if (_disposed ||
                e.Message is not string message)
            {
                return;
            }

            if (message.StartsWith("widget:", StringComparison.Ordinal) ||
                message.StartsWith("geometry:", StringComparison.Ordinal))
            {
                try
                {
                    if (message.Length > 4096)
                        return;

                    if (message.StartsWith("widget:", StringComparison.Ordinal))
                    {
                        var change = JsonSerializer.Deserialize<WidgetEvent>(message[7..], JsonOptions);
                        if (change != null && !string.IsNullOrEmpty(change.Id))
                            _widgetEvents.Enqueue(change);
                    }
                    else
                    {
                        var layout = JsonSerializer.Deserialize<PreviewLayout>(message[9..], JsonOptions);
                        if (layout?.Visible != null)
                            Interlocked.Exchange(ref _previewLayout, layout);
                    }
                }
                catch (JsonException)
                {
                    // Ignore malformed layout messages from the browser.
                }
                return;
            }

            const string previewPrefix = "preview:";

            if (message.StartsWith(
                    previewPrefix,
                    StringComparison.Ordinal))
            {
                if (message.Length > 256)
                {
                    return;
                }

                try
                {
                    PreviewViewState? view =
                        JsonSerializer.Deserialize<PreviewViewState>(
                            message[previewPrefix.Length..],
                            JsonOptions);

                    if (view != null &&
                        float.IsFinite(view.Yaw) &&
                        float.IsFinite(view.Zoom))
                    {
                        Interlocked.Exchange(
                            ref _previewView,
                            new PreviewViewState(
                                MathF.IEEERemainder(
                                    view.Yaw,
                                    MathF.Tau),

                                Math.Clamp(
                                    view.Zoom,
                                    0.75f,
                                    1.65f)));
                    }
                }
                catch (JsonException)
                {
                    // Некорректные параметры камеры игнорируются.
                }

                return;
            }

            const string prefix = "inventory:";
            if (Volatile.Read(ref _commandInputEnabled) == 0)
            {
                return;
            }

            if (message.StartsWith("visual:", StringComparison.Ordinal))
            {
                _visuals.Receive(message["visual:".Length..], JsonOptions);
                return;
            }

            if (!message.StartsWith(
                    prefix,
                    StringComparison.Ordinal) ||
                message.Length > 2048 ||
                _commands.Count >= 16)
            {
                return;
            }

            try
            {
                InventoryCommand? command =
                    JsonSerializer.Deserialize<InventoryCommand>(
                        message[prefix.Length..],
                        JsonOptions);

                if (command == null ||
                    command.RequestId <= 0 ||
                    string.IsNullOrWhiteSpace(command.Action) ||
                    (command.SourceId == Guid.Empty &&
                     command.Action != "customizeAppearance"))
                {
                    return;
                }

                _commands.Enqueue(command);
            }
            catch (JsonException)
            {
                // Некорректная команда не изменяет инвентарь.
            }
        }

        public void ProcessCommands(
            PlayerInventory inventory,
            Func<
                PlayerInventory,
                InventoryCommand,
                Task<InventoryCommandResult>> execute)
        {
            if (_disposed ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            if (_pendingCommand == null &&
                _commands.TryDequeue(
                    out InventoryCommand? command))
            {
                _pendingRequestId =
                    command.RequestId;

                try
                {
                    _pendingCommand = execute(
                        inventory,
                        command);
                }
                catch (Exception exception)
                {
                    _pendingCommand = Task.FromResult(
                        new InventoryCommandResult(
                            command.RequestId,
                            false,
                            inventory.Revision,
                            exception.Message));
                }
            }

            if (_pendingCommand is not
                { IsCompleted: true } completed)
            {
                return;
            }

            _pendingCommand = null;

            InventoryCommandResult result;

            try
            {
                result = completed
                    .GetAwaiter()
                    .GetResult();
            }
            catch (Exception exception)
            {
                result = new InventoryCommandResult(
                    _pendingRequestId,
                    false,
                    inventory.Revision,
                    exception.Message);
            }

            string json = JsonSerializer.Serialize(
                result,
                JsonOptions);

            _browser.ExecuteScriptAsync(
                $"window.inventoryCommandResult?.({json});");

            if (!result.Ok)
            {
                _lastRevision = -1;
            }
        }

        public void RotateDraggedItem()
        {
            if (!_disposed && _browser.IsBrowserInitialized && _browser.CanExecuteJavascriptInMainFrame)
                _browser.ExecuteScriptAsync("window.rotateInventoryItem?.();");
        }

        public void CancelInteraction()
        {
            if (_disposed ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            _browser.GetBrowserHost().SetFocus(false);
            _browser.ExecuteScriptAsync("window.cancelInventoryInteraction?.();");
        }

        public (float Yaw, float Zoom) GetPreviewView()
        {
            PreviewViewState view =
                Volatile.Read(
                    ref _previewView);

            return (
                view.Yaw,
                view.Zoom);
        }

        public void SetPreviewAvailable(
            bool available)
        {
            int version =
                Volatile.Read(
                    ref _pageVersion);

            if (_disposed ||
                version == 0 ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            if (_previewPageVersion == version &&
                _previewAvailable == available)
            {
                return;
            }

            _previewPageVersion = version;
            _previewAvailable = available;

            string value =
                available ? "true" : "false";

            _browser.ExecuteScriptAsync(
                $"window.setInventoryPreviewAvailable?.({value});");
        }

        public void SetCommandInputEnabled(bool enabled)
        {
            int previous = Interlocked.Exchange(ref _commandInputEnabled, enabled ? 1 : 0);
            if (!enabled && previous != 0)
            {
                while (_commands.TryDequeue(out var command))
                {
                    if (_browser.IsBrowserInitialized && _browser.CanExecuteJavascriptInMainFrame)
                    {
                        _browser.ExecuteScriptAsync(
                            $"window.inventoryCommandResult?.({{requestId:{command.RequestId},ok:false}});");
                    }
                }
                _visuals.Stop();
            }
        }

        public void PublishUsage(
            InventoryUsageView state,
            WidgetManager? widgets)
        {
            SetCommandInputEnabled(state.HasInteractiveWidgets);

            int version = Volatile.Read(ref _pageVersion);

            if (_disposed ||
                version == 0 ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            if (widgets != null && (_usagePageVersion != version || _widgetVersion != widgets.Version))
            {
                string layout = JsonSerializer.Serialize(widgets.Layout, JsonOptions);
                _browser.ExecuteScriptAsync($"window.updateWidgetLayout?.({layout});");
                _widgetVersion = widgets.Version;
            }

            if (_usagePageVersion == version &&
                _lastUsage == state)
            {
                return;
            }

            string json = JsonSerializer.Serialize(
                state,
                JsonOptions);

            _browser.ExecuteScriptAsync(
                $"window.updateInventoryUsage?.({json});");

            _usagePageVersion = version;

            _lastUsage = state;
        }

        public void Publish(
            PlayerInventory inventory,
            string playerName,
            float maxWeight)
        {
            int version =
                Volatile.Read(ref _pageVersion);

            if (_disposed ||
                version == 0 ||
                !_browser.IsBrowserInitialized ||
                !_browser.CanExecuteJavascriptInMainFrame)
            {
                return;
            }

            bool newPage =
                _publishedPageVersion != version;

            if (newPage)
            {
                string textures =
                    JsonSerializer.Serialize(
                        _textures.ReadInterface(),
                        JsonOptions);

                _browser.ExecuteScriptAsync(
                    $"window.setInventoryTextures({textures});");

                _publishedPageVersion = version;
            }

            if (Volatile.Read(ref _commandInputEnabled) != 0)
            {
                _visuals.Update(inventory, (id, inspect, image) =>
                {
                    string data = JsonSerializer.Serialize(new { id, inspect, image }, JsonOptions);
                    _browser.ExecuteScriptAsync($"window.inventoryVisual?.({data});");
                });
            }

            if (!newPage &&
                inventory.Revision == _lastRevision &&
                maxWeight == _lastMaxWeight)
            {
                return;
            }

            var backpack = inventory.Backpack
                .Select(item => ReadItem(
                    inventory,
                    item))
                .ToArray();

            var equipment = inventory.Equipment
                .ToDictionary(
                    pair => (int)pair.Key,
                    pair => ReadItem(
                        inventory,
                        pair.Value));

            var combatEquipment = inventory.CombatEquipment
                .ToDictionary(
                    pair => (int)pair.Key,
                    pair => ReadItem(
                        inventory,
                        pair.Value));

            var customization = inventory.Customization
                .ToDictionary(
                    pair => (int)pair.Key,
                    pair => ReadItem(
                        inventory,
                        pair.Value));

            var appearanceOptions = inventory
                .GetAppearanceOptions()
                .Select(skin => new
                {
                    SkinId = skin.Id,
                    skin.ModelTypeId,
                    CanToggleHood = inventory.CanToggleHood(skin.ModelTypeId),
                    HoodRaised = inventory.RaisedHoodType == skin.ModelTypeId,
                    Name = skin.Name,
                    Group = skin.Group,
                    Icon = _textures.Get(inventory.GetDefinition(skin.ModelTypeId).IconPath),
                    IsDefault = skin.IsDefault
                })
                .ToArray();

            EquipmentSlot[] moduleSlots =
            [
                EquipmentSlot.HelmetDevice,
                EquipmentSlot.HelmetVisor,
                EquipmentSlot.ArmorPlate,
                EquipmentSlot.Artifact1,
                EquipmentSlot.Artifact2,
                EquipmentSlot.Artifact3
            ];

            var moduleAvailability = moduleSlots.ToDictionary(
                slot => (int)slot,
                inventory.IsModuleSlotAvailable);

            EquipmentSlot[] modularWeaponSlots =
            [
                EquipmentSlot.PrimaryWeapon,
                EquipmentSlot.SecondaryPrimaryWeapon
            ];

            var weaponModules = modularWeaponSlots
                .Where(slot => inventory.GetEquipped(slot) != null)
                .ToDictionary(
                    slot => (int)slot,
                    slot =>
                    {
                        ItemInstance weapon = inventory.GetEquipped(slot)!;

                        var slots = Enum.GetValues<WeaponModuleKind>()
                            .Select(kind =>
                            {
                                ItemInstance? module =
                                    weapon.GetWeaponModule(kind);

                                return new
                                {
                                    Kind = (int)kind,

                                    Item = module == null
                                        ? null
                                        : ReadItem(inventory, module),

                                    CompatibleTypeIds =
                                        inventory.GetCompatibleWeaponModuleTypes(
                                            weapon,
                                            kind),

                                    CanDetach =
                                        inventory.CanDetachWeaponModule(
                                            weapon,
                                            kind)
                                };
                            })
                            .ToArray();

                        return new
                        {
                            WeaponId = weapon.InstanceId,
                            Slots = slots
                        };
                    });

            var snapshot = new
            {
                PlayerName = playerName,
                Profile = new
                {
                    _profile.Credits,
                    _profile.Silver,
                    _profile.Gold,
                    _profile.Faction,
                    _profile.Level,
                    _profile.Experience,
                    _profile.ExperienceToNextLevel,
                    _profile.Reputation,
                    Portrait = _textures.Get(
                        string.IsNullOrWhiteSpace(_profile.PortraitPath)
                            ? "soGUI/frame/minimap/avatar_icon.dds"
                            : _profile.PortraitPath),
                    FactionEmblem = _textures.Get(_profile.FactionEmblemPath)
                },
                StatsSettings = _statsSettings,
                Revision = inventory.Revision,

                Weight = inventory.TotalWeight,
                MaxWeight = maxWeight,
                BackpackWeightBonus = inventory.BackpackWeightBonus,

                UnknownWeightCount =
                    inventory.UnknownWeightCount,

                UsedSlots = inventory.UsedSlots,
                BaseSlots = inventory.BaseSlots,
                BackpackSlotBonus = inventory.BackpackSlotBonus,
                MaxSlots = inventory.MaxSlots,

                inventory.StorageId,
                inventory.Columns,
                inventory.AutoSort,
                Backpack = backpack,
                Equipment = equipment,
                CombatEquipment = combatEquipment,
                WeaponModules = weaponModules,
                ModuleAvailability = moduleAvailability,
                HelmetHasIntegratedVisor = inventory.HelmetHasIntegratedVisor,
                Customization = customization,

                SelectedSkinIds = inventory.SelectedSkinIds,
                AppearanceOptions = appearanceOptions,

                QuickSlots = inventory.QuickSlots
            };

            string json = JsonSerializer.Serialize(
                snapshot,
                JsonOptions);

            _browser.ExecuteScriptAsync(
                $"window.updateInventory({json});");

            _lastRevision = inventory.Revision;
            _lastMaxWeight = maxWeight;
        }

        private InventoryItemView ReadItem(
            PlayerInventory inventory,
            ItemInstance item)
        {
            ItemDefinition definition =
                inventory.GetDefinition(item.TypeId);

            int[] allowedSlots =
                item.Quantity == 1 &&
                definition.IsEnabled
                    ? EquipmentRules
                        .GetAllowedSlots(definition)
                        .Where(PlayerInventory.IsVisibleEquipmentSlot)
                        .Where(inventory.IsModuleSlotAvailable)
                        .Select(slot => (int)slot)
                        .ToArray()
                    : Array.Empty<int>();

            InstalledWeaponModuleView[] installedModules =
                item.WeaponModules
                    .OrderBy(pair => pair.Key)
                    .Select(pair =>
                        new InstalledWeaponModuleView(
                            pair.Key.ToString(),
                            pair.Value.TypeId,
                            inventory.GetDefinition(
                                pair.Value.TypeId).Name))
                    .ToArray();

            return new InventoryItemView(
                item.InstanceId,
                item.TypeId,
                definition.Name,
                definition.Description,
                definition.Class.ToString(),
                definition.CatalogCategoryId,
                definition.CatalogCategoryName,
                item.Quantity,
                item.GetConditionPercentForView(definition),
                item.UsesRemaining,
                definition.Weight,
                _textures.ItemIcon(definition),
                definition.MaxStack,
                definition.IsEnabled,
                allowedSlots,
                inventory.CanConsume(item),
                definition.UseTime,
                definition.WearableCategory.ToString(),
                inventory.GetWeaponStats(item),
                inventory.GetMagazineView(item),
                inventory.GetItemWeight(item),
                ReadWeaponModuleInfo(definition),
                installedModules)
            {
                Grid = inventory.GetFootprint(item),
                Position = inventory.GetPlacement(item.InstanceId)?.Position,
                CanDrop = definition.DropOnDeath && !PlayerInventory.IsAppearanceOnly(definition),
                HasModel = !string.IsNullOrWhiteSpace(definition.FloorModelPath) ||
                    !string.IsNullOrWhiteSpace(definition.ModelPath) || definition.ModelNames.Count > 0,
                CanToggleHood = inventory.CanToggleHood(item.TypeId),
                HoodRaised = inventory.RaisedHoodType == item.TypeId,
                FlaskCapacity = definition.FlaskCapacity,
                InitialUses = definition.FlaskCapacity ?? definition.InitialUses
            };
        }

        public void MouseMove(
            int x,
            int y,
            bool leave,
            CefEventFlags modifiers)
        {
            if (_disposed ||
                !_browser.IsBrowserInitialized)
            {
                return;
            }

            _browser.GetBrowserHost().SendMouseMoveEvent(
                new MouseEvent(x, y, modifiers),
                leave);
        }

        public void MouseClick(
            int x,
            int y,
            bool right,
            bool released,
            CefEventFlags modifiers)
        {
            if (_disposed ||
                !_browser.IsBrowserInitialized)
            {
                return;
            }

            var host = _browser.GetBrowserHost();

            host.SetFocus(true);

            host.SendMouseClickEvent(
                new MouseEvent(x, y, modifiers),
                right
                    ? MouseButtonType.Right
                    : MouseButtonType.Left,
                released,
                1);
        }

        public void MouseWheel(
            int x,
            int y,
            int delta,
            CefEventFlags modifiers)
        {
            if (_disposed ||
                !_browser.IsBrowserInitialized)
            {
                return;
            }

            _browser.GetBrowserHost().SendMouseWheelEvent(
                new MouseEvent(x, y, modifiers),
                0,
                delta);
        }

        private void OnPaint(
            object? sender,
            OnPaintEventArgs e)
        {
            if (_disposed ||
                e.IsPopup ||
                e.Width <= 0 ||
                e.Height <= 0)
            {
                return;
            }

            // A native-resolution frame can be several MiB. Reuse the previous
            // upload buffer only after the render thread has finished reading it.
            int length = checked(e.Width * e.Height * 4);
            var pixels = Interlocked.Exchange(ref _sparePixels, null);
            if (pixels == null || pixels.Length != length)
                pixels = new byte[length];

            Marshal.Copy(
                e.BufferHandle,
                pixels,
                0,
                pixels.Length);

            var superseded = Interlocked.Exchange(
                ref _pendingFrame,
                new BrowserFrame(e.Width, e.Height, pixels, LatestLayout));
            if (superseded != null)
                ReleaseFrame(superseded.Pixels);

            e.Handled = true;
        }

        public byte[]? TakeFrame(int width, int height, out PreviewLayout? layout)
        {
            layout = null;
            // A paint for the old viewport can arrive after CefSharp has been resized.
            var frame = Interlocked.Exchange(ref _pendingFrame, null);
            if (frame == null || frame.Width != width || frame.Height != height)
                return null;

            layout = frame.Layout;
            return frame.Pixels;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _visuals.Dispose();
            _commands.Clear();
            _widgetEvents.Clear();

            _browser.Paint -= OnPaint;
            _browser.FrameLoadEnd -= OnFrameLoadEnd;

            _browser.JavascriptMessageReceived -=
                OnJavascriptMessage;

            _browser.Dispose();
            Interlocked.Exchange(ref _sparePixels, null);

            Interlocked.Exchange(
                ref _pendingFrame,
                null);
        }

        private sealed record WeaponModuleInfoView(
            string? Kind,
            bool CanDetach,
            double? RecoilMultiplier,
            double? SpreadMultiplier,
            int? AmmoCapacity,
            string MagazineClass,
            string ScopeType,
            bool DisableStandardSight);

        private sealed record InstalledWeaponModuleView(
            string Kind,
            int TypeId,
            string Name);

        private sealed record InventoryItemView(
            Guid InstanceId,
            int TypeId,
            string Name,
            string Description,
            string ItemClass,
            int CategoryId,
            string CategoryName,
            int Quantity,
            double? Condition,
            int? UsesRemaining,
            double? UnitWeight,
            string? Icon,
            int MaxStack,
            bool IsEnabled,
            int[] AllowedSlots,
            bool CanUse,
            double? UseTime,
            string WearableCategory,
            WeaponEffectiveStats? WeaponStats,
            WeaponMagazineView? Magazine,
            double? TotalWeight,
            WeaponModuleInfoView? ModuleInfo,
            InstalledWeaponModuleView[] InstalledModules)
        {
            public required CatalogV2Grid Grid { get; init; }
            public InventoryPosition? Position { get; init; }
            public bool CanDrop { get; init; }
            public bool HasModel { get; init; }
            public int? InitialUses { get; init; }
            public int? FlaskCapacity { get; init; }
            public bool CanToggleHood { get; init; }
            public bool HoodRaised { get; init; }
        }
    }

    internal static class InventoryItemViewExtensions
    {
        public static double? GetConditionPercentForView(
            this ItemInstance item,
            ItemDefinition definition)
        {
            if (item.Condition == null ||
                definition.MaxCondition is not > 0)
            {
                return null;
            }

            return Math.Clamp(
                item.Condition.Value /
                definition.MaxCondition.Value * 100d,
                0d,
                100d);
        }
    }
}
