using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The two bikes from the shop: a green 600 with a small fairing and a graphite 1000 with violet accents.</summary>
static class SportBikes
{
    const float FrontZ = -0.76f, RearZ = 0.7f;

    static readonly Color Carbon = new(38, 39, 45, 255), Rim = new(52, 54, 62, 255), Aluminium = new(142, 147, 157, 255);
    static readonly Color Gold = new(214, 168, 74, 255), Titanium = new(172, 160, 146, 255);
    static readonly Color White = new(244, 246, 250, 255), Red = new(232, 40, 50, 255);
    static readonly Color Green = new(132, 214, 44, 255), Graphite = new(102, 106, 122, 255), Violet = new(158, 84, 255, 255);
    static readonly Color Smoke = new(46, 58, 72, 150);

    public static readonly PaintJob[] PartsOfSixHundred =
    [
        new(PaintPart.Primary, Green), new(PaintPart.Secondary, Carbon), new(PaintPart.Accent, White), new(PaintPart.Rims, Green, FollowsBody: true),
        new(PaintPart.Frame, Carbon), new(PaintPart.Fork, Palette.Metal), new(PaintPart.Seat, Palette.Black),
    ];
    public static readonly PaintJob[] PartsOfThousand =
    [
        new(PaintPart.Primary, Graphite), new(PaintPart.Secondary, Carbon), new(PaintPart.Accent, Violet), new(PaintPart.Rims, Rim),
        new(PaintPart.Frame, Aluminium), new(PaintPart.Fork, Gold), new(PaintPart.Seat, Palette.Black),
    ];

    static readonly Vector3[][] TankSections =
    [
        [V(0, 0.985f, -0.43f), V(0.09f, 0.97f, -0.43f), V(0.165f, 0.89f, -0.42f), V(0.165f, 0.74f, -0.4f), V(0, 0.74f, -0.4f)],
        [V(0, 1.055f, -0.27f), V(0.12f, 1.04f, -0.27f), V(0.2f, 0.92f, -0.26f), V(0.185f, 0.74f, -0.24f), V(0, 0.74f, -0.24f)],
        [V(0, 1.03f, -0.06f), V(0.115f, 1.01f, -0.06f), V(0.18f, 0.9f, -0.04f), V(0.155f, 0.72f, -0.02f), V(0, 0.72f, -0.02f)],
        [V(0, 0.88f, 0.15f), V(0.085f, 0.865f, 0.15f), V(0.12f, 0.82f, 0.15f), V(0.1f, 0.72f, 0.14f), V(0, 0.72f, 0.14f)],
    ];

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <param name="exhaust">Where the silencer ends.</param>
    static BikeShape Shape(Action<MeshBuilder, Color> lamps, Vector3 lightIndicator, Action<Instruments, BikeState> display, Vector3 exhaust) => new()
    {
        SteeringPivot = V(0, 1.0f, -0.48f),
        ForkFoot = V(0, 0.31f, FrontZ),
        DialFrame = Matrix4x4.CreateRotationX(-0.5f) * Matrix4x4.CreateTranslation(0, 0.1f, -0.07f),
        LightIndicator = lightIndicator,
        MirrorCenter = V(0.455f, 0.25f, -0.03f),
        MirrorsOnFairing = true,
        Lamps = lamps,
        Exhausts = [exhaust],
        Display = display,
    };

