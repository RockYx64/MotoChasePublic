using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Who lives on the mountain and what they have built there: chalets, a church, a cable car, and some odd characters.</summary>
sealed class MountainProps
{
    /// <param name="S">Next to this place of the road.</param>
    /// <param name="X">How far to the right of it, and how far further along its direction there. In a hairpin that is straight on.</param>
    /// <param name="Turn">0 looks towards those who come up the road, positive angles turn to their left.</param>
    /// <param name="Room">Nothing grows within this distance.</param>
    /// <param name="Stage">How much bigger than usual somebody small is, who stands on a rock to be seen across the wall.</param>
    readonly record struct Spot(Action<MeshBuilder> Build, float S, float X, float Ahead, float Turn, float Room, float Stage = 0f);

    static readonly Color Wood = new(156, 104, 64, 255), DarkWood = new(112, 74, 48, 255), Wall = new(244, 238, 224, 255), Roof = new(150, 84, 66, 255);
    static readonly Color Skin = new(250, 198, 158, 255), Water = new(122, 186, 222, 255), Foam = new(236, 246, 252, 255);

    readonly MountainTerrain terrain;
    readonly Spot[] spots;
    /// <summary>From where the trees would hide a place from the road, up to the place itself.</summary>
    readonly (Vector2 From, Vector2 Place, float Room)[] clearings;
    /// <summary>The front of the cuckoo clock, and the water from the top to the bottom of its fall.</summary>
    readonly Matrix4x4 clock;
    readonly Vector3 edge, pool;
    Mesh? bird;

    /// <summary>All the windows as they shine at night.</summary>
    public MeshBuilder Windows { get; } = new() { Glow = true };

    public MountainProps(MountainTerrain terrain)
    {
        this.terrain = terrain;
        spots =
        [
            new(b => MountainModels.Sign(b, new(250, 222, 120, 255), Palette.Black, "SORRY!", "NEXT SUMMIT", "2 KM"), 42, 8.2f, 0, 0, 3.5f),
            new(Chalet, 88, 27, 0, 0.5f, 12), new(Chalet, 120, -30, 0, -0.6f, 12), new(Cows, 60, -24, 0, 0.4f, 9), new(Chalet, 232, -25, 0, -0.3f, 11),
            new(Church, 432, 4, 58, 0.25f, 15), new(Cows, 600, 22, 0, 0.8f, 9), new(Alphorn, 706, 2, 47, 0.1f, 7, 1.5f), new(Chalet, 706, -20, 66, 0.4f, 11),
            new(Cows, 876, 0, 50, 2.4f, 9), new(Chalet, 1040, 6, 56, -0.2f, 12),
            new(b => MountainModels.Sign(b, new(250, 222, 120, 255), Palette.Black, "SUMMIT", "2 KM"), 1392, 8.2f, 0, 0, 3.5f),
            new(CuckooClock, 1836, -4, 52, 0.1f, 12), new(Logs, 1990, 2, 45, 0.3f, 7), new(Chalet, 2302, 4, 54, -0.3f, 12),
            new(b => MountainModels.Sign(b, new(250, 222, 120, 255), Palette.Black, "SUMMIT", "STILL 2 KM"), 2450, 8.2f, 0, 0, 3.5f),
            new(Cows, 2744, 3, 48, 0.4f, 9), new(Logs, 3200, 16, 0, 0.5f, 7),
            new(b => MountainModels.Sign(b, new(250, 222, 120, 255), Palette.Black, "SUMMIT", "ONLY 2 KM"), 4080, 8.2f, 0, 0, 3.5f),
            new(Ibex, 4270, 1, 44, 0.5f, 8, 1.5f), new(Marmots, 4432, -2, 42, 0.1f, 6, 1.8f), new(Hut, 4852, 2, 56, 0.15f, 15),
            new(Snowman, 5156, 0, 44, -0.3f, 8, 1.5f), new(Penguin, 5316, 1, 38, 0.1f, 5, 1.6f), new(Hut, 5486, -4, 58, 0.2f, 14),
            new(b => MountainModels.Sign(b, new(250, 222, 120, 255), Palette.Black, "ALMOST THERE!"), 5790, 8.2f, 0, 0, 3.5f),
            new(b => MountainModels.Sign(b, new(250, 222, 120, 255), Palette.Black, "SUMMIT", "BEHIND TUNNEL"), 5872, 8.2f, 0, 0, 3.5f),
        ];
        clearings = [.. spots.Select(spot => (Flat(spot with { Ahead = spot.Ahead * 0.55f }), Flat(spot), spot.Room))];
        clock = Place(spots.Single(spot => spot.Build == CuckooClock));
        float x = terrain.GorgeX(terrain.GorgeStart);
        edge = new(x, terrain.At(x, terrain.GorgeStart - 4f).Height + 0.4f, terrain.GorgeStart - 4f);
        pool = new(x, terrain.At(x, terrain.GorgeStart + 11f).Height + 0.5f, terrain.GorgeStart + 11f);
    }

