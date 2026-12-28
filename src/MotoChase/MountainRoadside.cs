using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Builds the mountain road itself and what belongs to it: walls, rails, viaducts, galleries and the tunnel.</summary>
sealed class MountainRoadside
{
    /// <summary>What keeps the vehicles on the road.</summary>
    enum Barrier { None, Rock, Wood, Metal, Blocks, Parapet }

    /// <summary>Points of the road in one piece of it.</summary>
    const int Points = (int)Scenery.ChunkLength / MountainRoad.Step;
    /// <summary>How far to the side of the road the ground is built together with it.</summary>
    const float Near = 8.7f, Far = 11f;
    /// <summary>Thickness of the bridges below the road.</summary>
    const float Deck = 0.9f;

    static readonly Color Asphalt = new(84, 86, 95, 255), Line = new(244, 244, 238, 255), Gravel = new(166, 156, 138, 255);
    static readonly Color Stone = new(176, 168, 154, 255), DarkStone = new(150, 143, 132, 255), Concrete = new(196, 194, 188, 255);
    static readonly Color Wood = new(164, 120, 80, 255), DarkWood = new(116, 82, 56, 255);

    static readonly float railX = Track.Mountain.RailX, gravelX = Track.Mountain.GravelX;

    readonly MountainTerrain terrain;
    readonly MountainGround ground;
    readonly Action<MeshBuilder> keep;
    readonly int count = MountainRoad.Points.Length - 1;
    /// <summary>What is at each point of the road, first on the left and then on the right.</summary>
    readonly Barrier[][] barriers;

    /// <summary>The arrows in the hairpins, which light up in the headlight: where they are and where they point to.</summary>
    public List<(Matrix4x4 Place, int Way)> Arrows { get; } = [];

    public MountainRoadside(MountainTerrain terrain, MountainGround ground, Action<MeshBuilder> keep)
    {
        (this.terrain, this.ground, this.keep) = (terrain, ground, keep);
        barriers = [.. Util.Sides.Select(Barriers)];
    }

    public void Build()
    {
        for (int from = 0; from < count; from += Points)
        {
            var b = new MeshBuilder();
            for (int i = from; i < from + Points; i++)
            {
                Surface(b, i);
                foreach (int side in Util.Sides)
                {
                    if (Point(i).Bed is RoadBed.Ground or RoadBed.Gallery) Verge(b, i, side);
                    Fence(b, i, side);
                    if (i % 6 == 0) Post(b, i, side);
                }
            }
            keep(b);
        }
        Hairpins();
        foreach (var (from, to) in MountainRoad.Runs(RoadBed.Bridge)) Viaduct(from, to);
        foreach (var (from, to) in MountainRoad.Runs(RoadBed.Tunnel)) Tunnel(from, to);
        foreach (var (from, to) in MountainRoad.Runs(RoadBed.Gallery)) Gallery(from, to);
    }

    /// <summary>A point of the road. Beyond the end of the lap it goes on with the next one.</summary>
    RoadPoint Point(int i)
    {
        int lap = (int)MathF.Floor((float)i / count);
        RoadPoint p = MountainRoad.Points[i - lap * count];
        return p with { Place = p.Place + MountainRoad.LapShift * lap };
    }

    /// <summary>A place beside the road: x to the right, y up.</summary>
    Vector3 At(int i, float x, float y = 0f)
    {
        RoadPoint p = Point(i);
        return p.Place + p.Right * x + new Vector3(0f, y, 0f);
    }

    /// <summary>For things that stand upright beside the road and face along it.</summary>
    static Matrix4x4 Upright(RoadPoint p) => Matrix4x4.CreateRotationY(-p.Heading) * Matrix4x4.CreateTranslation(p.Place);

    MountainTerrain.Ground Ground(int i, float x)
    {
        Vector3 p = At(i, x);
        return terrain.At(p.X, p.Z);
    }

