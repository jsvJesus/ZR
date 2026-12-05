using Runtime.UI.Inventory;
using Runtime.Gameplay.Loot;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.Viewport
{
    public sealed partial class Dx11Renderer
    {
        private HtmlInventoryRenderer? _inventoryUi;

        private PlayerInventory? _inventoryUiState;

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

        public void SetInventorySnapshot(
            PlayerInventory? inventory,
            string playerName,
            float maxWeight)
        {
            _inventoryUiState = inventory;

            _inventoryPlayerName = playerName;

            _inventoryMaxWeight = maxWeight;
        }

        private void RenderInventory()
        {
            if (_inventoryUiState == null ||
                _backBufferTarget == null ||
                InventoryCommandExecutor == null)
            {
                return;
            }

            _inventoryUi ??= new HtmlInventoryRenderer(
                _device,
                AssetPaths.FromApplication());

            _inventoryUi.Render(
                _context,
                _backBufferTarget,
                _width,
                _height,
                _inventoryUiState,
                _inventoryPlayerName,
                _inventoryMaxWeight,
                InventoryCommandExecutor,
                InventoryUsage.Open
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
            if (_inventoryUiState == null ||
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
