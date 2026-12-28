using System.Numerics;

namespace MotoChase;

/// <summary>
/// The shape of the mountain around the <see cref="MountainRoad"/>. The ground is stretched between the pieces of the road
/// like a cloth, so it always rises from one bend to the next one. Further away the mountain does what it likes. Everything
/// is measured on the map of one lap and goes on in the same way above and below it.
/// </summary>
sealed class MountainTerrain
{
    /// <summary>Half the width of what is flat for the road, and where the ground may be as high or low as it likes.</summary>
    public const float Edge = 5.6f, Slope = 6.9f;
    /// <summary>How far a piece of the road still pulls at the ground.</summary>
    const float Pull = 110f;
    const float BucketSize = 32f, ProfileStep = 10f;
    /// <summary>Height of the ground above the road in a tunnel, at least.</summary>
    const float Cover = 12f;

    /// <summary>A place where the road holds the ground.</summary>
    readonly record struct Pin(Vector3 Place, Vector2 Along, float Slope, RoadBed Bed);

    readonly Vector3 lap = MountainRoad.LapShift;
    readonly List<Pin>[] buckets;
    readonly int columns, rows;
    readonly float left, top;
    /// <summary>The usual height at each place along the way up, ignoring all the zigzag.</summary>
    readonly float[] profile;
    /// <summary>Where the gorge runs below the lower and the upper one of the two straight bridges.</summary>
    readonly Vector3 low, high;
    /// <summary>How far to the south of the start of a lap the crest with the tunnel is.</summary>
    readonly float crest;

    /// <summary>The outermost bends to the west and to the east.</summary>
    public float West { get; }
    public float East { get; }
    /// <summary>The gorge begins at a waterfall and ends far below, where it opens to the valley. Both are places on the way south.</summary>
    public float GorgeStart => high.Z - 36f;
    public float GorgeEnd => low.Z + 430f;

    public MountainTerrain()
    {
        ReadOnlySpan<RoadPoint> points = MountainRoad.Points;
        foreach (RoadPoint p in points) (West, East) = (MathF.Min(West, p.Place.X), MathF.Max(East, p.Place.X));

        (left, top) = (West - Pull - BucketSize, lap.Z - Pull - BucketSize);
        columns = (int)((East - West + 2 * (Pull + BucketSize)) / BucketSize) + 1;
        rows = (int)((-lap.Z + 2 * (Pull + BucketSize)) / BucketSize) + 1;
        buckets = new List<Pin>[columns * rows];
        for (int i = 0; i < buckets.Length; i++) buckets[i] = [];
        for (int i = 0; i < points.Length - 1; i += 2)
        {
            RoadPoint p = points[i];
            Vector3 place = p.Bed == RoadBed.Tunnel ? p.Place + new Vector3(0, Cover, 0) : p.Place;
            var pin = new Pin(place, Vector2.Normalize(new(p.Forward.X, p.Forward.Z)), p.Slope, p.Bed);
            for (int k = -1; k <= 1; k++)
            {
                Vector3 there = place + lap * k;
                int column = (int)((there.X - left) / BucketSize), row = (int)MathF.Floor((there.Z - top) / BucketSize);
                if (row >= 0 && row < rows) buckets[row * columns + column].Add(pin with { Place = there });
            }
        }
        Vector3[] bridges = [.. MountainRoad.Runs(RoadBed.Bridge).Select(run => MountainRoad.Points[(run.From + run.To) / 2])
            .Where(p => p.Curvature == 0f).Select(p => p.Place)];
        (low, high) = (bridges[0], bridges[1]);

        var (from, to) = MountainRoad.Runs(RoadBed.Tunnel)[0];
        crest = (points[from].Place.Z + points[to].Place.Z) / 2f - lap.Z;

        profile = new float[(int)MathF.Ceiling(-lap.Z / ProfileStep)];
        for (int i = 0; i < profile.Length; i++)
        {
            float north = -lap.Z * i / profile.Length, sum = 0f, weight = 0f;
            foreach (RoadPoint p in points[..^1])
                for (int k = -1; k <= 1; k++)
                {
                    float d = (-p.Place.Z - k * lap.Z - north) / 70f;
                    if (MathF.Abs(d) > 3f) continue;
                    float w = MathF.Exp(-d * d / 2f);
                    (sum, weight) = (sum + (p.Place.Y + k * lap.Y) * w, weight + w);
                }
            profile[i] = sum / weight;
        }
    }

