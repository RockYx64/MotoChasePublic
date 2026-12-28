using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The helmets from the shop. All of them are invented. The origin is the middle of the head, the face looks towards -Z.
/// </summary>
static class HelmetModels
{
    static readonly Color Rubber = new(24, 25, 30, 255), Shade = new(46, 48, 56, 255), Alloy = new(186, 192, 202, 255);
    static readonly Color White = new(244, 246, 250, 255), Red = new(226, 36, 44, 255), Blue = new(34, 70, 178, 255), Drop = new(150, 208, 255, 255);

    public static Mesh Build(HelmetKind kind)
    {
        // The rider bends over the tank and has to lift the chin to see the road.
        var b = new MeshBuilder { Transform = Matrix4x4.CreateRotationX(0.3f) };
        switch (kind)
        {
            case HelmetKind.HugeJuice: HugeJuice(b); break;
            case HelmetKind.Hatchooey: Hatchooey(b); break;
            case HelmetKind.Anchovy: Anchovy(b); break;
            default: Black(b); break;
        }
        return b.Build();
    }

    /// <summary>The cheap one: a plain round shell without any wings, a huge clear visor and a lot of lime juice.</summary>
    static void HugeJuice(MeshBuilder b)
    {
        Color neon = new(150, 226, 32, 255), black = new(38, 40, 46, 255);
        var shell = new RoundBody(b,
        [
            new(-0.18f, 0.15f, 0.12f, 0.132f), new(-0.14f, 0.192f, 0.152f, 0.158f), new(-0.08f, 0.206f, 0.182f, 0.177f),
            new(-0.01f, 0.204f, 0.2f, 0.187f), new(0.06f, 0.188f, 0.202f, 0.183f), new(0.12f, 0.15f, 0.175f, 0.156f),
            new(0.165f, 0.1f, 0.125f, 0.108f), new(0.19f, 0.05f, 0.065f, 0.055f), new(0.2f, 0.01f, 0.02f, 0.015f),
        ]);
        shell.Skin(2, 26, (_, _) => black);
        // Zigzag from the chin to the back of the head.
        shell.Band([(14, -0.15f, -0.075f), (52, -0.155f, -0.07f), (84, -0.12f, -0.05f), (108, -0.13f, 0.0f), (128, -0.03f, 0.05f), (180, -0.06f, 0.02f)], neon);
        shell.Band([(60, -0.062f, -0.05f), (84, -0.042f, -0.03f), (108, 0.008f, 0.02f), (128, 0.058f, 0.07f), (180, 0.028f, 0.04f)], White);
        shell.Band([(0, 0.118f, 0.185f), (24, 0.112f, 0.17f), (60, 0.1f, 0.13f), (115, 0.12f, 0.132f)], neon);
        shell.Band([(104, -0.165f, -0.145f), (140, -0.1f, -0.075f), (180, -0.115f, -0.085f)], White);

        Visor(b, shell, [(0, -0.066f, 0.092f), (45, -0.064f, 0.09f), (78, -0.044f, 0.07f), (100, -0.012f, 0.034f)],
            (_, h) => Util.Mix(new(96, 116, 134, 255), new(150, 176, 194, 255), h));
        Pivot(shell, 101f, 0.01f, 0.03f, black, Shade);
        // One slider on the forehead, one on the chin.
        shell.Mount(0, 0.135f, 0.004f, m => { m.Box(new(0, 0, 0), new(0.075f, 0.036f, 0.016f), black); m.Box(new(0, -0.012f, 0.004f), new(0.055f, 0.008f, 0.012f), Rubber); });
        shell.Band([(0, -0.13f, -0.094f), (17, -0.126f, -0.098f)], Rubber, 0.006f);
        shell.Band([(0, -0.115f, -0.108f), (14, -0.114f, -0.108f)], Shade, 0.009f);
        shell.Mount(180, 0.09f, 0f, m => m.Box(new(0, 0, 0), new(0.11f, 0.024f, 0.02f), Rubber));
        Collar(b, shell);
    }