    /// <summary>True where somebody has cut down the trees.</summary>
    public bool Cleared(float x, float z)
    {
        foreach (var (from, place, room) in clearings)
        {
            Vector2 way = place - from, p = new Vector2(x, z) - from;
            float t = Math.Clamp(Vector2.Dot(way, p) / (way.LengthSquared() + 1f), 0f, 1f);
            if ((p - way * t).LengthSquared() < room * room * (0.4f + 0.6f * t)) return true;
        }
        return false;
    }

    static Vector2 Flat(Spot spot)
    {
        RoadPoint p = MountainRoad.At(spot.S, out _);
        Vector3 there = p.Place + p.Right * spot.X + p.Forward * spot.Ahead;
        return new(there.X, there.Z);
    }

    /// <summary>On the ground, sunk into it a little where it is steep.</summary>
    Matrix4x4 Place(Spot spot)
    {
        RoadPoint p = MountainRoad.At(spot.S, out _);
        Vector2 there = Flat(spot);
        float middle = terrain.At(there.X, there.Y).Height, lowest = middle;
        foreach (int i in Util.Sides)
            foreach (int k in Util.Sides) lowest = MathF.Min(lowest, terrain.At(there.X + i * 0.4f * spot.Room, there.Y + k * 0.4f * spot.Room).Height);
        float height = Util.Lerp(middle, lowest, 0.6f);
        if (spot.Stage > 0f) height = MathF.Max(height, p.Place.Y + 3.4f);
        return Matrix4x4.CreateRotationY(spot.Turn - p.Heading) * Matrix4x4.CreateTranslation(there.X, height, there.Y);
    }

    public void Build(Action<MeshBuilder> keep)
    {
        foreach (Spot spot in spots)
        {
            var b = new MeshBuilder { Transform = Place(spot) };
            Windows.Transform = b.Transform;
            if (spot.Stage > 0f)
            {
                b.Transform = Matrix4x4.CreateScale(spot.Stage) * b.Transform;
                Stage(b, MountainGround.Zone(b.Transform.Translation));
            }
            spot.Build(b);
            keep(b);
        }
        River(keep, edge.Z - 130f, edge.Z);
        River(keep, pool.Z, terrain.GorgeEnd - 60f);
        Fall(keep);
    }

    /// <summary>Everything that moves. Belongs into the rigid world of the map, see <see cref="Renderer.BeginRigid"/>.</summary>
    /// <param name="map">Puts the map of this lap to where it is in the picture.</param>
    public void Draw(Renderer r, Matrix4x4 map, float time)
    {
        if (r.Sees(Vector3.Transform((edge + pool) / 2f, map), 30f))
        {
            const int splashes = 26;
            for (int i = 0; i < splashes; i++)
            {
                float t = (time * 0.42f + (float)i / splashes) % 1f, size = Util.Lerp(1.1f, 2.6f, Util.Hash01(i, 110));
                Vector3 p = Falling(t * t) + new Vector3(3.6f * Util.Hash01(i, 111) - 1.8f, 0, 0.3f);
                r.Draw(r.Puff, Matrix4x4.CreateScale(size, size * (1f + 2.4f * t), size * 0.6f) * Matrix4x4.CreateTranslation(p), Foam);
            }
            for (int i = 0; i < 9; i++)
            {
                float t = (time * 0.5f + Util.Hash01(i, 112)) % 1f, turn = i * 0.7f;
                Vector3 p = pool + new Vector3(MathF.Cos(turn) * (2f + 3f * t), 3.4f * t * (1.3f - t), 1f + MathF.Sin(turn) * (1f + 2f * t));
                r.Draw(r.Puff, Matrix4x4.CreateScale(3.2f * MathF.Sin(MathF.PI * t)) * Matrix4x4.CreateTranslation(p), Foam);
            }
        }

        // It comes out three times, like everybody expects it.
        float call = time % 9f;
        if (call > 3f || !r.Sees(Vector3.Transform(clock.Translation, map), 12f)) return;
        bird ??= CuckooBird();
        r.Draw(bird.Value, Matrix4x4.CreateTranslation(0, 7f, 1.9f + 2.2f * MathF.Pow(MathF.Abs(MathF.Sin(call * MathF.PI)), 0.4f)) * clock);
    }

    /// <summary>Where the water is on its way down, from 0 to 1.</summary>
    Vector3 Falling(float t) => new(edge.X, Util.Lerp(edge.Y, pool.Y, t), Util.Lerp(edge.Z, pool.Z - 1f, MathF.Sqrt(t)));