    Barrier[] Barriers(int side)
    {
        var found = new Barrier[count];
        for (int i = 0; i < count; i++)
        {
            RoadPoint p = Point(i);
            float rise = Ground(i, side * Near).Height - p.Place.Y, zone = MountainGround.Zone(p.Place);
            found[i] = p.Bed switch
            {
                RoadBed.Bridge => Barrier.Parapet,
                RoadBed.Tunnel => Barrier.None,
                _ => rise > 1.5f ? Barrier.Rock : zone < 0.27f ? Barrier.Wood : zone < 0.56f ? Barrier.Metal : zone < 0.8f ? Barrier.Blocks : Barrier.Metal,
            };
        }
        // Nobody builds a rail that is only two metres long.
        var smooth = new Barrier[count];
        for (int i = 0; i < count; i++)
        {
            smooth[i] = found[i];
            if (found[i] is Barrier.Parapet or Barrier.None) continue;
            smooth[i] = Enumerable.Range(i - 4, 9).Select(k => found[(k + count) % count]).Where(b => b is not (Barrier.Parapet or Barrier.None))
                .GroupBy(b => b).MaxBy(g => g.Count())!.Key;
        }
        return smooth;
    }

    void Strip(MeshBuilder b, int i, float x0, float x1, Color c, float y0 = 0f, float y1 = 0f) =>
        b.Quad(At(i, x0, y0), At(i, x1, y1), At(i + 1, x1, y1), At(i + 1, x0, y0), c);

    void Surface(MeshBuilder b, int i)
    {
        RoadPoint p = Point(i);
        // The road is patched after every winter.
        Color asphalt = Util.Mix(Asphalt, new(98, 99, 106, 255), Util.Hash01((int)MathF.Floor(i / 6f), 70) * 0.7f);
        const float dash = 0.07f, edge = Track.LaneWidth;
        bool line = MathF.Abs(p.Curvature) > 0.02f || i % 5 < 2;
        Color shoulder = p.Bed is RoadBed.Bridge or RoadBed.Tunnel ? asphalt : i % 2 == 0 ? Gravel : Util.Mix(Gravel, Palette.Black, 0.07f);
        Strip(b, i, -railX - 0.25f, -gravelX, shoulder);
        Strip(b, i, -gravelX, -edge - 0.07f, asphalt);
        Strip(b, i, -edge - 0.07f, -edge + 0.07f, Line);
        Strip(b, i, -edge + 0.07f, -dash, asphalt);
        Strip(b, i, -dash, dash, line ? Line : asphalt);
        Strip(b, i, dash, edge - 0.07f, asphalt);
        Strip(b, i, edge - 0.07f, edge + 0.07f, Line);
        Strip(b, i, edge + 0.07f, gravelX, asphalt);
        Strip(b, i, gravelX, railX + 0.25f, shoulder);
    }