    /// <summary>The one with a cold: smooth and rounded, with a sneeze across the sides, a stabiliser at the back and flaps below it.</summary>
    static void Hatchooey(MeshBuilder b)
    {
        var shell = new RoundBody(b,
        [
            new(-0.185f, 0.152f, 0.105f, 0.118f), new(-0.15f, 0.2f, 0.138f, 0.142f, 0.94f), new(-0.09f, 0.218f, 0.178f, 0.168f, 0.92f),
            new(-0.02f, 0.21f, 0.208f, 0.187f), new(0.05f, 0.19f, 0.222f, 0.186f), new(0.11f, 0.156f, 0.21f, 0.163f),
            new(0.16f, 0.106f, 0.165f, 0.12f), new(0.19f, 0.05f, 0.095f, 0.062f), new(0.2f, 0.01f, 0.03f, 0.015f),
        ]);
        shell.Skin(2, 26, (_, _) => White);
        // Blue wave over the side with a thin red line on top.
        shell.Band([(22, -0.16f, -0.13f), (60, -0.165f, -0.085f), (95, -0.165f, -0.05f), (125, -0.13f, 0.02f), (150, -0.08f, 0.045f), (180, -0.06f, 0.03f)], Blue);
        shell.Band([(30, -0.12f, -0.112f), (60, -0.075f, -0.062f), (95, -0.04f, -0.026f), (125, 0.032f, 0.045f), (138, 0.052f, 0.064f)], Red);
        shell.Band([(12, 0.106f, 0.15f), (40, 0.1f, 0.142f), (75, 0.1f, 0.128f), (120, 0.115f, 0.122f)], Blue);
        // Two long ridges over the top.
        foreach (int side in Util.Sides)
            Rail(b, shell, side, [(20, 0.15f), (38, 0.178f), (100, 0.186f), (152, 0.176f), (164, 0.15f)], 0.012f, White);

        Visor(b, shell, [(0, -0.058f, 0.084f), (45, -0.055f, 0.082f), (78, -0.036f, 0.064f), (99, -0.008f, 0.032f)],
            (_, h) => Util.Mix(new(40, 48, 60, 255), new(84, 98, 118, 255), h));
        Pivot(shell, 101f, 0.012f, 0.033f, White, Rubber);
        // The sneeze: drops that fly from the chin to the back and spread out on the way.
        (float Angle, float Y, float Size)[] drops =
        [
            (52, -0.122f, 0.007f), (66, -0.105f, 0.01f), (70, -0.137f, 0.008f), (84, -0.078f, 0.008f), (87, -0.115f, 0.013f), (103, -0.055f, 0.012f),
            (106, -0.1f, 0.009f), (122, -0.02f, 0.009f), (124, -0.068f, 0.014f), (143, -0.012f, 0.012f), (147, -0.055f, 0.008f),
        ];
        foreach (int side in Util.Sides)
            foreach (var (angle, y, size) in drops)
                shell.Mount(side * angle, y, 0.004f, m => m.Ellipsoid(Vector3.Zero, new(size * 1.3f, size, 0.005f), 5, 10, Drop));
        shell.Band([(0, 0.112f, 0.134f), (13, 0.112f, 0.132f)], Rubber, 0.007f);
        foreach (int side in Util.Sides) shell.Mount(side * 30f, 0.118f, 0.004f, m => m.Box(Vector3.Zero, new(0.034f, 0.012f, 0.012f), Rubber));
        shell.Band([(0, -0.142f, -0.098f), (24, -0.134f, -0.106f)], Rubber, 0.006f);
        shell.Band([(0, -0.124f, -0.116f), (20, -0.122f, -0.116f)], Shade, 0.009f);
        shell.Band([(32, -0.128f, -0.102f), (44, -0.118f, -0.106f)], Rubber, 0.006f);

        // Stabiliser at the back, with a wide slot under it.
        shell.Band([(136, 0.062f, 0.1f), (180, 0.066f, 0.108f)], Rubber, 0.005f);
        (float Angle, float Foot, float Tip, float Out)[] roof = [(128, 0.128f, 0.116f, 0.012f), (140, 0.132f, 0.112f, 0.036f), (158, 0.137f, 0.108f, 0.05f), (180, 0.139f, 0.106f, 0.054f)];
        Roof(b, shell, roof, 0.014f, White);
        foreach (int side in Util.Sides)
        {
            // Flaps at the bottom.
            Vector3 a = shell.Point(side * 112f, -0.1f), c = shell.Point(side * 112f, -0.15f);
            Vector3 d = shell.Point(side * 142f, -0.155f, 0.042f), e = shell.Point(side * 142f, -0.095f, 0.036f);
            b.Blade(a, e, d, c, 0.012f, Blue);
        }
        Collar(b, shell);
    }

