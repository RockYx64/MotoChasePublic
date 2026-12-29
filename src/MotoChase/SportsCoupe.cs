using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The sports coupe from the shop: a long bonnet with a dome, a low carbon roof, wide arches and a mouth full of teeth.
/// It has gills, a fin and a cup for taking part, so nobody mistakes it for a car from a real maker.
/// This file has its shape, <c>SportsCoupeBody.cs</c> what is on it, and <c>SportsCoupeCabin.cs</c> what is inside.
/// </summary>
sealed partial class SportsCoupe(VehiclePaint paint)
{
    static readonly Color Berry = new(222, 30, 108, 255), Carbon = new(40, 41, 48, 255), Gloss = new(28, 29, 35, 255), Bronze = new(196, 146, 92, 255);
    static readonly Color Mint = new(38, 222, 190, 255), Plum = new(94, 54, 116, 255), Steel = new(176, 181, 190, 255), Dark = new(17, 17, 22, 255);
    static readonly Color Window = new(48, 58, 74, 105);

    public static readonly PaintJob[] Parts =
    [
        new(PaintPart.Primary, Berry), new(PaintPart.Secondary, Carbon), new(PaintPart.Roof, Carbon), new(PaintPart.Trim, Gloss),
        new(PaintPart.Rims, Bronze), new(PaintPart.Calipers, Mint), new(PaintPart.Seats, Plum), new(PaintPart.Stitching, Mint),
    ];

    Color Paint { get; } = paint[PaintPart.Primary];
    /// <summary>For folds, and for the gaps around doors and bonnet.</summary>
    Color DarkPaint { get; } = paint.Shade(PaintPart.Primary, new(170, 20, 84, 255));
    Color Gap { get; } = paint.Shade(PaintPart.Primary, new(84, 10, 42, 255));
    /// <summary>Splitter, sills, diffuser and the lip on the boot.</summary>
    Color Aero { get; } = paint[PaintPart.Secondary];
    Color Trim { get; } = paint[PaintPart.Trim];
    Color Thread { get; } = paint[PaintPart.Stitching];

    /// <summary>The driver sits on the left.</summary>
    const float DriverX = -0.36f;
    const float FrontAxle = -1.47f, RearAxle = 1.38f, WheelRadius = 0.345f, ArchRadius = 0.392f, WheelX = 0.812f;
    /// <summary>The hole for a wheel in the skin of the sides. A bit bigger than the arch above it, or its corners would show below that.</summary>
    const float HoleRadius = ArchRadius + 0.008f;
    /// <summary>The corners of the car, where the front and the rear meet the sides.</summary>
    const float CornerX = 0.79f, FrontCorner = -2.2f, RearCorner = 2.18f;
    const float Sill = 0.2f;
    /// <summary>Where the bonnet ends, where the roof begins and ends, and where the boot begins.</summary>
    const float Cowl = -0.96f, RoofFront = -0.31f, RoofRear = 1.02f, Boot = 1.74f;

    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static Vector2 P(float u, float v) => new(u, v);

    /// <summary>A soft line through some points, for the shape of the body.</summary>
    static float Line(float at, params ReadOnlySpan<Vector2> points)
    {
        if (at <= points[0].X) return points[0].Y;
        if (at >= points[^1].X) return points[^1].Y;
        int i = 0;
        while (at > points[i + 1].X) i++;
        float length = points[i + 1].X - points[i].X, t = (at - points[i].X) / length;
        float from = Slope(points, i) * length, to = Slope(points, i + 1) * length;
        return Util.Lerp(points[i].Y, points[i + 1].Y, t * t * (3f - 2f * t)) + t * (1f - t) * ((1f - t) * from - t * to);

        static float Slope(ReadOnlySpan<Vector2> p, int i)
        {
            Vector2 a = p[Math.Max(i - 1, 0)], c = p[Math.Min(i + 1, p.Length - 1)];
            return (c.Y - a.Y) / (c.X - a.X);
        }
    }

    /// <summary>Places between two values, both included.</summary>
    static float[] Steps(float from, float to, int count) => [.. Enumerable.Range(0, count + 1).Select(i => Util.Lerp(from, to, (float)i / count))];

    /// <summary>How high the sides reach: the edge of the bonnet, the windows and the boot.</summary>
    static float Belt(float z) =>
        Line(z, P(FrontCorner, 0.7f), P(-1.9f, 0.79f), P(-1.45f, 0.862f), P(Cowl, 0.908f), P(0f, 0.925f), P(0.9f, 0.95f), P(1.4f, 0.972f), P(1.9f, 0.975f), P(RearCorner, 0.962f));

