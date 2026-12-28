using System.Numerics;

namespace MotoChase;

enum TrackKind { Highway, CountryRoad }

/// <summary>The layout of a road and the habits of its traffic. Lanes are counted from the left.</summary>
sealed class Track
{
    public const float LaneWidth = 3.5f;

    public required TrackKind Kind { get; init; }
    public required string Name { get; init; }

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
    public required int StartLane { get; init; }
    public required int TitleLane { get; init; }
    /// <summary>Drivers do not keep to the middle of their lane.</summary>
    public bool CutsCorners { get; init; }
    /// <summary>Beyond this distance from the middle the bike rides on gravel.</summary>
    public float GravelX { get; init; } = float.MaxValue;
    /// <summary>
    /// Beyond this distance lies the dirt of the hard shoulder. Bikes find a clean line, but it slows down fast cars, so
    /// nobody can simply drive past everybody there.
    /// </summary>
    public float ShoulderX { get; init; } = float.MaxValue;
    /// <summary>How strongly the road ahead curves (x) and rises (y) at a given distance.</summary>
    public required Func<double, Vector2> Shape { get; init; }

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

    public Vector2 Bend(double s) => Shape(s) * (float)Math.Clamp(s / 500.0, 0, 1);

    public static readonly Track Highway = new()
    {
        Kind = TrackKind.Highway,
        Name = "Highway",
        LaneSpeed = [35f, 31f, 26.5f, 23f],
        Gaps = [(88f, 40f), (88f, 40f), (88f, 40f), (88f, 40f)],
        WideSeconds = 3.5f,
        RailX = 9.2f,
        ShoulderX = 7.2f,
        FirstHeavyLane = 2,
        HeavyShare = 0.36f,
        HeavySpeed = 25f,
        StartLane = 2,
        TitleLane = 3,
        Shape = s => new Vector2(
            (float)(0.00034 * Math.Sin(s / 610) + 0.00020 * Math.Sin(s / 233 + 1.3)),
            (float)Math.Max(0.00007 * Math.Sin(s / 530 + 2.0) + 0.00004 * Math.Sin(s / 270) + 0.00002, -0.00006)),
    };

    /// <summary>One lane per direction. The trees hide what comes around the next curve.</summary>
    public static readonly Track CountryRoad = new()
    {
        Kind = TrackKind.CountryRoad,
        Name = "Country road",
        LaneSpeed = [-25f, 24.5f],
        Gaps = [(170f, 75f), (95f, 50f)],
        WideSeconds = 1.5f,
        RailX = 4.8f,
        FirstHeavyLane = 0,
        HeavyShare = 0.17f,
        HeavySpeed = 22.8f,
        StartLane = 1,
        TitleLane = 1,
        CutsCorners = true,
        GravelX = 3.4f,
        Shape = s => new Vector2(
            (float)(0.00048 * Math.Sin(s / 330) + 0.00026 * Math.Sin(s / 141 + 0.8)),
            (float)Math.Max(0.00010 * Math.Sin(s / 290 + 2.0) + 0.00006 * Math.Sin(s / 170) + 0.00002, -0.00009)),
    };

    public static Track Of(TrackKind kind) => kind == TrackKind.Highway ? Highway : CountryRoad;
}
