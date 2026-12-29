using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The tank from the shop, straight out of a cartoon: far too short, with big eyes, the barrel as its nose, daisies and a
/// rubber duck. It is not modelled on any real tank and carries no signs of any army. The rider stands in the hatch and
/// steers with the handlebar of a bike, because that is what the rider knows.
/// </summary>
sealed class PoliteTank(VehiclePaint paint)
{
    static readonly Color Green = new(116, 176, 92, 255), DarkGreen = new(82, 136, 70, 255), LightGreen = new(150, 204, 116, 255);
    static readonly Color Rubber = new(52, 53, 62, 255), Pupil = new(26, 28, 36, 255);
    static readonly Color Cream = new(236, 240, 206, 255), Pale = new(170, 176, 150, 255), Dial = new(26, 30, 28, 255);

    public static readonly PaintJob[] Parts =
    [
        new(PaintPart.Primary, Green), new(PaintPart.Secondary, DarkGreen, FollowsBody: true), new(PaintPart.Accent, new(255, 176, 52, 255)),
        new(PaintPart.Wheels, LightGreen, FollowsBody: true), new(PaintPart.Tracks, Rubber), new(PaintPart.Daisies, Palette.White), new(PaintPart.Duck, Palette.Yellow),
    ];

    Color Paint { get; } = paint[PaintPart.Primary];
    Color Light { get; } = paint.Shade(PaintPart.Primary, LightGreen);
    Color Dark { get; } = paint[PaintPart.Secondary];
    Color Hub { get; } = paint[PaintPart.Accent];

    /// <summary>The middle of turret and hatch. Hull and barrel together are as long in front of the origin as behind it.</summary>
    const float TurretZ = 0.5f, HatchZ = 0.52f, TurretTop = 1.97f;
    const float TrackInside = 0.72f, TrackOutside = 1.2f;

    /// <summary>Where the shells come out.</summary>
    public static readonly Vector3 Muzzle = new(0, 1.8f, -2.95f);
    static readonly Vector3 BarrelRoot = new(0, 1.62f, -0.2f);

    /// <summary>The way of a track seen from the side, z first and then the height.</summary>
    static readonly Vector2[] Loop =
    [
        new(-1.36f, 0.05f), new(2.2f, 0.05f), new(2.62f, 0.3f), new(2.76f, 0.6f), new(2.58f, 0.86f),
        new(2.2f, 0.95f), new(-1.3f, 0.95f), new(-1.62f, 0.82f), new(-1.74f, 0.58f), new(-1.66f, 0.3f),
    ];
    static readonly float LoopLength = Loop.Select((p, i) => Vector2.Distance(p, Loop[(i + 1) % Loop.Length])).Sum();
    /// <summary>About 17 cm apart, so that they fit all around.</summary>
    static readonly int Links = (int)MathF.Round(LoopLength / 0.17f);

    /// <summary>Three thick round gauges: km/h in the middle, thousands of revs on the left, and how warm the engine is on the right. It also makes the tea.</summary>
    static readonly Gauge Kmh = new(new(0f, 0.004f), 0.063f, 300f), Revs = new(new(-0.121f, -0.029f), 0.042f, 4f, 2.1f, -2.1f),
        Tea = new(new(0.121f, -0.029f), 0.042f, 1f, 1.5f, -1.5f);

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static BikeShape Create(VehiclePaint paint) => new PoliteTank(paint).Build();

    BikeShape Build()
    {
        Vector3 lamp = BikeType.Of(BikeKind.Tank).Lamp;
        var shape = new BikeShape
        {
            SteeringPivot = V(0, 2.03f, -0.42f),
            DialFrame = Matrix4x4.CreateRotationX(-0.6f) * Matrix4x4.CreateTranslation(0, 0.085f, -0.1f),
            LightIndicator = V(0.088f, 0.032f, 0.003f),
            MirrorCenter = V(0.46f, 0.27f, -0.02f),
            MirrorsOnFairing = true,
            Lamps = (b, color) =>
            {
                foreach (int side in Util.Sides) b.Ellipsoid(MeshBuilder.Mirror(lamp, side), new(0.13f, 0.13f, 0.06f), 6, 14, color);
            },
            TracksStep = LoopLength / Links,
            Exhausts = [V(-0.62f, 1.51f, 2.79f), V(0.62f, 1.51f, 2.79f)],
            Display = Show,
        };
        MeshBuilder b = shape.Body;
        Hull(b, lamp);
        Lights(shape);
        Tracks(shape);
        Turret(b);
        Luggage(b);
        Duck(b, V(-0.5f, TurretTop, -0.02f));
        Barrel(shape.Barrel);
        Controls(shape);
        return shape;
    }