    /// <summary>Half the width of the body at a height. Between the axles it has a waist, and the doors are hollow below the crease.</summary>
    static float SideX(float z, float y)
    {
        float wide = Line(z, P(FrontCorner, CornerX), P(-1.95f, 0.868f), P(-1.5f, 0.897f), P(-0.8f, 0.892f), P(0.1f, 0.888f), P(0.9f, 0.905f), P(1.45f, 0.915f), P(1.9f, 0.885f), P(RearCorner, CornerX));
        float t = (y - Sill) / (Belt(z) - Sill);
        float fold = Line(t, P(0f, -0.05f), P(0.1f, -0.016f), P(0.32f, -0.036f), P(0.56f, -0.018f), P(0.74f, 0f), P(0.86f, -0.012f), P(1f, -0.05f));
        return wide + fold * Util.SmoothStep((z - FrontCorner) / 0.4f) * Util.SmoothStep((RearCorner - z) / 0.35f);
    }

    static float FrontZ(float x, float y)
    {
        float round = Line(x, P(0f, -2.385f), P(0.35f, -2.365f), P(0.62f, -2.3f), P(CornerX, FrontCorner));
        float nose = Line(y, P(Sill, 0.05f), P(0.3f, 0.02f), P(0.48f, 0f), P(0.6f, 0.022f), P(0.75f, 0.085f));
        return round + nose * (1f - MathF.Pow(x / CornerX, 4f));
    }

    static float RearZ(float x, float y)
    {
        float round = Line(x, P(0f, 2.33f), P(0.4f, 2.315f), P(0.66f, 2.26f), P(CornerX, RearCorner));
        float tail = Line(y, P(Sill, -0.03f), P(0.36f, 0.012f), P(0.55f, 0.04f), P(0.66f, 0.024f), P(0.74f, -0.036f), P(0.9f, -0.02f), P(1f, 0.02f));
        return round + tail * (1f - MathF.Pow(x / CornerX, 4f));
    }

    /// <summary>The upper edge of the front and of the rear.</summary>
    static float NoseTop(float x) => Belt(FrontCorner) + 0.045f * (1f - x * x / (CornerX * CornerX));
    static float TailTop(float x) => Belt(RearCorner) + 0.026f * (1f - x * x / (CornerX * CornerX));

    /// <summary>The edge of the roof from the foot of the windscreen to the boot, on the right side.</summary>
    static Vector3 Arch(float z) => V(
        Line(z, P(Cowl, 0.775f), P(RoofFront, 0.6f), P(0.2f, 0.592f), P(0.7f, 0.585f), P(RoofRear, 0.58f), P(1.4f, 0.62f), P(Boot, 0.69f)),
        Line(z, P(Cowl, 0.918f), P(-0.62f, 1.137f), P(RoofFront, 1.31f), P(0.15f, 1.358f), P(0.6f, 1.34f), P(RoofRear, 1.262f), P(1.4f, 1.12f), P(Boot, 0.99f)), z);

    /// <summary>Doors, wings and sills: along the car and up.</summary>
    static readonly Surface Side = new((z, y) => V(SideX(z, y), y, z), V(0, 0.5f, 0));
    /// <summary>Across the car and up.</summary>
    static readonly Surface Nose = new((x, y) => V(x, y, FrontZ(x, y)), V(0, 0.4f, 0));
    static readonly Surface Back = new((x, y) => V(x, y, RearZ(x, y)), V(0, 0.5f, 0));
    /// <summary>From the middle (0) to the edge (1), and from the nose to the windscreen.</summary>
    static readonly Surface Bonnet = new(OnBonnet, V(0, 0.3f, -1.5f));
    /// <summary>The same way across, and from the rear window to the lip.</summary>
    static readonly Surface Deck = new(OnDeck, V(0, 0.3f, 1.9f));
    /// <summary>The same way across, and from the windscreen to the rear window.</summary>
    static readonly Surface Top = new((u, z) => Vaulted(u, z, 0.045f) + V(0, Bubble(u, z), 0), V(0, 0.8f, 0.3f));
    /// <summary>Next to the windows: along the car, and from the belt (0) to the edge of the roof (1).</summary>
    static readonly Surface Flank = new((z, t) => Vector3.Lerp(Shoulder(z), Arch(z), t), V(0, 1f, 0.3f));

