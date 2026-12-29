using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What every motorbike has, whatever it looks like otherwise: wheels, a chain and everything on the handlebar.</summary>
static class BikeParts
{
    static readonly Color Groove = new(24, 24, 28, 255), Embers = new(255, 92, 22, 255), Fluid = new(196, 146, 58, 255);
    static readonly Color Steel = new(150, 156, 166, 255), ChainLink = new(120, 116, 108, 255);

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>A wheel that rolls, with five spokes and brake discs on both sides.</summary>
    /// <param name="ring">The colour of the edge of the rim.</param>
    /// <param name="disc">How big the brake disc is, as a share of the radius. The rear wheel only has one, on the right.</param>
    /// <param name="twin">Every spoke is split into two thin ones.</param>
    public static void Wheel(BikeShape shape, float z, float radius, float width, Color rim, Color ring, float disc, bool twin)
    {
        bool front = z < 0f;
        MeshBuilder b = shape.Roll(V(0, radius, z), radius, steers: front);
        Roller wheel = shape.Rollers[^1];
        float half = width / 2, flat = width * 0.2f;
        b.Cylinder(V(-half, 0, 0), V(-flat, 0, 0), radius * 0.88f, radius, 25, Palette.Tyre);
        b.Cylinder(V(-flat, 0, 0), V(flat, 0, 0), radius, radius, 25, Palette.Tyre, caps: false);
        b.Cylinder(V(flat, 0, 0), V(half, 0, 0), radius, radius * 0.88f, 25, Palette.Tyre);
        Color behind = VehiclePaint.BehindRim(rim);
        const int spokes = 5;
        // Two grooves per spoke: with more of them the tyre would seem to turn backwards.
        for (int i = 0; i < spokes * 2; i++)
        {
            b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * (i / 2 * 5 + i % 2 + 0.25f) / 25);
            foreach (int side in Util.Sides)
            {
                float top = radius * 0.9925f + 0.0006f, edge = top * 0.92f;
                b.QuadOut(V(0, top, -0.028f), V(0, top, -0.016f), V(side * flat, top, -0.004f), V(side * flat, top, -0.016f), Vector3.Zero, Groove);
                b.QuadOut(V(side * flat, top, -0.016f), V(side * flat, top, -0.004f), V(side * half * 0.8f, edge, 0.026f), V(side * half * 0.8f, edge, 0.014f), Vector3.Zero, Groove);
            }
        }
        b.Transform = Matrix4x4.Identity;