    /// <summary>The wall or the slope right beside the road.</summary>
    void Verge(MeshBuilder b, int i, int side)
    {
        float inner = railX + 0.25f;
        Span<Vector3> now = [At(i, side * inner), Wall(i), Hill(i, MountainTerrain.Slope), Hill(i, Near), Hill(i, Far) - new Vector3(0, 1.3f, 0)];
        Span<Vector3> next = [At(i + 1, side * inner), Wall(i + 1), Hill(i + 1, MountainTerrain.Slope), Hill(i + 1, Near),
            Hill(i + 1, Far) - new Vector3(0, 1.3f, 0)];
        float rise = (now[2].Y - now[0].Y + next[2].Y - next[0].Y) / 2f;
        for (int k = 0; k + 1 < now.Length; k++)
        {
            Vector3 middle = (now[k] + now[k + 1] + next[k] + next[k + 1]) / 4f;
            Vector3 normal = Vector3.Normalize(Vector3.Cross(next[k + 1] - now[k], next[k] - now[k + 1]) * side);
            Color color = ground.Shade(middle, normal);
            // Below the road the slope is held by a wall of big stones.
            if (k < 2 && rise < -0.8f) color = Tint(Util.Mix(Stone, DarkStone, Util.Hash01(i, k, 71)), 0.7f + 0.3f * ground.Sunlight(middle));
            if (side > 0) b.Quad(now[k], now[k + 1], next[k + 1], next[k], color);
            else b.Quad(now[k + 1], now[k], next[k], next[k + 1], color);
        }

        Vector3 Hill(int i, float x)
        {
            Vector3 p = At(i, side * x);
            return p with { Y = terrain.At(p.X, p.Z).Height };
        }

        // Steep, but not quite upright, and rough where it is rock.
        Vector3 Wall(int i)
        {
            Vector3 foot = At(i, side * (inner + 0.12f)), top = Hill(i, MountainTerrain.Slope);
            float up = top.Y - foot.Y;
            if (up <= 0f) return foot + new Vector3(0, up * 0.75f, 0);
            float rough = (Util.Hash01((i % count + count) % count, side, 72) - 0.3f) * MathF.Min(0.6f, up * 0.2f);
            return At(i, side * (inner + 0.35f + rough), up * 0.62f);
        }
    }

    static Color Tint(Color c, float light) => new((byte)(c.R * light), (byte)(c.G * light), (byte)(c.B * light), (byte)255);

    void Fence(MeshBuilder b, int i, int side)
    {
        Barrier kind = barriers[side < 0 ? 0 : 1][i];
        if (kind is Barrier.None or Barrier.Rock) return;
        // Everything stands between this point and the next one.
        float x = side * (railX + 0.12f);
        Vector3 from = At(i, x), to = At(i + 1, x), way = to - from;
        float length = new Vector2(way.X, way.Z).Length();
        b.Transform = Matrix4x4.CreateRotationX(MathF.Atan2(way.Y, length)) * Matrix4x4.CreateRotationY(MathF.Atan2(-way.X, -way.Z))
            * Matrix4x4.CreateTranslation((from + to) / 2f);
        length = way.Length() + 0.03f;
        switch (kind)
        {
            case Barrier.Wood:
                foreach (float y in (float[])[0.42f, 0.8f]) b.Box(new(0, y, 0), new(0.1f, 0.17f, length), Wood);
                if (i % 2 == 0) b.Box(new(side * 0.1f, 0.3f, 0), new(0.16f, 1.2f, 0.16f), DarkWood);
                break;
            case Barrier.Metal:
                b.Box(new(0, 0.66f, 0), new(0.08f, 0.3f, length), Palette.Metal);
                b.Box(new(side * -0.05f, 0.66f, 0), new(0.05f, 0.09f, length), Palette.White);
                if (i % 2 == 0) b.Box(new(side * 0.1f, 0.2f, 0), new(0.1f, 1.1f, 0.14f), Palette.DarkMetal);
                break;
            case Barrier.Blocks:
                b.Frustum(new(side * 0.06f, -0.3f, 0), new(0.5f, 1.35f), new(0.4f, 1.25f), 1.02f,
                    Util.Mix(Stone, Palette.White, 0.45f + 0.3f * Util.Hash01(i, side, 73)));
                break;
            default:
                b.Box(new(side * 0.12f, 0.35f, 0), new(0.42f, 0.9f, length), Stone);
                b.Box(new(side * 0.12f, 0.86f, 0), new(0.56f, 0.12f, length), Util.Mix(Stone, Palette.White, 0.35f));
                break;
        }
        b.Transform = Matrix4x4.Identity;
    }