    static Vector3 Shoulder(float z) => V(SideX(z, Belt(z)) - 0.04f, Belt(z), z);

    /// <summary>The roof has a bubble above each seat, as if there was ever a helmet in it.</summary>
    static float Bubble(float u, float z)
    {
        float across = MathF.Sin(MathF.PI * MathF.Sqrt(u)), along = Util.SmoothStep((z - RoofFront) / 0.3f) * Util.SmoothStep((RoofRear - z) / 0.5f);
        return 0.022f * across * across * along;
    }

    static Vector3 Vaulted(float u, float z, float height)
    {
        Vector3 edge = Arch(z);
        return V(u * edge.X, edge.Y + height * (1f - u * u), z);
    }

    /// <summary>The shares of the bonnet at which its dome begins to fall and at which it is flat again.</summary>
    const float DomeTop = 0.4f, DomeFoot = 0.5f;

    /// <summary>How far to the side a share of the bonnet is. The dome gets narrower towards the nose.</summary>
    static float BonnetX(float u, float t)
    {
        float z = Util.Lerp(FrontCorner, Cowl, t), half = Util.Lerp(0.2f, 0.33f, t), foot = half + Util.Lerp(0.04f, 0.07f, t);
        return u <= DomeTop ? half * u / DomeTop : u <= DomeFoot ? Util.Lerp(half, foot, (u - DomeTop) / (DomeFoot - DomeTop))
            : Util.Lerp(foot, SideX(z, Belt(z)), (u - DomeFoot) / (1f - DomeFoot));
    }

    static Vector3 OnBonnet(float u, float t)
    {
        float z = Util.Lerp(FrontCorner, Cowl, t), x = BonnetX(u, t), share = x / SideX(z, Belt(z)), nose = BonnetX(u, 0f);
        float dome = 0.03f * Math.Clamp((DomeFoot - u) / (DomeFoot - DomeTop), 0f, 1f) * Util.SmoothStep(t / 0.35f);
        float front = NoseTop(nose), back = Belt(z) + 0.034f * (1f - share * share);
        return V(x, Util.Lerp(front, back, Util.SmoothStep(t / 0.12f)) + dome, Util.Lerp(FrontZ(nose, front), Cowl, t));
    }

    static Vector3 OnDeck(float u, float t)
    {
        float z = Util.Lerp(Boot, RearCorner, t), side = SideX(z, Belt(z)) * u, end = TailTop(u * CornerX);
        return V(side, Util.Lerp(Belt(z) + 0.02f * (1f - u * u), end, t), Util.Lerp(Boot, RearZ(u * CornerX, end), t));
    }

    public static BikeShape Create(VehiclePaint paint) => new SportsCoupe(paint).Build();

    BikeShape Build()
    {
        const float tilt = -0.38f;
        var shape = new BikeShape
        {
            SteeringPivot = V(0, 0.826f, -0.5f),
            Turn = steer => Matrix4x4.CreateRotationZ(-steer * 6f) * Matrix4x4.CreateRotationX(tilt) * Matrix4x4.CreateTranslation(DriverX, 0, 0),
            Grips =
            [
                new(new(-0.184f, 0.03f, 0f), 1.3f, V(DriverX - 0.33f, 0.62f, 0.1f)),
                new(new(0.184f, 0.03f, 0f), -1.3f, V(DriverX + 0.33f, 0.62f, 0.1f)),
            ],
            DialFrame = Matrix4x4.CreateRotationX(-0.3f) * Matrix4x4.CreateTranslation(DriverX, 0.031f, -0.122f),
            DialOnBody = true,
            LightIndicator = V(-0.078f, 0.026f, 0.004f),
            MirrorCenter = V(0.985f, 0.159f, -0.36f),
            MirrorsOnFairing = true,
            InnerMirror = V(-0.1f, 0.408f, 0.07f),
            Lamps = Lights,
            Display = Instruments,
            Exhausts = [.. from side in Util.Sides from x in Pipes select V(side * x, PipeY, PipeEnd(x))],
        };
        Skins(shape.Body);
        Windows(shape);
        Face(shape.Body);
        Flanks(shape.Body);
        Tail(shape);
        foreach (int side in Util.Sides)
            foreach (float z in (float[])[FrontAxle, RearAxle])
            {
                Fender(shape.Body, side, z);
                Wheel(shape, side, z);
            }
        shape.AddMirrors(0.83f, 0.104f, -0.33f, Aero);
        Cabin(shape);
        return shape;
    }
}
