namespace Server.Characters
{
    internal sealed record CharacterPosition(
        string MapId,
        double X,
        double Y,
        double Z,
        double Yaw)
    {
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(MapId) ||
                MapId.Length > 128 ||
                MapId.Any(character =>
                    !char.IsAsciiLetterOrDigit(character) &&
                    character is not ('_' or '-')))
            {
                throw new InvalidDataException(
                    "Invalid character map identifier.");
            }

            if (!double.IsFinite(X) ||
                !double.IsFinite(Y) ||
                !double.IsFinite(Z) ||
                !double.IsFinite(Yaw))
            {
                throw new InvalidDataException(
                    "Invalid character position.");
            }
        }
    }
}
