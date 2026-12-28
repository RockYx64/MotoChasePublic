using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Everything that stands around on the mountain pass, and the summits on the horizon.</summary>
static class MountainModels
{
    /// <summary>A pointed roof of branches, as cheap as possible because there are thousands of them.</summary>
    static void Cone(MeshBuilder b, float foot, float top, float radius, int sides, float turn, Color color, Color below)
    {
        Vector3 tip = new(0, top, 0);
        Vector3 Rim(int i)
        {
            var (sin, cos) = MathF.SinCos(turn + MathF.Tau * i / sides);
            return new(cos * radius, foot, -sin * radius);
        }
        for (int i = 0; i < sides; i++)
        {
            b.Triangle(Rim(i), Rim(i + 1), tip, color);
            if (i > 1) b.Triangle(Rim(0), Rim(i), Rim(i - 1), below);
        }
    }

    /// <param name="size">Height in metres.</param>
    /// <param name="snow">How much of it is white, from 0 to 1.</param>
    /// <param name="close">False for trees that nobody ever comes near.</param>
    public static void Fir(MeshBuilder b, float size, float shade, float snow, bool close)
    {
        Color dark = Util.Mix(new(38, 104, 76, 255), new(28, 80, 62, 255), shade), bright = Util.Mix(new(74, 146, 88, 255), new(52, 116, 74, 255), shade);
        Color white = new(238, 244, 252, 255);
        if (!close)
        {
            Cone(b, size * 0.08f, size * 0.7f, size * 0.24f, 5, shade * 6f, Util.Mix(dark, white, snow * 0.45f), dark);
            Cone(b, size * 0.42f, size, size * 0.17f, 5, shade * 9f, Util.Mix(bright, white, snow * 0.8f), dark);
            return;
        }
        b.Cylinder(new(0, -0.5f, 0), new(0, size * 0.2f, 0), size * 0.035f, size * 0.03f, 5, new(112, 80, 60, 255), caps: false);
        for (int i = 0; i < 3; i++)
            Cone(b, size * (0.13f + 0.25f * i), size * (0.55f + 0.225f * i), size * (0.25f - 0.055f * i), 7, shade * 6f + i,
                Util.Mix(Util.Mix(dark, bright, i / 2f), white, snow * (0.3f + 0.3f * i)), Util.Mix(dark, Palette.Black, 0.25f));
    }

    /// <summary>A round tree with bright leaves, for the lower slopes.</summary>
    public static void LeafTree(MeshBuilder b, float size, float shade, bool close)
    {
        Color leaves = Util.Mix(new(112, 178, 74, 255), new(170, 196, 82, 255), shade);
        b.Cylinder(new(0, -0.5f, 0), new(0, size * 0.45f, 0), size * 0.045f, size * 0.03f, 5, new(122, 90, 66, 255), caps: false);
        Rock(b, new(0, size * 0.66f, 0), new(size * 0.34f, size * 0.36f, size * 0.34f), (int)(shade * 1000f), leaves);
        if (close) Rock(b, new(size * 0.2f, size * 0.5f, size * 0.08f), new(size * 0.22f, size * 0.2f, size * 0.22f), (int)(shade * 2000f),
            Util.Mix(leaves, new(84, 150, 66, 255), 0.4f));
    }

    static readonly Vector3[] corners = BuildCorners();

