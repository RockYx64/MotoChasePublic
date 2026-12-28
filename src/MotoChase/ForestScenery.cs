using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The narrow road through the forest, with trees right behind its wooden rails.</summary>
sealed class ForestScenery : Scenery
{
    const int Variants = 6, ClearingVariants = 2;

    static readonly Color[] GroundColors = [new(92, 144, 66, 255), new(84, 134, 62, 255), new(106, 150, 70, 255), new(112, 130, 74, 255)];
    static readonly Color Wood = new(158, 116, 76, 255), DarkWood = new(112, 78, 52, 255), Fur = new(146, 96, 58, 255);

    readonly Mesh road, fieldLeft, fieldRight, logs, highSeat, deer, bear, warning;
    readonly Mesh[] woods = new Mesh[Variants], clearings = new Mesh[ClearingVariants];

    static Track Track => Track.CountryRoad;

    protected override (float X, float Spacing) Posts => (Track.RailX + 0.45f, ChunkLength / 2);

    public ForestScenery()
    {
        road = BuildRoad();
        fieldLeft = BuildField(-1);
        fieldRight = BuildField(1);
        for (int i = 0; i < Variants; i++) woods[i] = BuildWoods(new Random(500 + i), clearing: false);
        for (int i = 0; i < ClearingVariants; i++) clearings[i] = BuildWoods(new Random(600 + i), clearing: true);

        logs = Make(b =>
        {
            foreach (var (z, y) in new[] { (-1.1f, 0.4f), (-0.3f, 0.4f), (0.5f, 0.4f), (1.3f, 0.4f), (-0.7f, 1.08f), (0.1f, 1.08f), (0.9f, 1.08f), (-0.3f, 1.76f), (0.5f, 1.76f) })
            {
                b.Cylinder(new(-2.6f, y, z), new(2.6f, y, z), 0.4f, 0.4f, 10, DarkWood);
                foreach (int side in Util.Sides) b.Cylinder(new(side * 2.6f, y, z), new(side * 2.62f, y, z), 0.33f, 0.33f, 10, new(222, 184, 132, 255));
            }
        });
        highSeat = Make(b =>
        {
            foreach (int x in Util.Sides)
                foreach (int z in Util.Sides) b.Cylinder(new(x * 1.1f, 0, z * 1.1f), new(x * 0.8f, 4.2f, z * 0.8f), 0.1f, 0.09f, 6, DarkWood);
            b.Box(new(0, 4.2f, 0), new(2f, 0.16f, 2f), Wood);
            b.Box(new(0, 4.75f, 0), new(2f, 1f, 2f), Wood);
            foreach (int x in Util.Sides)
                foreach (int z in Util.Sides) b.Box(new(x * 0.92f, 5.6f, z * 0.92f), new(0.14f, 0.9f, 0.14f), DarkWood);
            b.Gable(new(0, 6f, 0), new(2.3f, 2.3f), 0.05f, 0.7f, Wood, new(84, 104, 78, 255));
            for (int i = 0; i < 9; i++) b.Box(new(0, 0.4f + i * 0.46f, 1.15f - i * 0.03f), new(0.7f, 0.08f, 0.08f), Wood);
        });
        deer = Make(b =>
        {
            Color coat = new(188, 128, 78, 255), light = new(240, 218, 186, 255);
            b.Ellipsoid(new(0, 1.15f, 0.1f), new(0.3f, 0.34f, 0.72f), 7, 10, coat);
            b.Ellipsoid(new(0, 1.2f, 0.76f), new(0.14f, 0.18f, 0.1f), 5, 7, light);
            b.Cylinder(new(0, 1.3f, -0.45f), new(0, 1.95f, -0.8f), 0.17f, 0.11f, 8, coat);
            b.Ellipsoid(new(0, 2.02f, -0.98f), new(0.14f, 0.15f, 0.27f), 6, 9, coat);
            b.Ellipsoid(new(0, 1.98f, -1.24f), new(0.07f, 0.06f, 0.05f), 4, 6, Palette.Black);
            foreach (int side in Util.Sides)
            {
                foreach (float z in (float[])[-0.4f, 0.55f]) b.Cylinder(new(side * 0.17f, 0, z), new(side * 0.15f, 1f, z), 0.045f, 0.08f, 6, coat);
                b.Ellipsoid(new(side * 0.12f, 2.06f, -1.06f), new(0.035f, 0.045f, 0.045f), 4, 6, Palette.Black);
                b.Cylinder(new(side * 0.12f, 2.1f, -0.84f), new(side * 0.32f, 2.24f, -0.78f), 0.06f, 0.02f, 5, coat);
                b.Cylinder(new(side * 0.07f, 2.12f, -0.9f), new(side * 0.34f, 2.62f, -0.74f), 0.03f, 0.02f, 5, light);
                b.Cylinder(new(side * 0.34f, 2.62f, -0.74f), new(side * 0.26f, 2.95f, -0.9f), 0.025f, 0.01f, 5, light);
                b.Cylinder(new(side * 0.24f, 2.42f, -0.8f), new(side * 0.36f, 2.6f, -1.06f), 0.025f, 0.01f, 5, light);
            }
        });
        // Wants to go to the beach and is prepared for it.
        bear = Make(b =>
        {
            Color snout = new(206, 162, 116, 255);
            b.Ellipsoid(new(0, 1.05f, 0), new(0.56f, 0.75f, 0.48f), 8, 12, Fur);
            b.Ellipsoid(new(0, 2.02f, 0.04f), new(0.4f, 0.38f, 0.37f), 8, 12, Fur);
            b.Ellipsoid(new(0, 1.93f, 0.36f), new(0.19f, 0.15f, 0.16f), 6, 9, snout);
            b.Ellipsoid(new(0, 1.99f, 0.51f), new(0.075f, 0.055f, 0.05f), 5, 7, Palette.Black);
            foreach (int side in Util.Sides)
            {
                b.Ellipsoid(new(side * 0.29f, 2.36f, 0.02f), new(0.14f, 0.14f, 0.08f), 5, 8, Fur);
                b.Ellipsoid(new(side * 0.29f, 2.36f, 0.06f), new(0.08f, 0.08f, 0.06f), 5, 7, snout);
                b.Ellipsoid(new(side * 0.15f, 2.1f, 0.35f), new(0.13f, 0.09f, 0.05f), 5, 9, Palette.Black);
                b.Cylinder(new(side * 0.26f, 0, 0.02f), new(side * 0.26f, 0.6f, 0), 0.22f, 0.22f, 9, Fur);
                b.Ellipsoid(new(side * 0.26f, 0.09f, 0.16f), new(0.2f, 0.1f, 0.26f), 5, 8, Fur);
            }
            b.Box(new(0, 2.12f, 0.36f), new(0.12f, 0.03f, 0.05f), Palette.Black);
            // Swimming ring.
            for (int i = 0; i < 14; i++)
            {
                float a0 = MathF.Tau * i / 14, a1 = MathF.Tau * (i + 1) / 14;
                b.Cylinder(new(MathF.Cos(a0) * 0.68f, 0.88f, MathF.Sin(a0) * 0.6f), new(MathF.Cos(a1) * 0.68f, 0.88f, MathF.Sin(a1) * 0.6f), 0.15f, 0.15f, 7,
                    i / 2 % 2 == 0 ? Palette.Red : Palette.White);
            }
            // One paw holds the sign, the other one points down the road.
            b.Cylinder(new(-0.46f, 1.45f, 0.05f), new(-0.98f, 1.75f, 0.2f), 0.17f, 0.13f, 8, Fur);
            b.Ellipsoid(new(-1.02f, 1.78f, 0.2f), new(0.16f, 0.15f, 0.15f), 5, 8, Fur);
            b.Cylinder(new(-1.04f, 1.86f, 0.2f), new(-1.04f, 2.08f, 0.2f), 0.055f, 0.045f, 6, Fur);
            b.Cylinder(new(0.46f, 1.45f, 0.05f), new(0.85f, 1.72f, 0.24f), 0.17f, 0.13f, 8, Fur);
            b.Cylinder(new(0.88f, 1.4f, 0.26f), new(0.88f, 2.3f, 0.26f), 0.035f, 0.035f, 6, Wood);
            b.Box(new(0.88f, 2.5f, 0.28f), new(1.2f, 0.62f, 0.06f), new(226, 190, 136, 255));
            VehicleModels.PixelText(b, "BEACH", new(0.88f, 2.5f, 0.3f), 0.055f, Palette.Black);
        });
        warning = Make(b =>
        {
            b.Cylinder(new(0, 0, 0), new(0, 2.7f, 0), 0.04f, 0.04f, 6, Palette.Metal);
            Triangle(0.62f, 0.05f, Palette.Red);
            Triangle(0.44f, 0.07f, Palette.White);
            // Leaping deer: body, neck, head, legs and antlers.
            Bar(-0.02f, -0.1f, 0.26f, 0.09f, -0.25f);
            Bar(0.13f, 0.01f, 0.06f, 0.14f, -0.5f);
            Bar(0.18f, 0.08f, 0.1f, 0.05f, 0.1f);
            Bar(-0.17f, -0.2f, 0.035f, 0.17f, 0.6f);
            Bar(0.13f, -0.17f, 0.035f, 0.15f, -0.9f);
            Bar(0.13f, 0.15f, 0.025f, 0.1f, 0.4f);

            void Triangle(float radius, float z, Color color)
            {
                Vector3 P(float angle) => new(MathF.Sin(angle) * radius, 2.4f + MathF.Cos(angle) * radius, z);
                b.Quad(P(MathF.Tau / 3), P(0), P(0), P(-MathF.Tau / 3), color);
                b.Quad(P(-MathF.Tau / 3) with { Z = 0.03f }, P(0) with { Z = 0.03f }, P(0) with { Z = 0.03f }, P(MathF.Tau / 3) with { Z = 0.03f }, Palette.Metal);
            }

            void Bar(float x, float y, float w, float h, float turn)
            {
                b.Transform = Matrix4x4.CreateRotationZ(turn) * Matrix4x4.CreateTranslation(x, 2.36f + y, 0.08f);
                b.Box(Vector3.Zero, new(w, h, 0.02f), Palette.Black);
                b.Transform = Matrix4x4.Identity;
            }
        });
    }

