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

        private MenuResources(
            AssetPaths assets,
            ItemDatabase items,
            CharacterEquipmentCatalog equipment,
            SkinCatalog skins,
            CharacterAsset defaultCharacter)
        {
            Assets = assets;
            Items = items;
            Equipment = equipment;
            Skins = skins;
            DefaultCharacter = defaultCharacter;
        }

        public static async Task<MenuResources> LoadAsync(
            Action<int, string> report,
            CancellationToken cancellationToken)
        {
            AssetPaths assets =
                AssetPaths.FromApplication();

            cancellationToken.ThrowIfCancellationRequested();

            report(
                4,
                "Загрузка каталога предметов...");

            ItemDatabase items = await Task.Run(
                () => ItemDatabase.Read(
                    assets,
                    cancellationToken),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                5,
                "Загрузка одежды и экипировки...");

            CharacterEquipmentCatalog equipment =
                await Task.Run(
                    () => CharacterEquipmentCatalog.Read(
                        assets,
                        cancellationToken),
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                6,
                "Загрузка каталога внешности...");

            SkinCatalog skins = await Task.Run(
                () => SkinCatalog.Read(
                    items,
                    equipment,
                    assets.Root),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            report(
                7,
                "Загрузка модели и скелета персонажа...");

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

            return new MenuResources(
                assets,
                items,
                equipment,
                skins,
                defaultCharacter);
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