    /// <summary>Posts with reflectors, and high up long poles for the snow plough.</summary>
    void Post(MeshBuilder b, int i, int side)
    {
        RoadPoint p = Point(i);
        if (p.Bed is RoadBed.Bridge or RoadBed.Tunnel || barriers[side < 0 ? 0 : 1][i] == Barrier.Rock) return;
        b.Transform = Upright(p);
        float x = side * (railX + 0.6f);
        b.Box(new(x, 0.35f, 0), new(0.14f, 1.5f, 0.14f), Palette.White);
        b.Box(new(x, 0.9f, 0), new(0.15f, 0.22f, 0.15f), Palette.Black);
        if (MountainGround.Zone(p.Place) > 0.72f)
            for (int k = 0; k < 4; k++)
                b.Cylinder(new(x, 1.1f + k * 0.55f, 0), new(x, 1.65f + k * 0.55f, 0), 0.045f, 0.045f, 5, k % 2 == 0 ? Palette.Orange : Palette.White);
        b.Transform = Matrix4x4.Identity;
    }

    /// <summary>Arrows along the outside of every hairpin, and a sign in front of it that counts them.</summary>
    void Hairpins()
    {
        int number = 0;
        for (int i = 1; i < count; i++)
        {
            if (!Tight(i) || Tight(i - 1)) continue;
            int from = i, outside = Point(i).Curvature > 0f ? -1 : 1;
            while (Tight(i)) i++;
            if (Point(i).Bed == RoadBed.Bridge || Point(from).Bed == RoadBed.Bridge) continue;
            var b = new MeshBuilder();
            for (int k = from; k <= i; k += 3)
            {
                RoadPoint p = Point(k);
                // Turned towards those who come up the road, and a little less towards the others.
                b.Transform = Matrix4x4.CreateTranslation(outside * (railX + 1.05f), 0f, 0f) * Upright(p with { Heading = p.Heading - outside * 0.25f });
                MountainModels.Arrows(b, -outside);
                Arrows.Add((b.Transform, -outside));
            }
            number++;
            b.Transform = Matrix4x4.CreateTranslation(railX + 1.3f, 0f, 0f) * Upright(Point(from - 12));
            // There were supposed to be twelve of them.
            MountainModels.Sign(b, new(52, 88, 160, 255), Palette.White, "BEND", $"{number} OF 12");
            keep(b);
        }

        bool Tight(int i) => MathF.Abs(Point(i).Curvature) > 0.042f;
    }

    /// <summary>A stone bridge on high arches, straight or in a circle.</summary>
    void Viaduct(int from, int to)
    {
        // The pillars stand about as far apart as eight points of the road, but never on the road below.
        int spans = Math.Max(1, (int)MathF.Round((to - from) / 7f));
        var pillars = new List<int>();
        for (int k = 0; k <= spans; k++)
        {
            int i = from + (to - from) * k / spans;
            if (k == 0 || k == spans || Ground(i, 0f).Road > 9.5f) pillars.Add(i);
        }

        const float half = 5.75f;
        for (int k = 0; k + 1 < pillars.Count; k++)
        {
            var b = new MeshBuilder();
            int start = pillars[k], end = pillars[k + 1];
            // A road passes below: there the bridge is flat to leave more room.
            bool wide = end - start > 9;
            for (int i = start; i < end; i++)
            {
                float a0 = Arch(i), a1 = Arch(i + 1);
                foreach (int side in Util.Sides)
                {
                    Vector3 p0 = At(i, side * half), p1 = At(i + 1, side * half);
                    Color stone = Util.Mix(Stone, DarkStone, Util.Hash01(i, side, 74));
                    b.QuadOut(p0, p1, p1 - new Vector3(0, a1, 0), p0 - new Vector3(0, a0, 0), At(i, 0f, -0.4f), stone);
                }
                b.QuadOut(At(i, -half, -a0), At(i, half, -a0), At(i + 1, half, -a1), At(i + 1, -half, -a1), At(i, 0f), DarkStone);
            }
            if (k > 0) Pillar(b, start);
            keep(b);

            // How far the stones reach down below the road.
            float Arch(int i)
            {
                float t = 2f * (i - start) / (end - start) - 1f;
                return Deck + (wide ? 0.2f + 0.5f * t * t : 5.2f * (1f - MathF.Sqrt(MathF.Max(0f, 1f - t * t))));
            }
        }

        void Pillar(MeshBuilder b, int i)
        {
            RoadPoint p = Point(i);
            float foot = MathF.Min(Ground(i, -half).Height, Ground(i, half).Height) - 2f, height = p.Place.Y - 1.2f - foot;
            if (height < 0.5f) return;
            b.Transform = Upright(p with { Place = p.Place with { Y = foot } });
            b.Frustum(Vector3.Zero, new(2f * half + 0.1f + height * 0.05f, 2.4f + height * 0.05f), new(2f * half + 0.1f, 2.4f), height,
                Util.Mix(Stone, DarkStone, 0.35f));
            b.Transform = Matrix4x4.Identity;
        }
    }

