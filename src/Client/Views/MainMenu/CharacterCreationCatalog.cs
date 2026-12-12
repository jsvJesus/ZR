using Network.Characters;
using ZoneReborn.World.Characters.Customization;

namespace Client.Views.MainMenu;

internal sealed record CreationText(string Ru, string En);
internal sealed record CreationCamouflage(
    string Id,
    CreationText Name);

internal sealed record CreationItem(
    int TypeId,
    CreationText Name,
    CreationCamouflage[] Camouflages);
internal sealed record CreationColor(string Id, string Hex, CreationText Name);
internal sealed record CreationPreset(CreationText Name, int TorsoType, int LegsType, int BootsType,
    string TorsoColor, string LegsColor, string BootsColor);
internal sealed record CreationFaction(
    string Id,
    CreationText Name,
    CreationText Description,
    CreationText Style,
    CreationItem[] Torsos,
    CreationItem[] Legs,
    CreationItem[] Boots,
    CreationColor[] Colors,
    CreationPreset[] Presets,
    bool AvailableAtCreation);

internal static class CharacterCreationCatalog
{
    private static readonly Dictionary<int, CreationText> Items = new()
    {
        [30100] = new("Туристическая куртка", "Tourist jacket"),
        [31010] = new("Штормовка", "Storm jacket"),
        [30105] = new("Мабута", "Mabuta trousers"),
        [56020] = new("Берцы", "Combat boots"),
        [36030] = new("Горка-1", "Gorka-1 jacket"),
        [27010] = new("M65", "M65 jacket"),
        [36035] = new("Горка-1", "Gorka-1 trousers"),
        [30080] = new("Штаны с карманами", "Cargo trousers"),
        [56010] = new("Армейские ботинки", "Army boots"),
        [35010] = new("Бандитская кожанка", "Bandit leather jacket"),
        [27520] = new("Спортивная куртка", "Tracksuit jacket"),
        [30060] = new("Джинсы", "Jeans"),
        [27525] = new("Спортивные штаны", "Tracksuit trousers"),
        [52040] = new("Импортные кеды", "Imported canvas shoes"),
        [54810] = new("Кроссовки Adidas", "Adidas trainers")
    };

    private static readonly Dictionary<string, CreationText> Colors = new()
    {
        ["olive"] = new("Оливковый", "Olive"), ["sand"] = new("Песочный", "Sand"),
        ["brown"] = new("Коричневый", "Brown"), ["khaki"] = new("Хаки", "Khaki"),
        ["blue_gray"] = new("Серо-синий", "Blue gray"), ["graphite"] = new("Графитовый", "Graphite"),
        ["navy"] = new("Тёмно-синий", "Navy"), ["gray"] = new("Серый", "Gray"),
        ["black"] = new("Чёрный", "Black"), ["dark_gray"] = new("Тёмно-серый", "Dark gray"),
        ["white"] = new("Белый", "White"), ["burgundy"] = new("Бордовый", "Burgundy")
    };

    private static readonly Dictionary<string, CreationText> CamouflageNames =
        new(StringComparer.Ordinal)
        {
            ["camo_flora"] = new("Флора", "Flora"),
            ["camo_butan"] = new("Бутан", "Butan"),
            ["camo_flecktarn"] = new("Флектарн", "Flecktarn"),
            ["camo_digital"] = new("Цифра", "Digital"),
            ["camo_berezka"] = new("Берёзка", "Berezka"),
            ["camo_partizan"] = new("Партизан", "Partizan"),
            ["camo_smog"] = new("Смог", "Smog"),
            ["camo_tiger"] = new("Тигр", "Tiger"),
            ["camo_tiger_stripes"] = new("Тигровые полосы", "Tiger stripes"),
            ["camo_woodland"] = new("Вудленд", "Woodland")
        };

    public static CreationFaction[] Build() => CharacterCreationRules.Factions.Select(faction =>
    {
        var (name, description, style, presets) = faction.Id switch
        {
            "wind" => (
                new CreationText("Ветер", "Wind"),
                new CreationText("Вольные сталкеры. Независимые исследователи, искатели артефактов и путешественники. Ценят свободу и не подчиняются военным организациям и политическим идеологиям.",
                    "Free stalkers. Independent explorers, artifact hunters and travellers who value freedom over military organisations and political ideologies."),
                new CreationText("Практичная одежда туриста и исследователя. Оливковые, коричневые и песочные оттенки.", "Practical explorer clothing in olive, brown and sand tones."),
                new CreationPreset[]
                {
                    new(new("Турист", "Tourist"), 30100, 30105, 56020, "olive", "sand", "brown"),
                    new(new("Скиталец", "Wanderer"), 31010, 30105, 56010, "brown", "khaki", "brown")
                }),
            "order" => (
                new CreationText("Орден", "Order"),
                new CreationText("Организация, изучающая Зону, аномалии и причины её возникновения. Имеет собственные исследовательские подразделения и боевые отряды.",
                    "An organisation studying the Zone, its anomalies and origins, with its own research units and combat squads."),
                new CreationText("Организованный исследовательский отряд. Аккуратная форма в серо-синих оттенках.", "An organised research squad with neat uniforms in blue gray tones."),
                new CreationPreset[]
                {
                    new(new("Исследователь", "Researcher"), 36030, 36035, 56010, "blue_gray", "graphite", "graphite"),
                    new(new("Разведчик", "Scout"), 27010, 30080, 56020, "navy", "gray", "graphite")
                }),
            "syndicate" => (
                new CreationText("Синдикат", "Syndicate"),
                new CreationText("Преступные группировки, контрабандисты, мародёры и торговцы чёрного рынка. Их главные принципы — деньги, влияние и власть.",
                    "Criminal gangs, smugglers, looters and black market traders driven by money, influence and power."),
                new CreationText("Чёрная кожа, спортивная одежда и тёмные джинсы с бордовыми элементами.", "Black leather, sportswear and dark jeans with burgundy accents."),
                new CreationPreset[]
                {
                    new(new("Налётчик", "Raider"), 35010, 30060, 52040, "black", "dark_gray", "black"),
                    new(new("Бродяга", "Drifter"), 27520, 27525, 54810, "burgundy", "black", "white")
                }),
            _ => throw new InvalidOperationException("Неизвестная стартовая фракция.")
        };
        return new CreationFaction(
            faction.Id,
            name,
            description,
            style,

            faction.TorsoTypes
                .Select(id => CreateItem(faction.Id, id))
                .ToArray(),

            faction.LegsTypes
                .Select(id => CreateItem(faction.Id, id))
                .ToArray(),

            faction.BootsTypes
                .Select(id => CreateItem(faction.Id, id))
                .ToArray(),

            faction.Colors
                .Select(id => new CreationColor(
                    id,
                    StarterAppearanceBuilder.Colors[id],
                    Colors[id]))
                .ToArray(),

            presets,
            faction.AvailableAtCreation);
    }).ToArray();

    private static CreationItem CreateItem(
        string factionId,
        int typeId)
    {
        CreationCamouflage[] camouflages =
            CharacterCreationRules.GetCamouflageIds(
                    factionId,
                    typeId)
                .Select(id => new CreationCamouflage(
                    id,
                    CamouflageNames[id]))
                .ToArray();

        return new CreationItem(
            typeId,
            Items[typeId],
            camouflages);
    }
}
