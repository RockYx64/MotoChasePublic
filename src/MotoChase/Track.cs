namespace MotoChase;

enum TrackKind { Highway, CountryRoad, Mountain }

/// <summary>The layout of a road and the habits of its traffic. Lanes are counted from the left.</summary>
sealed record Track
{
    public const float LaneWidth = 3.5f;

    public required TrackKind Kind { get; init; }
    public required string Name { get; init; }
    /// <summary>How the files with the high scores call it.</summary>
    public required string Id { get; init; }

    /// <summary>Cruising speed per lane, negative where the traffic comes towards the player.</summary>
    public required float[] LaneSpeed { get; init; }
    /// <summary>Average gap between vehicles per lane, at the start of a ride and later on.</summary>
    public required (float Start, float End)[] Gaps { get; init; }
    /// <summary>
    /// For a car or a tank: the average time in seconds until they reach the next vehicle of a lane. The more lanes there
    /// are, the more has to be passed at once.
    /// </summary>
    public required float WideSeconds { get; init; }
    /// <summary>Distance from the middle of the road to the guard rails.</summary>
    public required float RailX { get; init; }
    /// <summary>Trucks and buses only use the lanes from this one on.</summary>
    public required int FirstHeavyLane { get; init; }
    public required float HeavyShare { get; init; }
    public required float HeavySpeed { get; init; }
    /// <summary>Longer vehicles would not get around the bends.</summary>
    public float LongestVehicle { get; init; } = float.MaxValue;
    /// <summary>
    /// How far along the road there is traffic, in front of the player and behind. It has to be more where one looks down on
    /// the road again and again.
    /// </summary>
    public float SpawnAhead { get; init; } = 480f;
    public float SpawnBehind { get; init; } = 170f;
    /// <summary>
    /// Whoever is slower than the first speed makes granny angry, and above the second one she cannot keep up. In m/s, usually
    /// 80 and 104 km/h.
    /// </summary>
    public float SlowSpeed { get; init; } = 22f;
    public float EscapeSpeed { get; init; } = 29f;
    /// <summary>Passing closely only counts above this speed in m/s, usually 90 km/h.</summary>
    public float MinPassSpeed { get; init; } = 25f;
    public required int StartLane { get; init; }
    /// <summary>Drivers do not keep to the middle of their lane.</summary>
    public bool CutsCorners { get; init; }
    /// <summary>Beyond this distance from the middle the bike rides on gravel.</summary>
    public float GravelX { get; init; } = float.MaxValue;
    /// <summary>
    /// Beyond this distance lies the dirt of the hard shoulder. Bikes find a clean line, but it slows down fast cars, so
    /// nobody can simply drive past everybody there.
    /// </summary>
    public float ShoulderX { get; init; } = float.MaxValue;
    /// <summary>How much better the tyres hold in the bends of this road than elsewhere.</summary>
    public float Grip { get; init; } = 1f;
    /// <summary>How kind the bends are to whoever steers late, lets go too early or comes in too fast, from 0 to 1.</summary>
    public float Mercy { get; init; }
    /// <summary>How tight the curves are along the road: one divided by the radius in metres, positive to the right.</summary>
    public required Func<double, float> Curves { get; init; }
    /// <summary>Bends that are tighter than this have signs with arrows on the outside.</summary>
    public float ArrowsFrom { get; init; } = float.MaxValue;
    /// <summary>How steeply the road goes up along the way, in radians. Round hilltops hide what is behind them.</summary>
    public required Func<double, float> Hills { get; init; }
    /// <summary>
    /// The direction of the road in radians, for roads that wind so much that the sun has to stay in its place. Null for the
    /// others.
    /// </summary>
    public Func<double, float>? Heading { get; init; }
    /// <summary>
    /// The way of the jet: the same landscape, laid out along wide bends of its own. Nobody can follow a road at Mach 2.
    /// </summary>
    public bool FromAbove { get; init; }
    /// <summary>Metres between two places of the way the picture knows. Whoever sees further needs longer ones.</summary>
    public float Grid { get; init; } = 2f;
    /// <summary>What the menu says about the road, with traffic and without.</summary>
    public required string Text { get; init; }
    public required string EmptyText { get; init; }
    /// <summary>What else matters if the player rides for points.</summary>
    public string PointsText { get; init; } = "";

    public int LaneCount => LaneSpeed.Length;
    public float HalfWidth => LaneCount * LaneWidth / 2;

    public float LaneX(int lane) => (lane - (LaneCount - 1) / 2f) * LaneWidth;

    /// <summary>+1 where the traffic goes the player's way, -1 where it comes towards the player.</summary>
    public int Direction(int lane) => LaneSpeed[lane] < 0f ? -1 : 1;

    /// <summary>True for the lane a vehicle can leave towards the edge of the road, to the driver's right.</summary>
    public bool IsOuterLane(int lane) => lane == (Direction(lane) > 0 ? LaneCount - 1 : 0);

    /// <summary>How far from the middle a vehicle of this size can drive along the edge without touching the rails.</summary>
    public float EdgeX(float halfWidth) => RailX - halfWidth - 0.3f;

    /// <summary>The closest lane that goes the player's way.</summary>
    public int OwnLaneAt(float x) =>
        Math.Clamp((int)MathF.Round(x / LaneWidth + (LaneCount - 1) / 2f), Array.FindIndex(LaneSpeed, s => s > 0f), LaneCount - 1);

    /// <summary>
    /// How tight the curve is at a place: one divided by its radius in metres, positive to the right. The first metres of
    /// every ride are straight. A vehicle that does not steer moves towards the outside of the curve.
    /// </summary>
    public float Curvature(double s) => Curves(s) * Start(s);

