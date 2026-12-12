using Network.Characters;
using Network.Messages;

namespace Server.Characters
{
    internal sealed record ServerPlayerProfile(
        long Id,
        long AccountId,
        long Revision,
        string Name,
        string FactionId,
        string Reputation,
        int Level,
        long Experience,
        long Credits,
        long Gold,
        int TorsoType,
        int LegsType,
        int BootsType,
        string TorsoColor,
        string LegsColor,
        string BootsColor,
        IReadOnlyList<int> OwnedSkinIds,
        IReadOnlyList<int> SelectedSkinIds)
    {
        public int HairType { get; init; }

        public int BeardType { get; init; }

        public int MustacheType { get; init; }

        public string HairColor { get; init; } = CharacterFaceRules.DefaultHairColor;

        public string FaceShape { get; init; } = CharacterFaceDetailsRules.DefaultShape;

        public string SkinColor { get; init; } = CharacterFaceDetailsRules.DefaultColor;

        public string EyeColor { get; init; } = CharacterFaceDetailsRules.DefaultColor;

        public long FactionPrestige { get; init; }

        public int FactionReputation { get; init; }

        public CharacterProfile ToNetwork()
        {
            return new CharacterProfile
            {
                Id = Id,
                Revision = Revision,
                Name = Name,
                FactionId = FactionId,
                Reputation = Reputation,
                Level = Level,
                Experience = Experience,
                Credits = Credits,
                Gold = Gold,

                TorsoType = TorsoType,
                LegsType = LegsType,
                BootsType = BootsType,

                TorsoColor = TorsoColor,
                LegsColor = LegsColor,
                BootsColor = BootsColor,

                HairType = HairType,
                BeardType = BeardType,
                MustacheType = MustacheType,
                HairColor = HairColor,

                FaceShape = FaceShape,
                SkinColor = SkinColor,
                EyeColor = EyeColor,

                FactionPrestige = FactionPrestige,
                FactionReputation = FactionReputation,

                OwnedSkinIds = OwnedSkinIds.ToArray(),
                SelectedSkinIds = SelectedSkinIds.ToArray()
            };
        }
    }
}
