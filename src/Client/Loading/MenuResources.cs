using Client.Localization;
using Runtime.UI.MainMenu;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Customization;
using ZoneReborn.World.Items;

namespace Client.Loading
{
    internal sealed class MenuResources
    {
        public AssetPaths Assets { get; }

        public ItemDatabase Items { get; }

        public CharacterEquipmentCatalog Equipment { get; }

        public SkinCatalog Skins { get; }

        public CharacterAsset DefaultCharacter { get; }

        public MainMenuScene MainMenuScene { get; }

        private MenuResources(
            AssetPaths assets,
            ItemDatabase items,
            CharacterEquipmentCatalog equipment,
            SkinCatalog skins,
            CharacterAsset defaultCharacter,
            MainMenuScene mainMenuScene)
        {
            Assets = assets;
            Items = items;
            Equipment = equipment;
            Skins = skins;
            DefaultCharacter = defaultCharacter;
            MainMenuScene = mainMenuScene;
        }

        public static async Task<MenuResources> LoadAsync(
            Action<int, string> report,
            CancellationToken cancellationToken)
        {
            AssetPaths assets =
                AssetPaths.FromApplication();

            string language = ClientText.Language;

            cancellationToken.ThrowIfCancellationRequested();

            report(
                4,
                ClientText.Get(
                    "Loading item catalog...",
                    "Загрузка каталога предметов..."));

            ItemDatabase items = await Task.Run(
                () => ItemDatabase.ReadForClient(
                    assets,
                    language,
                    cancellationToken),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                5,
                ClientText.Get(
                    "Loading clothing and equipment...",
                    "Загрузка одежды и экипировки..."));

            CharacterEquipmentCatalog equipment =
                await Task.Run(
                    () => CharacterEquipmentCatalog.Read(
                        assets,
                        cancellationToken,
                        items),
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                6,
                ClientText.Get(
                    "Loading appearance catalog...",
                    "Загрузка каталога внешности..."));

            SkinCatalog skins = await Task.Run(
                () => SkinCatalog.Read(
                    items,
                    equipment,
                    assets.Root,
                    language),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                7,
                ClientText.Get(
                    "Loading character model and skeleton...",
                    "Загрузка модели и скелета персонажа..."));

            CharacterAsset defaultCharacter =
                await Task.Run(
                    () =>
                    {
                        CharacterPartSelection[] parts =
                            equipment.Compose(
                                equipment.DefaultOutfit);

                        return CharacterLoader.LoadIdle(
                            assets,
                            parts,
                            cancellationToken);
                    },
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                8,
                ClientText.Get(
                    "Loading main menu scene...",
                    "Загрузка сцены главного меню..."));

            MainMenuScene mainMenuScene = await Task.Run(
                () => Runtime.UI.MainMenu.MainMenuScene.LoadAsync(assets, cancellationToken),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            return new MenuResources(
                assets,
                items,
                equipment,
                skins,
                defaultCharacter,
                mainMenuScene);
        }

        public Task<CharacterAsset> BuildCharacterAsync(
            CharacterOutfit outfit,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(outfit);

            return Task.Run(
                () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    CharacterPartSelection[] parts =
                        Equipment.Compose(outfit);

                    return CharacterLoader.Rebuild(
                        Assets,
                        parts,
                        DefaultCharacter,
                        cancellationToken);
                },
                cancellationToken);
        }
    }
}
