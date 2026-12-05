namespace ZoneReborn.World.Characters.Customization
{
    public sealed class AccountSkinCollection
    {
        private readonly SkinCatalog _catalog;

        private readonly HashSet<int> _ownedSkinIds = new();

        private readonly Dictionary<string, int>
            _selectedSkins = new(StringComparer.Ordinal);

        public IReadOnlyList<SkinDefinition> OwnedSkins =>
            _catalog.Skins
                .Where(skin =>
                    _ownedSkinIds.Contains(skin.Id))
                .ToArray();

        public IReadOnlyList<SkinDefinition> AvailableSkins => _catalog.Skins;

        public SkinDefinition? FindSkin(int skinId) => _catalog.Find(skinId);

        public IReadOnlyList<int> SelectedSkinIds =>
            _selectedSkins.Values
                .OrderBy(id => id)
                .ToArray();

        public IReadOnlyList<int> SelectedModelTypes =>
            _selectedSkins.Values
                .Select(id => _catalog.Find(id)!)
                .Select(skin => skin.ModelTypeId)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

        public AccountSkinCollection(
            SkinCatalog catalog,
            IEnumerable<int> ownedSkinIds,
            IEnumerable<int> selectedSkinIds)
        {
            _catalog = catalog;

            foreach (SkinDefinition skin in catalog.Skins)
            {
                if (!skin.IsDefault)
                {
                    continue;
                }

                _ownedSkinIds.Add(skin.Id);

                _selectedSkins[skin.Group] =
                    skin.Id;
            }

            foreach (int id in ownedSkinIds)
            {
                if (_catalog.Find(id) != null)
                {
                    _ownedSkinIds.Add(id);
                }
            }

            foreach (int id in selectedSkinIds)
            {
                TrySelect(id);
            }
        }

        public bool Owns(int skinId)
        {
            return _ownedSkinIds.Contains(skinId);
        }

        public bool IsSelected(int skinId)
        {
            return _selectedSkins.Values.Contains(
                skinId);
        }

        public bool TrySelect(int skinId)
        {
            SkinDefinition? skin =
                _catalog.Find(skinId);

            if (skin == null ||
                !Owns(skinId))
            {
                return false;
            }

            _selectedSkins[skin.Group] =
                skin.Id;

            return true;
        }

        public AccountSkinCollection Copy()
        {
            return new AccountSkinCollection(
                _catalog,
                _ownedSkinIds,
                _selectedSkins.Values);
        }
    }
}
