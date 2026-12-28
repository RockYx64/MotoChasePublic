using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Builds the slopes of the mountain with everything that grows there. Small squares close to the road, big ones far away.</summary>
sealed class MountainGround
{
    /// <summary>How many small squares make the biggest piece, along one side.</summary>
    const int Biggest = 64;
    /// <summary>How far the ground goes on to the left and to the right of the road.</summary>
    const float Margin = 620f;

    static readonly Color Meadow = new(128, 190, 78, 255), Moss = new(92, 150, 70, 255), Dry = new(158, 164, 92, 255),
        Scree = new(162, 156, 146, 255), Snow = new(222, 232, 248, 255);
    static readonly Color Brown = new(164, 146, 126, 255), Grey = new(136, 138, 148, 255);

    readonly MountainTerrain terrain;
    readonly MountainProps props;
    readonly Action<MeshBuilder> keep;
    /// <summary>Length of a small square.</summary>
    readonly float size;
    readonly int columns, rows;
    readonly float left;
    readonly MountainTerrain.Ground[] known;
    readonly bool[] isKnown;
    readonly Vector3 sun = Lighting.Day.SunDirection;
    readonly Vector3[] tunnel;

    public MountainGround(MountainTerrain terrain, MountainProps props, Action<MeshBuilder> keep)
    {
        (this.terrain, this.props, this.keep) = (terrain, props, keep);
        float lap = -MountainRoad.LapShift.Z;
        rows = (int)MathF.Round(lap / (4.2f * Biggest)) * Biggest;
        size = lap / rows;
        columns = (int)MathF.Ceiling((terrain.East - terrain.West + 2f * Margin) / (size * Biggest)) * Biggest;
        left = (terrain.West + terrain.East) / 2f - columns * size / 2f;
        known = new MountainTerrain.Ground[(columns + 1) * rows];
        isKnown = new bool[known.Length];
        tunnel = [.. MountainRoad.Runs(RoadBed.Tunnel).SelectMany(run => MountainRoad.Points[run.From..run.To].ToArray()).Select(p => p.Place)];
    }

    public void Build()
    {
        for (int row = 0; row < rows; row += Biggest)
            for (int column = 0; column < columns; column += Biggest) Split(column, row, Biggest);
    }

    /// <summary>The ground at a corner of the small squares, counted from the west and from the south.</summary>
    MountainTerrain.Ground At(int column, int row)
    {
        column = Math.Clamp(column, 0, columns);
        int lap = (int)MathF.Floor((float)row / rows), i = (row - lap * rows) * (columns + 1) + column;
        if (!isKnown[i]) (known[i], isKnown[i]) = (terrain.At(left + column * size, -(row - lap * rows) * size), true);
        MountainTerrain.Ground g = known[i];
        float up = lap * MountainRoad.LapShift.Y;
        return g with { Height = g.Height + up, RoadHeight = g.RoadHeight + up };
    }

    /// <summary>Along the road the exact ground is built together with it, so here it stays hidden below that.</summary>
    Vector3 Corner(int column, int row)
    {
        MountainTerrain.Ground g = At(column, row);
        // A steep one needs more room, or it would come out in front of the wall.
        float steep = 0.5f * MathF.Max(0f, g.Height - g.RoadHeight) * Util.SmoothStep((10.5f - g.Road) / 3f);
        float height = g.Road < MountainTerrain.Slope ? MathF.Min(g.Height, g.RoadHeight) - 2.5f
            : g.Height - steep - 1.4f * Util.SmoothStep((12f - g.Road) / 2f);
        return new(left + column * size, height, -row * size);
    }

    /// <summary>Goes on with smaller pieces as long as there is a road nearby.</summary>
    void Split(int column, int row, int count)
    {
        float close = float.MaxValue;
        int half = count / 2;
        for (int k = 0; k <= 4; k++)
            for (int i = 0; i <= 4; i++)
            {
                MountainTerrain.Ground g = At(column + i * count / 4, row + k * count / 4);
                close = MathF.Min(close, MathF.Min(g.Road, g.Bridge));
            }
        if (count > 16 && close < 75f + count * size * 0.2f)
        {
            foreach (int k in (int[])[0, half])
                foreach (int i in (int[])[0, half]) Split(column + i, row + k, half);
            return;
        }
        Build(column, row, count, count / 16);
    }