    void Fall(Action<MeshBuilder> keep)
    {
        var b = new MeshBuilder();
        const int down = 12, across = 6;
        for (int i = 0; i < down; i++)
            for (int k = 0; k < across; k++)
            {
                Vector3 Drop(int i, int k) => Falling((float)i / down) + new Vector3((k - across / 2f) * (0.9f + 0.02f * i), 0, 0.5f * Util.Hash01(k, 113));
                b.Quad(Drop(i + 1, k), Drop(i + 1, k + 1), Drop(i, k + 1), Drop(i, k), Util.Mix(Water, Foam, 0.2f + 0.8f * Util.Hash01(k, i / 3, 114)));
            }
        foreach (int side in Util.Sides)
            for (int i = 0; i < 4; i++)
                MountainModels.Rock(b, pool + new Vector3(side * (4.2f + i * 0.8f), 0.4f, i * 1.7f - 2f), new Vector3(1.6f, 1.5f, 1.7f),
                    i + side * 9, new(128, 128, 136, 255));
        keep(b);
    }

    /// <summary>The stream, which follows the bottom of the gorge.</summary>
    void River(Action<MeshBuilder> keep, float from, float to)
    {
        const float step = 5f;
        var b = new MeshBuilder();
        for (float z = from; z < to; z += step)
        {
            Vector3 p = Bottom(z), q = Bottom(z + step);
            float rough = Util.Hash01((int)(z * 3f), 95);
            Color water = Util.Mix(Water, Foam, 0.75f * rough * rough);
            const float half = 3.2f;
            b.Quad(q with { X = q.X - half }, q with { X = q.X + half }, p with { X = p.X + half }, p with { X = p.X - half }, water);
            foreach (int side in Util.Sides)
                if (Util.Hash01((int)(z * 3f), side, 96) < 0.55f)
                    MountainModels.Rock(b, p + new Vector3(side * (half + 0.3f), 0.1f, 0),
                        new Vector3(1.1f, 0.9f, 1.3f) * Util.Lerp(0.6f, 1.6f, rough), (int)z, new(142, 140, 140, 255));
        }
        keep(b);

        Vector3 Bottom(float z)
        {
            float x = terrain.GorgeX(z), y = float.MinValue;
            // The ground consists of big squares, so the water has to be a little higher than its middle.
            foreach (float dx in (float[])[-3f, 0f, 3f]) y = MathF.Max(y, terrain.At(x + dx, z).Height);
            return new(x, y + 0.5f, z);
        }
    }

    void Chalet(MeshBuilder b)
    {
        // The cellar goes far enough down for any slope.
        b.Box(new(0, -1.3f, 0), new(8.4f, 7f, 9.6f), new(196, 190, 178, 255));
        b.Gable(new(0, 2.2f, 0), new(8.8f, 10f), 2.7f, 2.6f, Wood, Roof);
        b.Box(new(2.4f, 7f, -2f), new(0.8f, 2.4f, 0.8f), Wall);
        b.Box(new(0, 2.45f, 5.7f), new(8.6f, 0.16f, 1.5f), DarkWood);
        b.Box(new(0, 3.35f, 6.4f), new(8.6f, 0.12f, 0.1f), DarkWood);
        for (int i = -5; i <= 5; i++) b.Box(new(i * 0.82f, 2.9f, 6.4f), new(0.12f, 0.9f, 0.08f), DarkWood);
        for (int i = -4; i <= 4; i++)
            MountainModels.Rock(b, new(i * 0.9f, 3.45f, 6.45f), new(0.36f, 0.22f, 0.2f), i, i % 2 == 0 ? Palette.Red : new(255, 150, 180, 255));
        foreach (float x in (float[])[-2.5f, 2.5f])
        {
            Window(b, new(x, 3.7f, 5.02f));
            Window(b, new(x, 1f, 4.82f));
        }
        b.Box(new(0, 0.95f, 4.82f), new(1.2f, 2.1f, 0.12f), DarkWood);
    }

    void Window(MeshBuilder b, Vector3 p)
    {
        Windows.Box(p + new Vector3(0, 0, 0.05f), new(0.9f, 0.9f, 0.08f), new(255, 208, 122, 255));
        b.Box(p, new(1.1f, 1.1f, 0.08f), Palette.White);
        b.Box(p + new Vector3(0, 0, 0.03f), new(0.92f, 0.92f, 0.08f), new(94, 130, 158, 255));
        foreach (int side in Util.Sides) b.Box(p + new Vector3(side * 0.82f, 0, 0), new(0.5f, 1.15f, 0.1f), new(78, 132, 84, 255));
    }