    /// <summary>
    /// Does not copy any real model: a narrow black face with one band of light around it, small wings, a closed fairing
    /// with a black belly, an aluminium frame, a short tail that points up and a short silencer.
    /// </summary>
    public static BikeShape Thousand(VehiclePaint paint)
    {
        Color primary = paint[PaintPart.Primary], secondary = paint[PaintPart.Secondary], accent = paint[PaintPart.Accent];
        Vector3[][] nose =
        [
            [V(0, 0.915f, -0.95f), V(0.055f, 0.91f, -0.945f), V(0.08f, 0.865f, -0.94f), V(0.055f, 0.8f, -0.905f), V(0, 0.79f, -0.9f)],
            [V(0, 0.975f, -0.865f), V(0.105f, 0.965f, -0.855f), V(0.17f, 0.88f, -0.83f), V(0.125f, 0.765f, -0.81f), V(0, 0.745f, -0.8f)],
            [V(0, 1.035f, -0.74f), V(0.145f, 1.02f, -0.73f), V(0.228f, 0.9f, -0.69f), V(0.18f, 0.725f, -0.68f), V(0, 0.71f, -0.67f)],
            [V(0, 1.045f, -0.62f), V(0.17f, 1.025f, -0.6f), V(0.25f, 0.89f, -0.53f), V(0.21f, 0.68f, -0.53f), V(0, 0.66f, -0.52f)],
            [V(0, 0.98f, -0.5f), V(0.175f, 0.97f, -0.47f), V(0.25f, 0.86f, -0.37f), V(0.22f, 0.65f, -0.37f), V(0, 0.64f, -0.36f)],
        ];
        BikeShape shape = Shape(Headlight, V(0.077f, -0.036f, 0.004f), ShowThousand, V(0.234f, 0.478f, 0.71f));
        void Headlight(MeshBuilder b, Color color)
        {
            b.Polygon([V(-0.067f, 0.893f, -0.952f), V(0.067f, 0.893f, -0.952f), V(0.077f, 0.873f, -0.948f), V(-0.077f, 0.873f, -0.948f)], V(0, 0.88f, 0), color);
            Decal(b, nose, 0, 1, [new(0f, 0.4f), new(0.95f, 0.3f), new(0.95f, 0.42f), new(0f, 0.85f)], color, 0.004f);
        }
        MeshBuilder body = shape.Body;

        Chassis(shape, paint, ring: accent, twin: true);
        body.Shell(nose, (ring, corner) => ring == 0 && corner is 1 or 2 || ring == 1 && corner == 2 ? secondary : corner == 3 ? secondary : primary, Palette.Black, secondary);
        // The edge between the black face and the shoulders.
        Decal(body, nose, 1, 1, [new(0f, 0.02f), new(0.55f, 0.55f), new(0.55f, 1f), new(0f, 1f)], secondary);
        foreach (int side in Util.Sides)
        {
            // Two small wings joined at their tips.
            Vector3 M(float x, float y, float z) => MeshBuilder.Mirror(V(x, y, z), side);
            body.Blade(M(0.225f, 0.845f, -0.68f), M(0.345f, 0.8f, -0.66f), M(0.345f, 0.79f, -0.54f), M(0.235f, 0.835f, -0.53f), 0.012f, secondary);
            body.Blade(M(0.345f, 0.8f, -0.66f), M(0.335f, 0.71f, -0.62f), M(0.335f, 0.705f, -0.52f), M(0.345f, 0.79f, -0.54f), 0.012f, accent);
            body.Blade(M(0.335f, 0.71f, -0.62f), M(0.215f, 0.725f, -0.6f), M(0.225f, 0.72f, -0.5f), M(0.335f, 0.705f, -0.52f), 0.012f, secondary);
        }

        Vector3[][] flank =
        [
            [V(0, 0.76f, -0.52f), V(0.2f, 0.76f, -0.52f), V(0.232f, 0.6f, -0.47f), V(0.195f, 0.41f, -0.4f), V(0.09f, 0.27f, -0.34f), V(0, 0.265f, -0.34f)],
            [V(0, 0.83f, -0.34f), V(0.245f, 0.83f, -0.34f), V(0.258f, 0.61f, -0.27f), V(0.222f, 0.4f, -0.2f), V(0.105f, 0.235f, -0.18f), V(0, 0.23f, -0.18f)],
            [V(0, 0.79f, -0.12f), V(0.226f, 0.79f, -0.12f), V(0.246f, 0.59f, -0.04f), V(0.22f, 0.4f, 0.02f), V(0.11f, 0.225f, 0.05f), V(0, 0.22f, 0.05f)],
            [V(0, 0.68f, 0.02f), V(0.19f, 0.68f, 0.02f), V(0.212f, 0.54f, 0.13f), V(0.19f, 0.39f, 0.22f), V(0.1f, 0.245f, 0.27f), V(0, 0.24f, 0.27f)],
        ];
        body.Shell(flank, (_, corner) => corner <= 2 ? primary : secondary, Palette.Black, secondary);
        // One wide band sweeps down and forward across the side.
        Decal(body, flank, 2, 1, [new(0.24f, 0f), new(0.98f, 0f), new(0.8f, 1f), new(0.1f, 1f)], accent);
        Decal(body, flank, 2, 2, [new(0.1f, 0f), new(0.8f, 0f), new(0.56f, 1f), new(0f, 1f)], accent);
        // Outlet for the hot air.
        Decal(body, flank, 0, 1, [new(0.35f, 0.12f), new(0.86f, 0.2f), new(0.74f, 0.78f), new(0.22f, 0.7f)], secondary);
        Text(body, flank, 1, 2, "1000", 0.06f, 0.94f, 0.16f, 0.62f, VehiclePaint.Readable(White, primary));

        Tank(body, paint);
        Decal(body, TankSections, 0, 0, [new(0.1f, 0.5f), new(1f, 0.5f), new(1f, 0.8f), new(0.1f, 0.8f)], accent);
        Decal(body, TankSections, 1, 0, [new(0f, 0.5f), new(0.96f, 0.5f), new(0.96f, 0.8f), new(0f, 0.8f)], accent);

        Vector3[][] tail =
        [
            [V(0, 0.9f, 0.4f), V(0.09f, 0.89f, 0.4f), V(0.135f, 0.84f, 0.38f), V(0.1f, 0.78f, 0.38f), V(0, 0.77f, 0.38f)],
            [V(0, 0.98f, 0.62f), V(0.085f, 0.965f, 0.62f), V(0.125f, 0.91f, 0.62f), V(0.08f, 0.855f, 0.62f), V(0, 0.85f, 0.62f)],
            [V(0, 1.045f, 0.98f), V(0.035f, 1.04f, 0.98f), V(0.06f, 1.0f, 0.99f), V(0.035f, 0.965f, 0.96f), V(0, 0.96f, 0.96f)],
        ];
        body.Shell(tail, (_, corner) => corner <= 1 ? primary : secondary, secondary, secondary);
        Decal(body, tail, 1, 1, [new(0.1f, 0.15f), new(0.9f, 0.15f), new(0.7f, 0.85f), new(0f, 0.85f)], accent);
        RearLights(shape, 0.97f, 1.0f, 0.045f);
        PlateHolder(shape, "BYE");

        body.Cylinder(V(0.15f, 0.28f, 0.12f), V(0.185f, 0.33f, 0.36f), 0.035f, 0.045f, 10, Titanium);
        body.Cylinder(V(0.185f, 0.33f, 0.36f), V(0.225f, 0.45f, 0.64f), 0.058f, 0.066f, 10, Titanium);
        body.Cylinder(V(0.225f, 0.45f, 0.64f), V(0.232f, 0.472f, 0.69f), 0.068f, 0.056f, 10, secondary);
        body.Cylinder(V(0.2315f, 0.471f, 0.688f), V(0.2325f, 0.474f, 0.694f), 0.036f, 0.036f, 10, Palette.Black);

        Screen(shape.Glass, 1.05f, -0.75f, 0.145f, 1.21f, -0.605f);
        Cockpit(shape, secondary);
        MeshBuilder bar = shape.Handlebar;
        var dials = new Dials(bar, shape.DialFrame);
        Color background = new(20, 24, 34, 255), empty = new(48, 56, 74, 255);
        dials.Solid(V(0, -0.01f, -0.012f), V(0.236f, 0.148f, 0.02f), Palette.Black);
        dials.Lit(V(0, -0.01f, -0.001f), V(0.216f, 0.128f, 0.004f), background);
        dials.Lit(V(0, 0.041f, 0.0015f), V(0.2f, 0.017f, 0.002f), empty);
        // The last part of the rev counter is red even while nobody gets there.
        dials.Lit(V(0.093f, 0.041f, 0.0018f), V(0.014f, 0.017f, 0.002f), new(120, 36, 44, 255));
        dials.Lit(V(0, 0.029f, 0.002f), V(0.2f, 0.004f, 0.002f), accent);
        // Below the speed: how far the bike leans, with a mark for every fifteen degrees.
        dials.Lit(V(0, LeanY, 0.0015f), V(0.106f, 0.009f, 0.002f), empty);
        for (int i = -3; i <= 3; i++) dials.Lit(V(i * LeanWide / 4f, LeanY, 0.003f), V(0.0016f, i == 0 ? 0.015f : 0.009f, 0.002f), i == 0 ? Palette.White : background);
        foreach (int side in Util.Sides) dials.Solid(V(side * 0.1f, 0.053f, -0.002f), V(0.012f, 0.007f, 0.006f), Palette.DarkMetal);
        return shape;
    }

