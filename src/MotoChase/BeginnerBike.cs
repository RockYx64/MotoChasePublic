using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The bike everybody starts with: small, red, without any fairing.</summary>
static class BeginnerBike
{
    static readonly Color DimLamp = new(140, 22, 26, 255), Chrome = new(196, 202, 212, 255);

    public static readonly PaintJob[] Parts =
    [
        new(PaintPart.Primary, Palette.BikePaint), new(PaintPart.Secondary, Palette.BikePaint, FollowsBody: true), new(PaintPart.Accent, Palette.White),
        new(PaintPart.Rims, Palette.Yellow), new(PaintPart.Engine, Palette.DarkMetal), new(PaintPart.Seat, Palette.Black),
    ];

    /// <summary>One big speedometer, as on every bike whose top speed is a matter of opinion. The fuel is next to it.</summary>
    static readonly Gauge Kmh = new(new(-0.022f, 0f), 0.1f, 260f), Fuel = new(new(0.108f, -0.02f), 0.036f, 1f, 1.1f, -1.1f);

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static BikeShape Create(VehiclePaint paint)
    {
        Vector3 lamp = BikeType.Of(BikeKind.Cc200).Lamp;
        var shape = new BikeShape
        {
            SteeringPivot = V(0, 1.05f, -0.5f),
            ForkFoot = V(0, 0.33f, -0.76f),
            DialFrame = Matrix4x4.CreateRotationX(-0.4f) * Matrix4x4.CreateTranslation(0, 0.062f, -0.075f),
            LightIndicator = V(0.092f, 0.062f, 0.002f),
            MirrorCenter = V(0.455f, 0.235f, -0.01f),
            Lamps = (b, color) => b.Ellipsoid(lamp, new(0.09f, 0.08f, 0.05f), 6, 12, color),
            Exhausts = [V(0.25f, 0.56f, 0.93f)],
            Display = Show,
        };
        Color engine = paint[PaintPart.Engine], rims = paint[PaintPart.Rims];
        Body(shape.Body, paint);
        BikeParts.Wheel(shape, -0.76f, 0.33f, 0.13f, rims, rims, 0.46f, twin: false);
        BikeParts.Wheel(shape, 0.7f, 0.33f, 0.19f, rims, rims, 0.38f, twin: false);
        BikeParts.Chain(shape.Body, V(-0.135f, 0.42f, 0.2f), V(-0.135f, 0.33f, 0.7f), 0.045f, 0.085f, engine);
        Fork(shape.Fork, paint);
        Rear(shape);
        Handlebar(shape, paint);
        return shape;
    }