    /// <summary>
    /// Half pizza, half fish: visible carbon, a pointed chin, metal air vents, a mirrored visor, a round eye on each side,
    /// a tail fin at the back and the end of the drinking tube.
    /// </summary>
    static void Anchovy(MeshBuilder b)
    {
        Color carbonLight = new(66, 69, 78, 255), carbonDark = new(42, 44, 51, 255), green = new(24, 148, 78, 255);
        var shell = new RoundBody(b,
        [
            new(-0.185f, 0.168f, 0.095f, 0.118f, 1.2f), new(-0.15f, 0.228f, 0.132f, 0.146f, 1.28f), new(-0.1f, 0.25f, 0.167f, 0.166f, 1.24f),
            new(-0.02f, 0.216f, 0.202f, 0.182f, 1.1f), new(0.05f, 0.19f, 0.22f, 0.18f), new(0.11f, 0.152f, 0.214f, 0.157f),
            new(0.16f, 0.098f, 0.172f, 0.112f), new(0.19f, 0.044f, 0.105f, 0.058f), new(0.2f, 0.01f, 0.04f, 0.015f),
        ]);
        const int columns = 44, steps = 3;
        shell.Skin(steps, columns, (angle, y) => ((int)MathF.Floor(angle * columns / 360f) + (int)MathF.Floor((y + 0.2f) / 0.0165f)) % 2 == 0 ? carbonLight : carbonDark);
        // Tomato from the chin to the back, followed by mozzarella and basil.
        shell.Band([(26, -0.165f, -0.12f), (55, -0.165f, -0.08f), (92, -0.12f, -0.05f), (125, -0.05f, 0.0f), (155, -0.002f, 0.045f), (180, 0.0f, 0.05f)], Red);
        shell.Band([(55, -0.076f, -0.07f), (92, -0.046f, -0.034f), (125, 0.006f, 0.02f), (152, 0.05f, 0.064f)], White);
        shell.Band([(92, -0.03f, -0.018f), (125, 0.026f, 0.04f), (150, 0.07f, 0.083f)], green);
        shell.Band([(16, 0.112f, 0.142f), (45, 0.1f, 0.15f), (90, 0.112f, 0.155f), (140, 0.142f, 0.15f)], Red);
        shell.Band([(20, 0.104f, 0.109f), (45, 0.09f, 0.096f), (90, 0.099f, 0.107f), (136, 0.132f, 0.138f)], White);
        Letters(shell, "PIZZA", 124f, -0.112f, 0.0076f, White);

        Visor(b, shell, [(0, -0.056f, 0.09f), (45, -0.054f, 0.087f), (80, -0.038f, 0.066f), (104, -0.006f, 0.03f)], Sunset);
        Pivot(shell, 104f, 0.012f, 0.034f, White, Rubber);
        // Five metal air vents: three on the forehead, two next to the grille in the chin.
        Vent(0, 0.114f, 0.05f);
        shell.Band([(0, -0.142f, -0.094f), (15, -0.134f, -0.1f)], Rubber, 0.006f);
        foreach (float y in (float[])[-0.132f, -0.12f, -0.108f]) shell.Band([(0, y, y + 0.005f), (12, y + 0.001f, y + 0.005f)], Shade, 0.009f);
        foreach (int side in Util.Sides)
        {
            Vent(side * 28f, 0.108f, 0.036f);
            Vent(side * 30f, -0.112f, 0.036f);
            shell.Mount(side * 152f, 0.1f, 0.003f, m => m.Box(Vector3.Zero, new(0.036f, 0.03f, 0.008f), Rubber));
        }

        // The tail of the fish. It points up a little, away from the hump of the suit.
        foreach (int up in Util.Sides)
        {
            Vector3 root = shell.Point(180, 0.06f, -0.012f), edge = root + new Vector3(0, up * 0.04f, 0), notch = root + new Vector3(0, 0.012f, 0.085f);
            Vector3 back = root + new Vector3(0, 0.022f + up * 0.05f, 0.15f), tip = root + new Vector3(0, 0.025f + up * 0.095f, 0.165f);
            b.Blade(root, edge, tip, back, 0.016f, Red);
            b.Blade(root, back, notch, root, 0.016f, Red);
            foreach (float t in (float[])[0.2f, 0.5f, 0.8f])
                b.Cylinder(Vector3.Lerp(root, edge, t), Vector3.Lerp(root, Vector3.Lerp(back, tip, t), 0.85f), 0.01f, 0.01f, 4, White);
        }

        // Whoever rides a race can't stop for a drink.
        Vector3 mouth = shell.Point(-16f, -0.16f, 0.004f), bow = new(-0.075f, -0.205f, -0.17f), neck = new(-0.1f, -0.2f, -0.06f);
        b.Cylinder(mouth, bow, 0.008f, 0.008f, 6, Rubber);
        b.Cylinder(bow, neck, 0.008f, 0.008f, 6, Rubber);
        Collar(b, shell);

        void Vent(float angle, float y, float width) => shell.Mount(angle, y, 0.004f, m =>
        {
            m.Box(Vector3.Zero, new(width, 0.021f, 0.014f), Alloy);
            m.Box(new(0, 0, 0.003f), new(width * 0.78f, 0.009f, 0.0115f), Rubber);
        });

        static Color Sunset(float way, float height)
        {
            Color low = new(38, 110, 158, 255), middle = new(206, 72, 92, 255), high = new(250, 178, 62, 255);
            float t = Math.Clamp(height * 0.85f + (1f - way) * 0.2f, 0f, 1f);
            return t < 0.5f ? Util.Mix(low, middle, t * 2f) : Util.Mix(middle, high, t * 2f - 1f);
        }
    }

