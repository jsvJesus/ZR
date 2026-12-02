using Runtime.UI.Inventory;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.Viewport
{
    public sealed partial class Dx11Renderer
    {
        private HtmlInventoryRenderer? _inventoryUi;

        private PlayerInventory? _inventoryUiState;

        private string _inventoryPlayerName =
            string.Empty;

        private float _inventoryMaxWeight;

        internal Func< PlayerInventory, InventoryCommand, Task<InventoryCommandResult>>? InventoryCommandExecutor { get; set; }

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

            _inventoryUi ??=
                new HtmlInventoryRenderer(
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
                _character?.Asset);
        }

        public void SendInventoryMouse(
            uint message,
            int x,
            int y,
            int wheelDelta,
            int buttons)
        {
            if (_inventoryUiState == null)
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

        public void ClearInventory()
        {
            _inventoryUiState = null;

            _inventoryUi?.Dispose();

            _inventoryUi = null;
        }
    }
}