    static void Body(MeshBuilder b, VehiclePaint paint)
    {
        Color primary = paint[PaintPart.Primary], secondary = paint[PaintPart.Secondary], engine = paint[PaintPart.Engine],
            fold = paint.Shade(PaintPart.Primary, new(176, 40, 32, 255));
        foreach (int side in Util.Sides)
        {
            b.Cylinder(V(side * 0.13f, 0.33f, 0.7f), V(side * 0.12f, 0.5f, 0.15f), 0.028f, 0.036f, 8, engine);
            b.Box(V(side * 0.2f, 0.36f, 0.3f), V(0.12f, 0.04f, 0.06f), Palette.Tyre);
            // Two springs, because one never seems to be enough.
            BikeParts.Spring(b, V(side * 0.15f, 0.4f, 0.66f), V(side * 0.13f, 0.74f, 0.52f), 0.028f, Chrome);
            // Frame below the tank and down to the engine.
            b.Cylinder(V(side * 0.06f, 0.75f, -0.36f), V(side * 0.14f, 0.36f, -0.24f), 0.018f, 0.018f, 7, engine);
            b.Cylinder(V(side * 0.11f, 0.72f, 0.14f), V(side * 0.1f, 0.76f, 0.88f), 0.016f, 0.016f, 7, engine);
            // Knee pads and the size of the engine, which is nothing to be ashamed of.
            b.Blade(V(side * 0.163f, 0.73f, 0.06f), V(side * 0.163f, 0.73f, -0.12f), V(side * 0.128f, 0.9f, -0.14f), V(side * 0.128f, 0.9f, -0.0f), 0.012f, Palette.Black);
            b.Transform = Matrix4x4.CreateRotationX(-0.24f) * Matrix4x4.CreateRotationY(side * MathF.PI / 2) * Matrix4x4.CreateTranslation(side * 0.146f, 0.815f, -0.285f);
            VehicleModels.PixelText(b, "200", Vector3.Zero, 0.014f, VehiclePaint.Readable(Palette.White, primary), 0.008f);
            b.Transform = Matrix4x4.Identity;
        }
        // One cylinder with fins, a round cover on both sides and a carburettor.
        b.Box(V(0, 0.4f, 0.02f), V(0.3f, 0.2f, 0.44f), engine);
        b.Transform = Matrix4x4.CreateRotationX(-0.22f) * Matrix4x4.CreateTranslation(0, 0.5f, -0.1f);
        b.Box(V(0, 0.08f, 0), V(0.18f, 0.2f, 0.18f), engine);
        for (int i = 0; i < 5; i++) b.Box(V(0, i * 0.036f, 0), V(0.26f, 0.013f, 0.27f), Palette.Metal);
        b.Transform = Matrix4x4.Identity;
        foreach (int side in Util.Sides)
        {
            b.Cylinder(V(side * 0.14f, 0.41f, 0.06f), V(side * 0.175f, 0.41f, 0.06f), 0.1f, 0.088f, 14, engine);
            b.Cylinder(V(side * 0.175f, 0.41f, 0.06f), V(side * 0.18f, 0.41f, 0.06f), 0.05f, 0.05f, 12, Palette.Metal);
        }
        b.Cylinder(V(0, 0.62f, 0.02f), V(0, 0.62f, 0.12f), 0.04f, 0.04f, 10, Chrome);

        // The tank, with a seam in the middle and a cap with a lock.
        b.Frustum(V(0, 0.7f, -0.16f), new(0.32f, 0.62f), new(0.2f, 0.4f), 0.26f, primary, topShift: new(0, -0.05f));
        b.Box(V(0, 0.965f, -0.21f), V(0.06f, 0.012f, 0.4f), paint[PaintPart.Accent]);
        b.Cylinder(V(0, 0.96f, -0.24f), V(0, 0.978f, -0.24f), 0.056f, 0.052f, 16, Chrome);
        b.Cylinder(V(0, 0.978f, -0.24f), V(0, 0.99f, -0.24f), 0.038f, 0.034f, 16, Palette.Metal);
        b.Box(V(0, 0.991f, -0.24f), V(0.005f, 0.003f, 0.022f), Palette.Black);
        for (int i = 0; i < 6; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 6);
            b.Cylinder(V(sin * 0.046f, 0.977f, -0.24f + cos * 0.046f), V(sin * 0.046f, 0.982f, -0.24f + cos * 0.046f), 0.005f, 0.005f, 6, Palette.DarkMetal);
        }

        b.Frustum(V(0, 0.76f, 0.38f), new(0.28f, 0.56f), new(0.24f, 0.5f), 0.1f, paint[PaintPart.Seat]);
        // Seams of the seat, and a strap for whoever sits behind.
        for (int i = 0; i < 4; i++) b.Box(V(0, 0.86f, 0.2f + i * 0.09f), V(0.236f, 0.006f, 0.008f), Palette.DarkMetal);
        b.Box(V(0, 0.83f, 0.5f), V(0.286f, 0.075f, 0.03f), Palette.DarkMetal);
        b.Frustum(V(0, 0.76f, 0.78f), new(0.24f, 0.34f), new(0.12f, 0.26f), 0.16f, secondary, topShift: new(0, 0.05f));

        // The exhaust leaves the cylinder in front and runs along the right side, with a shield against hot legs.
        Vector3[] pipe = [V(0.05f, 0.56f, -0.2f), V(0.1f, 0.44f, -0.32f), V(0.16f, 0.29f, -0.22f), V(0.2f, 0.34f, 0.05f)];
        for (int i = 0; i + 1 < pipe.Length; i++) b.Cylinder(pipe[i], pipe[i + 1], 0.024f, 0.026f, 9, Chrome);
        b.Cylinder(V(0.2f, 0.34f, 0.04f), V(0.25f, 0.56f, 0.9f), 0.045f, 0.068f, 12, Palette.Metal);
        b.Cylinder(V(0.25f, 0.56f, 0.9f), V(0.2506f, 0.5626f, 0.91f), 0.05f, 0.05f, 12, Palette.Black);
        b.Blade(V(0.272f, 0.38f, 0.16f), V(0.302f, 0.5f, 0.62f), V(0.304f, 0.545f, 0.61f), V(0.274f, 0.425f, 0.15f), 0.006f, Chrome);