    void Church(MeshBuilder b)
    {
        b.Box(new(0, -2f, -1f), new(7.4f, 6f, 13f), new(196, 190, 178, 255));
        b.Gable(new(0, 1f, -1f), new(7f, 12.6f), 4.6f, 3.8f, Wall, Roof);
        b.Box(new(0, 5f, 6.8f), new(4.2f, 16f, 4.2f), Wall);
        b.Frustum(new(0, 13f, 6.8f), new(5f, 5f), new(0.1f, 0.1f), 7.5f, new(168, 72, 60, 255));
        b.Box(new(0, 21f, 6.8f), new(0.14f, 1.8f, 0.14f), Palette.Yellow);
        b.Box(new(0, 21.3f, 6.8f), new(0.9f, 0.14f, 0.14f), Palette.Yellow);
        b.Cylinder(new(0, 10.8f, 8.9f), new(0, 10.8f, 9f), 1.2f, 1.2f, 14, Palette.Black);
        b.Cylinder(new(0, 10.8f, 9f), new(0, 10.8f, 9.03f), 1.05f, 1.05f, 14, Palette.White);
        // Always lunch time.
        b.Box(new(0, 11.15f, 9.05f), new(0.09f, 0.75f, 0.03f), Palette.Black);
        b.Box(new(0.05f, 11.05f, 9.06f), new(0.13f, 0.5f, 0.03f), Palette.Black);
        b.Box(new(0, 1.9f, 8.95f), new(1.6f, 2.8f, 0.12f), DarkWood);
        foreach (int side in Util.Sides)
            for (int i = 0; i < 3; i++)
            {
                b.Box(new(side * 3.52f, 3.4f, 2f - i * 3.4f), new(0.08f, 2.2f, 0.9f), new(94, 130, 158, 255));
                Windows.Box(new(side * 3.54f, 3.4f, 2f - i * 3.4f), new(0.08f, 2.1f, 0.8f), new(255, 208, 122, 255));
            }
    }

    static void Cows(MeshBuilder b)
    {
        for (int i = 0; i < 4; i++) VehicleModels.Cow(b, new((i - 1.5f) * 3.1f, -0.2f, 2.6f * Util.Hash01(i, 97) - 1f), 1.2f + 5f * Util.Hash01(i, 98));
    }

    static void Person(MeshBuilder b, Vector3 foot, Color shirt, Color trousers)
    {
        foreach (int side in Util.Sides)
            b.Cylinder(foot + new Vector3(side * 0.13f, 0, 0), foot + new Vector3(side * 0.12f, 0.85f, 0), 0.1f, 0.12f, 7, trousers);
        b.Frustum(foot + new Vector3(0, 0.8f, 0), new(0.46f, 0.3f), new(0.56f, 0.32f), 0.68f, shirt);
        b.Ellipsoid(foot + new Vector3(0, 1.7f, 0), new(0.19f, 0.22f, 0.2f), 7, 10, Skin);
        foreach (int side in Util.Sides) b.Box(foot + new Vector3(side * 0.08f, 1.74f, 0.19f), new(0.05f, 0.06f, 0.03f), Palette.Black);
        b.Cylinder(foot + new Vector3(0, 1.84f, 0), foot + new Vector3(0, 1.88f, 0), 0.36f, 0.34f, 12, new(70, 104, 70, 255));
        b.Cylinder(foot + new Vector3(0, 1.88f, 0), foot + new Vector3(0, 2.12f, 0), 0.21f, 0.17f, 10, new(70, 104, 70, 255));
        b.Frustum(foot + new Vector3(0.2f, 1.9f, 0), new(0.04f, 0.1f), new(0.02f, 0.05f), 0.4f, Palette.White, topShift: new(0.06f, 0));
    }

    /// <summary>A rock with a flat top.</summary>
    static void Stage(MeshBuilder b, float zone)
    {
        Color stone = zone < 0.4f ? new(150, 140, 130, 255) : new(142, 144, 152, 255),
            top = zone < 0.4f ? new(128, 190, 78, 255) : zone > 0.74f ? new(222, 232, 248, 255) : new(150, 160, 96, 255);
        b.Cylinder(new(0, -7f, 0), new(0, -0.35f, 0), 5.4f, 3.9f, 9, stone);
        b.Cylinder(new(0, -0.35f, 0), Vector3.Zero, 4f, 3.8f, 9, top);
        for (int i = 0; i < 9; i++)
        {
            var (sin, cos) = MathF.SinCos(i * 0.7f);
            MountainModels.Rock(b, new(sin * 3.9f, -1.2f - 0.9f * (i % 3), cos * 3.9f), new(1.5f, 1.1f, 1.4f), i, stone);
        }
    }