    /// <summary>What is known about the ground at a place.</summary>
    /// <param name="Road">Distance to the middle of the closest road, or a lot if there is none.</param>
    /// <param name="RoadHeight">How high that road is.</param>
    /// <param name="Bridge">Distance to the middle of the closest bridge above.</param>
    public readonly record struct Ground(float Height, float Road, float RoadHeight, float Bridge);

    public Ground At(float x, float z)
    {
        // Every lap has the same ground, only higher.
        int k = (int)MathF.Floor(z / lap.Z);
        z -= k * lap.Z;
        Ground g = InLap(x, z);
        return g with { Height = g.Height + k * lap.Y, RoadHeight = g.RoadHeight + k * lap.Y };
    }

    Ground InLap(float x, float z)
    {
        float free = Free(x, z);
        float sum = 0f, weight = 0f, road = 1000f, roadHeight = 0f, bridge = 1000f, bridgeHeight = 0f;
        int column0 = Math.Max(0, (int)((x - Pull - left) / BucketSize)), column1 = Math.Min(columns - 1, (int)((x + Pull - left) / BucketSize));
        int row0 = Math.Max(0, (int)((z - Pull - top) / BucketSize)), row1 = Math.Min(rows - 1, (int)((z + Pull - top) / BucketSize));
        for (int row = row0; row <= row1; row++)
            for (int column = column0; column <= column1; column++)
                foreach (Pin pin in buckets[row * columns + column])
                {
                    var way = new Vector2(x - pin.Place.X, z - pin.Place.Z);
                    float square = way.LengthSquared();
                    if (square >= Pull * Pull) continue;
                    if (pin.Bed == RoadBed.Bridge)
                    {
                        if (square < bridge * bridge) (bridge, bridgeHeight) = (MathF.Sqrt(square), pin.Place.Y);
                        continue;
                    }
                    float fade = 1f - square / (Pull * Pull), w = fade * fade / MathF.Pow(square + 2f, 1.2f);
                    (sum, weight) = (sum + pin.Place.Y * w, weight + w);
                    if (pin.Bed == RoadBed.Tunnel || square > (road + 3f) * (road + 3f)) continue;
                    float along = Math.Clamp(Vector2.Dot(way, pin.Along), -2f, 2f), distance = (way - pin.Along * along).Length();
                    if (distance < road) (road, roadHeight) = (distance, pin.Place.Y + along * pin.Slope);
                }

        const float loose = 0.0012f;
        float height = (sum + free * loose) / (weight + loose);
        height += Rough(x, z) * Util.SmoothStep((road - 12f) / 50f);
        height += Crags(x, z) * Util.SmoothStep((MathF.Min(road, bridge - 6f) - 11f) / 14f);
        height -= Gorge(x, z) * Util.SmoothStep((road - 4f) / 10f);
        // Between the rocks the road has walls on one side and an abyss on the other one.
        float north = z / lap.Z;
        height += (height - roadHeight) * Util.Lerp(0.35f, 1.1f, Util.SmoothStep((north - 0.25f) / 0.35f)) * Util.SmoothStep((17f - road) / 9f);
        // Cut into the slope on one side and built up on the other one.
        height = Util.Lerp(roadHeight, height, road > 900f ? 1f : Util.SmoothStep((road - Edge) / (Slope - Edge)));
        // Nothing grows through a bridge.
        if (bridge < road) height = MathF.Min(height, bridgeHeight - 1.6f + 1.2f * MathF.Max(0f, bridge - 7f));
        return new(height, road, roadHeight, bridge);
    }