    void Hull(MeshBuilder b, Vector3 lamp)
    {
        const float wide = 0.98f;
        // Seen from the side: a steep nose, a flat top and a short tail. It reaches over the tracks above them.
        b.Plate([new(-1.62f, 0.62f), new(-1.42f, 0.36f), new(2.5f, 0.36f), new(2.78f, 0.7f), new(2.72f, 1.02f), new(-1.5f, 1.02f)], -TrackInside, TrackInside, Dark);
        b.Plate([new(-1.62f, 1.0f), new(-1.05f, 1.3f), new(2.45f, 1.3f), new(2.74f, 1.0f)], -wide, wide, Paint);
        // Radiator grille on the back of the deck and two fat exhausts.
        for (int i = 0; i < 5; i++) b.Box(V(0, 1.305f, 1.72f + i * 0.13f), V(1.1f, 0.03f, 0.06f), Dark);
        foreach (int side in Util.Sides)
        {
            b.Cylinder(V(side * 0.62f, 1.12f, 2.55f), V(side * 0.62f, 1.5f, 2.78f), 0.09f, 0.11f, 10, Palette.DarkMetal);
            b.Cylinder(V(side * 0.62f, 1.5f, 2.78f), V(side * 0.62f, 1.506f, 2.784f), 0.075f, 0.075f, 10, Palette.Black);
            // Mudguards with a yellow edge, so nobody gets caught on them.
            b.Plate([new(-1.78f, 0.86f), new(-1.6f, 1.02f), new(2.72f, 1.02f), new(2.86f, 0.86f), new(2.76f, 1.08f), new(-1.62f, 1.08f)], side * (TrackInside - 0.02f), side * (TrackOutside + 0.01f), Paint);
            b.Box(V(side * 0.96f, 1.05f, -1.62f), V(0.5f, 0.07f, 0.05f), Hub);
            b.Cylinder(MeshBuilder.Mirror(lamp, side) + V(0, 0, 0.16f), MeshBuilder.Mirror(lamp, side), 0.11f, 0.155f, 14, Dark);
            // Hooks at the front that look like the corners of a smile.
            b.Cylinder(V(side * 0.34f, 0.72f, -1.62f), V(side * 0.46f, 0.82f, -1.61f), 0.035f, 0.035f, 7, Light);
        }
        b.Cylinder(V(-0.34f, 0.72f, -1.62f), V(0.34f, 0.72f, -1.62f), 0.035f, 0.035f, 7, Light);
        // Number plate at the back.
        b.Box(V(0, 0.82f, 2.775f), V(0.72f, 0.2f, 0.03f), Palette.White);
        VehicleModels.PixelText(b, "SORRY", V(0, 0.82f, 2.79f), 0.026f, Palette.Black, 0.02f);
    }

    /// <summary>Rear lights that get brighter while braking, and indicators on the mudguards. A polite tank always indicates.</summary>
    static void Lights(BikeShape shape)
    {
        foreach (int side in Util.Sides)
        {
            Lamp(shape.Body, V(side * 0.75f, 1.14f, 2.66f), V(0.2f, 0.09f, 0.05f), new(142, 22, 28, 255));
            Lamp(shape.BrakeLights, V(side * 0.75f, 1.14f, 2.665f), V(0.205f, 0.095f, 0.05f), new(255, 62, 48, 255));
            foreach (Vector3 place in (Vector3[])[V(side * 0.93f, 1.14f, 2.665f), V(side * 1.08f, 1.115f, -1.56f)])
            {
                shape.Body.Box(place - V(0, 0.01f, MathF.Sign(place.Z) * 0.02f), V(0.13f, 0.11f, 0.05f), Palette.DarkMetal);
                Lamp(shape.Body, place, V(0.11f, 0.07f, 0.05f), new(176, 98, 32, 255));
                Lamp(shape.Indicators[side < 0 ? 0 : 1], place, V(0.115f, 0.075f, 0.06f), new(255, 176, 60, 255));
            }
        }

        static void Lamp(MeshBuilder b, Vector3 middle, Vector3 size, Color color)
        {
            b.Glow = true;
            b.Box(middle, size, color);
            b.Glow = false;
        }
    }

