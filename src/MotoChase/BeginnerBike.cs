using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The bike everybody starts with: small, red, without any fairing.</summary>
static class BeginnerBike
{
    public static readonly PaintJob[] Parts =
    [
        new(PaintPart.Primary, Palette.BikePaint), new(PaintPart.Secondary, Palette.BikePaint, FollowsBody: true), new(PaintPart.Accent, Palette.White),
        new(PaintPart.Rims, Palette.Yellow), new(PaintPart.Engine, Palette.DarkMetal), new(PaintPart.Seat, Palette.Black),
    ];

    public static BikeShape Create(VehiclePaint paint)
    {
        Vector3 lamp = BikeType.Of(BikeKind.Cc200).Lamp;
        var shape = new BikeShape
        {
            SteeringPivot = new(0, 1.05f, -0.5f),
            DialFrame = Matrix4x4.CreateRotationX(-0.43f) * Matrix4x4.CreateTranslation(0, 0.085f, -0.13f),
            DialRange = 260f,
            LightIndicator = new(0.118f, -0.02f, -0.003f),
            MirrorCenter = new(0.455f, 0.235f, -0.01f),
            Lamps = (b, color) => b.Ellipsoid(lamp, new(0.09f, 0.08f, 0.05f), 6, 12, color),
        };
        Body(shape.Body, paint);
        MeshBuilder bar = shape.Handlebar;
        bar.Cylinder(new(-0.4f, 0.03f, 0.06f), new(0.4f, 0.03f, 0.06f), 0.014f, 0.014f, 8, Palette.Metal);
        foreach (int side in Util.Sides)
        {
            bar.Cylinder(new(side * 0.27f, 0.03f, 0.06f), new(side * 0.42f, 0.03f, 0.06f), 0.022f, 0.022f, 10, Palette.Tyre);
            bar.Cylinder(new(side * 0.25f, 0.035f, 0.02f), new(side * 0.41f, 0.02f, -0.02f), 0.007f, 0.007f, 6, Palette.Metal);
        }
        shape.AddMirrors(0.25f, 0.03f, 0.03f, Palette.Tyre);
        shape.AddDial();
        return shape;
    }

    static void Body(MeshBuilder b, VehiclePaint paint)
    {
        Color primary = paint[PaintPart.Primary], secondary = paint[PaintPart.Secondary], engine = paint[PaintPart.Engine];
        foreach (var (z, w) in new[] { (-0.76f, 0.13f), (0.7f, 0.19f) })
        {
            b.Cylinder(new(-w / 2, 0.33f, z), new(w / 2, 0.33f, z), 0.33f, 0.33f, 18, Palette.Tyre);
            b.Cylinder(new(-w / 2 - 0.01f, 0.33f, z), new(w / 2 + 0.01f, 0.33f, z), 0.2f, 0.2f, 12, paint[PaintPart.Rims]);
            b.Cylinder(new(-w / 2 - 0.02f, 0.33f, z), new(w / 2 + 0.02f, 0.33f, z), 0.1f, 0.1f, 10, engine);
        }
        foreach (int side in Util.Sides)
        {
            b.Cylinder(new(side * 0.11f, 0.33f, -0.76f), new(side * 0.12f, 1.0f, -0.5f), 0.032f, 0.032f, 8, Palette.Metal);
            b.Cylinder(new(side * 0.13f, 0.33f, 0.7f), new(side * 0.12f, 0.5f, 0.15f), 0.035f, 0.045f, 8, engine);
            b.Box(new(side * 0.2f, 0.36f, 0.3f), new(0.12f, 0.04f, 0.06f), Palette.Metal);
        }
        b.Frustum(new(0, 0.62f, -0.78f), new(0.16f, 0.5f), new(0.13f, 0.34f), 0.08f, secondary);
        b.Box(new(0, 0.48f, 0.0f), new(0.36f, 0.36f, 0.5f), engine);
        for (int i = 0; i < 4; i++) b.Box(new(0, 0.4f + i * 0.07f, -0.02f), new(0.41f, 0.025f, 0.44f), Palette.Metal);
        b.Frustum(new(0, 0.7f, -0.16f), new(0.32f, 0.62f), new(0.2f, 0.4f), 0.26f, primary, topShift: new(0, -0.05f));
        b.Box(new(0, 0.965f, -0.21f), new(0.06f, 0.012f, 0.4f), paint[PaintPart.Accent]);
        b.Cylinder(new(0, 0.955f, -0.26f), new(0, 0.985f, -0.26f), 0.045f, 0.04f, 10, Palette.Metal);
        b.Frustum(new(0, 0.76f, 0.38f), new(0.28f, 0.56f), new(0.24f, 0.5f), 0.1f, paint[PaintPart.Seat]);
        b.Frustum(new(0, 0.76f, 0.78f), new(0.24f, 0.34f), new(0.12f, 0.26f), 0.16f, secondary, topShift: new(0, 0.05f));
        b.Cylinder(new(0.2f, 0.36f, 0.05f), new(0.25f, 0.56f, 0.9f), 0.05f, 0.075f, 10, Palette.Metal);
        // Headlight cowl.
        b.Frustum(new(0, 0.84f, -0.76f), new(0.26f, 0.16f), new(0.32f, 0.2f), 0.22f, primary, topShift: new(0, 0.05f));
        b.Glow = true;
        b.Box(new(0, 0.85f, 0.97f), new(0.16f, 0.05f, 0.03f), Palette.Red);
        b.Glow = false;
    }
}