    /// <summary>The mountain without any road.</summary>
    float Free(float x, float z)
    {
        float at = z / lap.Z * profile.Length;
        int i = (int)MathF.Floor(at);
        float height = Util.Lerp(Profile(i), Profile(i + 1), at - i);
        // Up to the ridge in the west, down to the next valley in the east.
        float west = MathF.Max(0f, West - 60f - x), east = MathF.Max(0f, x - East - 50f);
        height += 0.1f * west * west / (west + 90f) - 0.4f * east * east / (east + 80f);
        // The tunnel goes through a crest.
        float away = MathF.Min(MathF.Abs(z - crest), MathF.Abs(z - crest - lap.Z));
        return height + Util.SmoothStep(1.1f - away / 115f) * (46f + 18f * Noise(x, 0f, 47f, 0));

        float Profile(int i)
        {
            int k = (int)MathF.Floor((float)i / profile.Length);
            return profile[i - k * profile.Length] + k * lap.Y;
        }
    }

    float Rough(float x, float z) => 9f * Noise(x, z, 71f, 1) + 4.5f * Noise(x, z, 29f, 2) + 1.6f * Noise(x, z, 12f, 3);

    /// <summary>The middle of the gorge.</summary>
    public float GorgeX(float z) =>
        Util.Lerp(high.X, low.X, Util.SmoothStep((z - high.Z) / (low.Z - high.Z))) - 150f * Util.SmoothStep((z - low.Z) / 430f)
            + 12f * MathF.Sin(z / 31f) * Util.SmoothStep((z - high.Z) / 60f);

    /// <summary>How deep the gorge is at a place.</summary>
    float Gorge(float x, float z)
    {
        if (z < GorgeStart || z > GorgeEnd) return 0f;
        float down = (z - GorgeStart) / (GorgeEnd - GorgeStart), wide = 31f + 24f * down + 6f * Noise(x, z, 17f, 4),
            side = 1f - MathF.Abs(x - GorgeX(z)) / wide;
        if (side <= 0f) return 0f;
        return 30f * Util.SmoothStep((z - GorgeStart) / 5f) * Util.SmoothStep((1f - down) / 0.45f) * MathF.Min(1f, 1.5f * Util.SmoothStep(side));
    }

    /// <summary>Rocks that stick out of the slope with steep edges and a flat top. The higher up, the more of them.</summary>
    float Crags(float x, float z)
    {
        float north = z / lap.Z, many = Util.SmoothStep((north - 0.12f) / 0.4f) * Util.SmoothStep((0.985f - north) / 0.05f);
        float edge = 0.62f - 0.4f * many;
        return many * (13f * Util.SmoothStep((Noise(x, z, 58f, 9) + 0.15f * Noise(x, z, 14f, 10) - edge) / 0.16f)
            + 8f * Util.SmoothStep((Noise(x, z, 33f, 11) - edge) / 0.14f));
    }

    /// <summary>Between -1 and 1, without any edges, and the same in every lap.</summary>
    /// <param name="size">Metres between two hills.</param>
    public float Noise(float x, float z, float size, int kind)
    {
        int around = (int)MathF.Round(-lap.Z / size);
        (x, z) = (x / size, z / lap.Z * around);
        int i = (int)MathF.Floor(x), k = (int)MathF.Floor(z);
        float tx = Util.SmoothStep(x - i), tz = Util.SmoothStep(z - k);
        return 2f * Util.Lerp(Util.Lerp(At(i, k), At(i + 1, k), tx), Util.Lerp(At(i, k + 1), At(i + 1, k + 1), tx), tz) - 1f;

        float At(int i, int k) => Util.Hash01(i, (k % around + around) % around, 90 + kind);
    }
}
