using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Small drawings for the cards in the menu. All of them consist of two colours: ink and paper.</summary>
static class MenuPictures
{
    /// <summary>A cup for the winner, 112 high.</summary>
    public static void Cup(Ui ui, float x, float y, Color ink, Color paper)
    {
        foreach (int side in Util.Sides)
        {
            ui.Disc(x + side * 33, y + 25, 21, ink);
            ui.Disc(x + side * 33, y + 25, 13, paper);
        }
        ui.Convex([new(x - 37, y), new(x + 37, y), new(x + 31, y + 36), new(x + 11, y + 64), new(x - 11, y + 64), new(x - 31, y + 36)], ink);
        ui.Box(x - 7, y + 60, 14, 24, ink);
        ui.Convex([new(x - 22, y + 82), new(x + 22, y + 82), new(x + 28, y + 94), new(x - 28, y + 94)], ink);
        ui.Box(x - 38, y + 98, 76, 14, ink);
        ui.Fast("1", x + 1, y + 29, 44, paper, 0.5f);
    }

    /// <summary>An empty road towards the evening sun, 112 high.</summary>
    public static void OpenRoad(Ui ui, float x, float y, Color ink, Color paper)
    {
        const float horizon = 56f;
        for (int i = 1; i < 8; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.PI * i / 8);
            ui.Line(new(x + cos * 37, y + horizon - sin * 37), new(x + cos * 53, y + horizon - sin * 53), 4, ink);
        }
        ui.Disc(x, y + horizon, 29, ink);
        // Whatever is below the horizon belongs to the ground.
        ui.Box(x - 60, y + horizon, 120, 30, paper);
        ui.Box(x - 80, y + horizon, 160, 3.5f, ink);
        ui.Convex([new(x - 5, y + horizon), new(x + 5, y + horizon), new(x + 62, y + 112), new(x - 62, y + 112)], ink);
        foreach (var (from, to) in new[] { (0.16f, 0.3f), (0.42f, 0.62f), (0.78f, 1f) })
        {
            float top = y + horizon + from * 56, bottom = y + horizon + to * 56, thin = Util.Lerp(0.6f, 4f, from), wide = Util.Lerp(0.6f, 4f, to);
            ui.Convex([new(x - thin, top), new(x + thin, top), new(x + wide, bottom), new(x - wide, bottom)], paper);
        }
    }

    /// <param name="x">Middle of the picture.</param>
    /// <param name="ground">Where the wheels stand.</param>
    public static void Vehicle(Ui ui, BikeKind kind, float x, float ground, float w, Color ink, Color paper)
    {
        if (kind == BikeKind.JetLag)
        {
            // The nose, the body, the tail and the flame that never quite goes out.
            Fill(ink, (0.26f, 0.13f), (0.49f, 0.19f), (0.26f, 0.29f));
            Fill(ink, (-0.33f, 0.14f), (0.27f, 0.12f), (0.27f, 0.29f), (0.1f, 0.31f), (-0.33f, 0.28f));
            Fill(ink, (-0.35f, 0.15f), (-0.35f, 0.27f), (-0.41f, 0.255f), (-0.41f, 0.165f));
            Fill(ink, (-0.43f, 0.18f), (-0.43f, 0.24f), (-0.5f, 0.21f));
            Fill(ink, (-0.1f, 0.28f), (-0.27f, 0.47f), (-0.37f, 0.47f), (-0.32f, 0.27f));
            Fill(ink, (0.23f, 0.3f), (0.14f, 0.38f), (0.04f, 0.38f), (-0.04f, 0.32f), (0.02f, 0.3f));
            Fill(paper, (0.19f, 0.305f), (0.135f, 0.36f), (0.07f, 0.36f), (0.07f, 0.31f));
            Fill(paper, (0.07f, 0.17f), (-0.2f, 0.17f), (-0.27f, 0.2f), (-0.08f, 0.2f));
            // Its eye is half closed.
            ui.Disc(x + 0.31f * w, ground - 0.225f * w, 0.034f * w, paper);
            Fill(ink, (0.27f, 0.228f), (0.36f, 0.215f), (0.36f, 0.27f), (0.27f, 0.27f));
            foreach (float wheel in (float[])[-0.17f, 0.22f])
            {
                Fill(ink, (wheel - 0.012f, 0.04f), (wheel + 0.012f, 0.04f), (wheel + 0.012f, 0.15f), (wheel - 0.012f, 0.15f));
                ui.Disc(x + wheel * w, ground - 0.042f * w, 0.042f * w, ink);
                ui.Disc(x + wheel * w, ground - 0.042f * w, 0.016f * w, paper);
            }
            return;
        }
        if (kind == BikeKind.Emma)
        {
            // Long in front and short behind, with a lip on the boot, a fin on the roof and a grin.
            Fill(ink, (-0.48f, 0.07f), (0.49f, 0.055f), (0.49f, 0.14f), (0.46f, 0.165f), (0.2f, 0.215f), (-0.47f, 0.225f));
            Fill(ink, (-0.34f, 0.22f), (0.21f, 0.205f), (0.05f, 0.298f), (-0.06f, 0.31f), (-0.17f, 0.295f));
            Fill(ink, (-0.35f, 0.215f), (-0.47f, 0.215f), (-0.5f, 0.25f), (-0.485f, 0.255f));
            Fill(ink, (-0.13f, 0.295f), (-0.2f, 0.28f), (-0.19f, 0.335f));
            Fill(paper, (0.15f, 0.225f), (-0.05f, 0.23f), (-0.05f, 0.29f), (0.04f, 0.28f));
            Fill(paper, (-0.07f, 0.23f), (-0.2f, 0.232f), (-0.235f, 0.26f), (-0.16f, 0.282f), (-0.07f, 0.29f));
            Fill(paper, (0.46f, 0.148f), (0.39f, 0.165f), (0.395f, 0.15f));
            Fill(paper, (0.49f, 0.085f), (0.42f, 0.118f), (0.49f, 0.112f));
            foreach (float wheel in (float[])[-0.29f, 0.3f])
            {
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.105f * w, paper);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.084f * w, ink);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.052f * w, paper);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.02f * w, ink);
            }
            return;
        }
        if (kind == BikeKind.Nussat)
        {
            Fill(ink, (-0.49f, 0.08f), (0.47f, 0.08f), (0.49f, 0.16f), (0.44f, 0.19f), (0.2f, 0.235f), (-0.48f, 0.235f));
            Fill(ink, (-0.47f, 0.23f), (0.23f, 0.23f), (0.08f, 0.345f), (-0.37f, 0.345f));
            Fill(paper, (-0.41f, 0.235f), (-0.23f, 0.235f), (-0.23f, 0.325f), (-0.36f, 0.325f));
            Fill(paper, (-0.21f, 0.235f), (-0.05f, 0.235f), (-0.05f, 0.325f), (-0.21f, 0.325f));
            Fill(paper, (-0.03f, 0.235f), (0.17f, 0.235f), (0.07f, 0.325f), (-0.03f, 0.325f));
            Fill(ink, (-0.34f, 0.36f), (0.02f, 0.36f), (0.02f, 0.372f), (-0.34f, 0.372f));
            foreach (float wheel in (float[])[-0.31f, 0.3f])
            {
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.105f * w, paper);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.082f * w, ink);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.04f * w, paper);
            }
            return;
        }
        if (kind == BikeKind.Tank)
        {
            Fill(ink, (-0.42f, 0f), (0.32f, 0f), (0.42f, 0.09f), (0.36f, 0.17f), (-0.44f, 0.17f), (-0.49f, 0.09f));
            Fill(ink, (-0.46f, 0.185f), (0.36f, 0.185f), (0.24f, 0.25f), (-0.44f, 0.25f));
            Fill(ink, (-0.3f, 0.26f), (0.14f, 0.26f), (0.15f, 0.33f), (0.08f, 0.4f), (-0.24f, 0.4f), (-0.31f, 0.33f));
            Fill(ink, (0.12f, 0.29f), (0.49f, 0.335f), (0.485f, 0.375f), (0.1f, 0.34f));
            Fill(ink, (-0.27f, 0.41f), (-0.09f, 0.41f), (-0.09f, 0.43f), (-0.27f, 0.43f));
            for (int i = 0; i < 5; i++) ui.Disc(x + (-0.35f + i * 0.155f) * w, ground - 0.075f * w, 0.05f * w, paper);
            ui.Disc(x + 0.07f * w, ground - 0.345f * w, 0.034f * w, paper);
            return;
        }

        // Drawn from the side with the front to the right, in shares of the width.
        foreach (float wheel in (float[])[-0.335f, 0.335f])
        {
            ui.Disc(x + wheel * w, ground - 0.15f * w, 0.15f * w, ink);
            ui.Disc(x + wheel * w, ground - 0.15f * w, 0.085f * w, paper);
        }
        Fill(ink, (0.335f, 0.13f), (0.365f, 0.15f), (0.25f, 0.5f), (0.2f, 0.5f));
        Fill(ink, (-0.35f, 0.13f), (-0.33f, 0.17f), (0f, 0.26f), (0f, 0.17f));
        if (kind == BikeKind.Cc200)
        {
            Fill(ink, (-0.1f, 0.13f), (0.12f, 0.13f), (0.14f, 0.33f), (-0.1f, 0.33f));
            Fill(ink, (-0.08f, 0.31f), (0.2f, 0.33f), (0.17f, 0.46f), (-0.02f, 0.45f));
            Fill(ink, (-0.4f, 0.37f), (-0.05f, 0.32f), (-0.05f, 0.4f), (-0.38f, 0.42f));
            Fill(ink, (0.15f, 0.51f), (0.25f, 0.49f), (0.25f, 0.53f), (0.15f, 0.55f));
            ui.Disc(x + 0.29f * w, ground - 0.42f * w, 0.05f * w, ink);
            return;
        }
        Fill(ink, (-0.1f, 0.33f), (0.2f, 0.33f), (0.14f, 0.5f), (0.02f, 0.49f));
        Fill(ink, (-0.47f, 0.48f), (-0.45f, 0.43f), (-0.08f, 0.33f), (-0.06f, 0.42f), (-0.2f, 0.42f));
        Fill(ink, (0.12f, 0.36f), (0.36f, 0.36f), (0.43f, 0.43f), (0.3f, 0.5f), (0.14f, 0.51f));
        Fill(ink, (0.17f, 0.5f), (0.33f, 0.48f), (0.2f, 0.585f));
        if (kind == BikeKind.Cc600)
        {
            Fill(ink, (-0.08f, 0.12f), (0.12f, 0.12f), (0.17f, 0.35f), (-0.08f, 0.35f));
            Fill(ink, (-0.4f, 0.34f), (-0.38f, 0.29f), (-0.06f, 0.16f), (-0.05f, 0.21f));
            Fill(paper, (0.28f, 0.42f), (0.38f, 0.41f), (0.31f, 0.46f));
            return;
        }
        Fill(ink, (-0.13f, 0.09f), (0.12f, 0.1f), (0.22f, 0.22f), (0.24f, 0.38f), (-0.02f, 0.38f), (-0.12f, 0.2f));
        Fill(paper, (-0.055f, 0.17f), (0.01f, 0.17f), (0.08f, 0.32f), (0.015f, 0.32f));
        Fill(paper, (0.27f, 0.425f), (0.39f, 0.415f), (0.29f, 0.45f));

        void Fill(Color color, params ReadOnlySpan<(float X, float Y)> corners)
        {
            Span<Vector2> points = stackalloc Vector2[corners.Length];
            for (int i = 0; i < corners.Length; i++) points[i] = new(x + corners[i].X * w, ground - corners[i].Y * w);
            ui.Convex(points, color);
        }
    }

    /// <summary>A small drawing of the road: arrows show who drives where.</summary>
    public static void Road(Ui ui, Track track, float x, float y, float h, Color ink, Color paper)
    {
        if (track.Kind == TrackKind.Mountain)
        {
            Pass(ui, x, y, h, ink, paper);
            return;
        }
        float far = track.LaneCount * 3f, near = track.LaneCount == 2 ? 62f : 96f;
        if (track.Kind == TrackKind.CountryRoad)
            foreach (int side in Util.Sides)
                foreach (float t in (float[])[0.12f, 0.42f, 0.82f])
                {
                    float bottom = y + h * (0.12f + 0.86f * t), size = Util.Lerp(20f, 66f, t), tree = x + side * (Util.Lerp(far, near, t) + size * 0.42f + 5f);
                    ui.Box(tree - size * 0.05f, bottom - size * 0.2f, size * 0.1f, size * 0.2f, ink);
                    for (int i = 0; i < 2; i++)
                    {
                        float foot = bottom - size * (0.16f + i * 0.34f), wide = size * (0.34f - i * 0.08f);
                        ui.Convex([new(tree - wide, foot), new(tree + wide, foot), new(tree, foot - size * 0.56f)], ink);
                    }
                }
        ui.Convex([new(x - far, y), new(x + far, y), new(x + near, y + h), new(x - near, y + h)], ink);

        for (int lane = 1; lane < track.LaneCount; lane++)
            foreach (var (from, to) in new[] { (0.04f, 0.13f), (0.24f, 0.4f), (0.58f, 0.86f) })
            {
                float side = lane * 2f / track.LaneCount - 1f;
                Vector2 a = At(side, from), b = At(side, to);
                float wa = Util.Lerp(0.5f, 3f, from), wb = Util.Lerp(0.5f, 3f, to);
                ui.Convex([a - new Vector2(wa, 0), a + new Vector2(wa, 0), b + new Vector2(wb, 0), b - new Vector2(wb, 0)], paper);
            }
        for (int lane = 0; lane < track.LaneCount; lane++)
        {
            float side = (lane + 0.5f) * 2f / track.LaneCount - 1f;
            bool away = track.Direction(lane) > 0;
            Vector2 tip = At(side, away ? 0.54f : 0.92f), neck = At(side, away ? 0.71f : 0.75f), tail = At(side, away ? 0.92f : 0.54f);
            float wide = track.LaneCount == 2 ? 13f : 10f;
            ui.Convex([neck - new Vector2(wide, 0), neck + new Vector2(wide, 0), tip], paper);
            ui.Convex([neck - new Vector2(wide * 0.36f, 0), neck + new Vector2(wide * 0.36f, 0), tail + new Vector2(wide * 0.36f, 0), tail - new Vector2(wide * 0.36f, 0)], paper);
        }

        Vector2 At(float side, float t) => new(x + side * Util.Lerp(far, near, t), y + h * t);
    }

    /// <summary>A mountain with snow on top, and a road that winds up to it.</summary>
    static void Pass(Ui ui, float x, float y, float h, Color ink, Color paper)
    {
        ui.Convex([At(-1.05f, 1f), At(-0.2f, 1f), At(-0.6f, 0.4f)], ink);
        ui.Convex([At(0.2f, 1f), At(1.05f, 1f), At(0.64f, 0.33f)], ink);
        ui.Convex([At(-0.86f, 1f), At(0.86f, 1f), At(0f, 0f)], ink);
        ui.Convex([At(-0.12f, 0.2f), At(0f, 0.06f), At(0.12f, 0.2f), At(0.05f, 0.26f), At(-0.05f, 0.26f)], paper);

        // From below the picture to where it gets too narrow to see.
        (float X, float Y)[] bends = [(-0.3f, 1.02f), (0.42f, 0.87f), (-0.36f, 0.72f), (0.26f, 0.6f), (-0.2f, 0.5f), (0.13f, 0.42f), (-0.07f, 0.36f)];
        for (int i = 0; i + 1 < bends.Length; i++)
        {
            float wide = Util.Lerp(9f, 2.4f, i / (bends.Length - 2f));
            Vector2 from = At(bends[i].X, bends[i].Y), to = At(bends[i + 1].X, bends[i + 1].Y);
            ui.Line(from, to, wide, paper);
            ui.Disc(to.X, to.Y, wide / 2, paper);
        }

        Vector2 At(float side, float t) => new(x + side * 92f, y + h * t);
    }
}