    /// <summary>The inside of a tunnel: from the road on the left over the roof to the road on the right.</summary>
    static readonly Vector2[] tube = [new(-5.45f, 0f), new(-5.75f, 3.2f), new(-4.6f, 5.4f), new(-2f, 6.7f), new(2f, 6.7f), new(4.6f, 5.4f),
        new(5.75f, 3.2f), new(5.45f, 0f)];

    void Tunnel(int from, int to)
    {
        for (int start = from; start < to; start += Points)
        {
            var b = new MeshBuilder();
            for (int i = start; i < Math.Min(to, start + Points); i++)
            {
                for (int k = 0; k + 1 < tube.Length; k++)
                {
                    Color wall = Util.Mix(new(112, 104, 96, 255), new(92, 86, 82, 255), Util.Hash01(i, k, 75));
                    b.Quad(At(i + 1, tube[k].X, tube[k].Y), At(i + 1, tube[k + 1].X, tube[k + 1].Y), At(i, tube[k + 1].X, tube[k + 1].Y),
                        At(i, tube[k].X, tube[k].Y), wall);
                }
                if (i % 6 != 0) continue;
                b.Transform = Upright(Point(i));
                b.Glow = true;
                b.Box(new(0, 6.6f, 0), new(1.6f, 0.12f, 0.5f), new(255, 226, 160, 255));
                b.Glow = false;
                b.Transform = Matrix4x4.Identity;
            }
            keep(b);
        }
        Gate(from, -1);
        Gate(to, 1);
    }

    /// <summary>The wall around the entrance of the tunnel, with some room behind it that hides the hole in the mountain.</summary>
    /// <param name="outside">+1 if the road leaves the mountain here, -1 if it goes in.</param>
    void Gate(int i, int outside)
    {
        var b = new MeshBuilder { Transform = (outside > 0 ? Matrix4x4.Identity : Matrix4x4.CreateRotationY(MathF.PI)) * Upright(Point(i)) };
        // Here the road comes out towards -z.
        const float wide = 11f, high = 9.6f, front = -0.6f, back = 17f;
        Vector2[] outer = [new(-wide, 0f), new(-wide, 4f), new(-wide, high), new(-2f, high + 0.9f), new(2f, high + 0.9f), new(wide, high),
            new(wide, 4f), new(wide, 0f)];
        for (int k = 0; k + 1 < tube.Length; k++)
        {
            Color stone = Util.Mix(Stone, DarkStone, 0.6f * Util.Hash01(k, 76));
            b.QuadOut(new(tube[k], front), new(tube[k + 1], front), new(outer[k + 1], front), new(outer[k], front), new(0, 3f, 5f), stone);
            b.QuadOut(new(outer[k], front), new(outer[k + 1], front), new(outer[k + 1], back), new(outer[k], back), new(0, 3f, 3f), DarkStone);
            b.QuadOut(new(tube[k], front), new(tube[k + 1], front), new(tube[k + 1], back), new(tube[k], back), new(tube[k] * 3f, 3f), DarkStone);
        }
        // Lighter stones around the arch.
        for (int k = 0; k + 1 < tube.Length; k++)
        {
            Vector2 p = tube[k], q = tube[k + 1], p1 = Out(p), q1 = Out(q);
            b.QuadOut(new(p, front - 0.12f), new(q, front - 0.12f), new(q1, front - 0.12f), new(p1, front - 0.12f), new(0, 3f, 5f), Concrete);
        }
        keep(b);

        static Vector2 Out(Vector2 p) => new(p.X * 1.16f, p.Y == 0f ? 0f : p.Y + 0.75f);
    }

