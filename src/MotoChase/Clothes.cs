namespace MotoChase;

enum SuitKind { Own, Bratwurst, Alpacastars, Bolognese, Black }

enum HelmetKind { Own, HugeJuice, Hatchooey, Anchovy, Black }

/// <summary>A suit with gloves and boots.</summary>
sealed class SuitType : ShopItem
{
    public required SuitKind Kind { get; init; }

    public static readonly SuitType[] All =
    [
        new()
        {
            Kind = SuitKind.Own, Id = "own-suit", Name = "MY COLOURS", Title = "YOUR OWN SUIT",
            Text = "Choose the colours yourself under RIDER, free of charge.",
        },
        new()
        {
            Kind = SuitKind.Bratwurst, Id = "bratwurst-suit", Name = "BRATWURST", Title = "BRATWURST TRACTOR EVO 4",
            Text = "Fits like a sausage skin, in a green nobody can overlook. The knee sliders will stay as good as new.",
            Price = 15_000,
        },
        new()
        {
            Kind = SuitKind.Alpacastars, Id = "alpacastars-suit", Name = "ALPACASTARS", Title = "ALPACASTARS MISSTEP V2",
            Text = "Stretch panels, hard shoulders and a red that looks fast even at the traffic lights. Contains no alpacas.",
            Price = 80_000,
        },
        new()
        {
            Kind = SuitKind.Bolognese, Id = "bolognese-suit", Name = "BOLOGNESE", Title = "BOLOGNESE MOZZARELLO RR HOT-AIR",
            Text = "White leather, red sauce, titanium plates and an airbag full of hot air. Costs as much as four superbikes. Try not to spill.",
            Price = 400_000,
        },
        new()
        {
            Kind = SuitKind.Black, Id = "black-suit", Name = "ALL BLACK", Title = "THE ALL-BLACK SUIT",
            Text = "No maker, no colour, no questions. Nobody will ever know who that was.",
            Price = 500_000,
        },
    ];
}

sealed class HelmetType : ShopItem
{
    public required HelmetKind Kind { get; init; }

    public static readonly HelmetType[] All =
    [
        new()
        {
            Kind = HelmetKind.Own, Id = "own-helmet", Name = "MY COLOURS", Title = "YOUR OWN HELMET",
            Text = "Choose the colours yourself under RIDER, free of charge. The crest is included.",
        },
        new()
        {
            Kind = HelmetKind.HugeJuice, Id = "huge-juice-helmet", Name = "HUGE JUICE", Title = "HUGE JUICE VITAMIN C",
            Text = "Round, cheap and full of vitamin C. Keeps the flies out, and that is half the job.",
            Price = 5_000,
        },
        new()
        {
            Kind = HelmetKind.Hatchooey, Id = "hatchooey-helmet", Name = "HATCHOOEY", Title = "HATCHOOEY NOSE-SPRAY PRO",
            Text = "Shaped in the wind tunnel, where everybody caught a cold. The flaps at the back keep your head on, even when you sneeze.",
            Price = 40_000,
        },
        new()
        {
            Kind = HelmetKind.Anchovy, Id = "anchovy-helmet", Name = "ANCHOVY", Title = "ANCHOVY PIZZA GP RR",
            Text = "Carbon, metal vents, a drinking tube and a tail fin for your head. It still isn't any faster, which is a bit fishy.",
            Price = 200_000,
        },
        new()
        {
            Kind = HelmetKind.Black, Id = "black-helmet", Name = "ALL BLACK", Title = "THE ALL-BLACK HELMET",
            Text = "Black shell, black visor, black thoughts. Even the granny won't recognise you.",
            Price = 250_000,
        },
    ];
}