    /// <summary>Someone plays the alphorn, and three cows are not sure whether they like it.</summary>
    static void Alphorn(MeshBuilder b)
    {
        Person(b, Vector3.Zero, new(206, 60, 52, 255), new(150, 108, 70, 255));
        foreach (int side in Util.Sides) b.Cylinder(new(side * 0.3f, 1.4f, 0), new(side * 0.08f, 1.35f, 0.55f), 0.07f, 0.06f, 6, Palette.White);
        b.Cylinder(new(0, 1.6f, 0.24f), new(0, 0.3f, 3.6f), 0.035f, 0.11f, 8, Wood);
        b.Cylinder(new(0, 0.3f, 3.6f), new(0, 0.62f, 4.25f), 0.11f, 0.3f, 10, Wood);
        b.Cylinder(new(0, 0.62f, 4.25f), new(0, 0.63f, 4.27f), 0.24f, 0.24f, 10, DarkWood);
        for (int i = 0; i < 3; i++) VehicleModels.Cow(b, new(-4.4f + i * 1.5f, -0.25f, 3.6f + i * 0.9f), -2.6f + i * 0.35f);
    }

    static void Logs(MeshBuilder b)
    {
        foreach (var (z, y) in new[] { (-1.2f, 0.3f), (-0.4f, 0.3f), (0.4f, 0.3f), (1.2f, 0.3f), (-0.8f, 0.98f), (0f, 0.98f), (0.8f, 0.98f),
            (-0.4f, 1.66f), (0.4f, 1.66f) })
        {
            b.Cylinder(new(-2.8f, y, z), new(2.8f, y, z), 0.4f, 0.4f, 8, DarkWood);
            foreach (int side in Util.Sides) b.Cylinder(new(side * 2.8f, y, z), new(side * 2.82f, y, z), 0.33f, 0.33f, 8, new(222, 184, 132, 255));
        }
    }