    /// <summary>The height of the lean gauge, and half of its width, which is worth 60 degrees.</summary>
    const float LeanY = -0.0555f, LeanWide = 0.05f;

    /// <summary>What everybody knows from the big one: revs, speed and gear in colour. Below that the lean, the clock and what is running low.</summary>
    static void ShowThousand(Instruments show, BikeState now)
    {
        RideDetails live = show.Live;
        show.Screen(now);
        float lean = Math.Clamp(live.Lean / (MathF.PI / 3f), -1f, 1f) * LeanWide;
        show.Lamp(V(lean / 2f, LeanY, 0.0026f), V(MathF.Abs(lean), 0.009f, 0.002f), MathF.Abs(live.Lean) > 0.7f ? Palette.Orange : new(120, 200, 255, 255));
        show.Clock(V(-0.08f, LeanY, 0.003f), 0.0024f, 0.0095f, new(178, 188, 206, 255));
        // The gear blinks if another one would be better, and the tyres have a lamp of their own.
        if (live.ShiftAdvice != 0) show.Lamp(V(0.077f, 0.002f + live.ShiftAdvice * 0.0235f, 0.004f), V(0.024f, 0.004f, 0.002f), Palette.White);
        if (live.Sliding || live.Awake < 1f) show.Lamp(V(0.08f, LeanY, 0.003f), V(0.03f, 0.009f, 0.002f), Palette.Orange);
        foreach (int side in Util.Sides)
            if (live.Awake < 1f || live.BlinkOn && live.Turning == side) show.Lamp(V(side * 0.1f, 0.053f, 0.002f), V(0.012f, 0.007f, 0.002f), Palette.Green);
    }