    /// <summary>No maker, no name: black in black, with sharp edges and a short tail.</summary>
    static void Black(MeshBuilder b)
    {
        Color matt = new(34, 35, 40, 255), gloss = new(20, 20, 24, 255), edge = new(52, 54, 62, 255);
        var shell = new RoundBody(b,
        [
            new(-0.185f, 0.16f, 0.105f, 0.124f, 1.1f), new(-0.145f, 0.212f, 0.145f, 0.15f, 1.12f), new(-0.08f, 0.222f, 0.182f, 0.172f, 1.1f),
            new(-0.01f, 0.207f, 0.208f, 0.184f, 1.04f), new(0.06f, 0.184f, 0.216f, 0.18f), new(0.12f, 0.144f, 0.2f, 0.152f),
            new(0.165f, 0.092f, 0.155f, 0.106f), new(0.19f, 0.045f, 0.095f, 0.058f), new(0.2f, 0.01f, 0.03f, 0.015f),
        ]);
        shell.Skin(2, 26, (_, _) => matt);
        shell.Band([(30, -0.16f, -0.115f), (70, -0.15f, -0.075f), (110, -0.11f, -0.03f), (150, -0.04f, 0.03f), (180, -0.03f, 0.02f)], gloss);
        shell.Band([(50, -0.074f, -0.07f), (70, -0.068f, -0.063f), (110, -0.023f, -0.018f), (150, 0.037f, 0.042f), (180, 0.027f, 0.032f)], edge);
        Visor(b, shell, [(0, -0.058f, 0.084f), (45, -0.055f, 0.081f), (80, -0.037f, 0.06f), (102, -0.008f, 0.028f)],
            (_, h) => Util.Mix(new(26, 28, 36, 255), new(74, 80, 96, 255), h * h));
        Pivot(shell, 102f, 0.01f, 0.03f, gloss, edge);
        shell.Band([(0, -0.138f, -0.098f), (20, -0.13f, -0.104f)], gloss, 0.006f);
        shell.Band([(0, -0.121f, -0.114f), (15, -0.12f, -0.114f)], edge, 0.009f);
        foreach (int side in Util.Sides) shell.Mount(side * 18f, 0.118f, 0.003f, m => m.Box(Vector3.Zero, new(0.04f, 0.014f, 0.012f), gloss));
        Roof(b, shell, [(140, 0.122f, 0.112f, 0.012f), (155, 0.13f, 0.106f, 0.046f), (180, 0.134f, 0.104f, 0.056f)], 0.016f, gloss);
        Collar(b, shell);
    }

