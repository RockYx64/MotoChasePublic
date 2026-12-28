using System.Numerics;

namespace MotoChase;

/// <summary>What carries the mountain road at a place.</summary>
enum RoadBed { Ground, Gallery, Bridge, Tunnel }

/// <summary>A place on the mountain road as seen on a map: x to the east, y up, z to the south.</summary>
/// <param name="Heading">Direction of the road in radians, 0 is north (-z) and a quarter turn is east.</param>
readonly record struct RoadPoint(Vector3 Place, float Heading, float Slope, float Curvature, RoadBed Bed)
{
    public Vector3 Forward => new(MathF.Sin(Heading) * MathF.Cos(Slope), MathF.Sin(Slope), -MathF.Cos(Heading) * MathF.Cos(Slope));
    public Vector3 Right => new(MathF.Cos(Heading), 0f, MathF.Sin(Heading));
}

/// <summary>
/// Where the mountain pass goes. The road is laid out in advance as a list of straights and bends, called a lap. At its end
/// the road disappears into a tunnel and comes out on the next alp, where everything starts again one mountain higher.
/// </summary>
static class MountainRoad
{
    /// <summary>Metres between two known points. <see cref="RoadPath"/> has the same ones, so both draw exactly the same road.</summary>
    public const int Step = 2;
    /// <summary>How steep the road is, in radians: usually, in the hairpins and where it takes a rest.</summary>
    const float Climb = 0.09f, Hairpin = 0.06f, Gentle = 0.05f;

    /// <param name="Turn">How far a bend turns to the right, in degrees; 0 for a straight.</param>
    /// <param name="Size">Length of a straight or radius of a bend, in metres.</param>
    readonly record struct Part(float Turn, float Size, float Climb = MountainRoad.Climb, RoadBed Bed = RoadBed.Ground)
    {
        float Arc => MathF.Abs(Turn) * MathF.PI / 180f * Size;
        /// <summary>A bend tightens and opens over this distance, so nobody has to jerk the handlebar.</summary>
        float Ease => MathF.Min(0.3f * Size + 11f, 0.5f * Arc);
        public float Length => Turn == 0f ? Size : Arc + Ease;

        public float Curvature(float along) =>
            Turn == 0f ? 0f : MathF.CopySign(Util.SmoothStep(MathF.Min(along, Length - along) / Ease), Turn) / Size;
    }

    static readonly Part[] layout =
    [
        // The alp behind the tunnel.
        new(0, 125, Gentle), new(83, 50), new(0, 30), new(-32, 75), new(36, 75), new(0, 55),
        new(-173, 16, Hairpin), new(0, 55), new(24, 80), new(-28, 80), new(0, 45),
        new(174, 15, Hairpin), new(0, 110), new(-172, 14, Hairpin), new(0, 105), new(173, 15, Hairpin), new(0, 45), new(-26, 60), new(24, 60), new(0, 40),
        new(-168, 16, Hairpin),
        // Fast to the west, across the gorge.
        new(0, 50), new(22, 130), new(-31, 130), new(0, 25), new(0, 110, Gentle, RoadBed.Bridge), new(0, 25), new(9, 220), new(0, 65),
        // Up through the forest.
        new(171, 16, Hairpin), new(0, 95), new(-173, 14, Hairpin), new(0, 90), new(174, 14, Hairpin), new(0, 105), new(-173, 14, Hairpin),
        new(0, 75), new(26, 60), new(-25, 60), new(0, 40),
        new(173, 15, Hairpin), new(0, 130), new(-172, 14, Hairpin), new(0, 60), new(22, 70), new(-24, 70), new(0, 45), new(171, 17, Hairpin),
        // Fast back to the east above the waterfall, then a loop that crosses over itself.
        new(0, 60), new(-24, 130), new(24, 130), new(0, EastLeg), new(12, 200), new(0, 25), new(0, 70, Gentle, RoadBed.Bridge), new(0, 25), new(-14, 200),
        new(0, 40), new(-22, 130), new(26, 130), new(0, 50),
        new(30, 40, 0.07f), new(255, 23, 0.084f, RoadBed.Bridge), new(0, 26, 0.07f, RoadBed.Bridge), new(-96, 28, Hairpin, RoadBed.Bridge),
        // Between the rocks.
        new(0, 80), new(26, 75), new(-28, 75), new(0, 40),
        new(173, 14, Hairpin), new(0, 105), new(-173, 14, Hairpin), new(0, 8), new(0, 90, Climb, RoadBed.Gallery), new(0, 8), new(173, 15, Hairpin),
        new(0, 70), new(-24, 65), new(23, 65), new(0, 45), new(-172, 16, Hairpin),
        // Through the snow to the tunnel.
        new(0, 60), new(20, 110), new(-22, 110), new(0, 60),
        new(174, 14, Hairpin), new(0, 100), new(-173, 14, Hairpin), new(0, 115), new(172, 15, Hairpin), new(0, 90), new(-170, 16, Hairpin),
        new(0, 80), new(82, 40, Hairpin), new(0, 24, Gentle), new(0, TunnelLeg, Gentle, RoadBed.Tunnel), new(0, 20, Gentle),
    ];

    /// <summary>These two are stretched a little, so the end of a lap fits exactly to the start of the next one.</summary>
    const float EastLeg = 121, TunnelLeg = 151;

    /// <summary>One for every metre of a lap, and once more the first one.</summary>
    static readonly float[] curvature, slope;
    static readonly RoadPoint[] points;