    /// <summary>Does not copy any real model: one wide lamp, half a fairing with the engine on show and a high silencer.</summary>
    public static BikeShape SixHundred(VehiclePaint paint)
    {
        Color primary = paint[PaintPart.Primary], secondary = paint[PaintPart.Secondary], accent = paint[PaintPart.Accent];
        Vector3[][] nose =
        [
            [V(0, 0.95f, -0.92f), V(0.1f, 0.945f, -0.91f), V(0.135f, 0.88f, -0.9f), V(0.09f, 0.79f, -0.87f), V(0, 0.77f, -0.86f)],
            [V(0, 1.0f, -0.82f), V(0.14f, 0.99f, -0.8f), V(0.205f, 0.88f, -0.77f), V(0.15f, 0.74f, -0.75f), V(0, 0.72f, -0.74f)],
            [V(0, 1.045f, -0.68f), V(0.17f, 1.03f, -0.66f), V(0.245f, 0.87f, -0.6f), V(0.2f, 0.69f, -0.6f), V(0, 0.67f, -0.6f)],
            [V(0, 0.98f, -0.5f), V(0.175f, 0.97f, -0.47f), V(0.245f, 0.83f, -0.38f), V(0.21f, 0.66f, -0.4f), V(0, 0.65f, -0.4f)],
        ];
        BikeShape shape = Shape(Headlight, V(0.0215f, 0.0525f, 0.003f), ShowSixHundred, V(0.254f, 0.742f, 0.88f));
        void Headlight(MeshBuilder b, Color color)
        {
            b.Polygon([V(-0.088f, 0.925f, -0.922f), V(0.088f, 0.925f, -0.922f), V(0.112f, 0.88f, -0.912f), V(0.03f, 0.838f, -0.9f), V(-0.03f, 0.838f, -0.9f), V(-0.112f, 0.88f, -0.912f)],
                V(0, 0.88f, 0), color);
        }
        MeshBuilder body = shape.Body;
        Chassis(shape, paint, ring: secondary, twin: false);
        body.Shell(nose, (ring, corner) => corner == 3 || (ring == 0 && corner == 2) ? secondary : primary, secondary, secondary);

        Vector3[][] flank =
        [
            [V(0, 0.76f, -0.5f), V(0.2f, 0.76f, -0.5f), V(0.23f, 0.62f, -0.44f), V(0.16f, 0.47f, -0.38f), V(0, 0.46f, -0.38f)],
            [V(0, 0.8f, -0.32f), V(0.24f, 0.8f, -0.32f), V(0.25f, 0.62f, -0.25f), V(0.19f, 0.45f, -0.2f), V(0, 0.44f, -0.2f)],
            [V(0, 0.76f, -0.1f), V(0.205f, 0.76f, -0.1f), V(0.215f, 0.65f, -0.06f), V(0.185f, 0.56f, -0.06f), V(0, 0.55f, -0.06f)],
        ];
        body.Shell(flank, (_, corner) => corner == 3 ? secondary : primary, Palette.Black, secondary);
        Decal(body, flank, 0, 1, [new(0.3f, 0.2f), new(1f, 0.12f), new(1f, 0.5f), new(0.2f, 0.75f)], secondary);
        Decal(body, flank, 1, 1, [new(0f, 0.12f), new(0.9f, 0.3f), new(0f, 0.5f)], secondary);
        Text(body, flank, 1, 2, "600", 0.04f, 0.62f, 0.1f, 0.72f, VehiclePaint.Readable(accent, primary));

        // Engine on show, with cooling fins and a belly pan.
        body.Box(V(0, 0.47f, 0.02f), V(0.34f, 0.3f, 0.42f), Palette.DarkMetal);
        for (int i = 0; i < 3; i++) body.Box(V(0, 0.45f + i * 0.055f, -0.02f), V(0.38f, 0.022f, 0.36f), Palette.Metal);
        foreach (int side in Util.Sides) body.Cylinder(V(side * 0.17f, 0.44f, 0.1f), V(side * 0.205f, 0.44f, 0.1f), 0.085f, 0.075f, 12, secondary);
        body.Frustum(V(0, 0.23f, -0.02f), new(0.2f, 0.44f), new(0.3f, 0.56f), 0.1f, primary);

        Tank(body, paint);
        Decal(body, TankSections, 0, 0, [new(0.1f, 0f), new(1f, 0f), new(1f, 0.36f), new(0.1f, 0.36f)], accent);
        Decal(body, TankSections, 1, 0, [new(0f, 0f), new(0.96f, 0f), new(0.96f, 0.36f), new(0f, 0.36f)], accent);

        Vector3[][] tail =
        [
            [V(0, 0.9f, 0.4f), V(0.1f, 0.885f, 0.4f), V(0.14f, 0.83f, 0.38f), V(0.1f, 0.77f, 0.38f), V(0, 0.76f, 0.38f)],
            [V(0, 0.945f, 0.68f), V(0.1f, 0.93f, 0.68f), V(0.135f, 0.89f, 0.68f), V(0.09f, 0.835f, 0.66f), V(0, 0.83f, 0.66f)],
            [V(0, 0.99f, 0.96f), V(0.06f, 0.985f, 0.96f), V(0.085f, 0.95f, 0.97f), V(0.06f, 0.91f, 0.95f), V(0, 0.905f, 0.95f)],
        ];
        body.Shell(tail, (_, corner) => corner <= 1 ? primary : secondary, secondary, secondary);
        Decal(body, tail, 1, 1, [new(0.1f, 0.2f), new(0.9f, 0.2f), new(0.75f, 0.8f), new(0f, 0.8f)], accent);
        RearLights(shape, 0.935f, 0.98f, 0.06f);
        PlateHolder(shape, "WHEEE");

        body.Cylinder(V(0.16f, 0.36f, 0.12f), V(0.21f, 0.46f, 0.36f), 0.03f, 0.04f, 10, Palette.Metal);
        body.Cylinder(V(0.21f, 0.46f, 0.36f), V(0.25f, 0.72f, 0.84f), 0.058f, 0.07f, 10, Palette.Metal);
        body.Cylinder(V(0.25f, 0.72f, 0.84f), V(0.2515f, 0.732f, 0.862f), 0.045f, 0.045f, 10, Palette.Black);

        Screen(shape.Glass, 1.05f, -0.71f, 0.165f, 1.19f, -0.605f);
        Cockpit(shape, secondary);
        Instruments600(new Dials(shape.Handlebar, shape.DialFrame), accent);
        return shape;
    }