        foreach (int side in Util.Sides)
        {
            Vector3 way = Vector3.UnitX * side;
            Vector3 Out(float sticksOut) => way * (half + sticksOut);
            bool braked = front || side > 0;
            float inner = braked ? radius * disc : radius * 0.2f;
            b.Cylinder(Out(-0.01f), Out(0.004f), radius * 0.75f, radius * 0.75f, 20, ring);
            b.Ring(Out(0.0055f), way, 0f, radius * 0.69f, 20, behind);
            for (int i = 0; i < spokes; i++)
            {
                b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / spokes) * Matrix4x4.CreateTranslation(Out(0.004f));
                foreach (int part in twin ? Util.Sides : [0])
                {
                    // Their ends carry the colour of the ring, so one can see dark spokes turning, too.
                    if (twin)
                        b.Frustum(V(0, radius * 0.5f, part * (0.014f + radius * 0.084f)), new(0.018f, 0.026f), new(0.0142f, 0.026f), radius * 0.22f, ring,
                            topShift: new(0, part * radius * 0.046f));
                    b.Frustum(V(0, radius * 0.1f, part * 0.014f), new(0.02f, twin ? 0.026f : 0.06f), new(0.012f, twin ? 0.02f : 0.036f), radius * 0.62f, rim,
                        topShift: new(0, part * radius * 0.13f));
                }
                b.Transform = Matrix4x4.Identity;
            }
            Blur(wheel.Blur, Out(0.0165f), way, inner, radius * 0.73f, Util.Mix(behind, rim, 0.42f));
            if (braked)
            {
                b.Cylinder(Out(0.012f), Out(0.02f), radius * disc, radius * disc, 24, Steel);
                b.Ring(Out(0.0215f), way, 0f, radius * disc * 0.6f, 16, behind);
                for (int i = 0; i < 10; i++)
                {
                    // Holes against the heat in groups, and the bolts that hold the disc.
                    (float sin, float cos) = MathF.SinCos(MathF.Tau * (i / 2 + (i % 2) * 0.3f) / spokes);
                    Vector3 reach = V(0, cos, sin) * radius * disc;
                    b.Ring(Out(0.0215f) + reach * (i % 2 == 0 ? 0.74f : 0.88f), way, 0f, 0.0085f, 6, Groove);
                    if (i % 2 == 0) b.Cylinder(Out(0.02f) + reach * 0.52f, Out(0.026f) + reach * 0.52f, 0.009f, 0.007f, 6, rim);
                }
                wheel.Blur.Ring(Out(0.0225f), way, radius * disc * 0.62f, radius * disc, 24, Util.Mix(Steel, Groove, 0.12f));
                wheel.Hot.Glow = true;
                wheel.Hot.Ring(Out(0.0235f), way, radius * disc * 0.62f, radius * disc, 24, Embers);
            }
            b.Cylinder(Out(0f), Out(0.028f), radius * 0.13f, radius * 0.11f, 12, Palette.DarkMetal);
            b.Cylinder(Out(0.028f), Out(0.036f), radius * 0.06f, radius * 0.05f, 6, Palette.Metal);
        }
    }

    /// <summary>What spokes look like at speed: a ring in their colour, with two pale streaks that show that it turns.</summary>
    public static void Blur(MeshBuilder b, Vector3 center, Vector3 way, float inner, float outer, Color color) =>
        b.Ring(center, way, inner, outer, 30, color, shade: angle => Util.Mix(color, Palette.White, 0.11f * MathF.Pow(MathF.Cos(angle), 8f)));

    /// <summary>From the engine to the rear wheel, on the left side.</summary>
    /// <param name="front">The middle of the small sprocket.</param>
    public static void Chain(MeshBuilder b, Vector3 front, Vector3 rear, float small, float big, Color guard)
    {
        b.Cylinder(rear - V(0.006f, 0, 0), rear + V(0.006f, 0, 0), big, big, 18, Steel);
        b.Ring(rear - V(0.0075f, 0, 0), -Vector3.UnitX, 0f, big * 0.72f, 14, Palette.DarkMetal);
        Vector3 along = Vector3.Normalize(rear - front), up = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX));
        if (up.Y < 0f) up = -up;
        Vector3 topFront = front + up * small, topRear = rear + up * big, lowFront = front - up * small, lowRear = rear - up * big;
        b.Cylinder(topFront, topRear, 0.0105f, 0.0105f, 4, ChainLink);
        b.Cylinder(lowFront, Vector3.Lerp(lowFront, lowRear, 0.5f) - up * 0.012f, 0.0105f, 0.0105f, 4, ChainLink);
        b.Cylinder(Vector3.Lerp(lowFront, lowRear, 0.5f) - up * 0.012f, lowRear, 0.0105f, 0.0105f, 4, ChainLink);
        Vector3 start = topFront + up * 0.02f, end = Vector3.Lerp(topFront, topRear, 0.9f) + up * 0.02f, wide = V(0.022f, 0, 0);
        b.Blade(start - wide, end - wide, end + wide, start + wide, 0.008f, guard);
    }

    /// <summary>Grip, lever, switches and, for the brakes, a pot of fluid. Measured like the rest of the handlebar.</summary>
    /// <param name="pots">1 has a pot only on the right, 2 on both sides.</param>
    public static void Controls(MeshBuilder b, int side, int pots, Color weight, Color lever)
    {
        b.Cylinder(V(side * 0.27f, 0.03f, 0.06f), V(side * 0.42f, 0.03f, 0.06f), 0.022f, 0.022f, 10, Palette.Tyre);
        b.Cylinder(V(side * 0.262f, 0.03f, 0.06f), V(side * 0.272f, 0.03f, 0.06f), 0.029f, 0.029f, 12, Palette.Tyre);
        b.Cylinder(V(side * 0.42f, 0.03f, 0.06f), V(side * 0.445f, 0.03f, 0.06f), 0.024f, 0.019f, 10, weight);
        // The lever bends away from the fingers and ends in a ball.
        b.Cylinder(V(side * 0.235f, 0.036f, 0.028f), V(side * 0.3f, 0.032f, -0.004f), 0.0075f, 0.0075f, 6, lever);
        b.Cylinder(V(side * 0.3f, 0.032f, -0.004f), V(side * 0.415f, 0.022f, -0.016f), 0.0075f, 0.006f, 6, lever);
        b.Ellipsoid(V(side * 0.418f, 0.022f, -0.016f), new(0.011f, 0.011f, 0.011f), 5, 7, lever);
        b.Box(V(side * 0.228f, 0.036f, 0.045f), V(0.026f, 0.03f, 0.046f), Palette.DarkMetal);
        // Horn, light and indicators on the left. On the right the red switch that nobody has ever used on purpose.
        b.Box(V(side * 0.243f, 0.03f, 0.06f), V(0.034f, 0.052f, 0.05f), Palette.Black);
        if (side < 0)
        {
            b.Box(V(-0.243f, 0.043f, 0.087f), V(0.016f, 0.01f, 0.006f), Palette.Metal);
            b.Box(V(-0.241f, 0.028f, 0.088f), V(0.012f, 0.012f, 0.008f), Palette.Orange);
            b.Cylinder(V(-0.243f, 0.013f, 0.084f), V(-0.243f, 0.013f, 0.091f), 0.007f, 0.007f, 8, Palette.Yellow);
        }
        else
        {
            b.Box(V(0.243f, 0.041f, 0.088f), V(0.018f, 0.014f, 0.008f), Palette.Red);
            b.Cylinder(V(0.243f, 0.015f, 0.084f), V(0.243f, 0.015f, 0.091f), 0.007f, 0.007f, 8, Palette.Metal);
        }
        if (side < 0 && pots < 2) return;
        // A little window shows that there is enough fluid.
        b.Cylinder(V(side * 0.205f, 0.048f, 0.034f), V(side * 0.205f, 0.078f, 0.034f), 0.021f, 0.021f, 12, new(220, 206, 170, 255));
        b.Cylinder(V(side * 0.205f, 0.049f, 0.034f), V(side * 0.205f, 0.064f, 0.034f), 0.0217f, 0.0217f, 12, Fluid, caps: false);
        b.Cylinder(V(side * 0.205f, 0.078f, 0.034f), V(side * 0.205f, 0.088f, 0.034f), 0.0235f, 0.0235f, 12, Palette.Black);
        b.Cylinder(V(side * 0.205f, 0.05f, 0.034f), V(side * 0.222f, 0.036f, 0.04f), 0.01f, 0.01f, 6, Palette.DarkMetal);
    }

    /// <summary>A shock absorber with a spring around it.</summary>
    public static void Spring(MeshBuilder b, Vector3 low, Vector3 high, float radius, Color color, int turns = 6)
    {
        b.Cylinder(low, high, radius * 0.45f, radius * 0.45f, 7, Palette.Black);
        for (int i = 0; i < turns; i++)
        {
            Vector3 p = Vector3.Lerp(low, high, 0.2f + 0.7f * i / turns);
            b.Cylinder(p, p + Vector3.Normalize(high - low) * (0.32f * Vector3.Distance(low, high) / turns), radius, radius, 9, color);
        }
    }

    /// <summary>A cable or hose along a soft bend.</summary>
    /// <param name="pull">Where the bend goes to, but does not quite get to.</param>
    public static void Cable(MeshBuilder b, Vector3 from, Vector3 pull, Vector3 to, float radius, Color color, int parts = 6)
    {
        for (int i = 0; i < parts; i++) b.Cylinder(At((float)i / parts), At((i + 1f) / parts), radius, radius, 5, color, caps: false);

        Vector3 At(float t) => Vector3.Lerp(Vector3.Lerp(from, pull, t), Vector3.Lerp(pull, to, t), t);
    }

    /// <summary>The key in the ignition, with something on its ring that swings.</summary>
    public static void Key(BikeShape shape, Vector3 place, Color tag)
    {
        MeshBuilder b = shape.Handlebar;
        b.Cylinder(place, place + V(0, 0.006f, 0), 0.019f, 0.019f, 14, Palette.Metal);
        b.Cylinder(place + V(0, 0.006f, 0), place + V(0, 0.008f, 0), 0.014f, 0.014f, 12, Palette.Black);
        b.Box(place + V(0, 0.013f, 0), V(0.004f, 0.014f, 0.01f), Palette.Metal);
        b.Box(place + V(0, 0.027f, 0), V(0.007f, 0.019f, 0.022f), Palette.Black);
        MeshBuilder ring = shape.Hang(place + V(0, 0.03f, 0.011f), 1f, 1f, onBar: true);
        ring.Cylinder(V(0, 0, 0), V(0, -0.012f, 0.007f), 0.0016f, 0.0016f, 4, Palette.Metal);
        ring.Box(V(0, -0.028f, 0.012f), V(0.018f, 0.03f, 0.005f), tag);
        ring.Box(V(0, -0.028f, 0.015f), V(0.009f, 0.012f, 0.002f), Palette.White);
    }

    /// <summary>The lamps next to the number plate or the rear light, and their bright glass for while they blink.</summary>
    /// <param name="stem">Where the right one is fixed, and where it is.</param>
    public static void Indicator(BikeShape shape, Vector3 stem, Vector3 place, float front)
    {
        foreach (int side in Util.Sides)
        {
            Vector3 middle = MeshBuilder.Mirror(place, side), size = V(0.03f, 0.018f, 0.024f);
            shape.Body.Cylinder(MeshBuilder.Mirror(stem, side), middle, 0.008f, 0.008f, 6, Palette.Black);
            shape.Body.Ellipsoid(middle, size, 5, 8, new(196, 106, 30, 255));
            MeshBuilder lit = shape.Indicators[side < 0 ? 0 : 1];
            lit.Glow = true;
            lit.Ellipsoid(middle + V(0, 0, front * 0.004f), size * 1.12f, 5, 8, new(255, 176, 60, 255));
        }
    }
}