    /// <summary>How steeply the road goes up at a place, in radians.</summary>
    public float Slope(double s) => Hills(s) * Start(s);

    /// <summary>A road that is laid out in advance knows itself where a ride can start.</summary>
    float Start(double s) => Heading != null ? 1f : (float)Math.Clamp(s / 500.0, 0, 1);

    /// <summary>
    /// How fast somebody can be at a place who drives sensibly, also with regard to the bends ahead. More than anybody drives
    /// if there are no tight ones.
    /// </summary>
    /// <param name="way">+1 for the player's way, -1 for the other one.</param>
    public float BendSpeed(double s, int way)
    {
        if (Heading == null) return float.MaxValue;
        const float grip = 4.5f, brakes = 2.2f;
        float square = float.MaxValue;
        for (float ahead = 0f; ahead < 70f; ahead += 6f)
            square = MathF.Min(square, grip / (MathF.Abs(Curvature(s + way * ahead)) + 1e-4f) + 2f * brakes * ahead);
        return MathF.Sqrt(square);
    }

    /// <param name="points">The player rides for points.</param>
    /// <param name="empty">There is no traffic.</param>
    public string Describe(bool points, bool empty) => empty ? EmptyText : points && PointsText != "" ? Text + " " + PointsText : Text;

    public static readonly Track Highway = new()
    {
        Kind = TrackKind.Highway,
        Name = "Highway",
        Id = "highway",
        LaneSpeed = [35f, 31f, 26.5f, 23f],
        Gaps = [(88f, 40f), (88f, 40f), (88f, 40f), (88f, 40f)],
        WideSeconds = 3.5f,
        RailX = 9.2f,
        ShoulderX = 7.2f,
        FirstHeavyLane = 2,
        HeavyShare = 0.36f,
        HeavySpeed = 25f,
        StartLane = 2,
        Curves = s => Bends.At(s, 1000, 0.0012f, 150f, 7),
        ArrowsFrom = 0.0009f,
        Hills = s => (float)(-0.0371 * Math.Cos(s / 530 + 2.0) - 0.0108 * Math.Cos(s / 270)),
        Text = "Four wide lanes. Everybody drives your way.",
        EmptyText = "Four wide lanes. All of them are yours.",
    };

    /// <summary>One lane per direction. The trees hide what comes around the next curve.</summary>
    public static readonly Track CountryRoad = new()
    {
        Kind = TrackKind.CountryRoad,
        Name = "Country road",
        Id = "country",
        LaneSpeed = [-25f, 24.5f],
        Gaps = [(170f, 75f), (95f, 50f)],
        WideSeconds = 1.5f,
        RailX = 4.8f,
        FirstHeavyLane = 0,
        HeavyShare = 0.17f,
        HeavySpeed = 22.8f,
        StartLane = 1,
        CutsCorners = true,
        GravelX = 3.4f,
        Curves = s => Bends.At(s, 420, 0.0036f, 70f, 11),
        ArrowsFrom = 0.0024f,
        Hills = s => (float)(-0.0319 * Math.Cos(s / 290 + 2.0) - 0.0102 * Math.Cos(s / 170)),
        Text = "Two narrow lanes through the forest, and one of them belongs to the oncoming traffic.",
        EmptyText = "Two narrow lanes through the forest, and both of them are yours.",
        PointsText = "Passing that closely counts double.",
    };

    /// <summary>A pass that goes up forever, from one hairpin to the next one. See <see cref="MountainRoad"/>.</summary>
    public static readonly Track Mountain = new()
    {
        Kind = TrackKind.Mountain,
        Name = "Mountain pass",
        Id = "mountain",
        LaneSpeed = [-16f, 14.5f],
        Gaps = [(190f, 90f), (120f, 60f)],
        WideSeconds = 1.5f,
        RailX = 5.2f,
        FirstHeavyLane = 0,
        HeavyShare = 0.14f,
        HeavySpeed = 11.5f,
        LongestVehicle = 12f,
        SpawnAhead = 1200f,
        SpawnBehind = 520f,
        SlowSpeed = 9.5f,
        EscapeSpeed = 16f,
        MinPassSpeed = 16f,
        StartLane = 1,
        CutsCorners = true,
        GravelX = 4f,
        Grip = 2.1f,
        Mercy = 1f,
        Curves = MountainRoad.Curvature,
        Hills = MountainRoad.Slope,
        Heading = MountainRoad.Heading,
        Text = "Two lanes, countless hairpins and a summit that never gets any closer.",
        EmptyText = "Countless hairpins, a summit that never gets any closer, and nobody in the way.",
        PointsText = "Passing oncoming traffic closely counts double.",
    };

    /// <summary>All roads in the order of <see cref="TrackKind"/>.</summary>
    public static readonly Track[] All = [Highway, CountryRoad, Mountain];

    /// <summary>The same places for the jet. Whatever the road itself does, the way above it has bends of at least 6.5 km radius.</summary>
    static readonly Track[] Airways = [.. All.Select((road, i) => road with
    {
        FromAbove = true,
        Grid = 8f,
        Heading = null,
        Curves = s => (float)(0.000107 * Math.Sin(s / 2300 + i) + 0.000046 * Math.Sin(s / 990 + 1.3)),
        Hills = s => (float)(0.0150 * Math.Sin(s / 1400 + 2 * i) + 0.0052 * Math.Sin(s / 560 + 0.6)),
    })];

    public static Track Of(TrackKind kind, bool fromAbove = false) => (fromAbove ? Airways : All)[(int)kind];
}