    /// <summary>The big rev counter of the 600, in thousands per minute. Everything else has to fit in next to it.</summary>
    static readonly Gauge Revs = new(new(-0.058f, -0.006f), 0.07f, 16f, 2.5f, -1.9f);
    /// <summary>The limiter, in thousands per minute.</summary>
    const float Limiter = 15f;
    static readonly Color Ink = new(24, 30, 36, 255);

    static void Instruments600(Dials dials, Color accent)
    {
        dials.Solid(V(0, -0.002f, -0.02f), V(0.272f, 0.146f, 0.026f), Palette.Black);
        dials.Solid(V(0.066f, -0.002f, -0.008f), V(0.128f, 0.132f, 0.014f), new(44, 46, 54, 255));
        dials.Face(Revs, new(30, 32, 40, 255), new(94, 98, 110, 255), rim: 0.007f, depth: 0.012f);
        dials.Zone(Revs, 13.4f, 16f, Palette.Red, 0.8f, 0.96f);
        dials.Marks(Revs, 0.5f, 0.07f, 0.0014f, Palette.White);
        dials.Marks(Revs, 1f, 0.14f, 0.0028f, Palette.White);
        dials.Numbers(Revs, 2f, 0.0028f, Palette.White, reach: 0.66f);
        dials.Text("X1000", V(Revs.Middle.X - 0.002f, 0.022f, 0.0015f), 0.0014f, new(150, 156, 170, 255));
        dials.Hub(Revs, 0.011f, accent);
        dials.Lit(V(Revs.Middle.X, Revs.Middle.Y - 0.043f, 0.001f), V(0.026f, 0.034f, 0.002f), Palette.Black);
        // The screen is grey with dark digits, so the sun can do whatever it wants.
        dials.Lit(V(0.07f, -0.01f, 0.0005f), V(0.112f, 0.094f, 0.003f), new(176, 190, 184, 255));
        dials.Text("KM/H", V(0.109f, 0.0285f, 0.0025f), 0.0018f, Ink);
        dials.Lit(V(0.07f, -0.0315f, 0.0022f), V(0.1f, 0.0014f, 0.001f), new(120, 134, 130, 255));
        foreach (int side in Util.Sides) dials.Arrow(V(0.07f + side * 0.052f, 0.0525f, -0.0005f), side * 0.013f, new(24, 54, 32, 255));
    }

    static void ShowSixHundred(Instruments show, BikeState now)
    {
        RideDetails live = show.Live;
        show.Point(Revs, (now.Speed <= 0f ? 0f : live.Revs) * Limiter, Palette.Orange, 0.0075f, to: 0.88f);
        show.Number(now.Gear + 1, V(Revs.Middle.X, Revs.Middle.Y - 0.043f, 0.003f), 0.0052f, 0f, live.ShiftAdvice != 0 ? Palette.Orange : Palette.White);
        show.Number(Hud.Kmh(now.Speed), V(0.106f, -0.0025f, 0.0025f), 0.0076f, 0.0315f, Ink);
        show.Clock(V(0.037f, -0.0445f, 0.0025f), 0.0024f, 0.0098f, Ink);
        show.Decimal((int)(live.Distance / 100.0) % 100000, V(0.119f, -0.0445f, 0.0025f), 0.0024f, 0.0098f, Ink);
        // Three small lamps come closer to the big one in the middle, and then it is time for the next gear.
        bool test = live.Awake < 1f;
        for (int i = 0; i < 4; i++)
        {
            float at = 0.8f + i * 0.045f;
            bool on = test || (now.Rpm > at && now.Speed > 0f);
            Color color = i == 3 ? Palette.Red : i == 2 ? Palette.Orange : Palette.Green;
            show.Lamp(V(-0.098f + i * 0.024f + (i == 3 ? 0.006f : 0f), 0.0785f, 0.002f), V(i == 3 ? 0.026f : 0.016f, 0.01f, 0.012f), on ? color : new(46, 48, 56, 255));
        }
        foreach (int side in Util.Sides)
            if (test || live.BlinkOn && live.Turning == side) show.Lamp(V(0.07f + side * 0.048f, 0.0525f, 0.001f), V(0.012f, 0.01f, 0.002f), Palette.Green);
        if (live.Sliding || test) show.Lamp(V(0.086f, 0.0525f, 0.003f), V(0.022f, 0.011f, 0.004f), Palette.Orange);
        if (live.Fuel < 0.1f || test) show.Lamp(V(0.054f, 0.0525f, 0.003f), V(0.01f, 0.011f, 0.004f), Palette.Red);
    }

