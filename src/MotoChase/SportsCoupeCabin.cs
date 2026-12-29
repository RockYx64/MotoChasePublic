using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Where the driver sits.</summary>
sealed partial class SportsCoupe
{
    static readonly Color Dash = new(48, 49, 58, 255), DashLow = new(36, 37, 45, 255), Lining = new(102, 103, 115, 255);
    static readonly Color Red = new(226, 34, 40, 255), Screen = new(12, 14, 22, 255), Ink = new(214, 232, 240, 255);
    /// <summary>Carbon shines a little in every other square.</summary>
    static readonly Color Weave = new(58, 59, 69, 255);

    /// <summary>The doors from inside: along the car and up. They look towards the middle.</summary>
    static readonly Surface Door = new((z, y) => V(SideX(z, y) - DoorWidth, y, z), V(4f, 0.6f, 0.3f));

    Color Leather { get; } = paint[PaintPart.Seats];
    /// <summary>The middle of the seats, a bit lighter than the rest.</summary>
    Color Suede { get; } = paint.Shade(PaintPart.Seats, new(126, 80, 150, 255));

    void Cabin(BikeShape shape)
    {
        MeshBuilder b = shape.Body;
        Floor(b);
        foreach (int side in Util.Sides) DoorPanel(b, side);
        Dashboard(b);
        Matrix4x4 dial = shape.DialFrame * Matrix4x4.CreateTranslation(shape.SteeringPivot);
        Displays(b, dial);
        MiddleConsole(b);
        foreach (int side in Util.Sides) Seat(b, V(side * 0.36f, 0.32f, 0.2f));
        RearSeats(b);
        Above(b, shape.SteeringPivot + shape.InnerMirror!.Value);
        SteeringWheel(shape.Handlebar);
    }

    void Floor(MeshBuilder b)
    {
        const float low = Sill + 0.012f, back = 1.42f;
        b.Quad(V(-0.8f, low, back), V(0.8f, low, back), V(0.8f, low, -0.94f), V(-0.8f, low, -0.94f), DashLow);
        // The wall behind the engine, and the one behind the rear seats.
        b.Quad(V(-0.8f, low, -0.9f), V(0.8f, low, -0.9f), V(0.8f, 0.9f, -0.93f), V(-0.8f, 0.9f, -0.93f), DashLow);
        b.Quad(V(0.8f, low, back), V(-0.8f, low, back), V(-0.8f, 0.92f, back), V(0.8f, 0.92f, back), DashLow);
        foreach (int side in Util.Sides)
        {
            // Mats with a border, and a pair of pedals for the only two things it can do.
            b.Box(V(side * 0.4f, low + 0.005f, -0.5f), V(0.44f, 0.01f, 0.66f), Dash);
            foreach (int edge in Util.Sides)
            {
                b.Box(V(side * 0.4f + edge * 0.21f, low + 0.011f, -0.5f), V(0.008f, 0.004f, 0.64f), Thread);
                b.Box(V(side * 0.4f, low + 0.011f, -0.5f + edge * 0.316f), V(0.428f, 0.004f, 0.008f), Thread);
            }
        }
        foreach (var (x, w, h) in new[] { (DriverX + 0.13f, 0.06f, 0.17f), (DriverX, 0.1f, 0.09f), (DriverX - 0.2f, 0.07f, 0.16f) })
        {
            b.Transform = Matrix4x4.CreateRotationX(-0.5f) * Matrix4x4.CreateTranslation(x, 0.36f, -0.8f);
            b.Box(Vector3.Zero, V(w, h, 0.012f), Steel);
            for (int i = 0; i < 3; i++) b.Box(V(0, h * (i - 1) * 0.3f, 0.008f), V(w * 0.8f, 0.012f, 0.006f), Dark);
            b.Cylinder(V(0, 0, -0.01f), V(0, 0.12f, -0.12f), 0.01f, 0.01f, 5, Palette.DarkMetal);
        }
        b.Transform = Matrix4x4.Identity;
    }

    void DoorPanel(MeshBuilder b, int side)
    {
        Vector3 M(float x, float y, float z) => V(side * x, y, z);
        float[] along = [.. Steps(Cowl, 0.9f, 7), 1.1f, 1.3f, 1.5f, Boot];
        Door.Skin(b, side, along, _ => 0.21f, _ => 0.56f, [0.42f], [], DashLow);
        // A bit higher than the metal it ends at, which bends in other places. Otherwise the road shines through between them.
        Door.Skin(b, side, along, _ => 0.56f, z => Belt(z) + 0.004f, [0.735f], [], Dash);
        // Carbon, a seam above it and a speaker below. The light in the gap is in Ambience.
        for (int i = 0; i < 32; i++)
            foreach (int row in Util.Sides)
            {
                float z = -0.62f + 0.035f * i, y = 0.735f + 0.02f * i / 32f + 0.0125f * row;
                Door.Seam(b, side, 0.025f, 0.006f, i % 2 == (row + 1) / 2 ? Aero : paint.Shade(PaintPart.Secondary, Weave), P(z + 0.012f, y), P(z + 0.023f, y));
            }
        Door.Seam(b, side, 0.005f, 0.004f, Thread, P(-0.7f, 0.845f), P(0.9f, 0.875f));
        Door.Seam(b, side, 0.005f, 0.004f, Thread, P(-0.7f, 0.45f), P(0.42f, 0.45f));
        Vector3 speaker = Door.On(-0.5f, 0.34f), inwards = Vector3.Normalize(Door.On(-0.5f, 0.34f, 0.1f) - speaker);
        foreach (var (radius, lift, color) in new[] { (0.092f, 0.008f, Steel), (0.084f, 0.011f, Dark), (0.03f, 0.018f, Steel) })
            b.Cylinder(MeshBuilder.Mirror(speaker, side), MeshBuilder.Mirror(speaker + inwards * (lift + 0.024f), side), radius, radius * 0.96f, 16, color);
        // The arm rest with a handle to pull, and two switches for the windows.
        float x = SideX(0f, 0.6f) - DoorWidth - 0.035f;
        b.Frustum(M(x, 0.575f, -0.02f), new(0.09f, 0.62f), new(0.075f, 0.58f), 0.05f, Leather);
        foreach (int edge in Util.Sides) b.Cylinder(M(x + edge * 0.034f, 0.626f, -0.3f), M(x + edge * 0.034f, 0.626f, 0.26f), 0.0025f, 0.0025f, 4, Thread);
        b.Cylinder(M(x - 0.01f, 0.62f, -0.31f), M(x + 0.005f, 0.72f, -0.43f), 0.014f, 0.014f, 7, Aero);
        for (int i = 0; i < 2; i++) b.Box(M(x + 0.015f - 0.03f * i, 0.631f, -0.22f), V(0.02f, 0.012f, 0.045f), Steel);
        b.Box(M(SideX(-0.3f, 0.8f) - DoorWidth - 0.008f, 0.8f, -0.36f), V(0.014f, 0.022f, 0.11f), Steel);
    }