        // Headlight cowl with a chrome ring.
        b.Frustum(V(0, 0.84f, -0.76f), new(0.26f, 0.16f), new(0.32f, 0.2f), 0.22f, primary, topShift: new(0, 0.05f));
        b.Box(V(0, 0.852f, -0.765f), V(0.275f, 0.012f, 0.17f), fold);
        b.Cylinder(V(0, 0.95f, -0.8f), V(0, 0.95f, -0.845f), 0.1f, 0.102f, 18, Chrome);
    }

    /// <summary>Everything that turns with the front wheel.</summary>
    static void Fork(MeshBuilder b, VehiclePaint paint)
    {
        Color guard = paint[PaintPart.Secondary];
        foreach (int side in Util.Sides)
        {
            Vector3 foot = V(side * 0.11f, 0.33f, -0.76f), top = V(side * 0.12f, 1.05f, -0.485f);
            b.Cylinder(foot, Vector3.Lerp(foot, top, 0.52f), 0.034f, 0.034f, 9, Palette.DarkMetal);
            b.Cylinder(Vector3.Lerp(foot, top, 0.5f), top, 0.024f, 0.024f, 9, Chrome);
            b.Cylinder(Vector3.Lerp(foot, top, 0.5f), Vector3.Lerp(foot, top, 0.545f), 0.037f, 0.033f, 9, Palette.Black);
            b.Cylinder(Vector3.Lerp(foot, top, 0.42f), V(side * 0.075f, 0.68f, -0.9f), 0.007f, 0.007f, 5, Chrome);
        }
        // The calliper of the brake, and the hose that comes down to it.
        b.Box(V(0.108f, 0.42f, -0.625f), V(0.034f, 0.1f, 0.06f), Palette.Red);
        b.Cylinder(V(-0.12f, 0.33f, -0.76f), V(0.12f, 0.33f, -0.76f), 0.018f, 0.018f, 8, Palette.Metal);
        BikeParts.Cable(b, V(0.12f, 0.98f, -0.53f), V(0.16f, 0.7f, -0.66f), V(0.118f, 0.46f, -0.63f), 0.006f, Palette.Black);
        const int parts = 7;
        for (int i = 0; i < parts; i++)
        {
            var (a0, b0) = Arc(i);
            var (a1, b1) = Arc(i + 1);
            b.Blade(a0, b0, b1, a1, 0.012f, guard);
        }

        static (Vector3, Vector3) Arc(int i)
        {
            (float sin, float cos) = MathF.SinCos(Util.Lerp(-1.05f, 1.35f, (float)i / parts));
            float width = i is 0 or parts ? 0.055f : 0.08f;
            Vector3 p = V(0, 0.33f + cos * 0.366f, -0.76f + sin * 0.366f);
            return (p with { X = -width }, p with { X = width });
        }
    }

    /// <summary>Rear light, indicators and a number plate.</summary>
    static void Rear(BikeShape shape)
    {
        MeshBuilder b = shape.Body;
        b.Box(V(0, 0.85f, 0.955f), V(0.18f, 0.07f, 0.03f), Palette.Black);
        b.Glow = true;
        b.Box(V(0, 0.85f, 0.97f), V(0.16f, 0.05f, 0.03f), DimLamp);
        b.Glow = false;
        shape.BrakeLights.Glow = true;
        shape.BrakeLights.Box(V(0, 0.85f, 0.973f), V(0.164f, 0.054f, 0.032f), new(255, 62, 48, 255));
        BikeParts.Indicator(shape, V(0.06f, 0.79f, 0.93f), V(0.17f, 0.79f, 0.93f), 1f);
        b.Blade(V(-0.05f, 0.8f, 0.9f), V(0.05f, 0.8f, 0.9f), V(0.05f, 0.6f, 1.0f), V(-0.05f, 0.6f, 1.0f), 0.014f, Palette.Black);
        // Whoever starts to learn has to say so.
        b.Transform = Matrix4x4.CreateRotationX(-0.46f) * Matrix4x4.CreateTranslation(0, 0.665f, 0.98f);
        b.Box(Vector3.Zero, V(0.2f, 0.13f, 0.01f), Palette.White);
        VehicleModels.PixelText(b, "OOPS", V(0, 0, 0.006f), 0.0115f, Palette.Black, 0.004f);
        b.Transform = Matrix4x4.Identity;
    }

    static void Handlebar(BikeShape shape, VehiclePaint paint)
    {
        MeshBuilder bar = shape.Handlebar;
        foreach (int side in Util.Sides)
        {
            // The bar dips in the middle, where two clamps hold it.
            bar.Cylinder(V(0, -0.012f, 0.01f), V(side * 0.1f, -0.012f, 0.01f), 0.0135f, 0.0135f, 9, Chrome, caps: false);
            bar.Cylinder(V(side * 0.1f, -0.012f, 0.01f), V(side * 0.19f, 0.03f, 0.06f), 0.0135f, 0.0135f, 9, Chrome);
            bar.Cylinder(V(side * 0.19f, 0.03f, 0.06f), V(side * 0.28f, 0.03f, 0.06f), 0.0135f, 0.0135f, 9, Chrome);
            bar.Box(V(side * 0.055f, -0.012f, 0.01f), V(0.03f, 0.036f, 0.04f), Palette.Metal);
            bar.Cylinder(V(side * 0.12f, -0.03f, 0.012f), V(side * 0.12f, 0.004f, 0.015f), 0.03f, 0.028f, 12, Palette.Metal);
            bar.Cylinder(V(side * 0.12f, 0.004f, 0.015f), V(side * 0.12f, 0.009f, 0.015f), 0.014f, 0.014f, 6, Palette.DarkMetal);
            BikeParts.Controls(bar, side, pots: 1, Chrome, Palette.Metal);
            BikeParts.Cable(bar, V(side * 0.232f, 0.03f, 0.03f), V(side * 0.2f, 0.02f, -0.16f), V(side * 0.04f, -0.12f, -0.12f), 0.0055f, Palette.Black);
        }
        BikeParts.Cable(bar, V(0.25f, 0.01f, 0.05f), V(0.17f, -0.02f, -0.1f), V(0.07f, -0.12f, -0.02f), 0.0055f, Palette.Black);
        bar.Blade(V(-0.15f, -0.036f, -0.03f), V(0.15f, -0.036f, -0.03f), V(0.12f, -0.036f, 0.05f), V(-0.12f, -0.036f, 0.05f), 0.016f, Palette.DarkMetal);
        BikeParts.Key(shape, V(0f, -0.028f, 0.035f), paint[PaintPart.Primary]);
        shape.AddMirrors(0.225f, 0.045f, 0.05f, Palette.Tyre);

        // A chrome pot for the speedometer, with a small box for the lamps on its right.
        var dials = new Dials(bar, shape.DialFrame);
        Color face = new(26, 28, 36, 255), ink = new(240, 238, 226, 255);
        dials.Solid(V(0.066f, -0.004f, -0.018f), V(0.17f, 0.172f, 0.026f), Palette.Black);
        dials.Knob(Kmh.Middle, -0.07f, -0.012f, 0.06f, 0.104f, Chrome);
        dials.Face(Kmh, face, Chrome, depth: 0.03f);
        dials.Marks(Kmh, 10f, 0.07f, 0.0016f, ink);
        dials.Marks(Kmh, 20f, 0.13f, 0.003f, ink);
        dials.Zone(Kmh, 220f, 260f, Palette.Red, 0.9f, 0.955f);
        dials.Numbers(Kmh, 40f, 0.0034f, ink, reach: 0.64f);
        dials.Text("KM/H", V(Kmh.Middle.X, -0.034f, 0.0015f), 0.0018f, new(150, 156, 170, 255));
        dials.Hub(Kmh, 0.012f, Palette.Black);
        // The distance in grey digits, like on a cheap watch.
        dials.Lit(new(Kmh.Middle.X, -0.064f, 0.001f), V(0.066f, 0.024f, 0.002f), new(150, 168, 140, 255));
        dials.Face(Fuel, face, Palette.DarkMetal, rim: 0.004f, depth: 0.01f);
        dials.Marks(Fuel, 0.5f, 0.24f, 0.0025f, ink);
        dials.Zone(Fuel, 0f, 0.16f, Palette.Red, 0.74f, 0.94f);
        dials.Text("E", Fuel.At(1.45f, 0.62f, 0.0015f), 0.0022f, ink);
        dials.Text("F", Fuel.At(-1.45f, 0.62f, 0.0015f), 0.0022f, ink);
        dials.Hub(Fuel, 0.006f, Palette.Black);
        foreach (var (x, y, dark) in new (float, float, Color)[]
            { (0.092f, 0.062f, new(24, 36, 60, 255)), (0.126f, 0.062f, new(24, 54, 32, 255)), (0.092f, 0.036f, new(66, 42, 20, 255)), (0.126f, 0.036f, new(66, 22, 24, 255)) })
            dials.Lit(V(x, y, -0.002f), V(0.027f, 0.019f, 0.006f), dark);
    }

    static void Show(Instruments show, BikeState now)
    {
        RideDetails live = show.Live;
        show.Point(Kmh, now.Speed <= 0f ? 0f : live.Speed * 3.6f, Palette.Red, 0.0075f, to: 0.86f);
        show.Point(Fuel, live.Fuel, Palette.Orange, 0.004f);
        show.Decimal((int)(live.Distance / 100.0) % 10000, new(Kmh.Middle.X + 0.02f, -0.064f, 0.0025f), 0.0032f, 0.0125f, new(24, 34, 26, 255));
        // Neutral or standing still, both indicators in one, and the one that nobody wants to see.
        bool test = live.Awake < 1f;
        Lamp(0.126f, 0.062f, test || now.Speed < 0.5f, new(90, 240, 110, 255));
        Lamp(0.092f, 0.036f, test || live.BlinkOn, Palette.Orange);
        Lamp(0.126f, 0.036f, test || live.Fuel < 0.1f, Palette.Red);

        void Lamp(float x, float y, bool on, Color color)
        {
            if (on) show.Lamp(new(x, y, 0.002f), new(0.022f, 0.014f, 0.004f), color);
        }
    }
}