    /// <summary>Wheels, brakes, fork, swingarm, frame and foot pegs, which both bikes have in common.</summary>
    /// <param name="twin">See <see cref="BikeParts.Wheel"/>.</param>
    static void Chassis(BikeShape shape, VehiclePaint paint, Color ring, bool twin)
    {
        MeshBuilder b = shape.Body, front = shape.Fork;
        Color rim = paint[PaintPart.Rims], frame = paint[PaintPart.Frame], fork = paint[PaintPart.Fork];
        BikeParts.Wheel(shape, FrontZ, 0.31f, 0.13f, rim, ring, 0.52f, twin);
        BikeParts.Wheel(shape, RearZ, 0.325f, 0.2f, rim, ring, 0.36f, twin);
        BikeParts.Chain(b, V(-0.155f, 0.45f, 0.2f), V(-0.152f, 0.325f, RearZ), 0.036f, 0.085f, Palette.Black);
        // The calliper of the rear brake, and the shock absorber that shows its yellow spring to everybody.
        b.Box(V(0.128f, 0.39f, RearZ - 0.09f), V(0.03f, 0.07f, 0.05f), Red);
        BikeParts.Spring(b, V(0.045f, 0.46f, 0.4f), V(0.02f, 0.76f, 0.34f), 0.032f, Palette.Yellow, 7);
        front.Cylinder(V(-0.12f, 0.31f, FrontZ), V(0.12f, 0.31f, FrontZ), 0.016f, 0.016f, 8, Palette.Metal);
        foreach (int side in Util.Sides)
        {
            float x = side * 0.105f;
            front.Cylinder(V(x, 0.31f, FrontZ), V(x, 0.62f, -0.64f), 0.024f, 0.024f, 9, Palette.Metal);
            front.Cylinder(V(x, 0.58f, -0.655f), V(x, 1.0f, -0.49f), 0.034f, 0.034f, 9, fork);
            front.Cylinder(V(x, 0.575f, -0.657f), V(x, 0.6f, -0.647f), 0.037f, 0.037f, 9, Palette.Black);
            front.Box(V(side * 0.103f, 0.36f, FrontZ + 0.125f), V(0.036f, 0.11f, 0.06f), Red);
            front.Box(V(side * 0.103f, 0.36f, FrontZ + 0.125f), V(0.04f, 0.018f, 0.064f), Palette.DarkMetal);
            BikeParts.Cable(front, V(side * 0.09f, 0.94f, -0.52f), V(side * 0.14f, 0.72f, -0.56f), V(side * 0.115f, 0.42f, FrontZ + 0.14f), 0.0055f, Palette.Black);
            b.Plate([new(0.1f, 0.52f), new(0.1f, 0.4f), new(0.7f, 0.29f), new(0.76f, 0.325f), new(0.7f, 0.37f), new(0.44f, 0.46f)], side * 0.118f, side * 0.15f, Aluminium);
            b.Plate([new(-0.44f, 0.9f), new(-0.4f, 0.78f), new(0.1f, 0.47f), new(0.22f, 0.44f), new(0.25f, 0.58f), new(0.12f, 0.74f)], side * 0.165f, side * 0.198f, frame);
            b.Cylinder(V(side * 0.15f, 0.42f, 0.36f), V(side * 0.27f, 0.42f, 0.36f), 0.016f, 0.016f, 8, Palette.Metal);
            b.Plate([new(0.22f, 0.52f), new(0.3f, 0.38f), new(0.42f, 0.39f), new(0.4f, 0.46f)], side * 0.152f, side * 0.162f, Palette.DarkMetal);
        }
        // Mudguard over the front wheel.
        const int parts = 6;
        for (int i = 0; i < parts; i++)
        {
            var (a0, b0) = Arc(i);
            var (a1, b1) = Arc(i + 1);
            front.Blade(a0, b0, b1, a1, 0.012f, paint[PaintPart.Secondary]);
        }
        b.Box(V(0, 0.55f, -0.02f), V(0.3f, 0.36f, 0.42f), Palette.DarkMetal);

        static (Vector3, Vector3) Arc(int i)
        {
            (float sin, float cos) = MathF.SinCos(Util.Lerp(-0.75f, 1.15f, (float)i / parts));
            float width = i is 0 or parts ? 0.05f : 0.078f;
            var p = V(0, 0.31f + cos * 0.345f, FrontZ + sin * 0.345f);
            return (p with { X = -width }, p with { X = width });
        }
    }