    void Build(int column, int row, int count, int step)
    {
        var b = new MeshBuilder();
        for (int k = row; k < row + count; k += step)
            for (int i = column; i < column + count; i += step)
            {
                Vector3 p00 = Corner(i, k), p10 = Corner(i + step, k), p01 = Corner(i, k + step), p11 = Corner(i + step, k + step);
                if (step == 1 && InTunnel((p00 + p11) / 2f, MathF.Min(MathF.Min(p00.Y, p10.Y), MathF.Min(p01.Y, p11.Y)))) continue;
                // Folded along the shorter diagonal, which gives rounder hills.
                if (MathF.Abs(p00.Y - p11.Y) < MathF.Abs(p10.Y - p01.Y))
                {
                    Facet(b, p00, p10, p11);
                    Facet(b, p00, p11, p01);
                }
                else
                {
                    Facet(b, p00, p10, p01);
                    Facet(b, p10, p11, p01);
                }
            }
        // Pieces with squares of different sizes do not fit exactly, so they get an apron.
        for (int i = 0; i < count; i += step)
        {
            Apron(Corner(column + i, row), Corner(column + i + step, row));
            Apron(Corner(column + i + step, row + count), Corner(column + i, row + count));
            Apron(Corner(column, row + i + step), Corner(column, row + i));
            Apron(Corner(column + count, row + i), Corner(column + count, row + i + step));
        }
        if (step <= 4) Plant(b, column, row, count, step);
        keep(b);

        void Apron(Vector3 p, Vector3 q)
        {
            if (step == 1) return;
            Vector3 down = new(0, step * size * 0.35f, 0);
            b.Quad(p - down, q - down, q, p, Shade((p + q) / 2f, Vector3.UnitY));
        }
    }

    /// <summary>Trees, rocks and flowers, where they have room.</summary>
    void Plant(MeshBuilder b, int column, int row, int count, int step)
    {
        for (int k = row; k < row + count; k += step)
            for (int i = column; i < column + count; i += step)
                for (int n = 0; n < (step == 4 ? 4 : step); n++)
                {
                    float Chance(int kind) => Util.Hash01(i * 4 + n, k, 100 + kind);
                    float x = left + (i + step * Chance(0)) * size, z = -(k + step * Chance(1)) * size;
                    MountainTerrain.Ground g = terrain.At(x, z);
                    if (g.Road < 8.5f || g.Bridge < 10f || props.Cleared(x, z)) continue;
                    if (z > terrain.GorgeStart - 140f && z < terrain.GorgeEnd - 60f && MathF.Abs(x - terrain.GorgeX(z)) < 8f) continue;
                    var place = new Vector3(x, g.Height, z);
                    MountainTerrain.Ground east = At(i + step, k), west = At(i, k), north = At(i, k + step);
                    var normal = Vector3.Normalize(new(west.Height - east.Height, step * size, north.Height - west.Height));
                    float zone = Zone(place) + 0.04f * terrain.Noise(x, z, 53f, 7), thick = terrain.Noise(x, z, 61f, 8), kind = Chance(2), big = Chance(3);
                    bool close = g.Road < 30f || g.Bridge < 30f;

                    // The forest starts above the alp and ends below the rocks.
                    float wood = Util.SmoothStep((zone - 0.2f) / 0.1f) * Util.SmoothStep((0.66f - zone) / 0.12f);
                    float trees = Util.Lerp(0.05f, 0.42f, wood) * (thick > -0.25f ? 1f : 0.25f) * (zone > 0.8f ? 0.5f : 1f);
                    if (normal.Y < 0.66f || g.Road < 10.5f) trees = 0f;
                    b.Transform = Matrix4x4.CreateRotationY(MathF.Tau * Chance(4)) * Matrix4x4.CreateTranslation(place);
                    if (kind < trees)
                    {
                        float light = Sunlight(place + new Vector3(0, 4f, 0));
                        if (zone < 0.3f && big < 0.55f) MountainModels.LeafTree(b, Util.Lerp(4.5f, 8f, Chance(5)), 0.7f * Chance(6), close);
                        else MountainModels.Fir(b, Util.Lerp(5.5f, 12.5f, Chance(5)) * (zone > 0.6f ? 0.7f : 1f), 1f - 0.75f * light * Chance(6),
                            Util.SmoothStep((zone - 0.72f) / 0.08f), close);
                        continue;
                    }
                    if (step > 1) continue;
                    float rocks = Util.Lerp(0.015f, 0.1f, Util.SmoothStep((zone - 0.4f) / 0.3f)) * (normal.Y < 0.75f ? 1.6f : 1f);
                    if (kind > 1f - rocks)
                    {
                        float size = Util.Lerp(0.4f, 2.2f, big * big * big) * (g.Road < 13f ? 0.5f : 1f);
                        MountainModels.Rock(b, new(0, size * 0.25f, 0), new Vector3(1.2f, 0.85f, 1f) * size, i * 31 + k, Shade(place, new(0, 0.5f, 0)),
                            zone > 0.74f ? Snow : zone < 0.5f ? Moss : null);
                    }
                    else if (kind > 0.93f - rocks && zone < 0.62f)
                    {
                        float size = Util.Lerp(0.5f, 1.1f, big);
                        MountainModels.Rock(b, new(0, size * 0.4f, 0), new Vector3(1.1f, 0.8f, 1f) * size, i * 17 + k,
                            Util.Mix(new(84, 148, 66, 255), new(118, 170, 78, 255), Chance(6)));
                    }
                    else if (g.Road < 24f && zone < 0.36f && kind > 0.6f) MountainModels.Flowers(b, i * 13 + k);
                }
        b.Transform = Matrix4x4.Identity;
    }

