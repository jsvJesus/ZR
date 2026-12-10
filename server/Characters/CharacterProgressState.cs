namespace Server.Characters
{
    internal sealed record CharacterProgressState(
        int Level,
        long Experience,
        string Reputation)
    {
        public static CharacterProgressState FromProfile(
            ServerPlayerProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);

            return new CharacterProgressState(
                profile.Level,
                profile.Experience,
                profile.Reputation);
        }

        public void Validate()
        {
            if (Level < 1)
            {
                throw new InvalidDataException(
                    "Invalid character level.");
            }

            if (Experience < 0)
            {
                throw new InvalidDataException(
                    "Invalid character experience.");
            }

            if (Reputation is null ||
                Reputation.Length > 128)
            {
                throw new InvalidDataException(
                    "Invalid character reputation.");
            }
        }
    }
}