    Mesh BuildRoad()
    {
        Color asphalt = new(80, 82, 91, 255), line = new(240, 240, 232, 255);
        Color gravel = new(168, 154, 126, 255), gravelDark = new(156, 143, 117, 255), verge = new(100, 156, 66, 255), vergeDark = new(92, 146, 62, 255);
        var b = new MeshBuilder();
        const float step = 4f, dash = 0.07f;
        float rail = Track.RailX, edge = Track.GravelX;
        for (int i = 0; i < ChunkLength / step; i++)
        {
            float z0 = -i * step, z1 = z0 - step;
            void Strip(float x0, float x1, Color c) => b.Quad(new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1), new(x0, 0, z1), c);

            Strip(-13f, -rail, i % 2 == 0 ? verge : vergeDark);
            Strip(-rail, -edge, i % 2 == 0 ? gravel : gravelDark);
            Strip(-edge, -edge + 0.1f, asphalt);
            Strip(-edge + 0.1f, -edge + 0.24f, line);
            Strip(-edge + 0.24f, -dash, asphalt);
            Strip(-dash, dash, i % 3 == 0 ? line : asphalt);
            Strip(dash, edge - 0.24f, asphalt);
            Strip(edge - 0.24f, edge - 0.1f, line);
            Strip(edge - 0.1f, edge, asphalt);
            Strip(edge, rail, i % 2 == 0 ? gravel : gravelDark);
            Strip(rail, 13f, i % 2 == 0 ? verge : vergeDark);

            foreach (int side in Util.Sides)
            {
                b.Box(new(side * (rail + 0.1f), 0.64f, z0 - step / 2), new(0.14f, 0.24f, step), Wood);
                b.Box(new(side * (rail + 0.2f), 0.36f, z0 - step / 2), new(0.2f, 0.72f, 0.2f), DarkWood);
            }
        }
        AddPosts(b);
        return b.Build();
    }

    /// <summary>
    /// The trees along one piece of road, made for the right side: x is the distance from the middle of the road.
    /// One mesh per piece keeps hundreds of trees cheap.
    /// </summary>
    static Mesh BuildWoods(Random rng, bool clearing)
    {
        var b = new MeshBuilder();
        // Undergrowth right behind the rails.
        for (float z = 0.5f; z < ChunkLength; z += rng.Range(1.5f, 3.4f))
        {
            At(rng.Range(5.9f, 7.4f), z, rng.Range(0.4f, 0.8f));
            float kind = rng.NextSingle();
            if (kind < 0.4f) Bush(b);
            else if (kind < 0.72f) Fern(b, rng);
            else if (kind < 0.84f) Mushroom(b);
            else Boulder(b);
        }

        if (clearing)
        {
            for (int i = 0; i < 9; i++)
            {
                At(rng.Range(8f, 22f), rng.Range(0f, ChunkLength), rng.Range(0.5f, 1f));
                if (i < 5) Bush(b); else if (i < 7) Mushroom(b); else Boulder(b);
            }
            Row(25f, 31f, 4.2f, 1.2f, 1.8f);
        }
        else
        {
            Row(7.6f, 9.8f, 4.6f, 1f, 1.7f);
            Row(11f, 17f, 3.4f, 1.2f, 1.9f);
            Row(19f, 30f, 3f, 1.4f, 2.1f);
        }
        // Behind that a dark wall of firs closes the view.
        for (float z = 1f; z < ChunkLength; z += 3.4f)
        {
            b.Transform = Matrix4x4.CreateTranslation(rng.Range(34f, 40f), 0, -z);
            float height = rng.Range(11f, 17f);
            b.Cylinder(Vector3.Zero, new(0, height, 0), 3.4f, 0.1f, 6, Util.Mix(new(30, 88, 60, 255), new(48, 112, 70, 255), rng.NextSingle()));
        }
        return b.Build();

        void At(float x, float z, float size) => b.Transform =
            Matrix4x4.CreateScale(size, size * rng.Range(0.9f, 1.15f), size) * Matrix4x4.CreateRotationY(rng.Range(0f, MathF.Tau)) * Matrix4x4.CreateTranslation(x, 0, -z);

        void Row(float near, float far, float spacing, float small, float big)
        {
            for (float z = rng.Range(0f, spacing); z < ChunkLength; z += spacing * rng.Range(0.75f, 1.25f))
            {
                At(rng.Range(near, far), z, rng.Range(small, big));
                float kind = rng.NextSingle();
                if (kind < 0.62f) TallTree(b, rng.Range(0.2f, 1f));
                else if (kind < 0.86f) RoundTree(b);
                else Birch(b);
            }
        }
    }

    static void Bush(MeshBuilder b)
    {
        b.Ellipsoid(new(0, 0.5f, 0), new(0.9f, 0.75f, 0.9f), 5, 8, new(74, 146, 62, 255));
        b.Ellipsoid(new(0.8f, 0.35f, 0.4f), new(0.6f, 0.5f, 0.6f), 5, 7, new(96, 168, 74, 255));
    }

    static void Fern(MeshBuilder b, Random rng)
    {
        Matrix4x4 place = b.Transform;
        for (int i = 0; i < 7; i++)
        {
            b.Transform = Matrix4x4.CreateRotationX(0.75f) * Matrix4x4.CreateRotationY(MathF.Tau * i / 7 + rng.Range(-0.2f, 0.2f)) * place;
            b.Frustum(Vector3.Zero, new(0.16f, 0.05f), new(0.03f, 0.02f), 1.3f, i % 2 == 0 ? new(98, 176, 72, 255) : new(82, 156, 66, 255));
        }
        b.Transform = place;
    }

    static void Mushroom(MeshBuilder b)
    {
        b.Cylinder(Vector3.Zero, new(0, 0.62f, 0), 0.16f, 0.12f, 8, new(244, 236, 216, 255));
        b.Ellipsoid(new(0, 0.66f, 0), new(0.52f, 0.32f, 0.52f), 7, 12, new(222, 52, 44, 255));
        for (int i = 0; i < 6; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 6);
            b.Ellipsoid(new(cos * 0.37f, 0.84f, sin * 0.37f), new(0.075f, 0.05f, 0.075f), 4, 6, Palette.White);
        }
        b.Ellipsoid(new(0, 0.97f, 0), new(0.1f, 0.05f, 0.1f), 4, 6, Palette.White);
    }

    static void Boulder(MeshBuilder b)
    {
        b.Ellipsoid(new(0, 0.3f, 0), new(1f, 0.62f, 0.8f), 4, 6, new(142, 144, 148, 255));
        b.Ellipsoid(new(0.1f, 0.66f, 0), new(0.6f, 0.3f, 0.5f), 4, 6, new(96, 150, 80, 255));
    }

    static void Birch(MeshBuilder b)
    {
        b.Cylinder(Vector3.Zero, new(0, 4.4f, 0), 0.17f, 0.1f, 7, new(236, 234, 226, 255));
        foreach (float y in (float[])[0.7f, 1.3f, 2.1f, 2.6f]) b.Cylinder(new(0, y, 0), new(0, y + 0.1f, 0), 0.172f, 0.17f, 7, new(74, 72, 72, 255));
        b.Ellipsoid(new(0, 4.5f, 0), new(1.2f, 1.7f, 1.2f), 6, 9, new(142, 190, 84, 255));
        b.Ellipsoid(new(0.5f, 3.5f, 0.3f), new(0.8f, 0.8f, 0.8f), 5, 7, new(160, 204, 96, 255));
    }

    public override void DrawChunk(Renderer r, int k, Matrix4x4 chunk, float time, bool night)
    {
        r.Draw(road, chunk);
        int section = (int)MathF.Floor(k / 6f), part = (int)MathF.Floor(k / 2f);
        r.Draw(fieldLeft, chunk, GroundColors[(int)(Util.Hash01(section, 1) * GroundColors.Length)]);
        r.Draw(fieldRight, chunk, GroundColors[(int)(Util.Hash01(section, 2) * GroundColors.Length)]);

        foreach (int side in Util.Sides)
        {
            // Turning a piece around puts the trees on the other side of the road.
            Matrix4x4 place = side > 0 ? chunk : Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, 0, -ChunkLength) * chunk;
            bool open = Util.Hash01(part, 30, side) < 0.14f;
            Mesh[] kinds = open ? clearings : woods;
            r.Draw(kinds[(int)(Util.Hash01(k, 31, side) * kinds.Length)], place);

            if (open)
            {
                float what = Util.Hash01(k, 32, side), turn = MathF.Tau * Util.Hash01(k, 33, side);
                Mesh mesh = what < 0.35f ? logs : what < 0.6f ? highSeat : deer;
                Put(mesh, side * (mesh.VaoId == logs.VaoId ? 11f : 15f), -14f, mesh.VaoId == deer.VaoId ? turn : side * -0.5f);
                if (mesh.VaoId == deer.VaoId) Put(deer, side * 19f, -20f, turn + 2f);
            }
            else if (night) DrawEyes(side);
        }

        DrawArrows(r, Track, k, chunk, Track.RailX + 0.95f, ChunkLength / 2);
        if (Mod(k, 23) == 7) Put(warning, 5.9f, -9f, 0f);
        if (Mod(k, 37) == 11) Put(bear, 6.1f, -5f, -0.35f);

        void Put(Mesh mesh, float x, float z, float turn) =>
            r.Draw(mesh, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, 0, z) * chunk);

        // At night somebody is watching from the forest.
        void DrawEyes(int side)
        {
            for (int i = 0; i < 2; i++)
            {
                if (Util.Hash01(k, 40 + i, side) > 0.3f || (time + 7f * Util.Hash01(k, 42 + i, side)) % 3.4f < 0.14f) continue;
                float height = Util.Lerp(0.5f, 2.6f, Util.Hash01(k, 44 + i, side)), apart = 0.09f + height * 0.03f;
                foreach (int eye in Util.Sides)
                    r.Draw(r.GlowCube, Matrix4x4.CreateScale(apart * 0.62f, apart * 0.8f, 0.05f)
                        * Matrix4x4.CreateTranslation(side * Util.Lerp(6.6f, 7.4f, Util.Hash01(k, 46 + i, side)) + eye * apart, height, -30f * Util.Hash01(k, 48 + i, side)) * chunk,
                        height > 1.8f ? new(255, 214, 80, 255) : new(190, 240, 110, 255));
            }
        }
    }
}
