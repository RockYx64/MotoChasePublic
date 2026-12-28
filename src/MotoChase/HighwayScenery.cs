using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The motorway through sunny farmland.</summary>
sealed class HighwayScenery : Scenery
{
    static readonly Color[] FieldColors =
        [new(134, 198, 82, 255), new(118, 184, 74, 255), new(226, 200, 98, 255), new(150, 208, 92, 255), new(176, 140, 96, 255)];

    readonly Mesh road, fieldLeft, fieldRight;
    readonly Mesh roundTree, tallTree, bush, bale, barn, cow, fence, turbine, rotor, bridge, gantry;

    static Track Track => Track.Highway;

    protected override (float X, float Spacing) Posts => (Track.RailX + 0.8f, ChunkLength);

    public HighwayScenery()
    {
        road = BuildRoad();
        fieldLeft = BuildField(-1);
        fieldRight = BuildField(1);

        roundTree = Make(RoundTree);
        tallTree = Make(b => TallTree(b));
        bush = Make(b =>
        {
            b.Ellipsoid(new(0, 0.5f, 0), new(0.9f, 0.75f, 0.9f), 5, 8, new(92, 170, 70, 255));
            b.Ellipsoid(new(0.8f, 0.35f, 0.4f), new(0.6f, 0.5f, 0.6f), 5, 7, new(116, 190, 84, 255));
        });
        bale = Make(b =>
        {
            b.Cylinder(new(-0.7f, 0.8f, 0), new(0.7f, 0.8f, 0), 0.8f, 0.8f, 12, new(236, 200, 96, 255));
            b.Cylinder(new(-0.72f, 0.8f, 0), new(0.72f, 0.8f, 0), 0.4f, 0.4f, 10, new(214, 172, 72, 255));
        });
        barn = Make(b =>
        {
            b.Gable(Vector3.Zero, new(9, 14), 4.5f, 3.5f, new(206, 70, 56, 255), new(104, 76, 74, 255));
            b.Box(new(0, 1.7f, 7), new(3.4f, 3.4f, 0.15f), Palette.White);
            b.Box(new(0, 1.7f, 7.05f), new(3.0f, 3.0f, 0.15f), new(168, 52, 44, 255));
            b.Cylinder(new(7.5f, 0, 2), new(7.5f, 9, 2), 2, 2, 12, Palette.Metal);
            b.Ellipsoid(new(7.5f, 9, 2), new(2, 1.4f, 2), 6, 12, Palette.White);
        });
        cow = Make(b =>
        {
            b.Box(new(0, 1.05f, 0), new(0.75f, 0.75f, 1.6f), Palette.White);
            b.Box(new(0.05f, 1.15f, 0.3f), new(0.78f, 0.45f, 0.5f), Palette.Black);
            b.Box(new(-0.05f, 1.2f, -0.45f), new(0.78f, 0.4f, 0.4f), Palette.Black);
            b.Box(new(0, 1.4f, -1.0f), new(0.45f, 0.5f, 0.5f), Palette.White);
            b.Box(new(0, 1.28f, -1.28f), new(0.4f, 0.24f, 0.14f), new(255, 170, 170, 255));
            foreach (int x in Util.Sides)
                foreach (int z in Util.Sides)
                    b.Box(new(x * 0.25f, 0.35f, z * 0.6f), new(0.18f, 0.7f, 0.18f), Palette.White);
        });
        fence = Make(b =>
        {
            for (int i = 0; i < 6; i++) b.Box(new(0, 0.55f, -i * 6f), new(0.14f, 1.1f, 0.14f), new(168, 128, 88, 255));
            for (int i = 0; i < 6; i++)
                foreach (float y in (float[])[0.5f, 0.92f])
                    b.Box(new(0, y, -i * 6f - 3f), new(0.07f, 0.13f, 6f), new(190, 148, 104, 255));
        });
        turbine = Make(b =>
        {
            b.Cylinder(Vector3.Zero, new(0, 34, 0), 1.1f, 0.6f, 10, Palette.White);
            b.Box(new(0, 34.4f, 0), new(1.5f, 1.5f, 3.6f), Palette.White);
        });
        rotor = Make(b =>
        {
            b.Ellipsoid(Vector3.Zero, new(0.8f, 0.8f, 0.8f), 5, 8, Palette.Red);
            for (int i = 0; i < 3; i++)
            {
                b.Transform = Matrix4x4.CreateRotationZ(MathF.Tau * i / 3);
                b.Frustum(new(0, 0.4f, 0), new(1.1f, 0.3f), new(0.3f, 0.15f), 14f, Palette.White);
            }
        });
        bridge = Make(b =>
        {
            Color concrete = new(202, 200, 192, 255);
            b.Box(new(0, 6.9f, -18), new(64, 1.1f, 9), concrete);
            foreach (float z in (float[])[-13.6f, -22.4f]) b.Box(new(0, 7.9f, z), new(64, 0.9f, 0.25f), Palette.Orange);
            foreach (int side in Util.Sides)
            {
                b.Box(new(side * 10.8f, 3.2f, -18), new(1.2f, 6.4f, 7), concrete);
                b.Frustum(new(side * 34, 0, -18), new(44, 26), new(22, 10), 7.4f, FieldColors[1], topShift: new(side * 6, 0));
            }
        });
        gantry = Make(b =>
        {
            foreach (int side in Util.Sides) b.Cylinder(new(side * 10, 0, 0), new(side * 10, 7.4f, 0), 0.2f, 0.16f, 8, Palette.Metal);
            b.Box(new(0, 7.1f, 0), new(20, 0.25f, 0.25f), Palette.Metal);
            b.Box(new(0, 6.2f, 0), new(20, 0.2f, 0.2f), Palette.Metal);
            Color blue = new(40, 96, 200, 255);
            for (int lane = 0; lane < Track.LaneCount; lane++)
            {
                float x = Track.LaneX(lane);
                b.Box(new(x, 6.7f, 0.18f), new(2.9f, 2.1f, 0.1f), Palette.White);
                b.Box(new(x, 6.7f, 0.2f), new(2.75f, 1.95f, 0.1f), blue);
                // Arrow down to the lane.
                b.Box(new(x, 6.95f, 0.22f), new(0.24f, 1.0f, 0.1f), Palette.White);
                b.Quad(new(x, 5.95f, 0.28f), new(x + 0.5f, 6.5f, 0.28f), new(x + 0.5f, 6.5f, 0.28f), new(x - 0.5f, 6.5f, 0.28f), Palette.White);
            }
        });
    }