    /// <summary>Metres until everything repeats.</summary>
    public static double Lap { get; }
    /// <summary>From a place to the same one a lap further on: straight to the north and up.</summary>
    public static Vector3 LapShift { get; }
    /// <summary>The road of one lap, <see cref="Step"/> metres apart. The last point is the first one of the next lap.</summary>
    public static ReadOnlySpan<RoadPoint> Points => points;

    static MountainRoad()
    {
        float extra = 0f;
        do
        {
            Part[] parts = [.. layout.Select(p => p.Size == EastLeg ? p with { Size = EastLeg + extra } : p)];
            // Whole pieces of road only.
            float length = parts.Sum(p => p.Length), whole = MathF.Ceiling(length / Scenery.ChunkLength) * Scenery.ChunkLength;
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].Size == TunnelLeg) parts[i] = parts[i] with { Size = TunnelLeg + whole - length };
            (curvature, slope, RoadBed[] beds) = Measure(parts, (int)whole);
            points = Walk(curvature, slope, beds);
            extra -= points[^1].Place.X;
        }
        while (MathF.Abs(points[^1].Place.X) > 0.01f);
        Lap = curvature.Length - 1;
        LapShift = points[^1].Place with { X = 0f };
    }

    static (float[], float[], RoadBed[]) Measure(Part[] parts, int metres)
    {
        var (curvature, climb, beds) = (new float[metres + 1], new float[metres + 1], new RoadBed[metres + 1]);
        int part = 0;
        float start = 0f;
        for (int i = 0; i <= metres; i++)
        {
            while (part < parts.Length - 1 && i >= start + parts[part].Length) start += parts[part++].Length;
            (curvature[i], climb[i], beds[i]) = (parts[part].Curvature(i - start), parts[part].Climb, parts[part].Bed);
        }

        // After a lap the road goes exactly the same way again. Only the middles of the steps matter for that.
        double turn = 0, all = 0;
        for (int i = 1; i < metres; i += Step) (turn, all) = (turn + curvature[i] * Step, all + Math.Abs(curvature[i]) * Step);
        float correction = (float)((Math.Round(turn / Math.Tau) * Math.Tau - turn) / all);
        for (int i = 0; i <= metres; i++) curvature[i] += MathF.Abs(curvature[i]) * correction;

        // Nobody likes a kink in the road either.
        const int smooth = 16;
        var slope = new float[metres + 1];
        for (int i = 0; i <= metres; i++)
        {
            for (int k = -smooth; k <= smooth; k++) slope[i] += climb[((i + k) % metres + metres) % metres] * (smooth + 1 - Math.Abs(k));
            slope[i] /= (smooth + 1) * (smooth + 1);
        }
        return (curvature, slope, beds);
    }

    /// <summary>The same steps that <see cref="RoadPath.Follow"/> takes.</summary>
    static RoadPoint[] Walk(float[] curvature, float[] slope, RoadBed[] beds)
    {
        var points = new RoadPoint[(curvature.Length - 1) / Step + 1];
        double x = 0, y = 0, z = 0, heading = 0;
        for (int i = 0; i < points.Length; i++)
        {
            int s = i * Step;
            points[i] = new(new((float)x, (float)y, (float)z), (float)Math.IEEERemainder(heading, Math.Tau), slope[s], curvature[s], beds[s]);
            if (i == points.Length - 1) break;
            double half = curvature[s + 1] * Step / 2.0, along = Math.Cos(slope[s + 1]) * Step;
            x += Math.Sin(heading + half) * along;
            y += Math.Sin(slope[s + 1]) * Step;
            z -= Math.Cos(heading + half) * along;
            heading += 2 * half;
        }
        return points;
    }

    /// <summary>The pieces of a lap with this bed, as numbers of their first point and the first one behind them.</summary>
    public static List<(int From, int To)> Runs(RoadBed bed)
    {
        var runs = new List<(int, int)>();
        for (int i = 0; i < points.Length - 1; i++)
        {
            if (points[i].Bed != bed) continue;
            int from = i;
            while (i < points.Length - 1 && points[i].Bed == bed) i++;
            runs.Add((from, i));
        }
        return runs;
    }

    public static float Curvature(double s) => Look(curvature, s);

    public static float Slope(double s) => Look(slope, s);

    static float Look(float[] table, double s)
    {
        s -= Math.Floor(s / Lap) * Lap;
        int i = Math.Min((int)s, table.Length - 2);
        return Util.Lerp(table[i], table[i + 1], (float)(s - i));
    }

    public static float Heading(double s) => At(s, out _).Heading;

    /// <param name="lap">How many laps the road has already gone up before.</param>
    /// <returns>The place on the map of a single lap.</returns>
    public static RoadPoint At(double s, out int lap)
    {
        lap = (int)Math.Floor(s / Lap);
        s -= lap * Lap;
        int i = Math.Min((int)(s / Step), points.Length - 2);
        float rest = (float)(s - i * Step);
        RoadPoint a = points[i];
        float half = Look(curvature, i * Step + rest / 2) * rest / 2, slope = Look(MountainRoad.slope, i * Step + rest / 2);
        Vector3 way = (a with { Heading = a.Heading + half, Slope = slope }).Forward * rest;
        return new(a.Place + way, a.Heading + 2f * half, Slope(s), Curvature(s), a.Bed);
    }
}