    /// <summary>A roof against avalanches, open towards the valley.</summary>
    void Gallery(int from, int to)
    {
        int side = Ground((from + to) / 2, Far).Height > Ground((from + to) / 2, -Far).Height ? 1 : -1;
        const float wall = 5.9f, low = 6.3f;
        for (int start = from; start < to; start += Points)
        {
            var b = new MeshBuilder();
            for (int i = start; i < Math.Min(to, start + Points); i++)
            {
                Color concrete = Util.Mix(Concrete, DarkStone, 0.3f * Util.Hash01(i, 77));
                Quad(i, new(side * 5.4f, 0f), new(side * wall, low), new(0, 3f), Tint(concrete, 0.8f));
                Quad(i, new(side * wall, low), new(-side * 6.4f, low - 0.3f), new(0, 3f), Tint(concrete, 0.72f));
                Quad(i, new(-side * 6.4f, low - 0.3f), new(-side * 6.4f, low + 0.6f), new(-side * 20f, 6f), concrete);
                // Whatever comes down the slope slides over it.
                Vector3 top = At(i, side * 13f), next = At(i + 1, side * 13f);
                float back = MathF.Max(low + 1.2f, terrain.At(top.X, top.Z).Height - top.Y),
                    back1 = MathF.Max(low + 1.2f, terrain.At(next.X, next.Z).Height - next.Y);
                Vector3 p0 = At(i, -side * 6.4f, low + 0.6f), p1 = At(i, side * 13f, back), q0 = At(i + 1, -side * 6.4f, low + 0.6f),
                    q1 = At(i + 1, side * 13f, back1);
                b.QuadOut(p0, p1, q1, q0, At(i, 0f), ground.Shade((p0 + q1) / 2f, Vector3.UnitY));
                if ((i - from) % 3 != 0 && i != to - 1) continue;
                b.Transform = Upright(Point(i));
                b.Frustum(new(-side * 5.95f, -1.5f, 0), new(0.7f, 0.9f), new(0.55f, 0.65f), low + 1.4f, concrete);
                b.Transform = Matrix4x4.Identity;
            }
            // Closed at both ends between the wall and the slope.
            foreach (int i in (int[])[from, to])
            {
                if (i < start || i > start + Points) continue;
                Vector3 inside = At(i == from ? i + 3 : i - 3, 0f, 7f);
                Vector3 far = At(i, side * 13f);
                float up = MathF.Max(low + 1.2f, terrain.At(far.X, far.Z).Height - far.Y);
                b.QuadOut(At(i, -side * 6.4f, low - 0.3f), At(i, side * wall, low), At(i, side * 13f, up), At(i, -side * 6.4f, low + 0.6f), inside, Concrete);
                b.QuadOut(At(i, side * 5.4f), At(i, side * wall, low), At(i, side * 13f, up), At(i, side * 13f, 0f),
                    inside with { Y = inside.Y - 3f }, Concrete);
            }
            keep(b);

            void Quad(int i, Vector2 p, Vector2 q, Vector2 inside, Color color)
            {
                Vector3 a = At(i, p.X, p.Y), c = At(i + 1, q.X, q.Y), towards = At(i, inside.X, inside.Y);
                // These surfaces are seen from the road, so they face it.
                b.QuadOut(a, At(i, q.X, q.Y), c, At(i + 1, p.X, p.Y), a + c - towards, color);
            }
        }
    }
}
