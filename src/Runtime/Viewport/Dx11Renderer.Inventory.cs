using Runtime.UI.Inventory;
using Runtime.Gameplay.Loot;
using Runtime.Gameplay.Player;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.Viewport
{
    public sealed partial class Dx11Renderer
    {
        private HtmlInventoryRenderer? _inventoryUi;

        private PlayerInventory? _inventoryUiState;

        private LocalPlayerProfile? _inventoryProfile;

        private string _inventoryPlayerName = string.Empty;

        private float _inventoryMaxWeight;

        internal LootNode? LootContainer { get; set; }

        internal InventoryUsageView InventoryUsage { get; set; } =
            new(false, false, string.Empty, 0, string.Empty);

        internal Func<
            PlayerInventory,
            InventoryCommand,
            Task<InventoryCommandResult>>?
            InventoryCommandExecutor { get; set; }

        internal void SetInventorySnapshot(
            PlayerInventory? inventory,
            LocalPlayerProfile? profile,
            float maxWeight)
        {
            if (inventory is not null &&
                profile is null)
            {
                throw new InvalidOperationException(
                    "Local inventory requires a Local Play profile.");
            }

            if (profile is not null &&
                !ReferenceEquals(_inventoryProfile, profile))
            {
                _inventoryUi?.Dispose();

                _inventoryUi = null;
            }

            _inventoryUiState = inventory;

            if (profile is not null)
            {
                _inventoryProfile = profile;

                _inventoryPlayerName = profile.Name;
            }

            _inventoryMaxWeight = maxWeight;
        }

        private void RenderInventory()
        {
            if (_inventoryUiState is null ||
                _inventoryProfile is null ||
                _backBufferTarget is null ||
                InventoryCommandExecutor is null)
            {
                return;
            }

            _inventoryUi ??= new HtmlInventoryRenderer(
                _device,
                AssetPaths.FromApplication(),
                _inventoryProfile);

            _inventoryUi.Render(
                _context,
                _backBufferTarget,
                _width,
                _height,
                _inventoryUiState,
                _inventoryPlayerName,
                _inventoryMaxWeight,
                InventoryCommandExecutor,
                InventoryUsage.EquipmentOpen
                    ? _character?.Asset
                    : null,
                InventoryUsage,
                _hudSnapshot,
                LootContainer);
        }

        public void SendInventoryMouse(
            uint message,
            int x,
            int y,
            int wheelDelta,
            int buttons)
        {
            if (_inventoryUiState is null ||
                !InventoryUsage.Open)
            {
                return;
            }

            _inventoryUi?.SendMouse(
                message,
                x,
                y,
                _width,
                _height,
                wheelDelta,
                buttons);
        }

        public void RotateInventoryItem() => _inventoryUi?.RotateDraggedItem();

        public void CancelInventoryInteraction()
        {
            _inventoryUi?.CancelInteraction();
        }

        public bool TakeInventoryCloseRequest()
        {
            return _inventoryUi?.TakeCloseRequest()
                ?? false;
        }

        public void CloseInventoryWindow()
        {
            InventoryUsage = InventoryUsage with
            {
                Open = false
            };

            _inventoryUi?.CloseWindow();
        }

        public void ClearInventory()
        {
            _inventoryUiState = null;
            _inventoryProfile = null;

            _inventoryPlayerName = string.Empty;
            _inventoryMaxWeight = 0f;

            InventoryUsage = new InventoryUsageView(
                false,
                false,
                string.Empty,
                0,
                string.Empty);

            InventoryCommandExecutor = null;

            _inventoryUi?.Dispose();

            _inventoryUi = null;
        }
    }
}