    void Facet(MeshBuilder b, Vector3 p, Vector3 q, Vector3 r)
    {
        Color color = Shade((p + q + r) / 3f, Vector3.Normalize(Vector3.Cross(q - p, r - p)));
        b.Triangle(p, q, r, color);
    }

    /// <summary>The tunnel needs a hole in the mountain to go in and out. The gate hides its edges.</summary>
    bool InTunnel(Vector3 middle, float lowest)
    {
        foreach (Vector3 p in tunnel)
            foreach (int lap in (int[])[0, -1])
            {
                Vector3 there = p + MountainRoad.LapShift * lap;
                if (new Vector2(there.X - middle.X, there.Z - middle.Z).LengthSquared() < 72f && lowest < there.Y + 7.4f) return true;
            }
        return false;
    }

    /// <summary>What the ground looks like: grass at the bottom of a lap, snow at the top, and rock wherever it is steep.</summary>
    /// <param name="normal">Points away from the ground.</param>
    public Color Shade(Vector3 p, Vector3 normal)
    {
        float height = Zone(p) + 0.05f * terrain.Noise(p.X, p.Z, 37f, 5);
        float grain = terrain.Noise(p.X, p.Z, 9f, 6);
        Color ground = height < 0.34f ? Util.Mix(Meadow, Moss, Util.SmoothStep((height - 0.2f) / 0.14f))
            : height < 0.62f ? Util.Mix(Moss, Dry, Util.SmoothStep((height - 0.46f) / 0.14f))
            : Util.Mix(Dry, Scree, Util.SmoothStep((height - 0.62f) / 0.1f));
        Color rock = Util.Mix(Brown, Grey, Util.SmoothStep((height - 0.3f) / 0.4f));
        float steep = Util.SmoothStep((0.80f - normal.Y + 0.05f * grain) / 0.12f);
        // Snow does not stay where it is steep either.
        float snow = Util.SmoothStep((height - 0.76f) / 0.05f) * Util.SmoothStep((normal.Y - 0.62f + 0.06f * grain) / 0.1f);
        Color color = Util.Mix(Util.Mix(ground, rock, steep), Snow, snow);
        float light = (1f + 0.05f * grain) * (0.68f + 0.32f * Sunlight(p));
        // Shadows are a little blue.
        return new((byte)MathF.Min(255f, color.R * light), (byte)MathF.Min(255f, color.G * light), (byte)(color.B * MathF.Min(1f, light * 1.05f)), (byte)255);
    }

    /// <summary>How far up a place is within its lap, from 0 behind one tunnel to 1 above the next one.</summary>
    public static float Zone(Vector3 p)
    {
        float north = p.Z / MountainRoad.LapShift.Z;
        return north - MathF.Floor(north);
    }

    /// <summary>0 where another part of the mountain is in front of the sun.</summary>
    public float Sunlight(Vector3 p)
    {
        float light = 1f;
        for (float t = 7f; t < 150f; t *= 1.35f)
        {
            Vector3 q = p + sun * t;
            float above = q.Y + 0.6f - At((int)MathF.Round((q.X - left) / size), (int)MathF.Round(-q.Z / size)).Height;
            light = MathF.Min(light, 0.5f + above / (0.12f * t));
        }
        return Util.SmoothStep(light);
    }
}
