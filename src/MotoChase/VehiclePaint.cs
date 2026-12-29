using Raylib_cs;

namespace MotoChase;

/// <summary>Everything on a vehicle that can have its own colour. No vehicle has all of it. The names are also in the save file.</summary>
enum PaintPart
{
    Primary, Secondary, Accent, Roof, Trim, Lettering, Rims, Frame, Fork, Engine, Seat, Seats, Wheels, Tracks, Daisies, Duck, Canopy, LeftCase, RightCase, Pillow, Calipers,
    Stitching,
}

/// <param name="Original">The colour it came with.</param>
/// <param name="FollowsBody">
/// It came in the colour of the body or in a shade of it. As long as the player picks nothing else for it, it goes along with
/// the first part, so nobody gets a blue car with red doors.
/// </param>
readonly record struct PaintJob(PaintPart Part, Color Original, bool FollowsBody = false);

/// <summary>
/// The colours of one vehicle, part by part and free of charge. A paint never changes: another colour makes another paint,
/// so a model sees at once whether it has to be painted again.
/// </summary>
sealed class VehiclePaint
{
    /// <summary>The colours of the rider and some more for metal. Black is free here, unlike for suits.</summary>
    static readonly (string Name, Color Color)[] Shades =
    [
        ("White", RiderLook.Shade("White")), ("Silver", RiderLook.Shade("Silver")), ("Graphite", new(76, 80, 92, 255)), ("Black", new(22, 22, 28, 255)),
        ("Wine", new(122, 22, 44, 255)), ("Red", RiderLook.Shade("Red")), ("Orange", RiderLook.Shade("Orange")), ("Gold", new(204, 154, 66, 255)),
        ("Yellow", RiderLook.Shade("Yellow")), ("Green", RiderLook.Shade("Green")), ("Forest", new(28, 88, 56, 255)), ("Turquoise", RiderLook.Shade("Turquoise")),
        ("Sky", RiderLook.Shade("Sky")), ("Blue", RiderLook.Shade("Blue")), ("Purple", RiderLook.Shade("Purple")), ("Pink", RiderLook.Shade("Pink")),
    ];
    /// <summary>Instead of a shade: the colour it came with.</summary>
    public const int Original = -1;
    /// <summary>What a line in the save file starts with. The id of the vehicle follows.</summary>
    const string Prefix = "Paint.";

    static readonly VehiclePaint[] Originals = [.. BikeType.All.Select(type => new VehiclePaint(type, [.. type.Parts.Select(_ => Original)]))];

    readonly PaintJob[] jobs;
    /// <summary>One for every part of the vehicle.</summary>
    readonly int[] shades;

    public BikeType Type { get; }

    VehiclePaint(BikeType type, int[] shades) => (Type, jobs, this.shades) = (type, type.Parts, shades);

    /// <summary>How a vehicle leaves the shop.</summary>
    public static VehiclePaint OriginalOf(BikeType type) => Originals[(int)type.Kind];

    public static int ShadeCount => Shades.Length;

    /// <summary>The colour of a part, for the models.</summary>
    public Color this[PaintPart part] => ColorOf(IndexOf(part), shades[IndexOf(part)]);

    /// <param name="index">Which part, in the order of <see cref="BikeType.Parts"/>.</param>
    public int ShadeOf(int index) => shades[index];

    /// <summary>What a shade looks like on this part.</summary>
    public Color ColorOf(int index, int shade) => shade != Original ? Shades[shade].Color : jobs[index].FollowsBody ? Shade(0, jobs[index].Original) : jobs[index].Original;

    /// <summary>A darker or lighter area of a part. It is as much darker or lighter than the part as it was in the original.</summary>
    /// <param name="original">What it looked like then.</param>
    public Color Shade(PaintPart part, Color original) => Shade(IndexOf(part), original);

    Color Shade(int index, Color original)
    {
        if (!Repainted(index)) return original;
        Color color = ColorOf(index, shades[index]);
        float from = Brightness(jobs[index].Original), to = Brightness(original), now = Brightness(color);
        bool lighter = to > from;
        float step = lighter ? (to - from) / (255f - from) : 1f - to / from;
        // Black cannot get any darker and white no lighter. There the edges have to show the other way round.
        if (lighter ? now > 215f : now < 45f) (lighter, step) = (!lighter, step * 0.45f);
        return Util.Mix(color, lighter ? Palette.White : new(0, 0, 0, 255), step);
    }

    bool Repainted(int index) => shades[index] != Original || (jobs[index].FollowsBody && Repainted(0));

    /// <summary>Lettering in the colour of whatever it is on would be gone. It becomes a bit darker or lighter instead.</summary>
    public static Color Readable(Color ink, Color paper)
    {
        int apart = Math.Max(Math.Abs(ink.R - paper.R), Math.Max(Math.Abs(ink.G - paper.G), Math.Abs(ink.B - paper.B)));
        if (apart > 70) return ink;
        return Brightness(paper) > 100f ? Util.Mix(paper, new(0, 0, 0, 255), 0.42f) : Util.Mix(paper, Palette.White, 0.42f);
    }

    /// <summary>What can be seen between the spokes: black, or a bit of light behind black ones.</summary>
    public static Color BehindRim(Color rim) => Brightness(rim) < 30f ? new(62, 64, 72, 255) : Palette.Black;

    static float Brightness(Color c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

    int IndexOf(PaintPart part) => Array.FindIndex(jobs, job => job.Part == part);

    public VehiclePaint With(int index, int shade)
    {
        int[] wanted = [.. shades];
        wanted[index] = shade;
        return new(Type, wanted);
    }

    /// <summary>Random colours. No part has the same one as the body or the part before.</summary>
    public VehiclePaint Shuffled(Random rng)
    {
        var wanted = new int[shades.Length];
        for (int i = 0; i < wanted.Length; i++)
            do wanted[i] = rng.Next(Shades.Length);
            while (wanted[i] == shades[i] || (i > 0 && (wanted[i] == wanted[0] || wanted[i] == wanted[i - 1])));
        return new(Type, wanted);
    }

    /// <summary>Reads a line of the save file. Null if it is about something else; whatever is unknown keeps its original colour.</summary>
    public static VehiclePaint? Load(string name, string value)
    {
        if (!name.StartsWith(Prefix, StringComparison.Ordinal) || Array.Find(BikeType.All, t => t.Id == name[Prefix.Length..]) is not BikeType type) return null;
        VehiclePaint paint = OriginalOf(type);
        foreach (string entry in value.Split(',', StringSplitOptions.TrimEntries))
        {
            string[] job = entry.Split(':', 2, StringSplitOptions.TrimEntries);
            int index = Array.FindIndex(type.Parts, p => p.Part.ToString() == job[0]), shade = Array.FindIndex(Shades, s => s.Name == job[^1]);
            if (index >= 0 && shade >= 0) paint = paint.With(index, shade);
        }
        return paint;
    }

    /// <summary>One line for the save file, or none if nothing is painted.</summary>
    public string[] Save()
    {
        string painted = string.Join(',', Enumerable.Range(0, shades.Length).Where(i => shades[i] != Original).Select(i => $"{jobs[i].Part}:{Shades[shades[i]].Name}"));
        return painted == "" ? [] : [$"{Prefix}{Type.Id}={painted}"];
    }
}
