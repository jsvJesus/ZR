using System.Text;
using System.Text.Json;

namespace Server.Characters
{
    internal sealed record CharacterWorldState(
        CharacterPosition? Position,
        bool IsAlive,
        int StatsVersion,
        string StatsData)
    {
        public const int CurrentStatsVersion = 1;

        public const int MaxStatsDataBytes = 65536;

        public static CharacterWorldState CreateDefault()
        {
            return new CharacterWorldState(
                Position: null,
                IsAlive: true,
                StatsVersion: CurrentStatsVersion,
                StatsData: "{}");
        }

        public void Validate()
        {
            Position?.Validate();

            if (StatsVersion != CurrentStatsVersion)
            {
                throw new InvalidDataException(
                    $"Unsupported character stats version: {StatsVersion}.");
            }

            if (string.IsNullOrWhiteSpace(StatsData) ||
                Encoding.UTF8.GetByteCount(StatsData) >
                MaxStatsDataBytes)
            {
                throw new InvalidDataException(
                    "Invalid character stats data size.");
            }

            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(StatsData);

                if (document.RootElement.ValueKind !=
                    JsonValueKind.Object)
                {
                    throw new InvalidDataException(
                        "Character stats must be a JSON object.");
                }
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException(
                    "Invalid character stats JSON.",
                    exception);
            }
        }
    }
}
