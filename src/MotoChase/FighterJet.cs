using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The jet from the shop: short, fat, purple unless the player paints it, and dead tired. It has bags
/// under its eyes, an air intake that never stops yawning, a neck pillow in the cockpit and suitcases under the wings where
/// others carry something else. It is not modelled on any real jet and carries no signs of any air force.
/// </summary>
sealed class FighterJet(VehiclePaint paint)
{
    static readonly Color Panel = new(54, 56, 66, 255), PanelLow = new(42, 43, 52, 255), Steel = new(150, 156, 168, 255), Soot = new(64, 62, 72, 255);
    static readonly Color Glass = new(16, 22, 30, 255), Line = new(58, 78, 92, 255), Soft = new(132, 156, 168, 255), Ink = new(226, 244, 240, 255);
    static readonly Color Green = new(92, 232, 136, 255), Amber = new(255, 176, 62, 255), DimLamp = new(44, 46, 54, 255);
    static readonly Color Gum = new(226, 112, 128, 255), Pupil = new(26, 24, 36, 255);

    public static readonly PaintJob[] Parts =
    [
        new(PaintPart.Primary, new(134, 98, 218, 255)), new(PaintPart.Secondary, new(226, 218, 246, 255), FollowsBody: true),
        new(PaintPart.Accent, new(255, 206, 64, 255)), new(PaintPart.Canopy, new(150, 206, 236, 255)),
        new(PaintPart.LeftCase, new(214, 92, 76, 255)), new(PaintPart.RightCase, new(64, 158, 150, 255)), new(PaintPart.Pillow, new(126, 206, 226, 255)),
    ];

    Color Paint { get; } = paint[PaintPart.Primary];
    Color Dark { get; } = paint.Shade(PaintPart.Primary, new(98, 68, 172, 255));
    Color Belly { get; } = paint[PaintPart.Secondary];
    Color Stripe { get; } = paint[PaintPart.Accent];
    Color Window { get; } = paint[PaintPart.Canopy] with { A = 70 };

    /// <summary>How high the middle of the jet is while it stands on its wheels. In the air it rolls around it.</summary>
    public const float Middle = 1.42f;
    /// <summary>The deck of the cockpit: whatever is below it cannot be seen.</summary>
    const float Deck = 1.98f;
    static readonly Vector3 Jetpipe = new(0, 1.42f, 4.3f);
    /// <summary>The middle of the suitcase under the right wing.</summary>
    public static readonly Vector3 Rack = new(1.72f, 0.87f, 1.75f);

    static readonly Vector3 Pivot = V(0, 1.87f, -1.64f);
    static readonly Matrix4x4 DialPlace = Matrix4x4.CreateScale(1.25f, 1.25f, 1f) * Matrix4x4.CreateRotationX(-0.32f) * Matrix4x4.CreateTranslation(0, 0.258f, -0.252f);
    /// <summary>The glass on top of the hood, seen from the instruments. Its numbers are in front of the nose, so they never hide anybody.</summary>
    static readonly Matrix4x4 GlassOnDials = Matrix4x4.CreateRotationX(-0.185f) * Matrix4x4.CreateTranslation(0, 2.262f, -2.062f)
        * (Matrix4x4.Invert(DialPlace * Matrix4x4.CreateTranslation(Pivot), out Matrix4x4 back) ? back : Matrix4x4.Identity);

    /// <summary>The middle of the radar and of the screen for the engine. The one in the middle is for flying.</summary>
    const float RadarX = -0.219f, EngineX = 0.219f;
    /// <summary>Where the jet itself is on the radar, and how big a metre is there: to the side and ahead.</summary>
    const float RadarY = -0.05f, RadarAside = 0.00036f, RadarAhead = 0.1f / RideDetails.RadarReach;

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>The body from the nose to the engine: where it is, how high its back and its belly are, and half its width.</summary>
    static readonly (float Z, float Top, float Bottom, float Wide)[] Frames =
    [
        (-4.4f, 1.55f, 1.31f, 0.12f), (-4.2f, 1.68f, 1.15f, 0.33f), (-3.55f, 1.86f, 0.96f, 0.58f), (-2.55f, 1.97f, 0.86f, 0.74f), (-1.3f, Deck, 0.82f, 0.82f),
        (-0.35f, 2.02f, 0.82f, 0.88f), (0.35f, 2.2f, 0.84f, 0.92f), (1.6f, 2.16f, 0.88f, 0.95f), (2.8f, 2.06f, 0.9f, 0.9f), (3.6f, 1.98f, 0.94f, 0.78f),
    ];

    public static BikeShape Create(VehiclePaint paint) => new FighterJet(paint).Build();

    BikeShape Build()
    {
        Vector3 lamp = BikeType.Of(BikeKind.JetLag).Lamp;
        var shape = new BikeShape
        {
            SteeringPivot = Pivot,
            // The stick tilts to the side it is pushed to.
            Turn = steer => Matrix4x4.CreateRotationZ(-steer * 2.2f),
            Grips = [new(V(-0.4f, 0.28f, 0f), 0.1f, V(-0.5f, 1.86f, -1.02f), Still: true), new(V(0f, 0.21f, 0.01f), -1.35f, V(0.4f, 1.86f, -1.02f))],
            DialFrame = DialPlace,
            DialOnBody = true,
            LightIndicator = V(-0.282f, -0.088f, 0.001f),
            MirrorCenter = V(0.31f, 0.88f, -0.24f),
            MirrorsOnFairing = true,
            Nozzle = Jetpipe - V(0, 0, 0.12f),
            HorizonPlace = V(0f, 0.004f, 0.001f),
            Display = Show,
            Lamps = (b, color) => b.Ellipsoid(lamp, new(0.13f, 0.13f, 0.07f), 6, 14, color),
        };
        MeshBuilder b = shape.Body;
        Fuselage(b);
        Face(b);
        Engine(b, shape.Flame);
        foreach (int side in Util.Sides)
        {
            Wing(b, side);
            Tail(b, side);
            Suitcase(b, shape.Cases[side < 0 ? 0 : 1], V(side * 1.72f, 1.2f, 1.75f), paint[side < 0 ? PaintPart.LeftCase : PaintPart.RightCase], side);
        }
        Canopy(b, shape.Glass);
        Cockpit(shape);
        Wheels(shape.Wheels, lamp);
        return shape;
    }

