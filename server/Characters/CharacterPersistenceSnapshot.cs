namespace Server.Characters
{
    internal sealed record CharacterPersistenceSnapshot(
        ServerPlayerProfile Profile,
        CharacterWorldState State,
        DateTime SavedAtUtc)
    {
        public long CharacterId => Profile.Id;

        public long AccountId => Profile.AccountId;

        public long Revision => Profile.Revision;

        public CharacterProgressState Progress =>
            CharacterProgressState.FromProfile(Profile);
    }
}
