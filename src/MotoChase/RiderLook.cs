using Raylib_cs;

namespace MotoChase;

/// <summary>Everything about the rider's own helmet and suit that can have its own colour.</summary>
enum RiderPart { Helmet, Crest, Visor, Jacket, Stripes, Trousers, Gloves, Boots }

enum RiderBuild { Slim, Normal, Strong }

/// <summary>The colours and the build of the rider. All of it is free.</summary>
sealed class RiderLook
{
    /// <summary>There is no black on purpose: that is what the black suit and helmet in the shop are for.</summary>
    static readonly (string Name, Color Color)[] Shades =
    [
        ("White", new(244, 244, 246, 255)), ("Silver", new(168, 174, 184, 255)), ("Dark", new(62, 62, 78, 255)),
        ("Red", Palette.Red), ("Orange", Palette.Glove), ("Yellow", Palette.Helmet),
        ("Green", new(84, 184, 78, 255)), ("Turquoise", new(44, 190, 184, 255)), ("Sky", new(88, 170, 240, 255)),
        ("Blue", Palette.Jacket), ("Purple", new(132, 82, 204, 255)), ("Pink", new(244, 122, 180, 255)),
    ];
    const int Dark = 2;

    static readonly (RiderPart Part, string Shade)[] Standard =
    [
        (RiderPart.Helmet, "Yellow"), (RiderPart.Crest, "Red"), (RiderPart.Visor, "Dark"), (RiderPart.Jacket, "Blue"),
        (RiderPart.Stripes, "Yellow"), (RiderPart.Trousers, "Dark"), (RiderPart.Gloves, "Orange"), (RiderPart.Boots, "Dark"),
    ];

    static readonly RiderPart[] Parts = Enum.GetValues<RiderPart>();
    readonly int[] shades = new int[Parts.Length];

    public static int ShadeCount => Shades.Length;

    /// <summary>The vehicles can have these colours, too.</summary>
    public static Color Shade(string name) => Array.Find(Shades, s => s.Name == name).Color;

    /// <summary>Whether a part belongs to the helmet. Everything else is part of the suit.</summary>
    public static bool OnHelmet(RiderPart part) => part is RiderPart.Helmet or RiderPart.Crest or RiderPart.Visor;

    public RiderBuild Build { get; set; }

    public RiderLook() => Reset();

    public void Reset()
    {
        foreach (var (part, shade) in Standard) shades[(int)part] = Array.FindIndex(Shades, s => s.Name == shade);
        Build = RiderBuild.Normal;
    }

    public int this[RiderPart part]
    {
        get => shades[(int)part];
        set => shades[(int)part] = Math.Clamp(value, 0, Shades.Length - 1);
    }

    public Color ColorOf(RiderPart part) => ColorOf(part, this[part]);

    /// <summary>What a shade looks like on this part; the dark one depends on the material.</summary>
    public static Color ColorOf(RiderPart part, int shade) => shade != Dark ? Shades[shade].Color : part switch
    {
        RiderPart.Boots => Palette.Tyre,
        RiderPart.Visor => new(74, 96, 128, 255),
        RiderPart.Trousers or RiderPart.Gloves => Shades[Dark].Color,
        _ => new(104, 108, 120, 255),
    };

    /// <summary>A random look in which neighbouring parts never have the same colour.</summary>
    public void Shuffle(Random rng)
    {
        foreach (RiderPart part in Parts)
        {
            int shade;
            do shade = rng.Next(Shades.Length);
            while (shade == this[part] || (part is RiderPart.Crest or RiderPart.Visor && shade == this[RiderPart.Helmet])
                || (part is RiderPart.Stripes or RiderPart.Trousers && shade == this[RiderPart.Jacket]));
            this[part] = shade;
        }
    }

    /// <summary>Reads a line of the save file. Returns false if it is about something else.</summary>
    public bool Load(string name, string value)
    {
        if (name == nameof(Build))
        {
            if (Array.IndexOf(Enum.GetNames<RiderBuild>(), value) is >= 0 and int build) Build = (RiderBuild)build;
            return true;
        }
        int part = Array.IndexOf(Enum.GetNames<RiderPart>(), name), shade = Array.FindIndex(Shades, s => s.Name == value);
        if (part >= 0 && shade >= 0) shades[part] = shade;
        return part >= 0;
    }

    public IEnumerable<string> Save() => [$"{nameof(Build)}={Build}", .. Parts.Select(part => $"{part}={Shades[this[part]].Name}")];
}