    /// <summary>Two flat loops, a film of the links that run around them, and the wheels, which roll on these.</summary>
    void Tracks(BikeShape shape)
    {
        const float middle = (TrackInside + TrackOutside) / 2, width = TrackOutside - TrackInside;
        Color track = paint[PaintPart.Tracks], link = paint.Shade(PaintPart.Tracks, new(84, 87, 98, 255)), pad = Util.Mix(track, link, 0.45f);
        Color wheel = paint[PaintPart.Wheels], edge = paint.Shade(PaintPart.Wheels, DarkGreen), hole = VehiclePaint.BehindRim(wheel);
        foreach (int side in Util.Sides) shape.Body.Plate(Loop, side * TrackInside, side * (TrackOutside - 0.03f), track);
        const int pictures = 6;
        for (int picture = 0; picture < pictures; picture++)
        {
            var b = new MeshBuilder();
            shape.Tracks.Add(b);
            for (int i = 0; i < Links; i++)
            {
                // The lower side goes to the back while the tank goes to the front.
                float at = (i + picture / (float)pictures) * LoopLength / Links;
                int corner = 0;
                Vector2 Edge() => Loop[(corner + 1) % Loop.Length] - Loop[corner];
                for (; corner < Loop.Length - 1 && at > Edge().Length(); corner++) at -= Edge().Length();
                Vector2 way = Vector2.Normalize(Edge()), p = Loop[corner] + way * at;
                foreach (int side in Util.Sides)
                {
                    b.Transform = Matrix4x4.CreateRotationX(-MathF.Atan2(way.Y, way.X)) * Matrix4x4.CreateTranslation(side * middle, p.Y, p.X);
                    b.Box(Vector3.Zero, V(width, 0.07f, 0.09f), link);
                    foreach (int half in Util.Sides) b.Box(V(half * width * 0.25f, -0.036f, 0), V(width * 0.34f, 0.012f, 0.06f), pad);
                }
            }
        }

        for (int i = 0; i < 5; i++) Wheel(-1.0f + i * 0.72f, 0.36f, 0.29f, teeth: false);
        Wheel(-1.42f, 0.62f, 0.2f, teeth: true);
        Wheel(2.46f, 0.62f, 0.2f, teeth: true);

        // Those on the left and on the right turn together, so they are one.
        void Wheel(float z, float y, float radius, bool teeth)
        {
            MeshBuilder b = shape.Roll(V(0, y, z), radius);
            MeshBuilder blur = shape.Rollers[^1].Blur;
            foreach (int side in Util.Sides)
            {
                Vector3 On(float sticksOut) => V(side * (TrackOutside + sticksOut), 0, 0);
                Vector3 way = V(side, 0, 0);
                b.Cylinder(V(side * 1.1f, 0, 0), On(-0.005f), radius, radius, 20, edge);
                b.Cylinder(V(side * 1.1f, 0, 0), On(0f), radius * 0.76f, radius * 0.76f, 18, wheel);
                b.Cylinder(V(side * 1.1f, 0, 0), On(0.02f), radius * 0.34f, radius * 0.28f, 10, Hub);
                for (int i = 0; i < 5; i++)
                {
                    (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 5);
                    b.Ring(On(0.0015f) + V(0, cos, sin) * radius * 0.55f, way, 0f, radius * 0.135f, 8, hole);
                    (sin, cos) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 5);
                    b.Cylinder(On(0f) + V(0, cos, sin) * radius * 0.46f, On(0.008f) + V(0, cos, sin) * radius * 0.46f, radius * 0.05f, radius * 0.05f, 6, Palette.DarkMetal);
                    b.Cylinder(On(0.018f) + V(0, cos, sin) * radius * 0.18f, On(0.026f) + V(0, cos, sin) * radius * 0.18f, radius * 0.045f, radius * 0.045f, 6, Palette.DarkMetal);
                }
                // The one that pulls the track has teeth, one for every link.
                for (int i = 0; teeth && i < 10; i++)
                {
                    b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / 10);
                    b.Frustum(V(side * 1.15f, radius * 0.94f, 0), new(0.05f, 0.075f), new(0.04f, 0.035f), radius * 0.26f, Palette.Metal);
                    b.Transform = Matrix4x4.Identity;
                }
                BikeParts.Blur(blur, On(0.0095f), way, radius * 0.36f, radius * 0.72f, Util.Mix(wheel, hole, 0.3f));
            }
        }
    }

    void Turret(MeshBuilder b)
    {
        const int segments = 14;
        Vector3 Axis(float y) => V(0, y, TurretZ);
        b.Cylinder(Axis(1.28f), Axis(1.36f), 0.8f, 0.8f, segments, Dark);
        b.Cylinder(Axis(1.36f), Axis(1.62f), 0.92f, 0.98f, segments, Paint);
        b.Cylinder(Axis(1.62f), Axis(TurretTop), 0.98f, 0.76f, segments, Paint);
        b.Ellipsoid(V(0, 1.62f, -0.38f), new(0.27f, 0.24f, 0.22f), 8, 12, Dark);

        foreach (int side in Util.Sides)
        {
            // Friendly eyes on both sides of the barrel.
            Vector3 eye = V(side * 0.36f, 1.74f, -0.3f);
            b.Ellipsoid(eye, new(0.21f, 0.23f, 0.14f), 8, 14, Palette.White);
            b.Ellipsoid(eye + V(side * -0.03f, 0.0f, -0.09f), new(0.1f, 0.12f, 0.07f), 7, 12, Pupil);
            b.Ellipsoid(eye + V(side * -0.03f + 0.035f, 0.05f, -0.145f), new(0.032f, 0.036f, 0.02f), 5, 7, Palette.White);
            Daisy(b, side, 1.5f, 0.62f, 0.2f);
            Daisy(b, side, 1.46f, 1.06f, 0.14f);
        }

        // Hatch: a ring around the rider, black inside, with the lid open behind.
        b.Cylinder(V(0, TurretTop - 0.02f, HatchZ), V(0, TurretTop + 0.05f, HatchZ), 0.42f, 0.4f, 18, Dark);
        b.Cylinder(V(0, TurretTop + 0.05f, HatchZ), V(0, TurretTop + 0.054f, HatchZ), 0.33f, 0.33f, 18, Palette.Black);
        b.Transform = Matrix4x4.CreateRotationX(1.2f) * Matrix4x4.CreateTranslation(0, TurretTop + 0.05f, HatchZ + 0.43f);
        b.Cylinder(V(0, 0.36f, 0), V(0, 0.36f, 0.06f), 0.4f, 0.4f, 18, Light);
        b.Cylinder(V(0, 0.36f, -0.01f), V(0, 0.36f, 0), 0.3f, 0.3f, 18, Dark);
        // A handle to pull it shut when it rains.
        b.Cylinder(V(-0.09f, 0.44f, -0.05f), V(0.09f, 0.44f, -0.05f), 0.012f, 0.012f, 6, Palette.Metal);
        foreach (int side in Util.Sides) b.Cylinder(V(side * 0.09f, 0.44f, 0), V(side * 0.09f, 0.44f, -0.05f), 0.012f, 0.012f, 6, Palette.Metal);
        b.Transform = Matrix4x4.Identity;

        // Hinges, and bolts around the ring.
        foreach (int side in Util.Sides) b.Box(V(side * 0.16f, TurretTop + 0.05f, HatchZ + 0.42f), V(0.08f, 0.06f, 0.07f), Palette.DarkMetal);
        for (int i = 0; i < 12; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 12);
            b.Cylinder(V(sin * 0.37f, TurretTop + 0.05f, HatchZ + cos * 0.37f), V(sin * 0.37f, TurretTop + 0.06f, HatchZ + cos * 0.37f), 0.014f, 0.012f, 6, Palette.Metal);
        }
        // The periscope, for looking around the corner before saying hello.
        b.Cylinder(V(0.42f, TurretTop - 0.06f, 0.1f), V(0.42f, TurretTop + 0.08f, 0.1f), 0.075f, 0.07f, 12, Dark);
        b.Box(V(0.42f, TurretTop + 0.13f, 0.09f), V(0.17f, 0.1f, 0.12f), Paint);
        b.Box(V(0.42f, TurretTop + 0.185f, 0.08f), V(0.19f, 0.02f, 0.16f), Dark);
        b.Box(V(0.42f, TurretTop + 0.135f, 0.028f), V(0.13f, 0.06f, 0.01f), new(120, 190, 220, 255));

        // An aerial with a pennant.
        b.Cylinder(V(0.56f, 1.9f, 0.86f), V(0.62f, 2.95f, 1.0f), 0.018f, 0.009f, 6, Palette.DarkMetal);
        b.Blade(V(0.617f, 2.92f, 1.0f), V(0.6f, 2.7f, 0.97f), V(0.6f, 2.78f, 1.38f), V(0.602f, 2.8f, 1.38f), 0.014f, Hub);
    }

    /// <summary>What a polite tank takes along: a basket for a picnic, a blanket, tools and a rope to pull others out of the ditch.</summary>
    void Luggage(MeshBuilder b)
    {
        Color wicker = new(196, 148, 86, 255), weave = new(160, 114, 62, 255), red = new(214, 66, 62, 255);
        Vector3 basket = V(-0.62f, 1.3f, 1.62f);
        b.Frustum(basket, new(0.44f, 0.32f), new(0.5f, 0.38f), 0.2f, wicker);
        for (int i = 0; i < 2; i++) b.Box(basket + V(0, 0.06f + i * 0.08f, 0), V(0.475f + i * 0.02f, 0.02f, 0.355f + i * 0.02f), weave);
        b.Box(basket + V(0, 0.215f, 0), V(0.52f, 0.03f, 0.4f), weave);
        b.Box(basket + V(0.1f, 0.222f, 0), V(0.2f, 0.03f, 0.415f), red);
        for (int i = 0; i < 6; i++)
        {
            (float s0, float c0) = MathF.SinCos(MathF.PI * i / 6);
            (float s1, float c1) = MathF.SinCos(MathF.PI * (i + 1) / 6);
            b.Cylinder(basket + V(c0 * 0.2f, 0.22f + s0 * 0.16f, 0), basket + V(c1 * 0.2f, 0.22f + s1 * 0.16f, 0), 0.016f, 0.016f, 6, weave);
        }
        // The blanket is rolled up next to it.
        b.Cylinder(V(0.36f, 1.4f, 1.5f), V(0.86f, 1.4f, 1.5f), 0.1f, 0.1f, 12, red);
        foreach (float x in (float[])[0.46f, 0.76f]) b.Cylinder(V(x - 0.02f, 1.4f, 1.5f), V(x + 0.02f, 1.4f, 1.5f), 0.104f, 0.104f, 12, Palette.White);

        // A box with tools on the right mudguard and a shovel on the left one. The rope lies in front.
        b.Box(V(1.02f, 1.16f, 0.3f), V(0.26f, 0.16f, 0.7f), Dark);
        b.Box(V(1.02f, 1.245f, 0.3f), V(0.28f, 0.02f, 0.72f), Light);
        foreach (float z in (float[])[0.12f, 0.48f]) b.Box(V(1.155f, 1.2f, z), V(0.02f, 0.06f, 0.05f), Palette.Metal);
        b.Cylinder(V(-1.06f, 1.11f, -0.3f), V(-1.06f, 1.11f, 0.75f), 0.018f, 0.018f, 7, wicker);
        b.Box(V(-1.06f, 1.105f, -0.45f), V(0.17f, 0.02f, 0.32f), Palette.Metal);
        b.Box(V(-1.06f, 1.11f, 0.78f), V(0.12f, 0.03f, 0.03f), Palette.DarkMetal);
        foreach (int side in Util.Sides)
        {
            Vector3 hook = V(side * 0.62f, 1.18f, -1.3f), bend = V(side * 0.4f, 1.33f, -0.95f);
            b.Cylinder(hook, bend, 0.02f, 0.02f, 6, Palette.Metal);
            b.Cylinder(bend, V(0, 1.33f, -0.88f), 0.02f, 0.02f, 6, Palette.Metal);
            b.Cylinder(hook - V(0, 0.03f, 0), hook + V(0, 0.03f, 0), 0.035f, 0.035f, 8, Palette.DarkMetal);
        }
    }

    /// <summary>Painted onto the side of the turret.</summary>
    void Daisy(MeshBuilder b, int side, float y, float z, float radius)
    {
        // The turret is round: this is where its surface is at this place.
        float dz = z - TurretZ, reach = Util.Lerp(0.92f, 0.98f, (y - 1.36f) / 0.26f), x = MathF.Sqrt(reach * reach - dz * dz);
        Matrix4x4 place = Matrix4x4.CreateRotationY(MathF.Atan2(side * x, dz)) * Matrix4x4.CreateTranslation(side * x, y, z);
        Color petals = VehiclePaint.Readable(paint[PaintPart.Daisies], Paint);
        for (int i = 0; i < 7; i++)
        {
            b.Transform = Matrix4x4.CreateRotationZ(MathF.Tau * i / 7) * place;
            b.Ellipsoid(V(0, radius * 0.62f, 0), new(radius * 0.24f, radius * 0.38f, 0.02f), 5, 8, petals);
        }
        b.Transform = place;
        b.Ellipsoid(Vector3.Zero, new(radius * 0.3f, radius * 0.3f, 0.035f), 6, 10, Palette.Yellow);
        b.Transform = Matrix4x4.Identity;
    }

    void Barrel(MeshBuilder b)
    {
        Vector3 At(float t) => Vector3.Lerp(BarrelRoot, Muzzle, t);
        b.Cylinder(At(0f), At(0.36f), 0.15f, 0.14f, 14, Dark);
        b.Cylinder(At(0.34f), At(0.9f), 0.11f, 0.1f, 14, Paint);
        b.Cylinder(At(0.58f), At(0.66f), 0.135f, 0.135f, 14, Light);
        b.Cylinder(At(0.88f), At(0.998f), 0.17f, 0.17f, 14, Hub);
        b.Cylinder(At(0.92f), At(0.95f), 0.175f, 0.175f, 14, Palette.White);
        b.Cylinder(At(0.99f), At(1f), 0.115f, 0.115f, 14, Palette.Black);
    }

    void Controls(BikeShape shape)
    {
        MeshBuilder b = shape.Handlebar;
        b.Cylinder(V(-0.42f, 0.03f, 0.06f), V(0.42f, 0.03f, 0.06f), 0.014f, 0.014f, 8, Palette.Metal);
        foreach (int side in Util.Sides)
        {
            BikeParts.Controls(b, side, pots: 1, Hub, Palette.Metal);
            BikeParts.Cable(b, V(side * 0.235f, 0.03f, 0.035f), V(side * 0.16f, 0.03f, -0.02f), V(side * 0.05f, -0.07f, 0.0f), 0.007f, Palette.Black);
            b.Box(V(side * 0.05f, 0.03f, 0.06f), V(0.03f, 0.045f, 0.045f), Palette.DarkMetal);
        }
        // A bell. Whoever says thank you with a cannon should at least ring first.
        b.Ellipsoid(V(-0.187f, 0.052f, 0.06f), new(0.028f, 0.022f, 0.028f), 6, 12, Palette.Metal);
        b.Ellipsoid(V(-0.187f, 0.075f, 0.06f), new(0.008f, 0.006f, 0.008f), 4, 8, Palette.DarkMetal);
        BikeParts.Key(shape, V(0, 0.045f, 0.05f), Hub);
        Panel(new Dials(b, shape.DialFrame));

        Vector3 pivot = shape.SteeringPivot;
        shape.Body.Cylinder(V(0, TurretTop - 0.05f, pivot.Z + 0.3f), pivot + V(0, 0.03f, 0.03f), 0.04f, 0.03f, 8, Palette.DarkMetal);
        shape.AddMirrors(0.3f, -0.06f, 0.12f, Dark);
        Vase(b, Vector3.Transform(V(-0.202f, -0.1f, 0f), shape.DialFrame));
    }

    /// <summary>Everything on it is thick enough for gloves, and says what it is.</summary>
    void Panel(Dials dials)
    {
        Color steel = new(70, 78, 72, 255);
        dials.Solid(V(0, -0.043f, -0.022f), V(0.352f, 0.178f, 0.024f), Dark);
        dials.Solid(V(0, -0.043f, -0.012f), V(0.338f, 0.164f, 0.014f), steel);
        dials.Knob(Kmh.Middle, -0.034f, -0.006f, 0.077f, 0.077f, Dark);
        dials.Knob(Kmh.Middle, -0.03f, -0.0045f, 0.0725f, 0.0725f, steel);
        foreach (Gauge gauge in (Gauge[])[Kmh, Revs, Tea]) dials.Face(gauge, Dial, new(120, 128, 118, 255), rim: 0.008f, depth: 0.012f);
        dials.Marks(Kmh, 10f, 0.07f, 0.0014f, Pale);
        dials.Marks(Kmh, 50f, 0.15f, 0.0036f, Cream);
        dials.Numbers(Kmh, 100f, 0.0031f, Cream, reach: 0.66f);
        dials.Text("KM/H", V(0, -0.0155f, 0.0015f), 0.0017f, Pale);
        dials.Marks(Revs, 0.5f, 0.12f, 0.0016f, Pale);
        dials.Marks(Revs, 1f, 0.2f, 0.003f, Cream);
        dials.Numbers(Revs, 1f, 0.0028f, Cream, reach: 0.55f);
        dials.Zone(Revs, 3.6f, 4f, Palette.Red, 0.78f, 0.96f);
        dials.Text("REVS", V(Revs.Middle.X, Revs.Middle.Y - 0.024f, 0.0015f), 0.0019f, Pale);
        dials.Zone(Tea, 0f, 0.3f, new(96, 164, 236, 255), 0.74f, 0.94f);
        dials.Zone(Tea, 0.3f, 0.75f, new(120, 204, 96, 255), 0.74f, 0.94f);
        dials.Zone(Tea, 0.75f, 1f, Palette.Red, 0.74f, 0.94f);
        dials.Text("TEA", V(Tea.Middle.X, Tea.Middle.Y - 0.0225f, 0.0015f), 0.003f, Cream);
        foreach (Gauge gauge in (Gauge[])[Kmh, Revs, Tea]) dials.Hub(gauge, gauge.Radius * 0.13f, new(150, 156, 146, 255));
        dials.Lit(V(0, Kmh.Middle.Y - 0.043f, 0.0008f), V(0.024f, 0.029f, 0.002f), Palette.Black);
        foreach (int side in Util.Sides)
        {
            dials.Arrow(V(side * 0.16f, 0.032f, -0.0045f), side * 0.017f, new(30, 62, 40, 255));
            // Thick screws in all four corners.
            foreach (float y in (float[])[0.03f, -0.115f]) dials.Knob(new(side * 0.168f, y), -0.006f, -0.002f, 0.0055f, 0.005f, Palette.Metal, segments: 8);
        }
        // The lamp for the cannon, and how often it has said thank you.
        dials.Solid(V(-0.092f, -0.092f, -0.004f), V(0.136f, 0.03f, 0.008f), Palette.Black);
        dials.Solid(V(0.092f, -0.092f, -0.004f), V(0.136f, 0.03f, 0.008f), Palette.Black);
        dials.Text("THANKS", V(0.065f, -0.092f, 0.0005f), 0.0029f, Cream);
        // Switches with a guard each. What they do has been forgotten, but it was important.
        for (int i = 0; i < 6; i++)
        {
            float x = (i < 3 ? -0.13f : 0.07f) + i % 3 * 0.03f;
            dials.Knob(new(x, -0.118f), -0.006f, -0.001f, 0.0085f, 0.0085f, Palette.Metal, segments: 8);
            dials.Solid(V(x, -0.118f + (i % 2 == 0 ? 0.004f : -0.004f), 0.006f), V(0.005f, 0.007f, 0.02f), i is 1 or 5 ? Palette.Red : Palette.White);
        }
    }

    static void Show(Instruments show, BikeState now)
    {
        RideDetails live = show.Live;
        bool test = live.Awake < 1f, stands = now.Speed <= 0f;
        Color needle = new(255, 150, 50, 255);
        show.Point(Kmh, stands ? 0f : live.Speed * 3.6f, needle, 0.0085f, to: 0.8f);
        show.Point(Revs, stands ? 0f : live.Revs * 3.6f, needle, 0.0065f, to: 0.8f);
        show.Point(Tea, live.Warmth, needle, 0.0065f, to: 0.7f);
        show.Number(now.Gear + 1, V(0, Kmh.Middle.Y - 0.043f, 0.003f), 0.0044f, 0f, live.ShiftAdvice != 0 ? Palette.Orange : Palette.White);
        foreach (int side in Util.Sides)
            if (test || live.BlinkOn && live.Turning == side) show.Lamp(V(side * 0.151f, 0.032f, -0.003f), V(0.018f, 0.012f, 0.004f), Palette.Green);
        if (test || live.Fuel < 0.1f) show.Lamp(V(-0.088f, 0.032f, -0.003f), V(0.018f, 0.012f, 0.004f), Palette.Red);
        bool ready = live.Loaded >= 1f;
        show.Lamp(V(-0.092f, -0.092f, 0.0005f), V(0.128f, 0.023f, 0.002f), ready ? new(70, 190, 86, 255) : new(214, 126, 34, 255));
        show.Word(ready ? "READY" : "RELOADING", V(-0.092f, -0.092f, 0.0025f), 0.0032f, new(20, 24, 22, 255));
        // Three digits like on an old counter.
        int thanks = Math.Min(live.Hits, 999);
        for (int i = 0; i < 3; i++, thanks /= 10) show.Number(thanks % 10, V(0.151f - i * 0.016f, -0.092f, 0.0015f), 0.0038f, 0f, Palette.White);
    }

    /// <summary>Real daisies in a real vase, because the painted ones do not smell of anything.</summary>
    void Vase(MeshBuilder b, Vector3 foot)
    {
        Color china = new(120, 176, 226, 255), petals = paint[PaintPart.Daisies];
        b.Cylinder(foot, foot + V(0, 0.04f, 0), 0.013f, 0.021f, 10, china);
        b.Cylinder(foot + V(0, 0.04f, 0), foot + V(0, 0.06f, 0), 0.021f, 0.012f, 10, china);
        b.Cylinder(foot + V(0, 0.06f, 0), foot + V(0, 0.066f, 0), 0.013f, 0.015f, 10, Palette.White);
        foreach (var (x, high, z) in new[] { (-0.022f, 0.105f, 0.01f), (0.018f, 0.112f, -0.004f), (0.0f, 0.092f, 0.026f) })
        {
            Vector3 flower = foot + V(x, high, z);
            b.Cylinder(foot + V(0, 0.06f, 0), flower, 0.0022f, 0.0022f, 4, DarkGreen);
            b.Transform = Matrix4x4.CreateRotationX(0.9f) * Matrix4x4.CreateTranslation(flower);
            for (int i = 0; i < 6; i++)
            {
                (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 6);
                b.Ellipsoid(V(sin * 0.012f, 0, cos * 0.012f), V(0.0062f, 0.002f, 0.0062f), 4, 6, petals);
            }
            b.Ellipsoid(V(0, 0.002f, 0), V(0.0062f, 0.004f, 0.0062f), 4, 7, Palette.Yellow);
            b.Transform = Matrix4x4.Identity;
        }
    }

    /// <summary>Glued to the turret for good luck.</summary>
    void Duck(MeshBuilder b, Vector3 at)
    {
        Color duck = paint[PaintPart.Duck];
        b.Ellipsoid(at + V(0, 0.07f, 0), new(0.1f, 0.08f, 0.13f), 7, 10, duck);
        b.Ellipsoid(at + V(0, 0.18f, -0.07f), new(0.07f, 0.07f, 0.07f), 7, 10, duck);
        b.Ellipsoid(at + V(0, 0.165f, -0.145f), new(0.045f, 0.015f, 0.035f), 5, 8, Palette.Orange);
        b.Ellipsoid(at + V(0, 0.1f, 0.12f), new(0.04f, 0.03f, 0.05f), 5, 7, duck);
        foreach (int side in Util.Sides) b.Ellipsoid(at + V(side * 0.035f, 0.2f, -0.125f), new(0.013f, 0.016f, 0.011f), 4, 6, VehiclePaint.Readable(Palette.Black, duck));
    }
}