    /// <summary>The visor with its black seal around it.</summary>
    static void Visor(MeshBuilder b, RoundBody shell, (float Angle, float Low, float High)[] way, Func<float, float, Color> color)
    {
        const float seal = 0.011f;
        shell.Band([.. way.Select((p, i) => (p.Angle + (i == way.Length - 1 ? 5f : 0f), p.Low - seal, p.High + seal))], Rubber, 0.006f);
        // It mirrors the sky, so it stays brighter than the shell.
        b.SoftGlow = 0.35f;
        shell.Band(way, color, 0.011f);
        b.SoftGlow = 0f;
    }

    /// <summary>The round cover where the visor is fixed.</summary>
    static void Pivot(RoundBody shell, float angle, float y, float radius, Color cover, Color screw)
    {
        foreach (int side in Util.Sides)
            shell.Mount(side * angle, y, 0f, m =>
            {
                m.Cylinder(new(0, 0, -0.015f), new(0, 0, 0.012f), radius, radius * 0.8f, 14, cover);
                m.Cylinder(new(0, 0, 0.005f), new(0, 0, 0.0145f), radius * 0.42f, radius * 0.36f, 10, screw);
            });
    }

    /// <summary>The padding around the neck.</summary>
    static void Collar(MeshBuilder b, RoundBody shell)
    {
        float front = -shell.Point(0, -1f).Z, back = shell.Point(180, -1f).Z, side = shell.Point(90, -1f).X, y = shell.Point(0, -1f).Y;
        new RoundBody(b, [new(y - 0.022f, front * 0.8f, back * 0.86f, side * 0.86f), new(y + 0.004f, front * 0.97f, back * 0.97f, side * 0.97f)]).Skin(1, 18, (_, _) => Rubber);
    }

    /// <summary>
    /// A wing that starts on the shell and sticks out over the back of the head, the same on both sides. Lists the angle,
    /// the height on the shell and the height and distance of the edge at the back.
    /// </summary>
    static void Roof(MeshBuilder b, RoundBody shell, ReadOnlySpan<(float Angle, float Foot, float Tip, float Out)> way, float thickness, Color color)
    {
        for (int i = 0; i + 1 < way.Length; i++)
            foreach (int side in Util.Sides)
            {
                var (p, q) = (way[i], way[i + 1]);
                b.Blade(Foot(p, side), Foot(q, side), Tip(q, side), Tip(p, side), thickness, color);
            }

        Vector3 Foot((float Angle, float Foot, float Tip, float Out) p, int side) => shell.Point(side * p.Angle, p.Foot, -0.004f);

        Vector3 Tip((float Angle, float Foot, float Tip, float Out) p, int side)
        {
            // Straight back instead of away from the shell, so the wing stays flat.
            Vector3 foot = shell.Point(side * p.Angle, p.Foot);
            return foot with { X = foot.X * 1.04f, Y = p.Tip, Z = foot.Z + p.Out };
        }
    }

    /// <summary>A narrow raised line along the shell.</summary>
    static void Rail(MeshBuilder b, RoundBody shell, int side, ReadOnlySpan<(float Angle, float Y)> way, float height, Color color)
    {
        for (int i = 0; i + 1 < way.Length; i++)
        {
            Vector3 a = shell.Point(side * way[i].Angle, way[i].Y), c = shell.Point(side * way[i + 1].Angle, way[i + 1].Y);
            float from = i == 0 ? 0f : height, to = i + 2 == way.Length ? 0f : height;
            b.Blade(a, c, c + new Vector3(0, to, 0), a + new Vector3(0, from, 0), 0.016f, color);
        }
    }

    /// <summary>Lettering that can be read from both sides.</summary>
    static void Letters(RoundBody shell, string text, float angle, float y, float pixel, Color color)
    {
        // How far one pixel goes around the shell, in degrees.
        float wide = pixel / shell.Point(angle, y).Length() * (180f / MathF.PI);
        int width = VehicleModels.PixelWidth(text);
        foreach (int side in Util.Sides)
            foreach (var (column, row) in VehicleModels.Pixels(text))
            {
                // Seen from outside, text on the right side starts at the back.
                float from = angle - side * (column - width / 2f) * wide, top = y + (2.5f - row) * pixel;
                shell.Band([(from, top - pixel, top), (from - side * wide, top - pixel, top)], color, 0.005f, side);
            }
    }
}