    static Vector3[] BuildCorners()
    {
        float g = (1f + MathF.Sqrt(5f)) / 2f;
        Vector3[] all = [new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g),
            new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1)];
        return [.. all.Select(Vector3.Normalize)];
    }

    static readonly int[] faces =
        [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3,
            8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1];

    /// <summary>A lump with twenty sides. In grey it is a rock, in green a bush.</summary>
    /// <param name="top">Another colour for what faces up, such as snow or moss.</param>
    public static void Rock(MeshBuilder b, Vector3 center, Vector3 radius, int seed, Color color, Color? top = null)
    {
        Span<Vector3> points = stackalloc Vector3[12];
        for (int i = 0; i < points.Length; i++) points[i] = center + corners[i] * radius * Util.Lerp(0.78f, 1.18f, Util.Hash01(i, seed, 85));
        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 p = points[faces[i]], q = points[faces[i + 1]], r = points[faces[i + 2]];
            Color own = Util.Mix(color, Palette.Black, 0.1f * Util.Hash01(i, seed, 86));
            b.Triangle(p, q, r, top is Color above && Vector3.Normalize(Vector3.Cross(q - p, r - p)).Y > 0.55f ? above : own);
        }
    }

    static readonly Color[] blossoms = [new(255, 222, 70, 255), new(250, 250, 255, 255), new(178, 120, 226, 255), new(255, 130, 130, 255)];

    /// <summary>A few blossoms on the meadow.</summary>
    public static void Flowers(MeshBuilder b, int seed)
    {
        Color color = blossoms[seed % blossoms.Length];
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = new(2.4f * Util.Hash01(i, seed, 87) - 1.2f, 0.3f, 2.4f * Util.Hash01(i, seed, 88) - 1.2f);
            b.Triangle(p + new Vector3(-0.13f, 0, 0.09f), p + new Vector3(0.13f, 0, 0.09f), p + new Vector3(0, 0.07f, -0.14f), color);
            b.Triangle(p + new Vector3(-0.1f, -0.02f, 0.02f), p + new Vector3(0.1f, -0.02f, 0.02f), p + new Vector3(0, 0.16f, 0.02f), color);
        }
    }

    /// <summary>A flat rectangle facing +Z.</summary>
    static void Plane(MeshBuilder b, float x, float y, float z, float w, float h, Color color) =>
        b.Quad(new(x - w / 2, y - h / 2, z), new(x + w / 2, y - h / 2, z), new(x + w / 2, y + h / 2, z), new(x - w / 2, y + h / 2, z), color);

    /// <summary>A board on two legs with some lines of text on the side that faces +Z.</summary>
    public static void Sign(MeshBuilder b, Color paper, Color ink, params ReadOnlySpan<string> lines)
    {
        const float pixel = 0.062f, line = pixel * 7.5f;
        int widest = 0;
        foreach (string text in lines) widest = Math.Max(widest, VehicleModels.PixelWidth(text));
        float w = (widest + 6) * pixel, h = lines.Length * line + pixel * 3f, middle = 1.25f + h / 2;
        foreach (int side in Util.Sides) b.Box(new(side * w * 0.36f, 0.6f, -0.06f), new(0.09f, 2.6f, 0.09f), Palette.Metal);
        b.Box(new(0, middle, 0), new(w, h, 0.06f), ink);
        Plane(b, 0, middle, 0.034f, w - 0.07f, h - 0.07f, paper);
        for (int i = 0; i < lines.Length; i++)
        {
            float left = -pixel * VehicleModels.PixelWidth(lines[i]) / 2, top = middle + h / 2 - pixel * 2.5f - i * line;
            foreach (var (column, row) in VehicleModels.Pixels(lines[i]))
                Plane(b, left + (column + 0.5f) * pixel, top - row * pixel - pixel / 2, 0.04f, pixel, pixel, ink);
        }
    }

    /// <summary>A board with arrows on both sides.</summary>
    /// <param name="way">Where they point to for whoever looks along -Z: +1 to the right.</param>
    public static void Arrows(MeshBuilder b, int way)
    {
        b.Box(new(0, 0.5f, 0), new(0.1f, 2f, 0.1f), Palette.DarkMetal);
        b.Box(new(0, 1.45f, 0), new(1.56f, 0.76f, 0.05f), Palette.White);
        foreach (int face in Util.Sides)
        {
            Plane2(0, 1.45f, 1.5f, 0.7f, Palette.Red);
            for (int i = -1; i <= 1; i++) Arrow(i * 0.46f);

            void Plane2(float x, float y, float w, float h, Color color) =>
                b.QuadOut(new(x - w / 2, y - h / 2, face * 0.03f), new(x + w / 2, y - h / 2, face * 0.03f),
                    new(x + w / 2, y + h / 2, face * 0.03f), new(x - w / 2, y + h / 2, face * 0.03f), new(x, y, 0), color);

            void Arrow(float x)
            {
                foreach (int up in Util.Sides)
                    b.QuadOut(new(x + way * 0.17f, 1.45f, face * 0.036f), new(x - way * 0.01f, 1.45f, face * 0.036f),
                        new(x - way * 0.19f, 1.45f + up * 0.27f, face * 0.036f),
                        new(x - way * 0.01f, 1.45f + up * 0.27f, face * 0.036f), new(x, 1.45f, 0), Palette.White);
            }
        }
    }

    /// <summary>The white parts of <see cref="Arrows"/> as they shine in the light.</summary>
    public static Mesh ShiningArrows(int way)
    {
        var b = new MeshBuilder { Glow = true };
        for (int i = -1; i <= 1; i++)
            foreach (int up in Util.Sides)
                foreach (int face in Util.Sides)
                {
                    float x = i * 0.46f;
                    b.QuadOut(new(x + way * 0.17f, 1.45f, face * 0.05f), new(x - way * 0.01f, 1.45f, face * 0.05f),
                        new(x - way * 0.19f, 1.45f + up * 0.27f, face * 0.05f),
                        new(x - way * 0.01f, 1.45f + up * 0.27f, face * 0.05f), new(x, 1.45f, 0), Palette.White);
                }
        return b.Build();
    }

    /// <summary>
    /// The summits all around, for a camera in the middle. They stay where they are however far anybody rides, above all the
    /// one straight ahead.
    /// </summary>
    public static Mesh Peaks()
    {
        const int around = 200, rings = 11;
        const float inside = 860f, outside = 1330f;
        Color haze = new(190, 216, 234, 255);
        // Angle, distance, height and how far it reaches.
        var summits = new List<(Vector2 Place, float Height, float Wide)> { (Polar(-0.2f, 1190f), 560f, 420f), (Polar(-0.02f, 1230f), 330f, 330f) };
        for (int i = 0; i < 46; i++)
        {
            float angle = MathF.Tau * (i + 0.8f * Util.Hash01(i, 80)) / 46f, south = Util.SmoothStep(0.5f - 0.8f * MathF.Cos(angle));
            bool big = i % 2 == 0;
            float height = (big ? Util.Lerp(190f, 400f, Util.Hash01(i, 81)) : Util.Lerp(20f, 130f, Util.Hash01(i, 82))) * (1f - 0.3f * south);
            summits.Add((Polar(angle, big ? Util.Lerp(1130f, 1260f, Util.Hash01(i, 83)) : Util.Lerp(960f, 1080f, Util.Hash01(i, 84))), height,
                Util.Lerp(260f, 420f, Util.Hash01(i, 89))));
        }

        var points = new Vector3[around + 1, rings + 1];
        for (int i = 0; i <= around; i++)
            for (int ring = 0; ring <= rings; ring++)
            {
                float angle = MathF.Tau * (i % around + 0.7f * (Util.Hash01(i % around, ring, 91) - 0.5f)) / around;
                Vector2 p = Polar(angle, Util.Lerp(inside, outside, (ring + 0.6f * (Util.Hash01(i % around, ring, 92) - 0.5f)) / rings));
                points[i, ring] = new(p.X, Height(p), p.Y);
            }

        var b = new MeshBuilder { Sky = true };
        for (int i = 0; i < around; i++)
            for (int ring = 0; ring < rings; ring++)
            {
                Face(points[i, ring], points[i + 1, ring], points[i, ring + 1]);
                Face(points[i + 1, ring], points[i + 1, ring + 1], points[i, ring + 1]);
            }
        return b.Build();

        static Vector2 Polar(float angle, float distance) => new(MathF.Sin(angle) * distance, -MathF.Cos(angle) * distance);

        float Height(Vector2 p)
        {
            float height = -260f;
            foreach (var (place, top, wide) in summits)
            {
                Vector2 way = p - place;
                float d = way.Length() / wide, turn = MathF.Atan2(way.Y, way.X);
                // Ridges run down from every summit, steep at the top and flat at the bottom.
                float ridges = 0.16f * MathF.Sin(turn * 3f + top) + 0.1f * MathF.Sin(turn * 7f + wide);
                height = MathF.Max(height, -260f + (top + 260f) * MathF.Pow(MathF.Max(0f, 1f - d * (1f + ridges)), 1.35f));
            }
            return height;
        }

        void Face(Vector3 p, Vector3 q, Vector3 r)
        {
            Vector3 middle = (p + q + r) / 3f, normal = Vector3.Normalize(Vector3.Cross(q - p, r - p));
            float grain = Util.Hash01((int)middle.X, (int)middle.Z, 93);
            Color rock = Util.Mix(new(112, 124, 156, 255), new(134, 140, 162, 255), grain),
                wood = Util.Mix(new(92, 142, 118, 255), new(112, 158, 124, 255), grain);
            Color own = middle.Y + 60f * grain > 190f - 60f * normal.Y ? (normal.Y > 0.36f + 0.2f * grain ? new(246, 250, 255, 255) : rock)
                : Util.Mix(wood, rock, Util.SmoothStep((middle.Y - 20f) / 90f));
            float clear = Util.SmoothStep((middle.Y + 90f) / 330f) * (MathF.Sqrt(middle.X * middle.X + middle.Z * middle.Z) > 1090f ? 0.8f : 0.72f);
            b.Triangle(p, q, r, Util.Mix(haze, own, clear));
        }
    }
}