    static Vector3[] Section((float Z, float Top, float Bottom, float Wide) f)
    {
        float middle = Util.Lerp(f.Bottom, f.Top, 0.52f);
        return
        [
            V(0, f.Top, f.Z), V(f.Wide * 0.5f, f.Top - 0.02f, f.Z), V(f.Wide * 0.88f, Util.Lerp(middle, f.Top, 0.66f), f.Z), V(f.Wide, middle, f.Z),
            V(f.Wide * 0.84f, Util.Lerp(f.Bottom, middle, 0.36f), f.Z), V(f.Wide * 0.42f, f.Bottom, f.Z), V(0, f.Bottom, f.Z),
        ];
    }

    void Fuselage(MeshBuilder b)
    {
        b.Shell([.. Frames.Select(Section)], (i, j) => i == 0 ? Dark : j >= 4 ? Belly : i == 7 && j < 4 ? Stripe : Paint, Dark, Soot);
        // A yellow line along both sides, straight through to the wings.
        foreach (int side in Util.Sides)
        {
            Vector3 front = V(side * 0.72f, 1.52f, -2.62f), back = V(side * 0.93f, 1.6f, 0.36f);
            b.Blade(front, back, back + V(0, -0.13f, 0), front + V(0, -0.05f, 0), 0.05f, Stripe);
        }
        // Air brake and panel lines on the back.
        b.Box(V(0, 2.19f, 1.0f), V(0.62f, 0.05f, 0.95f), Dark);
        b.Box(V(0, 2.215f, 1.0f), V(0.5f, 0.03f, 0.83f), Paint);
    }

