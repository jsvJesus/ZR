namespace Network.Characters;

public sealed record FactionRankDefinition(
    int Stage,
    long RequiredPrestige,
    string LocalizationKey);

public sealed record FactionReputationDefinition(
    int MinimumValue,
    string LocalizationKey);

public static class FactionProgressRules
{
    public const int MaxStage = 7;

    public const long MaxPrestige = 1_000_000_000;

    public const int MinReputation = -30_000;
    public const int MaxReputation = 30_000;

    public static IReadOnlyList<FactionRankDefinition> Ranks { get; } =
        Array.AsReadOnly(new FactionRankDefinition[]
        {
            new(1, 0, "factionRankRecruit"),
            new(2, 1000, "factionRankMember"),
            new(3, 3000, "factionRankExperienced"),
            new(4, 7500, "factionRankVeteran"),
            new(5, 15000, "factionRankSpecialist"),
            new(6, 30000, "factionRankElite"),
            new(7, 60000, "factionRankLegend")
        });

    public static IReadOnlyList<FactionReputationDefinition>
        ReputationLevels { get; } =
        Array.AsReadOnly(new FactionReputationDefinition[]
        {
            new(-30000, "reputationHatred"),
            new(-15000, "reputationEnemies"),
            new(-7500, "reputationDislike"),
            new(-3000, "reputationDistrust"),
            new(-1000, "reputationCaution"),
            new(0, "reputationNeutral"),
            new(1000, "reputationSympathy"),
            new(3000, "reputationTrust"),
            new(7500, "reputationPartnership"),
            new(15000, "reputationFriendship"),
            new(30000, "reputationAlliance")
        });

    public static bool IsValid(
        long prestige,
        int reputation)
    {
        return prestige >= 0 &&
               prestige <= MaxPrestige &&
               reputation >= MinReputation &&
               reputation <= MaxReputation;
    }

    public static FactionRankDefinition GetRank(
        long prestige)
    {
        ValidatePrestige(prestige);

        return Ranks.Last(
            rank => prestige >= rank.RequiredPrestige);
    }

    public static FactionRankDefinition? GetNextRank(
        long prestige)
    {
        ValidatePrestige(prestige);

        return Ranks.FirstOrDefault(
            rank => rank.RequiredPrestige > prestige);
    }

    public static FactionReputationDefinition GetReputation(
        int reputation)
    {
        if (reputation < MinReputation ||
            reputation > MaxReputation)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reputation));
        }

        return ReputationLevels.Last(
            level => reputation >= level.MinimumValue);
    }

    private static void ValidatePrestige(
        long prestige)
    {
        if (prestige < 0 ||
            prestige > MaxPrestige)
        {
            throw new ArgumentOutOfRangeException(
                nameof(prestige));
        }
    }
}