    /// <summary>Three layers: a soft top, carbon with vents in it, and a box for gloves.</summary>
    void Dashboard(MeshBuilder b)
    {
        const float wide = 0.745f;
        b.Plate([P(-0.96f, 0.925f), P(-0.8f, 0.938f), P(-0.68f, 0.922f), P(-0.655f, 0.9f), P(-0.665f, 0.872f), P(-0.96f, 0.86f)], -wide, wide, Dash);
        b.Plate([P(-0.96f, 0.872f), P(-0.69f, 0.872f), P(-0.66f, 0.79f), P(-0.96f, 0.79f)], -wide, wide, Aero);
        b.Plate([P(-0.96f, 0.79f), P(-0.655f, 0.79f), P(-0.645f, 0.765f), P(-0.68f, 0.62f), P(-0.8f, 0.55f), P(-0.96f, 0.55f)], -wide, wide, DashLow);
        b.Cylinder(V(-wide, 0.911f, -0.664f), V(wide, 0.911f, -0.664f), 0.0025f, 0.0025f, 4, Thread);
        b.Cylinder(V(0.26f, 0.755f, -0.647f), V(0.7f, 0.755f, -0.647f), 0.0025f, 0.0025f, 4, Thread);
        Color weave = paint.Shade(PaintPart.Secondary, Weave);
        for (int i = 0; i < 48; i++)
            for (int row = 0; row < 2; row++)
            {
                if ((i + row) % 2 == 0) continue;
                float x = -wide + 0.031f * i, t0 = 0.04f + 0.46f * row, t1 = t0 + 0.46f;
                b.Quad(OnCarbon(x, t0), OnCarbon(x + 0.031f, t0), OnCarbon(x + 0.031f, t1), OnCarbon(x, t1), weave);
            }
        // Vents like gills: far left, in the middle and far right.
        foreach (var (x, count, lean) in new[] { (-0.715f, 3, 0.02f), (0.02f, 4, 0.02f), (0.15f, 4, 0.02f), (0.625f, 4, 0.02f) })
        {
            Vector3 frame = V(0, 0, 0.003f);
            float w = 0.028f * count + 0.012f;
            b.Quad(OnCarbon(x - 0.012f, 0.1f) + frame, OnCarbon(x + w - 0.012f, 0.1f) + frame, OnCarbon(x + w + lean - 0.006f, 0.92f) + frame, OnCarbon(x + lean - 0.006f, 0.92f) + frame, Dark);
            for (int i = 0; i < count; i++)
                b.Blade(OnCarbon(x + 0.028f * i, 0.14f) + 2 * frame, OnCarbon(x + 0.028f * i + 0.013f, 0.14f) + 5 * frame, OnCarbon(x + 0.028f * i + 0.013f + lean, 0.88f) + 5 * frame,
                    OnCarbon(x + 0.028f * i + lean, 0.88f) + 2 * frame, 0.003f, Palette.DarkMetal);
        }
        b.Transform = Matrix4x4.CreateRotationX(-0.35f) * Matrix4x4.CreateTranslation(OnCarbon(0.45f, 0.5f) + V(0, 0, 0.003f));
        VehicleModels.PixelText(b, "INCOMPETITION", Vector3.Zero, 0.0052f, Steel, 0.003f);
        b.Transform = Matrix4x4.Identity;
        // The glove box and its handle.
        b.Box(V(0.48f, 0.7f, -0.655f), V(0.42f, 0.006f, 0.02f), Dark);
        b.Box(V(0.48f, 0.675f, -0.66f), V(0.09f, 0.014f, 0.02f), Steel);

        static Vector3 OnCarbon(float x, float t) => V(x, Util.Lerp(0.79f, 0.872f, t), Util.Lerp(-0.659f, -0.689f, t));
    }

    /// <summary>How the second screen is turned towards the driver, seen from the instruments.</summary>
    static readonly Matrix4x4 SecondScreen = Matrix4x4.CreateTranslation(0.16f, 0, 0) * Matrix4x4.CreateRotationY(-0.3f) * Matrix4x4.CreateTranslation(0.196f, 0.03f, -0.002f);