    /// <summary>Two eyes that can hardly stay open, and a yawn that swallows ten cubic metres of air per second.</summary>
    void Face(MeshBuilder b)
    {
        foreach (int side in Util.Sides)
        {
            Vector3 eye = V(side * 0.4f, 1.79f, -3.68f);
            b.Ellipsoid(eye, new(0.25f, 0.25f, 0.21f), 9, 14, Palette.White);
            b.Ellipsoid(eye + V(side * 0.02f, -0.06f, -0.155f), new(0.1f, 0.11f, 0.075f), 7, 12, Pupil);
            b.Ellipsoid(eye + V(side * 0.02f + 0.035f, -0.03f, -0.22f), new(0.03f, 0.03f, 0.02f), 5, 7, Palette.White);
            // The lid has already won half of the way, and the bags are packed.
            b.Transform = Matrix4x4.CreateRotationX(-0.22f) * Matrix4x4.CreateRotationZ(side * -0.16f) * Matrix4x4.CreateTranslation(eye);
            HalfBall(b, new(0.275f, 0.275f, 0.235f), Dark);
            b.Box(V(0, 0.005f, -0.205f), V(0.36f, 0.035f, 0.08f), Pupil);
            b.Transform = Matrix4x4.CreateRotationZ(side * 0.2f) * Matrix4x4.CreateTranslation(eye + V(side * 0.05f, -0.24f, -0.1f));
            b.Ellipsoid(Vector3.Zero, new(0.2f, 0.06f, 0.12f), 5, 12, paint.Shade(PaintPart.Primary, new(184, 164, 233, 255)));
            b.Transform = Matrix4x4.Identity;
        }

        // The intake hangs below the nose: lips around a dark throat, a tongue and two teeth.
        const float front = -2.95f, back = -0.6f;
        Vector3[] mouth = [.. Enumerable.Range(0, 14).Select(i =>
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 14);
            return V(sin * 0.5f, 0.77f + cos * (cos > 0f ? 0.2f : 0.33f), front + cos * 0.1f);
        })];
        for (int i = 0; i < mouth.Length; i++)
        {
            Vector3 p = mouth[i], q = mouth[(i + 1) % mouth.Length];
            b.Cylinder(p, q, 0.06f, 0.06f, 7, Dark);
            b.QuadOut(p, q, Back(q), Back(p), V(0, 0.75f, -1.8f), p.Y + q.Y > 1.5f ? Paint : Belly);
            b.QuadOut(V(0, 0.75f, front + 0.55f), p, q, q, V(0, 0.75f, back), Util.Mix(Pupil, Gum, 0.22f));
        }
        b.Ellipsoid(V(0, 0.54f, front + 0.16f), new(0.27f, 0.085f, 0.24f), 7, 12, Gum);
        foreach (int side in Util.Sides) b.Box(V(side * 0.1f, 0.89f, front + 0.07f), V(0.15f, 0.12f, 0.05f), Palette.White);

        static Vector3 Back(Vector3 p) => V(p.X * 1.15f, Util.Lerp(p.Y, 0.98f, 0.62f), back);
    }

    static void HalfBall(MeshBuilder b, Vector3 radius, Color color)
    {
        const int rings = 5, segments = 14;
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < segments; j++)
                b.QuadOut(At(i, j), At(i, j + 1), At(i + 1, j + 1), At(i + 1, j), Vector3.Zero, color);

        Vector3 At(int ring, int segment)
        {
            float up = MathF.PI / 2 * ring / rings, around = MathF.Tau * segment / segments;
            return radius * V(MathF.Cos(up) * MathF.Cos(around), MathF.Sin(up), MathF.Cos(up) * MathF.Sin(around));
        }
    }

    static void Engine(MeshBuilder b, MeshBuilder flame)
    {
        Vector3 At(float z) => Jetpipe with { Z = z };
        b.Cylinder(At(3.45f), At(3.75f), 0.72f, 0.7f, 18, Soot);
        // Petals around the jet pipe.
        for (int i = 0; i < 12; i++)
        {
            b.Transform = Matrix4x4.CreateRotationZ(MathF.Tau * i / 12) * Matrix4x4.CreateTranslation(0, Jetpipe.Y, 0);
            b.Blade(V(-0.18f, 0.68f, 3.7f), V(0.18f, 0.68f, 3.7f), V(0.145f, 0.54f, Jetpipe.Z), V(-0.145f, 0.54f, Jetpipe.Z), 0.05f, i % 2 == 0 ? Steel : Soot);
        }
        b.Transform = Matrix4x4.Identity;
        b.Glow = true;
        for (int ring = 0; ring < 3; ring++)
            b.Cylinder(At(3.8f + ring * 0.03f), At(3.82f + ring * 0.03f), 0.5f - ring * 0.14f, 0.5f - ring * 0.14f, 18,
                ring switch { 0 => new(150, 52, 40, 255), 1 => new(236, 112, 48, 255), _ => new(255, 214, 120, 255) });
        b.Glow = false;

        // From the inside to the outside, so each flame shines through the next one.
        flame.Glow = true;
        Cone(0.2f, 2.2f, new(255, 250, 226, 255), new(255, 224, 130, 120));
        Cone(0.36f, 3.4f, new(255, 204, 92, 170), new(255, 160, 60, 0));
        Cone(0.5f, 4.8f, new(255, 132, 40, 130), new(255, 90, 30, 0));
        flame.Glow = false;

        void Cone(float radius, float length, Color near, Color far)
        {
            const int segments = 14, parts = 5;
            for (int part = 0; part < parts; part++)
                for (int i = 0; i < segments; i++)
                {
                    float t0 = (float)part / parts, t1 = (part + 1f) / parts;
                    flame.Quad(P(i, t0), P(i + 1, t0), P(i + 1, t1), P(i, t1), Shade(t0), Shade(t1));
                }

            Vector3 P(int i, float t)
            {
                (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
                // Bulges a little before it gets thin.
                float r = radius * (1f - t) * (1f + 1.1f * t);
                return V(cos * r, sin * r, t * length);
            }

            Color Shade(float t) => new((byte)Util.Lerp(near.R, far.R, t), (byte)Util.Lerp(near.G, far.G, t), (byte)Util.Lerp(near.B, far.B, t),
                (byte)Util.Lerp(near.A, far.A, t));
        }
    }

    void Wing(MeshBuilder b, int side)
    {
        const float y = 1.42f;
        Vector3 P(float x, float z, float up = 0f) => V(side * x, y + up, z);
        b.Blade(P(0.8f, -0.9f), P(2.2f, 1.42f), P(2.2f, 2.62f), P(0.8f, 2.95f), 0.17f, Paint);
        b.Blade(P(2.2f, 1.42f), P(2.62f, 2.1f), P(2.62f, 2.66f), P(2.2f, 2.62f), 0.15f, Stripe);
        b.Blade(P(0.86f, 2.72f, 0.01f), P(2.2f, 2.4f, 0.01f), P(2.2f, 2.66f, 0.01f), P(0.86f, 3.02f, 0.01f), 0.19f, Dark);
        // The front edge goes on towards the cockpit.
        b.Blade(P(0.66f, -2.1f, 0.14f), P(1.02f, -0.6f, 0.02f), P(0.9f, 0.2f), P(0.66f, 0.2f), 0.1f, Dark);
        // A fat cushion at the tip, so nobody bumps their head on it.
        b.Ellipsoid(P(2.72f, 2.32f), new(0.17f, 0.17f, 0.66f), 7, 10, Belly);
        b.Glow = true;
        b.Ellipsoid(P(2.8f, 1.9f), new(0.09f, 0.08f, 0.14f), 5, 8, side < 0 ? new(255, 60, 50, 255) : new(70, 230, 100, 255));
        b.Glow = false;
    }

    void Tail(MeshBuilder b, int side)
    {
        // Two fins that lean outwards, with a snore on each.
        Vector3 root0 = V(side * 0.66f, 1.92f, 2.2f), root1 = V(side * 0.66f, 1.9f, 3.8f), top1 = V(side * 1.12f, 3.2f, 4.2f), top0 = V(side * 1.12f, 3.2f, 3.45f);
        b.Blade(root0, root1, top1, top0, 0.12f, Paint);
        b.Blade(Vector3.Lerp(root0, top0, 0.8f), Vector3.Lerp(root1, top1, 0.8f), top1, top0, 0.14f, Stripe);
        b.Blade(V(side * 0.7f, 1.42f, 2.95f), V(side * 1.72f, 1.36f, 3.72f), V(side * 1.72f, 1.36f, 4.2f), V(side * 0.6f, 1.42f, 4.05f), 0.12f, Dark);
        foreach (int face in Util.Sides)
        {
            // Along the fin, up the fin and away from it; always readable from left to right.
            Vector3 up = Vector3.Normalize(top1 - root1), along = V(0, 0, -face), away = Vector3.Normalize(Vector3.Cross(along, up));
            Vector3 middle = Vector3.Lerp((root0 + root1) / 2, (top0 + top1) / 2, 0.42f) + V(0, 0, face > 0 ? 0.1f : -0.02f) + away * 0.065f;
            up = Vector3.Cross(away, along);
            float[] sizes = [0.052f, 0.07f, 0.092f];
            float at = -0.41f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = middle + along * (at + sizes[i] * 1.5f) + up * (i * 0.1f - 0.16f);
                b.Transform = new Matrix4x4(along.X, along.Y, along.Z, 0, up.X, up.Y, up.Z, 0, away.X, away.Y, away.Z, 0, p.X, p.Y, p.Z, 1);
                VehicleModels.PixelText(b, "Z", Vector3.Zero, sizes[i], VehiclePaint.Readable(Palette.White, Paint), 0.03f);
                at += sizes[i] * 3f + 0.09f;
            }
            b.Transform = Matrix4x4.Identity;
        }
    }

    /// <summary>One piece of luggage per wing. Hand luggage goes under the seat in front of you.</summary>
    /// <param name="wing">The part of the jet it hangs on, which stays when the suitcase leaves.</param>
    void Suitcase(MeshBuilder wing, MeshBuilder b, Vector3 top, Color color, int side)
    {
        Color edge = Util.Mix(color, Palette.Black, 0.3f);
        wing.Box(top + V(0, 0.05f, 0), V(0.1f, 0.2f, 0.7f), Dark);
        Vector3 middle = top - V(0, 0.33f, 0);
        b.Box(middle, V(0.4f, 0.62f, 1.05f), color);
        foreach (float z in (float[])[-0.33f, 0.33f]) b.Box(middle + V(0, 0, z), V(0.425f, 0.645f, 0.09f), edge);
        b.Box(middle + V(0, 0, 0.58f), V(0.06f, 0.05f, 0.14f), edge);
        b.Box(middle + V(0, 0, 0.64f), V(0.06f, 0.3f, 0.05f), edge);
        foreach (int x in Util.Sides)
            foreach (int y in Util.Sides) b.Ellipsoid(middle + V(x * 0.14f, y * 0.24f, -0.55f), new(0.05f, 0.05f, 0.05f), 5, 8, Palette.Black);
        // Stickers from places it has slept through.
        b.Box(middle + V(side * 0.205f, 0.1f, 0.02f), V(0.02f, 0.2f, 0.26f), Palette.White);
        b.Box(middle + V(side * 0.21f, 0.1f, 0.02f), V(0.02f, 0.11f, 0.17f), Palette.Orange);
        b.Box(middle + V(side * 0.205f, -0.14f, 0.09f), V(0.02f, 0.14f, 0.2f), Palette.Yellow);
        b.Box(middle + V(side * 0.205f, -0.12f, -0.14f), V(0.02f, 0.17f, 0.14f), new(120, 200, 240, 255));
        // The tag flaps in the wind.
        b.Blade(middle + V(0, 0.2f, 0.62f), middle + V(0, 0.08f, 0.62f), middle + V(0, 0.12f, 0.98f), middle + V(0, 0.24f, 0.98f), 0.02f, Palette.White);
    }

    /// <summary>The right edge of the canopy where it meets the body, and its ridge, from the front to the back.</summary>
    static readonly (float Z, float X, float Y, float Top)[] Arches =
        [(-2.6f, 0.4f, 1.96f, 1.99f), (-1.96f, 0.56f, 1.97f, 2.92f), (-1.35f, 0.6f, 1.98f, 3.02f), (-0.62f, 0.58f, 1.99f, 2.98f), (0.3f, 0.36f, 2.1f, 2.24f)];

    static Vector3 OnArch(int i, float angle)
    {
        var (z, x, y, top) = Arches[i];
        (float sin, float cos) = MathF.SinCos(angle);
        return V(x * sin, y + (top - y) * MathF.Pow(MathF.Max(0f, cos), 0.8f), z);
    }

    void Canopy(MeshBuilder b, MeshBuilder glass)
    {
        const int steps = 10;
        float Angle(int j) => MathF.PI * (j / (float)steps - 0.5f);
        for (int i = 0; i + 1 < Arches.Length; i++)
            for (int j = 0; j < steps; j++)
                glass.QuadOut(OnArch(i, Angle(j)), OnArch(i, Angle(j + 1)), OnArch(i + 1, Angle(j + 1)), OnArch(i + 1, Angle(j)), V(0, 2f, -1.2f), Window);
        // One thin bow in front of the pilot, a stronger one behind.
        for (int j = 0; j < steps; j++)
        {
            b.Cylinder(OnArch(1, Angle(j)), OnArch(1, Angle(j + 1)), 0.022f, 0.022f, 6, Dark);
            b.Cylinder(OnArch(3, Angle(j)), OnArch(3, Angle(j + 1)), 0.045f, 0.045f, 6, Dark);
        }
        foreach (int side in Util.Sides)
            for (int i = 0; i + 1 < Arches.Length; i++)
                b.Cylinder(OnArch(i, side * MathF.PI / 2), OnArch(i + 1, side * MathF.PI / 2), 0.035f, 0.035f, 6, Dark);
    }

    void Cockpit(BikeShape shape)
    {
        MeshBuilder b = shape.Body;
        // The hood over the instruments, and a piece of glass on top of it.
        b.Plate([new(-2.5f, 1.9f), new(-1.99f, 1.9f), new(-1.985f, 2.21f), new(-2.02f, 2.225f), new(-2.5f, 2.02f)], -0.42f, 0.42f, Panel);
        b.Plate([new(-2.03f, 2.222f), new(-1.915f, 2.236f), new(-1.915f, 2.228f), new(-2.03f, 2.205f)], -0.42f, 0.42f, PanelLow);
        b.Box(V(0, 1.985f, -1.4f), V(0.62f, 0.02f, 1.2f), PanelLow);
        foreach (int side in Util.Sides)
        {
            Console(b, side);
            b.Box(V(side * 0.13f, 2.31f, -2.06f), V(0.012f, 0.17f, 0.02f), Panel);
        }
        shape.Glass.Quad(V(-0.13f, 2.23f, -2.06f), V(0.13f, 2.23f, -2.06f), V(0.13f, 2.39f, -2.09f), V(-0.13f, 2.39f, -2.09f), new(150, 255, 190, 60));
        Seat(b);
        Screens(new Dials(b, shape.DialFrame * Matrix4x4.CreateTranslation(shape.SteeringPivot)));

        shape.Horizon.Glow = true;
        const int parts = 24;
        const float radius = 0.056f;
        for (int i = 0; i < parts; i++)
        {
            (float s0, float c0) = MathF.SinCos(MathF.Tau * i / parts);
            (float s1, float c1) = MathF.SinCos(MathF.Tau * (i + 1) / parts);
            shape.Horizon.Quad(V(0, 0, 0.004f), V(c0 * radius, s0 * radius, 0.004f), V(c1 * radius, s1 * radius, 0.004f), V(0, 0, 0.004f),
                i < parts / 2 ? new(76, 156, 232, 255) : new(146, 100, 60, 255));
        }
        shape.Horizon.Box(V(0, 0, 0.005f), V(radius * 1.98f, 0.0022f, 0.001f), Palette.White);
        // A ladder for how far the nose is up or down, and a mark that shows on the ring how far the jet leans.
        foreach (int step in (int[])[-2, -1, 1, 2]) shape.Horizon.Box(V(0, step * 0.0135f, 0.005f), V(step % 2 == 0 ? 0.034f : 0.02f, 0.0014f, 0.001f), Palette.White);
        shape.Horizon.Triangle(V(0, radius * 0.985f, 0.0055f), V(-0.0055f, radius * 0.8f, 0.0055f), V(0.0055f, radius * 0.8f, 0.0055f), Palette.White);

        // The throttle on the left stays where it is, the stick in the middle comes from a very old computer.
        b.Box(shape.SteeringPivot + V(-0.4f, 0.2f, 0.01f), V(0.03f, 0.16f, 0.04f), Palette.Metal);
        b.Cylinder(shape.SteeringPivot + V(-0.47f, 0.28f, 0.01f), shape.SteeringPivot + V(-0.33f, 0.28f, 0.01f), 0.03f, 0.03f, 10, Palette.Black);
        b.Cylinder(shape.SteeringPivot + V(-0.33f, 0.28f, 0.01f), shape.SteeringPivot + V(-0.318f, 0.28f, 0.01f), 0.031f, 0.026f, 10, Stripe);
        MeshBuilder stick = shape.Handlebar;
        stick.Cylinder(V(0, -0.04f, 0), V(0, 0.02f, 0), 0.085f, 0.05f, 14, PanelLow);
        for (int i = 0; i < 3; i++) stick.Cylinder(V(0, 0.02f + i * 0.018f, 0), V(0, 0.032f + i * 0.018f, 0), 0.05f - i * 0.007f, 0.047f - i * 0.007f, 14, Palette.Black);
        stick.Cylinder(V(0, 0.03f, 0), V(0, 0.27f, 0), 0.026f, 0.034f, 10, Palette.Black);
        stick.Ellipsoid(V(0, 0.285f, 0), new(0.04f, 0.025f, 0.04f), 6, 12, Palette.Red);
        stick.Box(V(0, 0.2f, -0.035f), V(0.018f, 0.045f, 0.02f), Palette.Red);

        foreach (int side in Util.Sides)
            b.Cylinder(OnArch(1, side * 0.57f), shape.SteeringPivot + MeshBuilder.Mirror(shape.MirrorCenter, side) + V(0, 0, -0.05f), 0.012f, 0.012f, 6, Dark);
        shape.AddMirrors(0.31f, 0.93f, -0.3f, Dark);
    }

    /// <summary>Consoles left and right with far too many buttons, and something to stay awake.</summary>
    static void Console(MeshBuilder b, int side)
    {
        b.Plate([new(-1.84f, 1.96f), new(-0.8f, 1.96f), new(-0.8f, 2.02f), new(-1.84f, 2.03f)], side * 0.3f, side * 0.54f, PanelLow);
        for (int group = 0; group < 3; group++)
        {
            float z = -1.52f + group * 0.24f;
            Vector3 On(float x, float ahead, float up) => V(side * x, 2.03f - (z + ahead + 1.84f) * 0.0096f + up, z + ahead);
            b.Box(On(0.42f, 0, 0.002f), V(0.2f, 0.008f, 0.21f), Panel);
            foreach (int x in Util.Sides)
                foreach (int y in Util.Sides) b.Cylinder(On(0.42f + x * 0.09f, y * 0.095f, 0.005f), On(0.42f + x * 0.09f, y * 0.095f, 0.009f), 0.005f, 0.005f, 6, Palette.Metal);
            for (int i = 0; i < 6; i++)
            {
                Vector3 foot = On(0.36f + i % 3 * 0.06f, i < 3 ? -0.05f : 0.04f, 0.006f);
                if (group == 1)
                {
                    // Round knobs with a line.
                    b.Cylinder(foot, foot + V(0, 0.018f, 0), 0.02f, 0.017f, 12, Palette.Black);
                    b.Box(foot + V(0, 0.0185f, -0.008f), V(0.004f, 0.002f, 0.014f), Palette.White);
                }
                else if (group == 0)
                {
                    b.Cylinder(foot, foot + V(0, 0.005f, 0), 0.012f, 0.012f, 8, Palette.Metal);
                    b.Cylinder(foot, foot + V(0, 0.032f, i % 2 == 0 ? -0.012f : 0.012f), 0.0045f, 0.006f, 6, i == 4 ? Palette.Red : Palette.Metal);
                }
                else b.Box(foot + V(0, 0.005f, 0), V(0.04f, 0.014f, 0.05f), i switch { 1 => Palette.Red, 2 => Palette.Yellow, 4 => Palette.Green, _ => Palette.Metal });
            }
        }
        if (side < 0)
        {
            // Coffee, the only reason why anybody here is awake.
            Vector3 cup = V(-0.49f, 2.03f, -1.79f);
            b.Cylinder(cup, cup + V(0, 0.09f, 0), 0.036f, 0.042f, 14, Palette.White);
            b.Cylinder(cup + V(0, 0.03f, 0), cup + V(0, 0.06f, 0), 0.0395f, 0.0415f, 14, new(196, 132, 74, 255), caps: false);
            b.Ring(cup + V(0, 0.0905f, 0), Vector3.UnitY, 0f, 0.036f, 14, new(84, 52, 34, 255));
        }
    }

    /// <summary>Seat, headrest, belts and the neck pillow every long flight needs.</summary>
    void Seat(MeshBuilder b)
    {
        b.Plate([new(-0.8f, 1.9f), new(-0.62f, 1.9f), new(-0.5f, 2.62f), new(-0.66f, 2.62f)], -0.24f, 0.24f, PanelLow);
        b.Plate([new(-0.83f, 2.0f), new(-0.79f, 2.0f), new(-0.69f, 2.42f), new(-0.73f, 2.42f)], -0.19f, 0.19f, Util.Mix(Panel, Palette.Orange, 0.18f));
        b.Box(V(0, 2.55f, -0.66f), V(0.26f, 0.13f, 0.07f), Palette.Black);
        foreach (int side in Util.Sides)
        {
            b.Box(V(side * 0.25f, 2.25f, -0.66f), V(0.03f, 0.7f, 0.1f), Steel);
            b.Blade(V(side * 0.06f, 2.44f, -0.75f), V(side * 0.11f, 2.44f, -0.75f), V(side * 0.15f, 2.02f, -0.86f), V(side * 0.1f, 2.02f, -0.86f), 0.012f, new(92, 96, 78, 255));
            // Two loops above the head. Whoever is tired of flying could pull them.
            b.Cylinder(V(side * 0.1f, 2.63f, -0.62f), V(side * 0.03f, 2.69f, -0.68f), 0.013f, 0.013f, 6, Palette.Yellow);
            b.Cylinder(V(side * 0.03f, 2.69f, -0.68f), V(0, 2.69f, -0.68f), 0.013f, 0.013f, 6, Palette.Black);
        }
        for (int i = 0; i < 9; i++)
        {
            float a0 = Util.Lerp(-2.5f, 2.5f, i / 9f), a1 = Util.Lerp(-2.5f, 2.5f, (i + 1) / 9f);
            b.Cylinder(V(MathF.Sin(a0) * 0.18f, 2.33f, -1.0f + MathF.Cos(a0) * 0.2f), V(MathF.Sin(a1) * 0.18f, 2.33f, -1.0f + MathF.Cos(a1) * 0.2f),
                0.085f, 0.085f, 8, paint[PaintPart.Pillow]);
        }
    }

    /// <summary>Three screens with buttons around them: who is ahead, how the jet flies, and what the engine and the luggage are doing.</summary>
    static void Screens(Dials dials)
    {
        dials.Solid(V(0, -0.012f, -0.014f), V(0.63f, 0.186f, 0.016f), PanelLow);
        Screen(0f, 0.274f, 0.142f, 5);
        Screen(RadarX, 0.146f, 0.142f, 4);
        Screen(EngineX, 0.146f, 0.142f, 4);

        // The ring around the horizon, with marks for 0, 30 and 60 degrees. The little plane in the middle always stays level.
        var ring = new Gauge(new(0f, 0.004f), 0.063f, 120f, MathF.PI / 3f, -MathF.PI / 3f);
        dials.Ring(ring.Middle, 0.0065f, 0.0565f, 0.0615f, Line);
        dials.Marks(ring, 30f, 0.12f, 0.0018f, Ink, edge: 1.06f, height: 0.0075f);
        foreach (int side in Util.Sides) dials.Lit(V(side * 0.021f, 0.004f, 0.0075f), V(0.02f, 0.0034f, 0.001f), Palette.Yellow);
        dials.Lit(V(0, 0.004f, 0.0075f), V(0.0042f, 0.0042f, 0.001f), Palette.Yellow);
        dials.Text("KM/H", V(-0.1f, 0.051f, 0.0025f), 0.0019f, Soft);
        dials.Text("MACH", V(-0.1f, -0.013f, 0.0025f), 0.0019f, Soft);
        dials.Text("HEIGHT", V(0.1f, 0.051f, 0.0025f), 0.0019f, Soft);
        dials.Text("CLIMB", V(0.1f, -0.013f, 0.0025f), 0.0019f, Soft);

        // Radar: the jet at the bottom, and a line for every kilometre ahead of it.
        for (int i = 1; i <= 3; i++) dials.Ring(new(RadarX, RadarY), 0.0022f, i * 0.0333f - 0.0006f, i * 0.0333f + 0.0006f, Line, MathF.PI / 4f, MathF.PI * 3f / 4f);
        foreach (int side in Util.Sides)
            dials.Shape([V(RadarX, RadarY, 0.0022f), V(RadarX + side * 0.0715f, RadarY + 0.0715f, 0.0022f), V(RadarX + side * 0.0697f, RadarY + 0.0715f, 0.0022f)], Line);
        dials.Shape([V(RadarX - 0.005f, RadarY - 0.004f, 0.003f), V(RadarX + 0.005f, RadarY - 0.004f, 0.003f), V(RadarX, RadarY + 0.008f, 0.003f)], Palette.Yellow);
        dials.Text("RADAR", V(RadarX - 0.0505f, 0.0605f, 0.0025f), 0.0019f, Soft);

        foreach (var (text, row) in new[] { ("POWER", 0), ("FUEL", 1) })
        {
            dials.Text(text, V(EngineX - 0.064f + VehicleModels.PixelWidth(text) * 0.0009f, BarY(row), 0.0025f), 0.0018f, Soft);
            dials.Lit(V(EngineX + 0.026f, BarY(row), 0.0018f), V(0.078f, 0.011f, 0.001f), new(38, 52, 62, 255));
        }
        // The suitcases, seen from behind.
        foreach (int side in Util.Sides)
        {
            dials.Lit(V(EngineX + side * 0.036f, CasesY, 0.0018f), V(0.03f, CasesHigh, 0.001f), new(38, 52, 62, 255));
            dials.Lit(V(EngineX + side * 0.036f, CasesY + CasesHigh / 2f + 0.002f, 0.0018f), V(0.012f, 0.004f, 0.001f), new(38, 52, 62, 255));
        }
        // Warnings below the radar.
        foreach (var (_, x) in Warnings) dials.Solid(V(x, -0.088f, -0.005f), V(0.047f, 0.019f, 0.008f), Palette.Black);

        void Screen(float x, float wide, float high, int buttons)
        {
            dials.Solid(V(x, 0, -0.004f), V(wide + 0.012f, high + 0.012f, 0.012f), Palette.Black);
            dials.Lit(V(x, 0, 0.0008f), V(wide, high, 0.002f), Glass);
            for (int i = 0; i < buttons; i++) dials.Solid(V(x + (i - (buttons - 1) / 2f) * wide / buttons, -0.0755f, 0.003f), V(0.014f, 0.0065f, 0.006f), Steel);
        }
    }

    /// <summary>Suitcases and bars keep to the upper part of the screen for the engine, because the lower part is behind the signs of the game.</summary>
    const float CasesY = 0.0335f, CasesHigh = 0.025f;
    static float BarY(int row) => 0.0085f - row * 0.0195f;

    static readonly (string Text, float X)[] Warnings = [("LOCK", -0.222f), ("SONIC", -0.17f)];

    static void Show(Instruments show, BikeState now)
    {
        RideDetails live = show.Live;
        bool test = live.Awake < 1f;
        // How the jet flies: four numbers around the horizon.
        const float pixel = 0.0041f, step = 0.0162f, left = -0.0745f, right = 0.125f;
        float mach = Flight.Mach(now.Speed);
        show.Number(Hud.Kmh(now.Speed), V(left, 0.028f, 0.0025f), pixel, step, Ink);
        Hundredths((int)MathF.Round(mach * 100f), V(left, -0.036f, 0.0025f), mach >= 1f ? Amber : Ink);
        show.Number((int)MathF.Round(live.Height), V(right, 0.028f, 0.0025f), pixel, step, Ink);
        int climb = (int)MathF.Round(live.Climb);
        show.Number(Math.Abs(climb), V(right, -0.036f, 0.0025f), pixel, step, Ink);
        // Below that, a bar that grows to the right while climbing and to the left while diving.
        float share = Math.Clamp(live.Climb / 60f, -1f, 1f) * 0.029f;
        show.Lamp(V(0.1f + share / 2f, -0.0555f, 0.0025f), V(MathF.Abs(share) + 0.0015f, 0.005f, 0.001f), climb < 0 ? Amber : Green);

        bool locked = false;
        foreach (Echo echo in live.Radar)
        {
            locked |= echo.Aimed;
            Vector3 p = V(RadarX + Math.Clamp(echo.Place.X * RadarAside, -0.068f, 0.068f), RadarY + 0.004f + echo.Place.Z * RadarAhead, 0.0035f);
            Color color = echo.Aimed ? Amber : Green;
            show.Lamp(p, V(0.0068f, 0.0068f, 0.001f), color);
            // The line shows whether they fly above or below.
            float above = Math.Clamp(echo.Place.Y * 0.0002f, -0.012f, 0.012f);
            show.Lamp(p + V(0, above / 2f, 0), V(0.0016f, MathF.Abs(above), 0.001f), color);
        }

        show.Clock(V(EngineX + 0.045f, 0.059f, 0.0025f), 0.0024f, 0.0098f, Ink);
        show.Bar(V(EngineX - 0.013f, BarY(0), 0.003f), V(0.078f, 0.011f, 0.001f), live.Revs, live.Revs > 0.93f ? Amber : Green);
        show.Bar(V(EngineX - 0.013f, BarY(1), 0.003f), V(0.078f, 0.011f, 0.001f), live.Fuel, live.Fuel < 0.1f ? Amber : Green);
        for (int i = 0; i < 2; i++)
        {
            float there = i == 0 ? now.LeftCase : now.RightCase, x = EngineX + Util.Sides[i] * 0.036f;
            if (there <= 0.01f) continue;
            show.Lamp(V(x, CasesY - CasesHigh / 2f * (1f - there), 0.003f), V(0.03f, CasesHigh * there, 0.001f), there >= 1f ? Green : Amber);
        }
        show.Number(live.Hits, V(EngineX + (live.Hits > 9 ? live.Hits > 99 ? 0.012f : 0.006f : 0f), CasesY, 0.003f), 0.003f, 0.012f, Ink);

        Warn(0, test || locked, Amber);
        Warn(1, test || mach >= 1f, Green);

        // Speed and height once more on the glass, so nobody has to look down for them.
        show.MoveTo(GlassOnDials);
        show.Number(Hud.Kmh(now.Speed), V(-0.026f, 0f, 0.004f), 0.0052f, 0.0205f, Green);
        show.Number((int)MathF.Round(live.Height), V(0.098f, 0f, 0.004f), 0.0052f, 0.0205f, Green);

        void Hundredths(int number, Vector3 last, Color color)
        {
            show.Number(number % 10, last, pixel, 0f, color);
            show.Number(number / 10 % 10, last - V(step, 0, 0), pixel, 0f, color);
            show.Letter('.', last - V(step * 1.62f, 0, 0), pixel, color);
            show.Number(number / 100, last - V(step * 2.24f, 0, 0), pixel, step, color);
        }

        void Warn(int i, bool on, Color color)
        {
            var (text, x) = Warnings[i];
            show.Lamp(V(x, -0.088f, 0.0f), V(0.043f, 0.015f, 0.003f), on ? color : DimLamp);
            show.Word(text, V(x, -0.088f, 0.002f), 0.0021f, on ? Palette.Black : Soft);
        }
    }

    /// <summary>Only out while the jet stands somewhere.</summary>
    void Wheels(MeshBuilder b, Vector3 lamp)
    {
        Leg(V(0, 0.27f, -2.5f), 1.0f, 0.27f, 0);
        foreach (int side in Util.Sides) Leg(V(side * 0.95f, 0.31f, 1.35f), 1.3f, 0.31f, side);
        b.Cylinder(lamp + V(0, 0, 0.14f), lamp, 0.1f, 0.15f, 12, Dark);

        void Leg(Vector3 axle, float top, float radius, int side)
        {
            Color behind = VehiclePaint.BehindRim(Stripe);
            b.Cylinder(axle, axle with { Y = top }, 0.04f, 0.04f, 9, Palette.Metal);
            b.Cylinder(axle with { Y = Util.Lerp(axle.Y, top, 0.42f) }, axle with { Y = top }, 0.065f, 0.075f, 10, Steel);
            b.Cylinder(axle + V(0, 0.16f, 0.03f), V(axle.X, top, axle.Z + 0.42f), 0.026f, 0.026f, 7, Steel);
            b.Cylinder(axle - V(0.12f, 0, 0), axle + V(0.12f, 0, 0), radius, radius, 22, Palette.Tyre);
            // The doors the wheels fold into.
            foreach (int door in side == 0 ? Util.Sides : [side])
                b.Blade(V(axle.X + door * 0.17f, top + 0.02f, axle.Z - 0.34f), V(axle.X + door * 0.17f, top + 0.02f, axle.Z + 0.34f), V(axle.X + door * 0.27f, top - 0.36f, axle.Z + 0.28f),
                    V(axle.X + door * 0.27f, top - 0.36f, axle.Z - 0.28f), 0.025f, side == 0 ? Belly : Dark);
            foreach (int face in Util.Sides)
            {
                Vector3 On(float sticksOut) => axle + V(face * (0.12f + sticksOut), 0, 0);
                b.Cylinder(On(-0.02f), On(0.008f), radius * 0.62f, radius * 0.6f, 18, Stripe);
                b.Ring(On(0.009f), V(face, 0, 0), 0f, radius * 0.5f, 18, behind);
                for (int i = 0; i < 5; i++)
                {
                    b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / 5) * Matrix4x4.CreateTranslation(On(0.012f));
                    b.Box(V(0, radius * 0.28f, 0), V(0.012f, radius * 0.5f, 0.045f), Stripe);
                    b.Transform = Matrix4x4.Identity;
                }
                b.Cylinder(On(0f), On(0.03f), radius * 0.2f, radius * 0.15f, 10, Palette.Metal);
            }
        }
    }

    /// <summary>What the jet throws on the ground far below, or on the road it stands on.</summary>
    public static Mesh BuildShadow()
    {
        var b = new MeshBuilder();
        const float y = 0.045f;
        void Area(Vector3 p, Vector3 q, Vector3 r, Vector3 s) => b.QuadOut(p, q, r, s, V(0, -5f, 0), Palette.Shadow);
        Area(V(-0.85f, y, 3.7f), V(0.85f, y, 3.7f), V(0.75f, y, -2.6f), V(-0.75f, y, -2.6f));
        Area(V(-0.75f, y, -2.6f), V(0.75f, y, -2.6f), V(0.12f, y, -4.4f), V(-0.12f, y, -4.4f));
        foreach (int side in Util.Sides)
        {
            Area(V(side * 0.8f, y, -0.9f), V(side * 2.8f, y, 1.7f), V(side * 2.8f, y, 2.7f), V(side * 0.8f, y, 2.9f));
            Area(V(side * 0.6f, y, 2.95f), V(side * 1.72f, y, 3.72f), V(side * 1.72f, y, 4.2f), V(side * 0.6f, y, 4.1f));
        }
        return b.Build();
    }
}
