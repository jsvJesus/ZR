using MessagePack;
using Network.Characters;

namespace Network.Messages
{
    [MessagePackObject]
    public sealed class CharacterProfile
    {
        [Key(0)]
        public long Id { get; set; }

        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Key(2)]
        public string FactionId { get; set; } = string.Empty;

        [Key(3)]
        public int TorsoType { get; set; }

        [Key(4)]
        public int LegsType { get; set; }

        [Key(5)]
        public int BootsType { get; set; }

        [Key(6)]
        public string TorsoColor { get; set; } = string.Empty;

        [Key(7)]
        public string LegsColor { get; set; } = string.Empty;

        [Key(8)]
        public string BootsColor { get; set; } = string.Empty;

        [Key(9)]
        public int Level { get; set; }

        [Key(10)]
        public long Experience { get; set; }

        [Key(11)]
        public long Credits { get; set; }

        [Key(12)]
        public long Gold { get; set; }

        [Key(13)]
        public string Reputation { get; set; } = string.Empty;

        [Key(14)]
        public long Revision { get; set; }

        [Key(15)]
        public int[] OwnedSkinIds { get; set; } = [];

        [Key(16)]
        public int[] SelectedSkinIds { get; set; } = [];

        [Key(17)]
        public int HairType { get; set; }

        [Key(18)]
        public int BeardType { get; set; }

        [Key(19)]
        public int MustacheType { get; set; }

        [Key(20)]
        public string HairColor { get; set; } = CharacterFaceRules.DefaultHairColor;

        [Key(21)]
        public string FaceShape { get; set; } = CharacterFaceDetailsRules.DefaultShape;

        [Key(22)]
        public string SkinColor { get; set; } = CharacterFaceDetailsRules.DefaultColor;

        [Key(23)]
        public string EyeColor { get; set; } = CharacterFaceDetailsRules.DefaultColor;

        [Key(24)]
        public long FactionPrestige { get; set; }

        [Key(25)]
        public int FactionReputation { get; set; }
    }

    [MessagePackObject]
    public sealed class CharacterCreateRequest
    {
        [Key(0)]
        public int RequestId { get; set; }

        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Key(2)]
        public string FactionId { get; set; } = string.Empty;

        [Key(3)]
        public int TorsoType { get; set; }

        [Key(4)]
        public int LegsType { get; set; }

        [Key(5)]
        public int BootsType { get; set; }

        [Key(6)]
        public string TorsoColor { get; set; } = string.Empty;

        [Key(7)]
        public string LegsColor { get; set; } = string.Empty;

        [Key(8)]
        public string BootsColor { get; set; } = string.Empty;

        [Key(9)]
        public int HairType { get; set; }

        [Key(10)]
        public int BeardType { get; set; }

        [Key(11)]
        public int MustacheType { get; set; }

        [Key(12)]
        public string HairColor { get; set; } = CharacterFaceRules.DefaultHairColor;

        [Key(13)]
        public long ExpectedRevision { get; set; }

        [Key(14)]
        public string FaceShape { get; set; } = CharacterFaceDetailsRules.DefaultShape;

        [Key(15)]
        public string SkinColor { get; set; } = CharacterFaceDetailsRules.DefaultColor;

        [Key(16)]
        public string EyeColor { get; set; } = CharacterFaceDetailsRules.DefaultColor;
    }

    [MessagePackObject]
    public sealed class CharacterProfileRequest
    {
        [Key(0)]
        public int RequestId { get; set; }
    }

    [MessagePackObject]
    public sealed class CharacterProfileResult
    {
        [Key(0)]
        public int RequestId { get; set; }

        [Key(1)]
        public bool Success { get; set; }

        [Key(2)]
        public string ErrorCode { get; set; } = string.Empty;

        [Key(3)]
        public CharacterProfile? Character { get; set; }
    }
}
