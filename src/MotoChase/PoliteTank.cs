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

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static BikeShape Create(VehiclePaint paint) => new PoliteTank(paint).Build();

    BikeShape Build()
    {
        Vector3 lamp = BikeType.Of(BikeKind.Tank).Lamp;
        var shape = new BikeShape
        {
            SteeringPivot = V(0, 2.03f, -0.42f),
            DialFrame = Matrix4x4.CreateRotationX(-0.6f) * Matrix4x4.CreateTranslation(0, 0.085f, -0.1f),
            LightIndicator = V(0.077f, -0.036f, 0.004f),
            MirrorCenter = V(0.46f, 0.27f, -0.02f),
            MirrorsOnFairing = true,
            Lamps = (b, color) =>
            {
                foreach (int side in Util.Sides) b.Ellipsoid(MeshBuilder.Mirror(lamp, side), new(0.13f, 0.13f, 0.06f), 6, 14, color);
            },
        };
        MeshBuilder b = shape.Body;
        Hull(b, lamp);
        foreach (int side in Util.Sides) Tracks(b, side);
        Turret(b);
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
            b.Glow = true;
            b.Box(V(side * 0.75f, 1.14f, 2.66f), V(0.2f, 0.09f, 0.05f), Palette.Red);
            b.Glow = false;
            // Hooks at the front that look like the corners of a smile.
            b.Cylinder(V(side * 0.34f, 0.72f, -1.62f), V(side * 0.46f, 0.82f, -1.61f), 0.035f, 0.035f, 7, Light);
        }
        b.Cylinder(V(-0.34f, 0.72f, -1.62f), V(0.34f, 0.72f, -1.62f), 0.035f, 0.035f, 7, Light);
        // Number plate at the back.
        b.Box(V(0, 0.82f, 2.775f), V(0.72f, 0.2f, 0.03f), Palette.White);
        VehicleModels.PixelText(b, "SORRY", V(0, 0.82f, 2.79f), 0.026f, Palette.Black, 0.02f);
    }

    /// <summary>One track with its wheels, drawn as a flat loop with links all around.</summary>
    void Tracks(MeshBuilder b, int side)
    {
        const float middle = (TrackInside + TrackOutside) / 2, width = TrackOutside - TrackInside;
        Color track = paint[PaintPart.Tracks], link = paint.Shade(PaintPart.Tracks, new(84, 87, 98, 255));
        Color wheel = paint[PaintPart.Wheels], edge = paint.Shade(PaintPart.Wheels, DarkGreen);
        Vector2[] loop = [new(-1.36f, 0.05f), new(2.2f, 0.05f), new(2.62f, 0.3f), new(2.76f, 0.6f), new(2.58f, 0.86f), new(2.2f, 0.95f), new(-1.3f, 0.95f), new(-1.62f, 0.82f), new(-1.74f, 0.58f), new(-1.66f, 0.3f)];
        b.Plate(loop, side * TrackInside, side * (TrackOutside - 0.03f), track);
        const float spacing = 0.17f;
        float rest = 0f;
        for (int i = 0; i < loop.Length; i++)
        {
            Vector2 from = loop[i], to = loop[(i + 1) % loop.Length], way = Vector2.Normalize(to - from);
            float length = Vector2.Distance(from, to), at = rest;
            for (; at < length; at += spacing)
            {
                Vector2 p = from + way * at;
                b.Transform = Matrix4x4.CreateRotationX(-MathF.Atan2(way.Y, way.X)) * Matrix4x4.CreateTranslation(side * middle, p.Y, p.X);
                b.Box(Vector3.Zero, V(width, 0.07f, 0.09f), link);
            }
            rest = at - length;
        }
        b.Transform = Matrix4x4.Identity;

        for (int i = 0; i < 5; i++) Disc(-1.0f + i * 0.72f, 0.36f, 0.29f);
        Disc(-1.42f, 0.62f, 0.2f);
        Disc(2.46f, 0.62f, 0.2f);

        void Disc(float z, float y, float radius)
        {
            b.Cylinder(V(side * 1.1f, y, z), V(side * (TrackOutside - 0.005f), y, z), radius, radius, 16, edge);
            b.Cylinder(V(side * 1.1f, y, z), V(side * TrackOutside, y, z), radius * 0.72f, radius * 0.72f, 14, wheel);
            b.Cylinder(V(side * 1.1f, y, z), V(side * (TrackOutside + 0.02f), y, z), radius * 0.36f, radius * 0.3f, 10, Hub);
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
        b.Transform = Matrix4x4.Identity;

        // An aerial with a pennant.
        b.Cylinder(V(0.56f, 1.9f, 0.86f), V(0.62f, 2.95f, 1.0f), 0.018f, 0.009f, 6, Palette.DarkMetal);
        b.Blade(V(0.617f, 2.92f, 1.0f), V(0.6f, 2.7f, 0.97f), V(0.6f, 2.78f, 1.38f), V(0.602f, 2.8f, 1.38f), 0.014f, Hub);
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
            b.Cylinder(V(side * 0.27f, 0.03f, 0.06f), V(side * 0.42f, 0.03f, 0.06f), 0.022f, 0.022f, 10, Palette.Tyre);
            b.Cylinder(V(side * 0.42f, 0.03f, 0.06f), V(side * 0.44f, 0.03f, 0.06f), 0.026f, 0.024f, 10, Hub);
        }
        // A bell. Whoever says thank you with a cannon should at least ring first.
        b.Ellipsoid(V(0.2f, 0.06f, 0.05f), new(0.034f, 0.026f, 0.034f), 6, 12, Palette.Metal);
        b.Transform = shape.DialFrame;
        b.Box(V(0, 0, -0.018f), V(0.25f, 0.14f, 0.03f), Dark);
        b.Box(V(0, 0, -0.006f), V(0.236f, 0.128f, 0.01f), Palette.Black);
        b.Glow = true;
        b.Box(V(0, 0, -0.001f), V(0.216f, 0.108f, 0.004f), new(20, 24, 34, 255));
        b.Box(V(0, 0.041f, 0.0015f), V(0.2f, 0.017f, 0.002f), new(48, 56, 74, 255));
        b.Glow = false;
        b.Transform = Matrix4x4.Identity;

        Vector3 pivot = shape.SteeringPivot;
        shape.Body.Cylinder(V(0, TurretTop - 0.05f, pivot.Z + 0.3f), pivot + V(0, 0.03f, 0.03f), 0.04f, 0.03f, 8, Palette.DarkMetal);
        shape.AddMirrors(0.3f, -0.06f, 0.12f, Dark);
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