    /// <summary>A cuckoo clock as big as a house. The bird belongs to <see cref="Draw"/>.</summary>
    static void CuckooClock(MeshBuilder b)
    {
        b.Box(new(0, -1.5f, 0), new(6.6f, 5f, 5.4f), new(196, 190, 178, 255));
        b.Gable(new(0, 1f, 0), new(7f, 5.8f), 7f, 3.6f, Wood, DarkWood);
        b.Cylinder(new(0, 4.4f, 2.9f), new(0, 4.4f, 3f), 2.1f, 2.1f, 20, DarkWood);
        b.Cylinder(new(0, 4.4f, 3f), new(0, 4.4f, 3.05f), 1.8f, 1.8f, 20, Wall);
        for (int i = 0; i < 12; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 12f);
            b.Box(new(sin * 1.5f, 4.4f + cos * 1.5f, 3.07f), new(0.16f, 0.16f, 0.04f), Palette.Black);
        }
        b.Box(new(0, 4.95f, 3.1f), new(0.13f, 1.2f, 0.03f), Palette.Black);
        b.Box(new(0.4f, 4.4f, 3.1f), new(0.9f, 0.15f, 0.03f), Palette.Black);
        // The door of the bird is open.
        b.Box(new(0, 7.6f, 2.92f), new(1.7f, 1.8f, 0.06f), Palette.Black);
        foreach (int side in Util.Sides) b.Box(new(side * 1.25f, 7.6f, 3.3f), new(0.1f, 1.8f, 0.85f), new(78, 132, 84, 255));
        b.Box(new(0, 1.6f, 2.95f), new(1.4f, 2.6f, 0.1f), DarkWood);
        // Pine cones on chains, as it should be.
        foreach (int side in Util.Sides)
        {
            b.Box(new(side * 2.4f, 1.9f + side * 0.6f, 3.2f), new(0.05f, 2.4f, 0.05f), Palette.Metal);
            b.Ellipsoid(new(side * 2.4f, 0.4f + side * 0.6f, 3.2f), new(0.35f, 0.75f, 0.35f), 6, 8, DarkWood);
        }
    }

    static Mesh CuckooBird()
    {
        var b = new MeshBuilder();
        Color feathers = new(66, 150, 236, 255);
        b.Box(new(0, -0.1f, -1f), new(0.16f, 0.16f, 3f), Palette.Metal);
        b.Ellipsoid(new(0, 0.5f, 0), new(0.42f, 0.42f, 0.6f), 7, 10, feathers);
        b.Ellipsoid(new(0, 0.42f, 0.16f), new(0.34f, 0.34f, 0.5f), 7, 10, new(250, 222, 120, 255));
        b.Ellipsoid(new(0, 1.05f, 0.4f), new(0.33f, 0.32f, 0.33f), 7, 10, feathers);
        b.Cylinder(new(0, 1.12f, 0.66f), new(0, 1.16f, 1.12f), 0.12f, 0.01f, 7, Palette.Orange);
        b.Cylinder(new(0, 1f, 0.66f), new(0, 0.9f, 1.02f), 0.1f, 0.01f, 7, Palette.Orange);
        foreach (int side in Util.Sides)
        {
            b.Ellipsoid(new(side * 0.18f, 1.18f, 0.62f), new(0.1f, 0.11f, 0.07f), 5, 8, Palette.White);
            b.Ellipsoid(new(side * 0.18f, 1.18f, 0.68f), new(0.045f, 0.05f, 0.04f), 4, 6, Palette.Black);
        }
        return b.Build();
    }

    /// <summary>An ibex that takes safety seriously.</summary>
    static void Ibex(MeshBuilder b)
    {
        Color coat = new(150, 118, 88, 255), belly = new(204, 186, 160, 255), horn = new(92, 78, 68, 255);
        MountainModels.Rock(b, new(0, 0.6f, 0), new(2.6f, 3f, 2.3f), 7, new(150, 146, 146, 255));
        Matrix4x4 place = b.Transform;
        b.Transform = Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, 3.25f, 0) * place;
        b.Ellipsoid(new(0, 1f, 0), new(0.32f, 0.36f, 0.72f), 7, 10, coat);
        b.Ellipsoid(new(0, 0.88f, 0), new(0.27f, 0.3f, 0.6f), 6, 9, belly);
        b.Cylinder(new(0, 1.15f, -0.5f), new(0, 1.66f, -0.78f), 0.19f, 0.14f, 8, coat);
        b.Ellipsoid(new(0, 1.74f, -0.95f), new(0.14f, 0.15f, 0.27f), 6, 9, coat);
        b.Ellipsoid(new(0, 1.56f, -1.06f), new(0.05f, 0.16f, 0.05f), 5, 7, belly);
        foreach (int side in Util.Sides)
        {
            foreach (float z in (float[])[-0.42f, 0.5f]) b.Cylinder(new(side * 0.17f, -0.3f, z), new(side * 0.16f, 0.85f, z), 0.045f, 0.09f, 6, coat);
            b.Ellipsoid(new(side * 0.12f, 1.8f, -1.02f), new(0.04f, 0.05f, 0.05f), 4, 6, Palette.Black);
            for (int i = 0; i < 5; i++)
            {
                Vector3 Horn(int k) => new(side * (0.1f + k * 0.055f), 1.88f + 0.62f * MathF.Sin(k * 0.42f), -0.82f + 0.75f * (1f - MathF.Cos(k * 0.42f)));
                b.Cylinder(Horn(i), Horn(i + 1), 0.085f - i * 0.013f, 0.072f - i * 0.013f, 6, horn);
            }
        }
        b.Ellipsoid(new(0, 1.86f, -0.92f), new(0.19f, 0.14f, 0.22f), 6, 10, Palette.Red);
        for (int i = 0; i < 10; i++)
        {
            float a0 = MathF.Tau * i / 10, a1 = MathF.Tau * (i + 1) / 10;
            b.Cylinder(new(MathF.Cos(a0) * 0.4f, 1f + MathF.Sin(a0) * 0.45f, -0.16f),
                new(MathF.Cos(a1) * 0.4f, 1f + MathF.Sin(a1) * 0.45f, -0.16f), 0.06f, 0.06f, 5, i % 2 == 0 ? Palette.Orange : Palette.Yellow);
        }
        b.Transform = place;
    }

    /// <summary>Three marmots who want a toll.</summary>
    static void Marmots(MeshBuilder b)
    {
        Color fur = new(168, 126, 82, 255), light = new(222, 190, 146, 255);
        for (int i = 0; i < 3; i++)
        {
            Matrix4x4 place = b.Transform;
            b.Transform = Matrix4x4.CreateScale(1.5f - 0.25f * i) * Matrix4x4.CreateTranslation(-1.4f + i * 1.25f, 0, 0.5f * (i % 2)) * place;
            b.Ellipsoid(new(0, 0.5f, 0), new(0.32f, 0.52f, 0.28f), 7, 10, fur);
            b.Ellipsoid(new(0, 0.48f, 0.09f), new(0.22f, 0.4f, 0.22f), 6, 9, light);
            b.Ellipsoid(new(0, 1.12f, 0.03f), new(0.22f, 0.21f, 0.22f), 7, 10, fur);
            b.Ellipsoid(new(0, 1.06f, 0.21f), new(0.12f, 0.09f, 0.1f), 5, 8, light);
            b.Ellipsoid(new(0, 1.11f, 0.3f), new(0.045f, 0.035f, 0.03f), 4, 6, Palette.Black);
            b.Box(new(0, 0.98f, 0.29f), new(0.08f, 0.09f, 0.02f), Palette.White);
            foreach (int side in Util.Sides)
            {
                b.Ellipsoid(new(side * 0.17f, 1.29f, 0), new(0.06f, 0.06f, 0.04f), 4, 6, fur);
                b.Ellipsoid(new(side * 0.1f, 1.18f, 0.2f), i == 1 ? new(0.1f, 0.07f, 0.04f) : new(0.035f, 0.045f, 0.03f), 5, 7, Palette.Black);
                b.Cylinder(new(side * 0.26f, 0.75f, 0.08f), new(side * 0.12f, 0.62f, 0.3f), 0.07f, 0.05f, 6, fur);
                b.Ellipsoid(new(side * 0.16f, 0.04f, 0.12f), new(0.1f, 0.06f, 0.17f), 4, 7, fur);
            }
            b.Transform = place;
        }
        b.Transform = Matrix4x4.CreateRotationY(-0.25f) * Matrix4x4.CreateTranslation(3.4f, 0, 0) * b.Transform;
        MountainModels.Sign(b, new(226, 190, 136, 255), Palette.Black, "TOLL", "2 NUTS");
    }

    /// <summary>The inn that everybody means when they talk about the summit.</summary>
    void Hut(MeshBuilder b)
    {
        b.Box(new(0, -1.6f, 0.5f), new(13.6f, 7f, 9f), new(184, 178, 168, 255));
        b.Transform = Matrix4x4.CreateRotationY(MathF.PI / 2) * b.Transform;
        b.Gable(new(1f, 1.9f, 0), new(8f, 12f), 2.9f, 3f, Wood, new(116, 122, 134, 255));
        b.Transform = Matrix4x4.CreateRotationY(-MathF.PI / 2) * b.Transform;
        for (int i = -2; i <= 2; i++)
            if (i != 0) Window(b, new(i * 2.4f, 3.4f, 3.05f));
        b.Box(new(0, 3f, 3.03f), new(1.2f, 2.2f, 0.1f), DarkWood);
        // The terrace.
        b.Box(new(0, -0.8f, 7f), new(13f, 5.2f, 6f), new(172, 166, 156, 255));
        foreach (float x in (float[])[-4.4f, 0f, 4.4f])
        {
            b.Box(new(x, 2.5f, 7f), new(2f, 0.1f, 0.9f), Wood);
            foreach (int side in Util.Sides) b.Box(new(x, 2.2f, 7f + side * 0.9f), new(2f, 0.09f, 0.35f), Wood);
            b.Box(new(x, 2.1f, 7f), new(0.2f, 0.9f, 0.6f), DarkWood);
            b.Cylinder(new(x, 1.8f, 7f), new(x, 4.6f, 7f), 0.05f, 0.05f, 6, Palette.White);
            for (int i = 0; i < 8; i++)
            {
                Vector3 Rim(int k) => new(x + MathF.Cos(MathF.Tau * k / 8) * 1.6f, 4f, 7f + MathF.Sin(MathF.Tau * k / 8) * 1.6f);
                Vector3 top = new(x, 4.7f, 7f);
                Color color = i % 2 == 0 ? Palette.Red : Palette.White;
                b.QuadOut(Rim(i), Rim(i + 1), top, top, new(x, 3f, 7f), color);
                b.QuadOut(Rim(i), Rim(i + 1), top, top, new(x, 9f, 7f), Util.Mix(color, Palette.Black, 0.25f));
            }
        }
        b.Transform = Matrix4x4.CreateTranslation(-7.6f, 1f, 6.5f) * b.Transform;
        MountainModels.Sign(b, new(226, 190, 136, 255), Palette.Black, "SOUP", "TODAY!");
    }

    /// <summary>A snowman on holiday. It is not a good idea.</summary>
    static void Snowman(MeshBuilder b)
    {
        Color snow = new(240, 246, 252, 255);
        // What is left of the feet.
        b.Cylinder(new(0, -0.1f, 1.5f), new(0, 0.06f, 1.5f), 1.3f, 1.2f, 12, new(150, 204, 236, 255));
        Matrix4x4 place = b.Transform;
        b.Transform = Matrix4x4.CreateRotationX(0.45f) * Matrix4x4.CreateTranslation(0, 0.7f, 0) * place;
        b.Box(new(0, 0.75f, -0.35f), new(1.3f, 2.1f, 0.08f), new(250, 196, 52, 255));
        b.Box(new(0, -0.1f, 0.4f), new(1.3f, 0.08f, 1.5f), new(66, 150, 236, 255));
        foreach (int side in Util.Sides) b.Box(new(side * 0.7f, 0.1f, 0.25f), new(0.08f, 0.1f, 1.7f), Wood);
        b.Ellipsoid(new(0, 0.4f, 0.25f), new(0.62f, 0.58f, 0.6f), 8, 12, snow);
        b.Ellipsoid(new(0, 1.15f, 0.1f), new(0.46f, 0.44f, 0.44f), 8, 12, snow);
        b.Ellipsoid(new(0, 1.8f, 0f), new(0.36f, 0.35f, 0.35f), 8, 12, snow);
        b.Cylinder(new(0, 1.78f, 0.3f), new(0, 1.72f, 0.72f), 0.07f, 0.01f, 7, Palette.Orange);
        b.Box(new(0, 1.93f, 0.31f), new(0.56f, 0.05f, 0.06f), Palette.Black);
        foreach (int side in Util.Sides)
        {
            b.Ellipsoid(new(side * 0.15f, 1.89f, 0.32f), new(0.13f, 0.09f, 0.05f), 5, 9, Palette.Black);
            b.Cylinder(new(side * 0.4f, 1.3f, 0.1f), new(side * 0.95f, 1.1f, 0.5f), 0.035f, 0.025f, 5, DarkWood);
        }
        for (int i = -2; i <= 2; i++) b.Ellipsoid(new(i * 0.07f, 1.62f + 0.012f * i * i, 0.33f), new(0.022f, 0.022f, 0.02f), 4, 5, Palette.Black);
        b.Transform = place;
        // Something cold in one hand.
        b.Cylinder(new(1f, 1.25f, 1.1f), new(1f, 1.6f, 1.1f), 0.08f, 0.13f, 8, Palette.Orange);
        b.Cylinder(new(1.03f, 1.5f, 1.1f), new(1.12f, 1.9f, 1.1f), 0.015f, 0.015f, 5, Palette.Red);
        // The parasol.
        b.Cylinder(new(-1.5f, -0.4f, 0), new(-1.2f, 3.4f, 0.2f), 0.05f, 0.05f, 6, Palette.White);
        for (int i = 0; i < 10; i++)
        {
            Vector3 top = new(-1.2f, 3.5f, 0.2f);
            Vector3 Rim(int k) => new(-1.2f + MathF.Cos(MathF.Tau * k / 10) * 1.9f, 2.75f, 0.2f + MathF.Sin(MathF.Tau * k / 10) * 1.9f);
            Color color = i % 2 == 0 ? Palette.Red : Palette.White;
            b.QuadOut(Rim(i), Rim(i + 1), top, top, new(-1.2f, 1f, 0.2f), color);
            b.QuadOut(Rim(i), Rim(i + 1), top, top, new(-1.2f, 9f, 0.2f), Util.Mix(color, Palette.Black, 0.2f));
        }
        b.Transform = Matrix4x4.CreateRotationY(-0.2f) * Matrix4x4.CreateTranslation(3f, 0, 0.5f) * place;
        MountainModels.Sign(b, Palette.White, Palette.Black, "DO NOT", "DISTURB");
        b.Transform = place;
    }

    /// <summary>Has taken the wrong turn somewhere and would like a lift.</summary>
    static void Penguin(MeshBuilder b)
    {
        Color black = new(44, 48, 62, 255);
        Matrix4x4 place = b.Transform;
        b.Transform = Matrix4x4.CreateScale(1.4f) * place;
        b.Ellipsoid(new(0, 0.78f, 0), new(0.44f, 0.72f, 0.4f), 8, 12, black);
        b.Ellipsoid(new(0, 0.72f, 0.11f), new(0.34f, 0.6f, 0.33f), 7, 10, Palette.White);
        b.Ellipsoid(new(0, 1.58f, 0.02f), new(0.28f, 0.27f, 0.27f), 8, 12, black);
        b.Cylinder(new(0, 1.55f, 0.26f), new(0, 1.5f, 0.48f), 0.07f, 0.01f, 7, Palette.Orange);
        foreach (int side in Util.Sides)
        {
            b.Ellipsoid(new(side * 0.11f, 1.63f, 0.22f), new(0.07f, 0.08f, 0.05f), 5, 8, Palette.White);
            b.Ellipsoid(new(side * 0.11f, 1.63f, 0.26f), new(0.03f, 0.04f, 0.03f), 4, 6, Palette.Black);
            b.Ellipsoid(new(side * 0.17f, 0.05f, 0.14f), new(0.14f, 0.06f, 0.22f), 4, 7, Palette.Orange);
        }
        b.Cylinder(new(-0.38f, 1.1f, 0), new(-0.85f, 1.45f, 0.1f), 0.12f, 0.07f, 7, black);
        b.Cylinder(new(0.38f, 1.1f, 0), new(0.66f, 0.5f, 0.1f), 0.12f, 0.07f, 7, black);
        b.Box(new(0.7f, 0.25f, 0.12f), new(0.22f, 0.42f, 0.6f), new(166, 92, 60, 255));
        // A scarf, because it is a cold country after all.
        b.Cylinder(new(0, 1.28f, 0.02f), new(0, 1.4f, 0.02f), 0.3f, 0.27f, 12, Palette.Red);
        b.Transform = Matrix4x4.CreateRotationY(0.15f) * Matrix4x4.CreateTranslation(-2.6f, 0, 0) * place;
        MountainModels.Sign(b, new(226, 190, 136, 255), Palette.Black, "SOUTH", "POLE?");
        b.Transform = place;
    }
}