    Mesh BuildRoad()
    {
        Color asphalt = new(88, 91, 102, 255), shoulder = new(102, 105, 114, 255), line = new(246, 246, 240, 255);
        Color verge = new(126, 192, 78, 255), vergeDark = new(116, 180, 72, 255);
        var b = new MeshBuilder();
        const float step = 6f, dash = 0.1f;
        float half = Track.HalfWidth;
        for (int i = 0; i < ChunkLength / step; i++)
        {
            float z0 = -i * step, z1 = z0 - step;
            void Strip(float x0, float x1, Color c) => b.Quad(new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1), new(x0, 0, z1), c);

            // Strips lie side by side instead of on top of each other, so lines never flicker in the distance.
            Strip(-13f, -Track.RailX, i % 2 == 0 ? verge : vergeDark);
            Strip(-Track.RailX, -half - 0.2f, shoulder);
            Strip(-half - 0.2f, -half, line);
            float x = -half;
            for (int lane = 1; lane < Track.LaneCount; lane++)
            {
                float border = -half + lane * Track.LaneWidth;
                Strip(x, border - dash, asphalt);
                Strip(border - dash, border + dash, i % 3 == 0 ? line : asphalt);
                x = border + dash;
            }
            Strip(x, half, asphalt);
            Strip(half, half + 0.2f, line);
            Strip(half + 0.2f, Track.RailX, shoulder);
            Strip(Track.RailX, 13f, i % 2 == 0 ? verge : vergeDark);

            foreach (int side in Util.Sides)
            {
                b.Box(new(side * (Track.RailX + 0.14f), 0.68f, z0 - step / 2), new(0.1f, 0.32f, step), Palette.Metal);
                b.Box(new(side * (Track.RailX + 0.08f), 0.68f, z0 - step / 2), new(0.06f, 0.09f, step), Palette.White);
                b.Box(new(side * (Track.RailX + 0.24f), 0.4f, z0 - step / 2), new(0.12f, 0.8f, 0.16f), Palette.DarkMetal);
            }
        }
        AddPosts(b);
        return b.Build();
    }

    public override void DrawChunk(Renderer r, int k, Matrix4x4 chunk, float time, bool night)
    {
        r.Draw(road, chunk);
        int section = (int)MathF.Floor(k / 5f);
        r.Draw(fieldLeft, chunk, FieldColors[(int)(Util.Hash01(section, 1) * FieldColors.Length)]);
        r.Draw(fieldRight, chunk, FieldColors[(int)(Util.Hash01(section, 2) * FieldColors.Length)]);

        bool hasBridge = Mod(k, 41) == 23;
        if (hasBridge) r.Draw(bridge, chunk);
        if (Mod(k, 29) == 12) r.Draw(gantry, chunk);
        if (!hasBridge) DrawArrows(r, Track, k, chunk, Track.RailX + 1.4f, ChunkLength);

        for (int side = -1; side <= 1; side += 2)
        {
            if (hasBridge) continue;
            if (Util.Hash01(section, 3, side) < 0.45f) r.Draw(fence, Matrix4x4.CreateTranslation(side * 13.4f, 0, 0) * chunk);

            // One plant close to the road in every section gives a constant feeling of speed.
            Place(side, 0, Util.Hash01(k, 10, side) < 0.5f ? bush : tallTree, 15.5f + 3f * Util.Hash01(k, 11, side));
            for (int i = 1; i <= 5; i++)
            {
                float kind = Util.Hash01(k * 7 + i, 12, side), spread = Util.Hash01(k * 7 + i, 13, side);
                float x = 21f + 110f * spread * spread;
                Mesh mesh = kind < 0.32f ? roundTree : kind < 0.60f ? tallTree : kind < 0.74f ? bush : kind < 0.88f ? bale : cow;
                Place(side, i, mesh, x);
            }
            if (Util.Hash01(k, 20, side) < 0.07f)
                r.Draw(barn, Matrix4x4.CreateRotationY(side * -0.5f) * Matrix4x4.CreateTranslation(side * 48f, 0, -18) * chunk);
            if (Util.Hash01(k, 21, side) < 0.11f)
            {
                Matrix4x4 tower = Matrix4x4.CreateTranslation(side * Util.Lerp(75, 190, Util.Hash01(k, 22, side)), 0, -10) * chunk;
                r.Draw(turbine, tower);
                r.Draw(rotor, Matrix4x4.CreateRotationZ(time * 0.9f + k) * Matrix4x4.CreateTranslation(0, 34.4f, 2.2f) * tower);
            }
        }

        void Place(int side, int i, Mesh mesh, float x)
        {
            float size = Util.Lerp(0.8f, 1.35f, Util.Hash01(k * 7 + i, 14, side));
            if (mesh.VaoId == cow.VaoId) size = 1f;
            Matrix4x4 m = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(MathF.Tau * Util.Hash01(k * 7 + i, 15, side));
            r.Draw(mesh, m * Matrix4x4.CreateTranslation(side * x, 0, -ChunkLength * Util.Hash01(k * 7 + i, 16, side)) * chunk);
        }
    }
}