    static void Tank(MeshBuilder b, VehiclePaint paint)
    {
        Color primary = paint[PaintPart.Primary], pad = paint[PaintPart.Secondary], leather = paint[PaintPart.Seat];
        b.Shell(TankSections, (ring, corner) => corner == 0 && ring == 2 ? pad : corner == 3 ? pad : primary, pad, pad);
        // The cap of the tank with its bolts and a keyhole.
        b.Cylinder(V(0, 1.03f, -0.17f), V(0, 1.05f, -0.17f), 0.056f, 0.053f, 18, pad);
        b.Cylinder(V(0, 1.05f, -0.17f), V(0, 1.058f, -0.17f), 0.036f, 0.034f, 16, Aluminium);
        b.Box(V(0, 1.0585f, -0.17f), V(0.005f, 0.003f, 0.02f), Palette.Black);
        for (int i = 0; i < 6; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 6);
            b.Cylinder(V(sin * 0.045f, 1.049f, -0.17f + cos * 0.045f), V(sin * 0.045f, 1.054f, -0.17f + cos * 0.045f), 0.005f, 0.005f, 6, Aluminium);
        }
        // Seat, a little higher at the back.
        Vector3[][] seat =
        [
            [V(0, 0.87f, 0.12f), V(0.075f, 0.86f, 0.12f), V(0.1f, 0.8f, 0.12f), V(0, 0.76f, 0.12f)],
            [V(0, 0.85f, 0.26f), V(0.115f, 0.84f, 0.26f), V(0.14f, 0.79f, 0.26f), V(0, 0.75f, 0.26f)],
            [V(0, 0.885f, 0.43f), V(0.1f, 0.875f, 0.43f), V(0.135f, 0.81f, 0.43f), V(0, 0.76f, 0.43f)],
        ];
        b.Shell(seat, (_, _) => leather, leather, leather);
    }

    static void RearLights(BikeShape shape, float y, float z, float halfWidth)
    {
        Lights(shape.Body, new(150, 20, 28, 255), 0f);
        Lights(shape.BrakeLights, new(255, 62, 48, 255), 0.004f);

        void Lights(MeshBuilder b, Color color, float back)
        {
            b.Glow = true;
            foreach (int side in Util.Sides)
                b.Blade(V(side * 0.006f, y - 0.008f, z + back), V(side * halfWidth, y + 0.02f, z - 0.006f + back),
                    V(side * halfWidth, y + 0.034f, z - 0.006f + back), V(side * 0.006f, y + 0.012f, z + back), 0.012f, color);
            b.Glow = false;
        }
    }

    /// <summary>Behind the rear wheel, with the indicators next to it.</summary>
    static void PlateHolder(BikeShape shape, string plate)
    {
        MeshBuilder b = shape.Body;
        b.Blade(V(-0.03f, 0.88f, 0.84f), V(0.03f, 0.88f, 0.84f), V(0.03f, 0.68f, 1.03f), V(-0.03f, 0.68f, 1.03f), 0.02f, Palette.Black);
        b.Transform = Matrix4x4.CreateRotationX(-0.46f) * Matrix4x4.CreateTranslation(0, 0.675f, 1.048f);
        b.Box(Vector3.Zero, V(0.19f, 0.125f, 0.012f), White);
        VehicleModels.PixelText(b, plate, V(0, 0, 0.007f), MathF.Min(0.0115f, 0.165f / VehicleModels.PixelWidth(plate)), Palette.Black, 0.004f);
        b.Transform = Matrix4x4.Identity;
        BikeParts.Indicator(shape, V(0.02f, 0.77f, 0.97f), V(0.13f, 0.775f, 0.97f), 1f);
    }

    /// <summary>Two short handlebars below the instruments, the bridge between them and the mirrors.</summary>
    static void Cockpit(BikeShape shape, Color housing)
    {
        MeshBuilder b = shape.Handlebar;
        b.Blade(V(-0.13f, 0.012f, -0.03f), V(0.13f, 0.012f, -0.03f), V(0.1f, 0.012f, 0.05f), V(-0.1f, 0.012f, 0.05f), 0.022f, Palette.DarkMetal);
        // Holes make it lighter, or at least look like it.
        foreach (int side in Util.Sides) b.Cylinder(V(side * 0.05f, 0.0235f, 0.018f), V(side * 0.05f, 0.0245f, 0.018f), 0.014f, 0.014f, 10, Palette.Black);
        foreach (int side in Util.Sides)
        {
            b.Cylinder(V(side * 0.105f, 0.0f, -0.01f), V(side * 0.105f, 0.032f, -0.01f), 0.036f, 0.036f, 14, Aluminium);
            // The screw that sets how hard the fork is, with a line to see how far it is turned.
            b.Cylinder(V(side * 0.105f, 0.032f, -0.01f), V(side * 0.105f, 0.043f, -0.01f), 0.019f, 0.017f, 6, side < 0 ? Red : new(60, 110, 210, 255));
            b.Box(V(side * 0.105f, 0.0435f, -0.01f), V(0.004f, 0.002f, 0.024f), Palette.White);
            b.Cylinder(V(side * 0.1f, 0.01f, 0.0f), V(side * 0.29f, 0.03f, 0.06f), 0.016f, 0.016f, 8, Palette.DarkMetal);
            b.Box(V(side * 0.138f, 0.016f, 0.012f), V(0.03f, 0.044f, 0.046f), Aluminium);
            BikeParts.Controls(b, side, pots: 2, Palette.Metal, Palette.Black);
            BikeParts.Cable(b, V(side * 0.21f, 0.045f, 0.012f), V(side * 0.17f, 0.05f, -0.07f), V(side * 0.12f, -0.06f, -0.07f), 0.0055f, Palette.Black);
        }
        BikeParts.Key(shape, V(0, 0.023f, 0.022f), housing);
        shape.AddMirrors(0.185f, 0.0f, -0.14f, housing);
    }

    /// <summary>A windscreen with four panes that can be seen from both sides.</summary>
    static void Screen(MeshBuilder b, float footY, float footZ, float halfWidth, float topY, float topZ)
    {
        Vector3[] foot = [V(0, footY, footZ - 0.02f), V(halfWidth * 0.62f, footY - 0.005f, footZ + 0.01f), V(halfWidth + 0.02f, footY - 0.03f, footZ + 0.13f)];
        Vector3[] top = [V(0, topY, topZ), V(halfWidth * 0.5f, topY - 0.012f, topZ + 0.012f), V(halfWidth * 0.95f, topY - 0.075f, topZ + 0.05f)];
        foreach (int side in Util.Sides)
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = MeshBuilder.Mirror(foot[i], side), q = MeshBuilder.Mirror(foot[i + 1], side);
                Vector3 r = MeshBuilder.Mirror(top[i + 1], side), s = MeshBuilder.Mirror(top[i], side);
                b.Quad(p, q, r, s, Smoke);
                b.Quad(s, r, q, p, Smoke);
            }
    }

    /// <summary>
    /// Paints a shape onto one area of a shell, on both sides of the bike. In its corners x goes from front to back and
    /// y from top to bottom, both from 0 to 1.
    /// </summary>
    static void Decal(MeshBuilder b, Vector3[][] sections, int ring, int corner, ReadOnlySpan<Vector2> shape, Color color, float lift = 0.003f)
    {
        foreach (int side in Util.Sides) Decal(b, sections, ring, corner, side, shape, color, lift);
    }

    static void Decal(MeshBuilder b, Vector3[][] sections, int ring, int corner, int side, ReadOnlySpan<Vector2> shape, Color color, float lift)
    {
        Vector3 a = sections[ring][corner], d = sections[ring][corner + 1], e = sections[ring + 1][corner], f = sections[ring + 1][corner + 1];
        Vector3 normal = Vector3.Normalize(Vector3.Cross(f - a, d - e));
        if (normal.X < 0f) normal = -normal;
        // Most areas are slightly twisted. The paint must not sink into them.
        lift += MathF.Abs(Vector3.Dot(a - d - e + f, normal)) / 4;
        var points = new Vector3[shape.Length];
        for (int i = 0; i < points.Length; i++)
            points[i] = MeshBuilder.Mirror(Vector3.Lerp(Vector3.Lerp(a, e, shape[i].X), Vector3.Lerp(d, f, shape[i].X), shape[i].Y) + normal * lift, side);
        b.Polygon(points, points[0] - MeshBuilder.Mirror(normal, side), color);
    }

    /// <summary>Lettering on one area of a shell, readable from both sides of the bike.</summary>
    static void Text(MeshBuilder b, Vector3[][] sections, int ring, int corner, string text, float left, float right, float top, float bottom, Color color)
    {
        float w = (right - left) / VehicleModels.PixelWidth(text), h = (bottom - top) / 5f;
        foreach (int side in Util.Sides)
            foreach (var (column, row) in VehicleModels.Pixels(text))
            {
                // On the right side of the bike the text starts at the back.
                float x0 = side < 0 ? left + column * w : right - column * w, x1 = x0 - side * w, y = top + row * h;
                Decal(b, sections, ring, corner, side, [new(x0, y), new(x1, y), new(x1, y + h), new(x0, y + h)], color, 0.005f);
            }
    }
}