    /// <summary>Two screens behind one piece of glass that bends towards the driver.</summary>
    void Displays(MeshBuilder b, Matrix4x4 dial)
    {
        // The frame goes up in the middle of the car.
        b.Transform = dial;
        Slab([P(-0.2f, -0.055f), P(-0.185f, -0.068f), P(0.196f, -0.068f), P(0.196f, 0.098f), P(0.16f, 0.072f), P(-0.19f, 0.072f), P(-0.2f, 0.06f)], 0.018f, Trim);
        b.Transform = SecondScreen * dial;
        Slab([P(-0.16f, -0.098f), P(0.145f, -0.098f), P(0.158f, -0.085f), P(0.158f, 0.078f), P(0.145f, 0.09f), P(-0.13f, 0.09f), P(-0.16f, 0.068f)], 0.018f, Trim);
        b.Glow = true;
        Slab([P(-0.152f, -0.09f), P(0.142f, -0.09f), P(0.15f, -0.082f), P(0.15f, 0.075f), P(0.142f, 0.082f), P(-0.128f, 0.082f), P(-0.152f, 0.064f)], -0.002f, new(24, 20, 36, 255));
        // Everybody knows somebody who needs this.
        VehicleModels.PixelText(b, "BLINKERS", V(0, 0.05f, 0.003f), 0.0072f, Palette.White, 0.002f);
        VehicleModels.PixelText(b, "TRIAL ENDED", V(0, 0.012f, 0.003f), 0.0052f, new(255, 196, 70, 255), 0.002f);
        b.Box(V(0, -0.037f, 0.003f), V(0.17f, 0.042f, 0.002f), Berry);
        VehicleModels.PixelText(b, "BUY NOW!", V(0, -0.037f, 0.005f), 0.0046f, Palette.White, 0.002f);
        foreach (int side in Util.Sides)
        {
            // Two arrows, both of them grey.
            Vector3 tip = V(side * 0.136f, -0.037f, 0.004f), top = V(side * 0.108f, -0.015f, 0.004f), low = V(side * 0.108f, -0.059f, 0.004f);
            b.QuadOut(tip, top, low, low, V(0, 0, -1f), new(74, 78, 92, 255));
        }
        for (int i = 0; i < 5; i++) b.Box(V(-0.05f + 0.025f * i, -0.077f, 0.003f), V(0.012f, 0.004f, 0.002f), i == 2 ? Palette.White : new(74, 78, 92, 255));

        b.Transform = dial;
        Slab([P(-0.192f, -0.05f), P(-0.182f, -0.06f), P(0.19f, -0.06f), P(0.19f, 0.084f), P(0.158f, 0.064f), P(-0.186f, 0.064f), P(-0.192f, 0.056f)], -0.002f, Screen);
        // What does not change: a dark place for every part of the rev counter, and names for the numbers.
        for (int i = 0; i < RevParts; i++) Rev(b, i, 0.001f, i < RevRed ? new(38, 44, 60, 255) : new(74, 22, 30, 255));
        VehicleModels.PixelText(b, "KM", V(0.049f, -0.007f, 0.003f), 0.0029f, Ink, 0.002f);
        VehicleModels.PixelText(b, "H", V(0.049f, -0.028f, 0.003f), 0.0029f, Ink, 0.002f);
        b.Box(V(0.049f, -0.0175f, 0.003f), V(0.016f, 0.0018f, 0.002f), Ink);
        VehicleModels.PixelText(b, "TRIP", V(-0.128f, 0.023f, 0.003f), 0.0026f, new(130, 146, 164, 255), 0.002f);
        VehicleModels.PixelText(b, "KM", V(-0.128f, -0.0125f, 0.003f), 0.0026f, new(130, 146, 164, 255), 0.002f);
        foreach (var (y, color) in new[] { (GasY, new Color(24, 60, 56, 255)), (BrakeY, new Color(66, 22, 28, 255)) }) b.Box(V(-0.128f, y, 0.0025f), V(PedalBar, 0.005f, 0.002f), color);
        // The gear has a frame of its own.
        foreach (int side in Util.Sides)
        {
            b.Box(V(0.111f + side * 0.028f, -0.012f, 0.003f), V(0.002f, 0.062f, 0.002f), Mint);
            b.Box(V(0.111f, -0.012f + side * 0.031f, 0.003f), V(0.058f, 0.002f, 0.002f), Mint);
        }
        b.Glow = false;
        b.Transform = Matrix4x4.Identity;

        // A flat shape with its front at z = 0, or a little in front of that.
        void Slab(Vector2[] outline, float deep, Color color)
        {
            float front = deep > 0f ? 0f : -deep;
            Vector3 middle = V(0, 0, front - 0.01f);
            b.Polygon([.. outline.Select(p => V(p.X, p.Y, front))], middle, color);
            if (deep <= 0f) return;
            b.Polygon([.. outline.Select(p => V(p.X, p.Y, -deep))], middle, color);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Length];
                b.QuadOut(V(p.X, p.Y, 0), V(q.X, q.Y, 0), V(q.X, q.Y, -deep), V(p.X, p.Y, -deep), middle, color);
            }
        }
    }

    const int RevParts = 26, RevRed = 22;
    const float GasY = -0.026f, BrakeY = -0.036f, PedalBar = 0.066f;

    /// <summary>One part of the rev counter. They start small on the left, go up in a curve and get bigger towards the red ones.</summary>
    static void Rev(MeshBuilder b, int part, float lift, Color color)
    {
        (Vector2 low0, Vector2 high0) = Edge(part + 0.12f);
        (Vector2 low1, Vector2 high1) = Edge(part + 0.88f);
        b.Quad(At(low0), At(low1), At(high1), At(high0), color);

        Vector3 At(Vector2 p) => V(p.X, p.Y, lift + 0.002f);

        static (Vector2 Low, Vector2 High) Edge(float at)
        {
            float t = at / RevParts, x = Util.Lerp(-0.176f, 0.168f, t), top = Line(t, P(0f, 0.004f), P(0.12f, 0.038f), P(0.3f, 0.053f), P(0.8f, 0.058f), P(1f, 0.066f));
            float high = Util.Lerp(0.009f, 0.034f, t * t);
            return (P(x, top - high), P(x + 0.35f * high, top));
        }
    }

    /// <summary>All parts of the rev counter up to a number. All of them turn red when it is time for the next gear.</summary>
    static void Revs(MeshBuilder b, int lit)
    {
        bool shift = lit > RevParts;
        for (int i = 0; i < Math.Min(lit, RevParts); i++)
        {
            float t = (float)i / RevRed;
            Color color = shift || i >= RevRed ? new(255, 48, 56, 255) : t < 0.55f ? Util.Mix(new(110, 240, 214, 255), Palette.White, t / 0.55f) : Util.Mix(Palette.White, new(255, 170, 40, 255), (t - 0.55f) / 0.45f);
            Rev(b, i, 0.002f, color);
        }
        if (!shift) return;
        // The shift light: arrows on both sides of the speed.
        foreach (int side in Util.Sides)
            for (int i = 0; i < 2; i++)
            {
                float x = side < 0 ? -0.0665f - 0.0105f * i : 0.0625f + 0.0105f * i;
                b.QuadOut(V(x, 0.012f, 0.004f), V(x + side * 0.01f, -0.011f, 0.004f), V(x, -0.034f, 0.004f), V(x + side * 0.004f, -0.011f, 0.004f), V(0, 0, -1f), new(255, 48, 56, 255));
            }
    }

    /// <summary>What moves on the screen behind the steering wheel.</summary>
    static void Instruments(Instruments pen, BikeState state)
    {
        pen.Shape(state.Rpm > 0.93f ? RevParts + 1 : Math.Clamp((int)(state.Rpm * RevParts + 0.5f), 1, RevParts), Revs);
        pen.Number(Hud.Kmh(state.Speed), V(0.0205f, -0.009f, 0.004f), 0.0098f, 0.034f, Palette.White);
        pen.Number(state.Gear + 1, V(0.111f, -0.012f, 0.004f), 0.0096f, 0.034f, Palette.Yellow);
        // The way in kilometres, with one place behind the point.
        int way = (int)(pen.Live.Distance / 100.0) % 100_000;
        const float last = -0.1f, step = 0.0128f;
        pen.Number(way % 10, V(last, 0.0055f, 0.004f), 0.0036f, step, Ink);
        pen.Lamp(V(last - 0.0088f, -0.0017f, 0.004f), V(0.003f, 0.003f, 0.002f), Ink);
        pen.Number(way / 10, V(last - 0.0175f, 0.0055f, 0.004f), 0.0036f, step, Ink);
        pen.Bar(V(-0.128f - PedalBar / 2, GasY, 0.004f), V(PedalBar, 0.005f, 0.002f), state.Throttle, Mint);
        pen.Bar(V(-0.128f - PedalBar / 2, BrakeY, 0.004f), V(PedalBar, 0.005f, 0.002f), state.Brake, Red);
    }

    /// <summary>Between the seats: a red button, a short lever, a wheel to turn and room for two cups.</summary>
    void MiddleConsole(MeshBuilder b)
    {
        const float half = 0.105f;
        b.Plate([P(-0.8f, 0.21f), P(-0.8f, 0.7f), P(-0.665f, 0.67f), P(-0.5f, 0.52f), P(0.06f, 0.47f), P(0.06f, 0.21f)], -half, half, DashLow);
        b.Plate([P(0.06f, 0.21f), P(0.06f, 0.52f), P(0.1f, 0.54f), P(0.5f, 0.54f), P(0.54f, 0.5f), P(0.54f, 0.21f)], -half, half, Leather);
        foreach (int side in Util.Sides) b.Cylinder(V(side * 0.08f, 0.541f, 0.1f), V(side * 0.08f, 0.541f, 0.5f), 0.0025f, 0.0025f, 4, Thread);
        // The carbon plate on top, tilted like the console below it.
        const float tilt = 0.089f;
        b.Transform = Matrix4x4.CreateRotationX(tilt) * Matrix4x4.CreateTranslation(0, 0.497f, -0.22f);
        b.Box(V(0, 0, 0), V(0.19f, 0.012f, 0.54f), Aero);
        foreach (int side in Util.Sides) b.Box(V(side * 0.096f, 0.002f, 0), V(0.004f, 0.014f, 0.54f), Steel);
        // START is where everybody can reach it, also the passenger.
        b.Cylinder(V(0, 0, -0.21f), V(0, 0.012f, -0.21f), 0.034f, 0.032f, 18, Steel);
        b.Cylinder(V(0, 0.005f, -0.21f), V(0, 0.018f, -0.21f), 0.027f, 0.025f, 18, Red);
        b.Box(V(0, 0.018f, -0.21f), V(0.004f, 0.003f, 0.02f), Palette.White);
        // The lever for the gears, on a boot of leather.
        b.Frustum(V(-0.035f, 0.004f, -0.1f), new(0.07f, 0.11f), new(0.03f, 0.03f), 0.045f, Leather);
        b.Cylinder(V(-0.035f, 0.04f, -0.1f), V(-0.035f, 0.075f, -0.095f), 0.009f, 0.009f, 8, Steel);
        b.Frustum(V(-0.035f, 0.072f, -0.092f), new(0.034f, 0.05f), new(0.046f, 0.075f), 0.036f, Aero, Trim, new(0, 0.008f));
        b.Box(V(-0.035f, 0.109f, -0.09f), V(0.008f, 0.004f, 0.05f), Red);
        // A wheel to turn, for a menu that nobody has ever found the end of.
        b.Cylinder(V(0.05f, 0.004f, -0.1f), V(0.05f, 0.022f, -0.1f), 0.03f, 0.028f, 16, Steel);
        b.Cylinder(V(0.05f, 0.02f, -0.1f), V(0.05f, 0.025f, -0.1f), 0.022f, 0.022f, 16, Dark);
        for (int i = 0; i < 3; i++) b.Box(V(0.05f, 0.012f, -0.035f + 0.02f * i), V(0.05f, 0.012f, 0.013f), Trim);
        // Two holders and one cup.
        foreach (float z in (float[])[0.08f, 0.185f])
        {
            b.Cylinder(V(0, 0.004f, z), V(0, 0.011f, z), 0.047f, 0.047f, 18, Steel);
            b.Cylinder(V(0, 0.008f, z), V(0, 0.0125f, z), 0.04f, 0.04f, 18, Dark);
        }
        b.Cylinder(V(0, 0.01f, 0.08f), V(0, 0.105f, 0.08f), 0.03f, 0.038f, 14, Palette.White);
        b.Cylinder(V(0, 0.04f, 0.08f), V(0, 0.08f, 0.08f), 0.0335f, 0.0368f, 14, Bronze);
        b.Cylinder(V(0, 0.105f, 0.08f), V(0, 0.117f, 0.08f), 0.041f, 0.036f, 14, Dark);
        b.Transform = Matrix4x4.Identity;
    }

    /// <summary>The padding of a front seat from the front, measured from where back and cushion meet.</summary>
    static readonly Surface SeatFront = new((x, y) => V(x, y, SeatZ(x, y)), V(0, 0.4f, 0.4f));
    /// <summary>The shell behind it.</summary>
    static readonly Surface SeatShell = new((x, y) => V(x, y, 0.07f - 0.9f * x * x), V(0, 0.4f, -0.4f));
    static readonly Surface SeatCushion = new((x, z) => V(x, 0.05f * Util.SmoothStep((x - 0.12f) / 0.07f) - 0.05f * Util.SmoothStep((-0.18f - z) / 0.09f), z), V(0, -0.5f, 0));

    /// <summary>Big sides hold the driver in bends, up to the shoulders. The head has a pillow of its own.</summary>
    static float SeatZ(float x, float y)
    {
        float sides = Line(x, P(0f, 0f), P(0.11f, -0.006f), P(0.17f, -0.07f), P(0.2f, -0.095f), P(0.24f, -0.07f));
        return sides * Util.SmoothStep((0.56f - y) / 0.16f) - 0.028f * Util.SmoothStep((y - 0.58f) / 0.05f);
    }

    static float HeadTop(float x) => 0.79f - 0.055f * Math.Clamp((x - 0.1f) / 0.03f, 0f, 1f);
    static float ShoulderTop(float x) => Line(x, P(0.13f, 0.56f), P(0.17f, 0.53f), P(0.21f, 0.47f), P(0.24f, 0.36f));
    static float SeatFoot(float x) => Line(x, P(0.17f, 0f), P(0.24f, 0.1f));

    /// <summary>A bucket seat: a carbon shell with holes in it, thick sides and seams like a row of teeth.</summary>
    void Seat(MeshBuilder b, Vector3 place)
    {
        float[] middle = [0f, 0.03f, 0.07f, 0.1f, 0.13f], sides = [0.13f, 0.15f, 0.17f, 0.19f, 0.21f, 0.24f], folds = [0.12f, 0.24f, 0.36f, 0.42f, 0.48f, 0.54f, 0.59f, 0.63f];
        Opening hole = new(0.03f, 0.1f, x => 0.515f + 0.25f * (x - 0.03f), x => 0.572f);
        b.Transform = Matrix4x4.CreateRotationX(0.2f) * Matrix4x4.CreateTranslation(place + V(0, 0.01f, 0.27f));
        foreach (int side in Util.Sides)
        {
            Vector3 M(Vector3 p) => MeshBuilder.Mirror(p, side);
            SeatFront.Skin(b, side, middle, _ => 0f, HeadTop, folds, [hole], Suede);
            SeatFront.Skin(b, side, sides, SeatFoot, ShoulderTop, folds, [], Leather);
            SeatShell.Skin(b, side, middle, _ => 0f, HeadTop, folds, [hole], Aero);
            SeatShell.Skin(b, side, sides, SeatFoot, ShoulderTop, folds, [], Aero);
            // Around the edge, and through the hole.
            List<Vector2> edge = [.. middle.Select(x => P(x, HeadTop(x))), .. sides.Select(x => P(x, ShoulderTop(x))), .. sides.Reverse().Select(x => P(x, SeatFoot(x)))];
            for (int i = 0; i + 1 < edge.Count; i++) Wall(edge[i], edge[i + 1], V(0.08f, 0.35f, 0));
            Vector2[] around = [P(hole.From, hole.Low(hole.From)), P(hole.To, hole.Low(hole.To)), P(hole.To, hole.High(hole.To)), P(hole.From, hole.High(hole.From))];
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = around[i], q = around[(i + 1) % 4];
                Vector3 centre = V(0.065f, 0.55f, 0), at = V((p.X + q.X) / 2, (p.Y + q.Y) / 2, 0);
                Wall(p, q, 2 * at - centre);
            }
            void Wall(Vector2 p, Vector2 q, Vector3 inside)
            {
                Vector3 a = SeatFront.On(p.X, p.Y), c = SeatFront.On(q.X, q.Y), d = SeatShell.On(q.X, q.Y), e = SeatShell.On(p.X, p.Y);
                b.QuadOut(M(a), M(c), M(d), M(e), M(inside with { Z = (a.Z + e.Z) / 2 }), Aero);
            }

            // Seams: along the sides, and a zigzag across the back that looks familiar.
            SeatFront.Seam(b, side, 0.007f, 0.006f, Thread, P(0.122f, 0.03f), P(0.122f, 0.49f));
            for (int row = 0; row < 4; row++)
                SeatFront.Seam(b, side, 0.005f, 0.005f, Thread, P(0f, 0.1f + 0.1f * row), P(0.04f, 0.06f + 0.1f * row), P(0.08f, 0.1f + 0.1f * row), P(0.118f, 0.06f + 0.1f * row));
            SeatFront.Seam(b, side, 0.005f, 0.006f, Thread, P(0f, 0.7f), P(0.022f, 0.67f), P(0.044f, 0.708f), P(0.066f, 0.688f), P(0.08f, 0.72f));

            // The cushion with its own shell, and the rails below.
            b.Transform = Matrix4x4.CreateTranslation(place);
            float[] across = [0f, 0.06f, 0.12f, 0.15f, 0.19f, 0.225f];
            SeatCushion.Skin(b, side, across, _ => -0.27f, _ => 0.27f, [-0.24f, -0.21f, -0.18f, 0f], [], Leather);
            for (int row = 0; row < 3; row++) SeatCushion.Seam(b, side, 0.005f, 0.005f, Thread, P(0f, -0.1f + 0.1f * row), P(0.04f, -0.14f + 0.1f * row), P(0.08f, -0.1f + 0.1f * row), P(0.115f, -0.14f + 0.1f * row));
            SeatCushion.Seam(b, side, 0.007f, 0.006f, Thread, P(0.12f, -0.26f), P(0.12f, 0.24f));
            for (int i = 0; i + 1 < across.Length; i++)
            {
                Vector3 a = SeatCushion.On(across[i], -0.27f), c = SeatCushion.On(across[i + 1], -0.27f);
                b.QuadOut(M(a), M(c), M(c with { Y = -0.085f, Z = -0.24f }), M(a with { Y = -0.085f, Z = -0.24f }), Vector3.Zero, Leather);
            }
            Vector3 front = SeatCushion.On(0.225f, -0.27f), high = SeatCushion.On(0.225f, -0.17f), rear = SeatCushion.On(0.225f, 0.27f);
            b.Polygon([M(front), M(high), M(rear), M(rear + V(0.012f, 0.09f, 0.03f)), M(V(0.215f, -0.085f, 0.33f)), M(V(0.215f, -0.085f, -0.24f))], V(0, 0, 0), Aero);
            b.Box(M(V(0.17f, -0.096f, 0.03f)), V(0.03f, 0.025f, 0.5f), Steel);
            b.Transform = Matrix4x4.CreateRotationX(0.2f) * Matrix4x4.CreateTranslation(place + V(0, 0.01f, 0.27f));
        }
        // Steel rings for a belt that did not fit into the budget.
        foreach (int side in Util.Sides) b.Cylinder(V(side * 0.185f, 0.44f, SeatZ(0.185f, 0.44f) + 0.01f), V(side * 0.185f, 0.44f, SeatZ(0.185f, 0.44f) - 0.012f), 0.016f, 0.014f, 10, Steel);
        b.Transform = Matrix4x4.Identity;
        // The belt that did, from the pillar to the buckle next to the console.
        int outer = MathF.Sign(place.X);
        b.Blade(V(outer * 0.72f, 0.98f, 0.5f), V(outer * 0.72f, 0.94f, 0.5f), V(outer * 0.74f, 0.33f, 0.53f), V(outer * 0.745f, 0.33f, 0.57f), 0.006f, Thread);
        b.Box(V(outer * 0.12f, 0.42f, 0.4f), V(0.018f, 0.1f, 0.035f), Red);
    }

    /// <summary>Two seats for people with short legs, and a shelf for what matters in life.</summary>
    void RearSeats(MeshBuilder b)
    {
        foreach (int side in Util.Sides)
        {
            float x = side * 0.29f;
            b.Frustum(V(x, 0.22f, 0.98f), new(0.48f, 0.46f), new(0.44f, 0.42f), 0.17f, Leather, Suede);
            b.Transform = Matrix4x4.CreateRotationX(0.3f) * Matrix4x4.CreateTranslation(x, 0.38f, 1.2f);
            b.Frustum(V(0, 0, 0.02f), new(0.48f, 0.12f), new(0.42f, 0.09f), 0.5f, Leather);
            b.Frustum(V(0, 0.03f, -0.045f), new(0.28f, 0.03f), new(0.24f, 0.03f), 0.42f, Suede);
            for (int row = 0; row < 3; row++)
                foreach (int half in Util.Sides) b.Cylinder(V(0, 0.16f + 0.1f * row, -0.062f), V(half * 0.1f, 0.12f + 0.1f * row, -0.062f), 0.003f, 0.003f, 4, Thread);
            b.Frustum(V(0, 0.5f, 0.02f), new(0.2f, 0.08f), new(0.16f, 0.06f), 0.09f, Leather);
            b.Transform = Matrix4x4.Identity;
        }
        // Its ends are behind the panels on the sides.
        b.Box(V(0, 0.905f, 1.58f), V(1.62f, 0.02f, 0.36f), DashLow);
        // From the shelf up to the lower edge of the rear window.
        foreach (int side in Util.Sides)
            for (int i = 0; i < 6; i++)
            {
                (Vector3 p, Vector3 q) = (Mirrored(Deck.On(i / 6f, 0f), side), Mirrored(Deck.On((i + 1) / 6f, 0f), side));
                b.QuadOut(p, q, q with { Y = 0.9f }, p with { Y = 0.9f }, V(0, 0.9f, 3f), Trim);
            }
        Cup(b, V(0.2f, 0.915f, 1.56f));
        PaperInDisguise(b, V(-0.24f, 0.915f, 1.56f));
    }

    /// <summary>For taking part.</summary>
    static void Cup(MeshBuilder b, Vector3 at)
    {
        Color gold = new(232, 184, 66, 255);
        b.Box(at + V(0, 0.012f, 0), V(0.075f, 0.024f, 0.06f), Dark);
        b.Cylinder(at + V(0, 0.024f, 0), at + V(0, 0.05f, 0), 0.022f, 0.008f, 10, gold);
        b.Cylinder(at + V(0, 0.048f, 0), at + V(0, 0.075f, 0), 0.012f, 0.04f, 12, gold);
        b.Cylinder(at + V(0, 0.075f, 0), at + V(0, 0.11f, 0), 0.04f, 0.044f, 12, gold);
        b.Cylinder(at + V(0, 0.108f, 0), at + V(0, 0.111f, 0), 0.037f, 0.037f, 12, new(150, 108, 30, 255));
        foreach (int side in Util.Sides)
        {
            b.Cylinder(at + V(side * 0.04f, 0.1f, 0), at + V(side * 0.064f, 0.092f, 0), 0.005f, 0.005f, 5, gold);
            b.Cylinder(at + V(side * 0.064f, 0.094f, 0), at + V(side * 0.036f, 0.066f, 0), 0.005f, 0.005f, 5, gold);
        }
        // Its place in the race.
        b.Transform = Matrix4x4.CreateTranslation(at + V(0, 0.092f, 0.043f));
        VehicleModels.PixelText(b, "99", Vector3.Zero, 0.0055f, Dark, 0.004f);
        b.Transform = Matrix4x4.Identity;
    }

    /// <summary>A roll of paper in a crocheted hat. It has been in every car like this for fifty years.</summary>
    static void PaperInDisguise(MeshBuilder b, Vector3 at)
    {
        Color wool = new(250, 226, 120, 255), stripe = new(120, 196, 236, 255);
        for (int i = 0; i < 4; i++) b.Cylinder(at + V(0, 0.02f * i, 0), at + V(0, 0.02f * (i + 1), 0), 0.054f, 0.054f, 14, i % 2 == 0 ? wool : stripe);
        b.Cylinder(at + V(0, 0.08f, 0), at + V(0, 0.1f, 0), 0.054f, 0.034f, 14, wool);
        b.Cylinder(at, at + V(0, 0.008f, 0), 0.068f, 0.066f, 14, stripe);
        b.Ellipsoid(at + V(0, 0.112f, 0), new(0.02f, 0.019f, 0.02f), 6, 9, Palette.White);
    }

    /// <summary>Everything that hangs from the roof: sun visors, the mirror, handles and a lamp.</summary>
    void Above(MeshBuilder b, Vector3 mirror)
    {
        foreach (int side in Util.Sides)
        {
            b.Transform = Matrix4x4.CreateRotationX(0.12f) * Matrix4x4.CreateTranslation(side * 0.35f, 1.302f, -0.17f);
            b.Box(Vector3.Zero, V(0.36f, 0.014f, 0.15f), Lining);
            b.Box(V(0, -0.0075f, 0.06f), V(0.3f, 0.003f, 0.004f), Thread);
            b.Transform = Matrix4x4.Identity;
            b.Cylinder(V(side * 0.5f, 1.27f, 0.05f), V(side * 0.5f, 1.27f, 0.22f), 0.009f, 0.009f, 6, Dash);
            foreach (float z in (float[])[0.05f, 0.22f]) b.Cylinder(V(side * 0.5f, 1.27f, z), V(side * 0.51f, 1.33f, z), 0.009f, 0.009f, 6, Dash);
        }
        b.Box(V(0, 1.345f, 0.0f), V(0.16f, 0.02f, 0.1f), Trim);
        foreach (int side in Util.Sides) b.Box(V(side * 0.04f, 1.334f, 0.0f), V(0.05f, 0.006f, 0.05f), Ink);

        const float w = BikeShape.InnerWidth, h = BikeShape.InnerHeight;
        b.Cylinder(mirror + V(0, 0.03f, -0.03f), mirror + V(0.02f, 0.085f, -0.02f), 0.012f, 0.012f, 6, Trim);
        b.Transform = Matrix4x4.CreateScale(w + 0.01f, h + 0.01f, 1f) * Matrix4x4.CreateTranslation(mirror);
        b.Cylinder(V(0, 0, -0.035f), V(0, 0, -0.004f), 0.94f, 1f, 28, Trim);
        b.Transform = Matrix4x4.CreateScale(w, h, 1f) * Matrix4x4.CreateTranslation(mirror);
        b.Cylinder(V(0, 0, -0.03f), V(0, 0, -0.002f), 1f, 1f, 28, new(176, 212, 232, 255));
        b.Transform = Matrix4x4.Identity;
    }

    /// <summary>Lies in the x-y plane with the driver at +Z. Flat at the bottom, thick where the hands are.</summary>
    void SteeringWheel(MeshBuilder b)
    {
        const float radius = 0.182f, flat = -0.142f;
        const int parts = 40;
        Color leather = DashLow, weave = paint.Shade(PaintPart.Secondary, Weave);
        for (int i = 0; i < parts; i++)
        {
            float angle = MathF.Tau * (i + 0.5f) / parts, side = MathF.Abs(MathF.Cos(angle));
            // Carbon at the top and at the bottom, leather in between. The mark shows where straight on is.
            bool mark = i is parts / 4 - 1 or parts / 4, carbon = side < 0.68f;
            (Vector3 p, Vector3 q) = (At(i), At(i + 1));
            b.Cylinder(p, q, Thick(i), Thick(i + 1), 9, mark ? Red : carbon ? i % 2 == 0 ? Aero : weave : leather, caps: false);
            // The seam on the inside of the leather.
            if (!carbon) b.Cylinder(p * 0.93f + V(0, 0, 0.015f), Vector3.Lerp(p, q, 0.6f) * 0.93f + V(0, 0, 0.015f), 0.0022f, 0.0022f, 4, Thread);
        }
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            // Rests for the thumbs, and wide spokes with buttons.
            b.Ellipsoid(M(0.166f, 0.062f, 0.008f), V(0.017f, 0.028f, 0.014f), 6, 9, leather);
            b.Blade(M(0.03f, 0.028f, -0.006f), M(0.17f, 0.03f, 0f), M(0.172f, -0.024f, 0f), M(0.03f, -0.04f, -0.006f), 0.014f, Trim);
            b.Blade(M(0.045f, 0.022f, 0.002f), M(0.13f, 0.022f, 0.006f), M(0.128f, -0.02f, 0.006f), M(0.045f, -0.03f, 0.002f), 0.006f, Aero);
            for (int i = 0; i < 4; i++) b.Box(M(0.076f + 0.022f * (i % 2), 0.008f - 0.018f * (i / 2), 0.0105f), V(0.016f, 0.011f, 0.004f), Steel);
            // Two red buttons. One is for more, the other one asks whether that is wise.
            b.Cylinder(M(0.07f, 0.036f, -0.004f), M(0.07f, 0.036f, 0.012f), 0.0135f, 0.012f, 12, Red);
            b.Transform = Matrix4x4.CreateTranslation(side * 0.07f, 0.036f, 0.0125f);
            VehicleModels.PixelText(b, side < 0 ? "?" : "!", Vector3.Zero, 0.0026f, Palette.White, 0.002f);
            b.Transform = Matrix4x4.Identity;
            // The lower spokes leave a hole between them.
            b.Blade(M(0.012f, -0.04f, -0.006f), M(0.034f, -0.04f, -0.006f), M(0.05f, flat, 0f), M(0.026f, flat, 0f), 0.012f, Steel);
            // Shift paddles, plus on the right and minus on the left. They end below the instruments.
            Vector3 near = V(0, 0, -0.036f);
            b.Blade(M(0.06f, 0.03f, 0) + near, M(0.152f, 0.05f, 0) + near, M(0.158f, -0.05f, 0) + near, M(0.06f, -0.03f, 0) + near, 0.006f, Red);
            b.Box(M(0.142f, 0.036f, -0.032f), V(0.014f, 0.003f, 0.003f), Palette.White);
            if (side > 0) b.Box(M(0.142f, 0.036f, -0.032f), V(0.003f, 0.014f, 0.003f), Palette.White);
        }
        // The middle, with a grin instead of a badge.
        b.Cylinder(V(0, -0.004f, -0.05f), V(0, -0.004f, 0.004f), 0.056f, 0.048f, 18, leather);
        b.Cylinder(V(0, -0.004f, 0f), V(0, -0.004f, 0.007f), 0.026f, 0.025f, 18, Trim);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.0135f + 0.009f * i;
            b.Triangle(V(x - 0.0045f, 0.001f + Bend(x - 0.0045f), 0.0085f), V(x, -0.0115f + Bend(x), 0.0085f), V(x + 0.0045f, 0.001f + Bend(x + 0.0045f), 0.0085f), Palette.White);
        }
        b.Cylinder(V(0, 0, -0.18f), V(0, 0, -0.05f), 0.045f, 0.045f, 10, Trim);

        static float Bend(float x) => 22f * x * x;

        static float Thick(int i)
        {
            float side = MathF.Abs(MathF.Cos(MathF.Tau * i / parts));
            return 0.0165f + 0.0035f * Util.SmoothStep((side - 0.6f) / 0.3f);
        }

        static Vector3 At(int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / parts);
            return V(cos * radius, MathF.Max(sin * radius, flat), 0);
        }
    }

    /// <summary>Thin lines of light in the doors and below the dashboard. They go on together with the headlights.</summary>
    static void Ambience(MeshBuilder b)
    {
        Color color = b.Glow ? Mint : new(60, 92, 92, 255);
        foreach (int side in Util.Sides) Door.Seam(b, side, 0.007f, 0.008f, color, P(-0.62f, 0.704f), P(0.5f, 0.724f));
        foreach (var (from, to) in new[] { (-0.74f, -0.6f), (0.02f, 0.74f) }) b.Box(V((from + to) / 2, 0.789f, -0.655f), V(to - from, 0.005f, 0.006f), color);
        foreach (int side in Util.Sides) b.Box(V(side * 0.107f, 0.4f, -0.2f), V(0.004f, 0.006f, 0.5f), color);
    }
}
