using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The family estate from the shop, red unless the player paints it: long roof with silver rails, sloping
/// tailgate, low and wide front, white lettering on both sides. Does not carry the badge or the name of any real maker.
/// It has real windows and a cockpit, because the player sits inside.
/// </summary>
sealed class EstateCar(VehiclePaint paint)
{
    static readonly Color Red = new(206, 24, 34, 255), DarkRed = new(164, 18, 30, 255), Plastic = new(30, 31, 36, 255), Chrome = new(206, 210, 218, 255);
    static readonly Color Dash = new(52, 54, 62, 255), DashLow = new(40, 41, 48, 255), Lining = new(150, 152, 156, 255);
    static readonly Color Window = new(54, 70, 86, 105);

    public static readonly PaintJob[] Parts =
    [
        new(PaintPart.Primary, Red), new(PaintPart.Secondary, DarkRed, FollowsBody: true), new(PaintPart.Roof, Red, FollowsBody: true), new(PaintPart.Trim, Plastic),
        new(PaintPart.Lettering, Palette.White), new(PaintPart.Rims, new(186, 190, 198, 255)), new(PaintPart.Seats, new(74, 78, 90, 255)),
    ];

    Color Paint { get; } = paint[PaintPart.Primary];
    /// <summary>For folds and for whatever is recessed. The lower half of the doors has a colour of its own.</summary>
    Color DarkPaint { get; } = paint.Shade(PaintPart.Primary, DarkRed);
    Color Roof { get; } = paint[PaintPart.Roof];
    Color Trim { get; } = paint[PaintPart.Trim];
    Color Alloy { get; } = paint[PaintPart.Rims];
    Color Cloth { get; } = paint[PaintPart.Seats];

    /// <summary>The driver sits on the left.</summary>
    const float DriverX = -0.36f;
    const float FrontAxle = -1.45f, RearAxle = 1.4f, WheelRadius = 0.33f;
    /// <summary>Where windscreen and roof meet, where the roof ends and where the windows end below it.</summary>
    const float RoofFront = -0.36f, RoofRear = 1.9f, Cowl = -1.06f, Tail = 2.27f;

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>
    /// The right half of the body below the windows, from the front to the back: middle, shoulder, crease and sill.
    /// The bonnet ends at <see cref="Cowl"/>, behind it the car is open at the top.
    /// </summary>
    static readonly Vector3[][] Sections =
    [
        [V(0, 0.7f, -2.36f), V(0.64f, 0.69f, -2.3f), V(0.7f, 0.5f, -2.3f), V(0.68f, 0.24f, -2.27f)],
        [V(0, 0.8f, -2.27f), V(0.76f, 0.785f, -2.2f), V(0.84f, 0.52f, -2.18f), V(0.82f, 0.22f, -2.15f)],
        [V(0, 0.875f, -1.95f), V(0.81f, 0.85f, -1.93f), V(0.905f, 0.54f, -1.9f), V(0.88f, 0.21f, -1.88f)],
        [V(0, 0.93f, -1.5f), V(0.815f, 0.9f, -1.5f), V(0.92f, 0.56f, -1.5f), V(0.89f, 0.2f, -1.5f)],
        [V(0, 0.975f, Cowl), V(0.815f, 0.94f, Cowl), V(0.92f, 0.58f, Cowl), V(0.89f, 0.2f, Cowl)],
        [V(0, 0.95f, 0.2f), V(0.845f, 0.95f, 0.2f), V(0.92f, 0.59f, 0.2f), V(0.89f, 0.2f, 0.2f)],
        [V(0, 0.97f, 1.4f), V(0.845f, 0.97f, 1.4f), V(0.92f, 0.6f, 1.4f), V(0.89f, 0.2f, 1.4f)],
        [V(0, 0.99f, 2.02f), V(0.81f, 0.99f, 2.02f), V(0.9f, 0.62f, 2.04f), V(0.87f, 0.22f, 2.04f)],
        [V(0, 1.0f, Tail), V(0.73f, 1.0f, Tail), V(0.82f, 0.62f, 2.33f), V(0.79f, 0.24f, 2.3f)],
    ];
    const int CowlSection = 4;

    /// <summary>The edge of the roof on the right side. In front of it, the windscreen goes on at the same height.</summary>
    static readonly Vector3[] RoofEdge = [V(0.62f, 1.4f, RoofFront), V(0.655f, 1.445f, 0.35f), V(0.65f, 1.44f, 1.1f), V(0.61f, 1.405f, RoofRear)];

    public static BikeShape Create(VehiclePaint paint) => new EstateCar(paint).Build();

    BikeShape Build()
    {
        const float tilt = -0.42f;
        var shape = new BikeShape
        {
            SteeringPivot = V(0, 0.86f, -0.54f),
            Turn = steer => Matrix4x4.CreateRotationZ(-steer * 6f) * Matrix4x4.CreateRotationX(tilt) * Matrix4x4.CreateTranslation(DriverX, 0, 0),
            Grips =
            [
                new(new(-0.182f, 0.056f, 0f), 1.25f, V(DriverX - 0.33f, 0.66f, 0.1f)),
                new(new(0.182f, 0.056f, 0f), -1.25f, V(DriverX + 0.33f, 0.66f, 0.1f)),
            ],
            DialFrame = Matrix4x4.CreateScale(1.05f, 1.05f, 1f) * Matrix4x4.CreateRotationX(-0.4f) * Matrix4x4.CreateTranslation(DriverX, 0.062f, -0.115f),
            DialOnBody = true,
            LightIndicator = V(0.077f, -0.036f, 0.004f),
            MirrorCenter = V(0.99f, 0.16f, -0.32f),
            MirrorsOnFairing = true,
            InnerMirror = V(-0.03f, 0.475f, 0.04f),
            Lamps = Headlights,
        };
        MeshBuilder b = shape.Body;
        LowerBody(b);
        Greenhouse(b, shape.Glass);
        Front(b);
        Rear(b);
        foreach (int side in Util.Sides)
        {
            Lettering(b, side);
            foreach (float z in (float[])[FrontAxle, RearAxle]) Wheel(b, side, z);
        }
        Cockpit(b, shape.DialFrame * Matrix4x4.CreateTranslation(shape.SteeringPivot));
        Seats(b);
        shape.AddMirrors(0.8f, 0.09f, -0.34f, Paint);
        InnerMirror(b, shape.SteeringPivot + shape.InnerMirror.Value);
        SteeringWheel(shape.Handlebar);
        return shape;
    }

    /// <summary>Bonnet, wings, doors and sills, from inside as well.</summary>
    void LowerBody(MeshBuilder b)
    {
        Color lower = paint[PaintPart.Secondary], gap = paint.Shade(PaintPart.Primary, new(96, 12, 22, 255)), lowerGap = paint.Shade(PaintPart.Secondary, new(96, 12, 22, 255));
        for (int i = 0; i + 1 < Sections.Length; i++)
            foreach (int side in Util.Sides)
            {
                Vector3[] front = [.. Sections[i].Select(p => MeshBuilder.Mirror(p, side))], back = [.. Sections[i + 1].Select(p => MeshBuilder.Mirror(p, side))];
                Vector3 inside = V(0, 0.5f, (front[1].Z + back[1].Z) / 2);
                if (i < CowlSection) b.QuadOut(front[0], front[1], back[1], back[0], inside, Paint);
                b.QuadOut(front[1], front[2], back[2], back[1], inside, Paint);
                b.QuadOut(front[2], front[3], back[3], back[2], inside, lower);
                b.QuadOut(front[3], front[3] with { X = 0 }, back[3] with { X = 0 }, back[3], inside, Trim);
                if (i < CowlSection) continue;
                // The doors from inside, and the floor.
                Vector3 In(Vector3 p) => p with { X = p.X - side * 0.05f };
                b.QuadOut(In(front[1]), In(front[2]), In(back[2]), In(back[1]), new(side * 3f, 0.6f, inside.Z), Dash);
                b.QuadOut(In(front[2]), In(front[3]), In(back[3]), In(back[2]), new(side * 3f, 0.6f, inside.Z), DashLow);
                b.QuadOut(front[1], In(front[1]), In(back[1]), back[1], inside, Trim);
                b.QuadOut(V(0, 0.27f, front[3].Z), front[3] with { Y = 0.27f }, back[3] with { Y = 0.27f }, V(0, 0.27f, back[3].Z), V(0, -1f, inside.Z), DashLow);
            }
        // Two folds in the bonnet, and the gap behind it with the wipers.
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            b.Blade(M(0.5f, 0.795f, -2.23f), M(0.52f, 0.795f, -2.23f), M(0.6f, 0.962f, Cowl), M(0.57f, 0.962f, Cowl), 0.03f, DarkPaint);
            b.Cylinder(V(side * 0.36f - 0.3f, 0.985f, -1.02f), V(side * 0.36f + 0.3f, 1.0f, -0.99f), 0.008f, 0.008f, 5, Trim);
        }
        b.Box(V(0, 0.955f, Cowl + 0.02f), V(1.6f, 0.04f, 0.08f), Trim);
        foreach (int side in Util.Sides)
        {
            // Side skirts in black, as on every car that has to survive a garden centre.
            b.Box(V(side * 0.885f, 0.23f, -0.02f), V(0.05f, 0.08f, 2.05f), Trim);
            // The gaps around the doors.
            foreach (float z in (float[])[-0.92f, 0.25f])
            {
                Vector3 On(int corner, float dz) =>
                    MeshBuilder.Mirror(Edge([.. Sections.Select(s => s[corner])], z + dz) + V(0.005f, 0, 0), side);
                for (int corner = 1; corner < 3; corner++)
                    b.QuadOut(On(corner, -0.007f), On(corner, 0.007f), On(corner + 1, 0.007f), On(corner + 1, -0.007f), V(0, 0.6f, z), corner == 1 ? gap : lowerGap);
            }
        }
    }

    static Vector3 Edge(Vector3[] line, float z)
    {
        int i = 0;
        while (i < line.Length - 2 && z > line[i + 1].Z) i++;
        return Vector3.Lerp(line[i], line[i + 1], Math.Clamp((z - line[i].Z) / (line[i + 1].Z - line[i].Z), 0f, 1f)) with { Z = z };
    }

    /// <summary>A place on the right side above the doors: t is 0 at the lower edge of the windows and 1 at the roof.</summary>
    static Vector3 OnSide(float z, float t) => Vector3.Lerp(Edge([.. Sections.Select(s => s[1])], z), Edge(RoofEdge, z), t);

    /// <summary>Pillars, windows, roof and rails.</summary>
    void Greenhouse(MeshBuilder b, MeshBuilder glass)
    {
        foreach (int side in Util.Sides)
        {
            Vector3 Outer(Vector2 p) => MeshBuilder.Mirror(OnSide(p.X, p.Y), side);
            Vector3 Inner(Vector2 p) => MeshBuilder.Mirror(OnSide(p.X, p.Y) - V(0.045f, 0.004f, 0), side);
            void Pillar(Color outside, params ReadOnlySpan<Vector2> corners)
            {
                Span<Vector3> outer = stackalloc Vector3[corners.Length], inner = stackalloc Vector3[corners.Length];
                Vector3 middle = default;
                for (int i = 0; i < corners.Length; i++)
                {
                    (outer[i], inner[i]) = (Outer(corners[i]), Inner(corners[i]));
                    middle += (outer[i] + inner[i]) / (2 * corners.Length);
                }
                b.Polygon(outer, middle, outside);
                b.Polygon(inner, middle, Dash);
                for (int i = 0; i < corners.Length; i++)
                {
                    int next = (i + 1) % corners.Length;
                    b.QuadOut(outer[i], outer[next], inner[next], inner[i], middle, Trim);
                }
            }
            void Pane(params ReadOnlySpan<Vector2> corners)
            {
                Span<Vector3> pane = stackalloc Vector3[corners.Length];
                for (int i = 0; i < corners.Length; i++) pane[i] = Vector3.Lerp(Outer(corners[i]), Inner(corners[i]), 0.4f);
                glass.Polygon(pane, V(0, 1.2f, pane[0].Z), Window);
            }

            Pillar(Paint, new(Cowl, 0), new(Cowl + 0.09f, 0), new(RoofFront + 0.07f, 1), new(RoofFront, 1));
            Pillar(Trim, new(0.2f, 0), new(0.3f, 0), new(0.28f, 1), new(0.2f, 1));
            Pillar(Trim, new(1.1f, 0), new(1.19f, 0), new(1.12f, 1), new(1.04f, 1));
            Pillar(Paint, new(1.9f, 0), new(Tail, 0), new(RoofRear, 1), new(1.64f, 1));
            Pane(new(Cowl + 0.09f, 0), new(0.2f, 0), new(0.2f, 0.95f), new(RoofFront + 0.04f, 0.95f));
            Pane(new(0.3f, 0), new(1.1f, 0), new(1.04f, 0.95f), new(0.28f, 0.95f));
            Pane(new(1.19f, 0), new(1.9f, 0), new(1.65f, 0.95f), new(1.12f, 0.95f));

            for (int i = 0; i + 1 < RoofEdge.Length; i++)
            {
                Vector3 a = MeshBuilder.Mirror(RoofEdge[i], side), c = MeshBuilder.Mirror(RoofEdge[i + 1], side);
                Vector3 top = V(0, a.Y + 0.045f, a.Z), topBack = V(0, c.Y + 0.045f, c.Z), inside = V(0, 1.2f, a.Z);
                b.QuadOut(a, c, topBack, top, inside, Roof);
                Vector3 down = V(0, 0.035f, 0);
                b.QuadOut(a - down, c - down, topBack - down, top - down, V(0, 3f, a.Z), Lining);
                // The edge above the windows, a bit of it visible from inside.
                Vector3 low = V(side * 0.03f, -0.045f, 0);
                b.QuadOut(a, c, c + low, a + low, inside, Trim);
                b.QuadOut(a - down, c - down, c + low, a + low, V(side * 3f, 1.4f, a.Z), Dash);
            }
            // Chrome below the windows, and the rails for the roof box.
            Vector3 lift = V(side * 0.006f, 0.008f, 0);
            for (float z = Cowl + 0.1f; z < 1.8f; z += 0.3f)
                b.Cylinder(MeshBuilder.Mirror(OnSide(z, 0), side) + lift, MeshBuilder.Mirror(OnSide(MathF.Min(z + 0.3f, 1.9f), 0), side) + lift, 0.013f, 0.013f, 6, Chrome);
            Vector3 railFront = V(side * 0.6f, 1.515f, -0.12f), railRear = V(side * 0.585f, 1.505f, 1.7f);
            b.Cylinder(railFront, railRear, 0.022f, 0.022f, 8, Chrome);
            foreach (float t in (float[])[0f, 0.5f, 1f])
            {
                Vector3 p = Vector3.Lerp(railFront, railRear, t);
                b.Box(p - V(0, 0.035f, 0), V(0.04f, 0.07f, 0.13f), Chrome);
            }
        }

        // Windscreen and rear window, with the frame above them.
        Vector3 foot = Sections[CowlSection][1], head = RoofEdge[0];
        Window2(foot, head, 0.02f, 0.045f);
        Window2(Sections[^1][1] - V(0.1f, -0.02f, 0.01f), RoofEdge[^1] - V(0.06f, 0.05f, -0.03f), 0f, 0.035f);
        b.Box(V(0, 1.4f, RoofFront + 0.02f), V(1.2f, 0.035f, 0.07f), Dash);
        // Tailgate: painted frame around the window, and a spoiler at the end of the roof.
        Vector3 tailFoot = Sections[^1][1], tailHead = RoofEdge[^1];
        foreach (int side in Util.Sides)
        {
            Vector3 M(Vector3 p) => MeshBuilder.Mirror(p, side);
            b.Blade(M(tailFoot), M(tailFoot - V(0.1f, 0, 0)), M(tailHead - V(0.06f, 0, 0)), M(tailHead), 0.04f, Paint);
            b.Blade(M(V(0, 1.45f, RoofRear - 0.02f)), M(tailHead - V(0.02f, 0f, 0.02f)), M(tailHead - V(0.05f, 0.025f, -0.17f)), M(V(0, 1.41f, RoofRear + 0.18f)), 0.035f, Roof);
        }
        b.Box(V(0, 1.02f, Tail - 0.02f), V(1.4f, 0.07f, 0.05f), Paint);
        b.Cylinder(V(0, 1.03f, Tail + 0.01f), V(0.38f, 1.09f, Tail - 0.03f), 0.01f, 0.007f, 5, Trim);

        void Window2(Vector3 low, Vector3 high, float bulgeLow, float bulgeHigh)
        {
            Vector3 a = low, c = high, m = V(0, low.Y + bulgeLow, low.Z), n = V(0, high.Y + bulgeHigh, high.Z);
            foreach (int side in Util.Sides) glass.QuadOut(m, MeshBuilder.Mirror(a, side), MeshBuilder.Mirror(c, side), n, V(0, 1f, 0.6f), Window);
        }
    }

    /// <summary>A low black grille that joins the headlights, and a wide mouth below it.</summary>
    void Front(MeshBuilder b)
    {
        Vector3[] first = Sections[0];
        foreach (int side in Util.Sides)
            b.Polygon([.. first.Select(p => MeshBuilder.Mirror(p, side)), V(0, 0.24f, -2.33f)], V(0, 0.4f, 0), Paint);
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            // Grille between the lamps, following the slight bend of the nose.
            b.Blade(M(0f, 0.6f, -2.372f), M(0.5f, 0.6f, -2.327f), M(0.5f, 0.5f, -2.327f), M(0f, 0.5f, -2.372f), 0.03f, Trim);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.512f + i * 0.038f;
                b.Cylinder(M(0f, y, -2.39f), M(0.5f, y, -2.345f), 0.007f, 0.007f, 5, Chrome);
            }
            // Bumper with the air intake.
            b.Blade(M(0f, 0.42f, -2.36f), M(0.48f, 0.42f, -2.32f), M(0.56f, 0.28f, -2.31f), M(0f, 0.28f, -2.35f), 0.035f, Trim);
            b.Blade(M(0f, 0.25f, -2.38f), M(0.74f, 0.25f, -2.3f), M(0.74f, 0.22f, -2.27f), M(0f, 0.22f, -2.35f), 0.05f, Trim);
            b.Glow = true;
            b.Blade(M(0.6f, 0.36f, -2.315f), M(0.67f, 0.36f, -2.305f), M(0.67f, 0.32f, -2.305f), M(0.6f, 0.32f, -2.315f), 0.02f, new(255, 240, 200, 255));
            b.Glow = false;
        }
        b.Box(V(0, 0.42f, -2.385f), V(0.5f, 0.11f, 0.02f), Palette.White);
        // Turned around, so it can be read from the front.
        b.Transform = Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, 0.42f, -2.397f);
        VehicleModels.PixelText(b, "FAST 1", Vector3.Zero, 0.017f, Plastic, 0.01f);
        b.Transform = Matrix4x4.Identity;
    }

    static void Headlights(MeshBuilder b, Color color)
    {
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            // Around the corner: a flat piece in front, and one that runs back into the wing.
            b.Blade(M(0.515f, 0.615f, -2.325f), M(0.69f, 0.625f, -2.29f), M(0.715f, 0.53f, -2.29f), M(0.515f, 0.5f, -2.325f), 0.03f, color);
            b.Blade(M(0.68f, 0.625f, -2.295f), M(0.795f, 0.665f, -2.16f), M(0.835f, 0.6f, -2.15f), M(0.7f, 0.53f, -2.295f), 0.03f, color);
        }
    }

    void Rear(MeshBuilder b)
    {
        Vector3[] last = Sections[^1];
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            b.QuadOut(last[0], M(last[1].X, last[1].Y, last[1].Z), M(last[2].X, last[2].Y, last[2].Z), V(0, last[2].Y, last[2].Z), V(0, 0.8f, 0), Paint);
            b.QuadOut(V(0, last[2].Y, last[2].Z), M(last[2].X, last[2].Y, last[2].Z), M(last[3].X, last[3].Y, last[3].Z), V(0, last[3].Y, last[3].Z), V(0, 0.5f, 0), Paint);
            b.Glow = true;
            b.Blade(M(0.4f, 0.9f, 2.3f), M(0.77f, 0.9f, 2.285f), M(0.82f, 0.74f, 2.3f), M(0.44f, 0.74f, 2.325f), 0.04f, new(196, 20, 26, 255));
            b.Blade(M(0.75f, 0.9f, 2.29f), M(0.835f, 0.9f, 2.1f), M(0.88f, 0.74f, 2.1f), M(0.8f, 0.74f, 2.305f), 0.04f, new(196, 20, 26, 255));
            b.Blade(M(0.46f, 0.835f, 2.325f), M(0.74f, 0.835f, 2.31f), M(0.75f, 0.805f, 2.312f), M(0.47f, 0.805f, 2.327f), 0.03f, new(255, 236, 220, 255));
            b.Glow = false;
            // Tailpipes.
            b.Box(M(0.5f, 0.27f, 2.33f), V(0.2f, 0.07f, 0.08f), Chrome);
            b.Box(M(0.5f, 0.27f, 2.372f), V(0.16f, 0.04f, 0.01f), Palette.Black);
        }
        b.Box(V(0, 0.33f, 2.32f), V(1.5f, 0.2f, 0.08f), Trim);
        b.Box(V(0, 0.92f, 2.29f), V(0.8f, 0.018f, 0.04f), Chrome);
        b.Box(V(0, 0.74f, 2.32f), V(0.6f, 0.16f, 0.03f), DarkPaint);
        b.Box(V(0, 0.74f, 2.335f), V(0.5f, 0.11f, 0.02f), Palette.White);
        VehicleModels.PixelText(b, "FAST 1", V(0, 0.74f, 2.345f), 0.017f, Plastic, 0.01f);
    }

    /// <summary>FAST, in slanted letters across both doors, readable from both sides.</summary>
    void Lettering(MeshBuilder b, int side)
    {
        const string text = "FAST";
        Color color = VehiclePaint.Readable(paint[PaintPart.Lettering], Paint);
        const float pixel = 0.098f, high = 0.066f, slant = 0.3f, middle = -0.02f;
        float width = VehicleModels.PixelWidth(text) * pixel;
        // Stays white on the side that is turned away from the sun as well.
        b.SoftGlow = 0.6f;
        foreach (var (column, row) in VehicleModels.Pixels(text))
        {
            // On the left side the text starts at the front, on the right side at the back. Letters always lean forward in reading direction.
            Vector3 At(float x, float y)
            {
                float z = middle - side * (x - width / 2 + (y - 2.5f * high) * slant), height = 0.594f + y;
                Vector3 shoulder = Edge([.. Sections.Select(s => s[1])], z), crease = Edge([.. Sections.Select(s => s[2])], z);
                float t = (height - crease.Y) / (shoulder.Y - crease.Y);
                return MeshBuilder.Mirror(Vector3.Lerp(crease, shoulder, t) with { Z = z } + V(0.014f, 0, 0), side);
            }
            float left = column * pixel, bottom = (4 - row) * high;
            b.QuadOut(At(left, bottom), At(left + pixel, bottom), At(left + pixel, bottom + high), At(left, bottom + high), V(0, 0.6f, middle), color);
        }
        b.SoftGlow = 0f;
    }

    void Wheel(MeshBuilder b, int side, float z)
    {
        const float width = 0.24f, outside = 0.935f;
        // The arch: a dark half disc that sticks out of the paint.
        const int parts = 12;
        var arch = new Vector2[parts + 1];
        for (int i = 0; i <= parts; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.PI * i / parts);
            arch[i] = new(z - cos * 0.405f, WheelRadius - 0.09f + sin * 0.48f);
        }
        b.Plate(arch, side * 0.6f, side * 0.924f, Trim);
        float x0 = side * (outside - width), x1 = side * outside, y = WheelRadius;
        b.Cylinder(V(x0, y, z), V(x1 - side * 0.03f, y, z), WheelRadius, WheelRadius, 20, Palette.Tyre);
        b.Cylinder(V(x1 - side * 0.03f, y, z), V(x1, y, z), WheelRadius, WheelRadius * 0.9f, 20, Palette.Tyre);
        b.Cylinder(V(x1, y, z), V(x1 + side * 0.004f, y, z), WheelRadius * 0.74f, WheelRadius * 0.74f, 20, VehiclePaint.BehindRim(Alloy));
        b.Cylinder(V(x1, y, z), V(x1 + side * 0.012f, y, z), WheelRadius * 0.17f, WheelRadius * 0.17f, 12, Alloy);
        for (int i = 0; i < 5; i++)
        {
            b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / 5) * Matrix4x4.CreateTranslation(x1 + side * 0.008f, y, z);
            foreach (int half in Util.Sides) b.Frustum(V(0, 0.02f, half * 0.022f), new(0.014f, 0.032f), new(0.012f, 0.045f), WheelRadius * 0.7f, Alloy, topShift: new(0, half * 0.028f));
            b.Transform = Matrix4x4.Identity;
        }
    }

    /// <summary>Everything in front of the driver: dashboard, instruments, a screen and the lever of the gearbox.</summary>
    static void Cockpit(MeshBuilder b, Matrix4x4 dial)
    {
        b.Plate([new(-1.05f, 0.95f), new(-0.78f, 0.945f), new(-0.7f, 0.92f), new(-0.67f, 0.86f), new(-0.7f, 0.74f), new(-0.86f, 0.56f), new(-1.05f, 0.5f)], -0.8f, 0.8f, Dash);
        b.Plate([new(-0.685f, 0.862f), new(-0.66f, 0.85f), new(-0.665f, 0.825f), new(-0.69f, 0.815f)], -0.79f, 0.79f, Chrome);
        b.Box(V(0, 0.42f, -1.03f), V(1.6f, 0.4f, 0.04f), DashLow);
        // Hood over the instruments.
        b.Plate([new(-0.98f, 0.94f), new(-0.93f, 0.995f), new(-0.66f, 1.012f), new(-0.645f, 0.998f), new(-0.72f, 0.985f), new(-0.75f, 0.92f)], DriverX - 0.19f, DriverX + 0.19f, DashLow);
        b.Transform = dial;
        b.Box(V(0, 0, -0.012f), V(0.25f, 0.13f, 0.02f), Palette.Black);
        b.Glow = true;
        b.Box(V(0, 0, -0.001f), V(0.228f, 0.11f, 0.004f), new(20, 24, 34, 255));
        b.Box(V(0, 0.041f, 0.0015f), V(0.2f, 0.017f, 0.002f), new(48, 56, 74, 255));
        b.Glow = false;
        b.Transform = Matrix4x4.Identity;

        // The screen in the middle shows the way to the garden centre: straight on.
        b.Transform = Matrix4x4.CreateRotationX(-0.25f) * Matrix4x4.CreateRotationY(-0.16f) * Matrix4x4.CreateTranslation(0.06f, 0.965f, -0.655f);
        b.Box(V(0, 0, 0), V(0.3f, 0.16f, 0.02f), Palette.Black);
        b.Glow = true;
        b.Box(V(0, 0, 0.011f), V(0.276f, 0.138f, 0.002f), new(38, 62, 60, 255));
        b.Quad(V(-0.05f, -0.069f, 0.0135f), V(0.05f, -0.069f, 0.0135f), V(0.012f, 0.069f, 0.0135f), V(-0.012f, 0.069f, 0.0135f), new(150, 156, 166, 255));
        b.Quad(V(-0.022f, -0.05f, 0.015f), V(0f, -0.038f, 0.015f), V(0f, 0f, 0.015f), V(0f, 0f, 0.015f), new(90, 190, 255, 255));
        b.Quad(V(0f, -0.038f, 0.015f), V(0.022f, -0.05f, 0.015f), V(0f, 0f, 0.015f), V(0f, 0f, 0.015f), new(90, 190, 255, 255));
        b.Glow = false;
        b.Transform = Matrix4x4.Identity;

        // Air vents, the console between the seats and the gear lever.
        foreach (var (x, w) in new[] { (-0.7f, 0.15f), (0.62f, 0.26f), (0.06f, 0.26f) })
            for (int i = 0; i < 3; i++) b.Box(V(x, 0.795f - i * 0.02f, -0.688f), V(w, 0.009f, 0.02f), Palette.Black);
        b.Frustum(V(0, 0.27f, -0.1f), new(0.26f, 1.3f), new(0.2f, 1.2f), 0.24f, DashLow);
        b.Cylinder(V(0, 0.5f, -0.32f), V(0, 0.64f, -0.35f), 0.012f, 0.012f, 6, Chrome);
        b.Ellipsoid(V(0, 0.66f, -0.355f), V(0.032f, 0.036f, 0.032f), 6, 9, Palette.Black);
        // Arm rests and door handles.
        foreach (int side in Util.Sides)
            foreach (float z in (float[])[-0.3f, 0.75f])
            {
                b.Box(V(side * 0.81f, 0.68f, z), V(0.09f, 0.05f, 0.5f), DashLow);
                b.Box(V(side * 0.805f, 0.8f, z - 0.16f), V(0.02f, 0.03f, 0.13f), Chrome);
            }
    }

    void Seats(MeshBuilder b)
    {
        foreach (int side in Util.Sides)
        {
            float x = side * 0.38f;
            b.Frustum(V(x, 0.3f, 0.22f), new(0.5f, 0.52f), new(0.48f, 0.5f), 0.14f, Cloth);
            b.Transform = Matrix4x4.CreateRotationX(0.2f) * Matrix4x4.CreateTranslation(x, 0.42f, 0.5f);
            b.Frustum(Vector3.Zero, new(0.48f, 0.14f), new(0.4f, 0.1f), 0.56f, Cloth);
            b.Frustum(V(0, 0.61f, 0), new(0.24f, 0.09f), new(0.2f, 0.07f), 0.13f, Cloth);
            foreach (int post in Util.Sides) b.Cylinder(V(post * 0.06f, 0.55f, 0), V(post * 0.06f, 0.64f, 0), 0.008f, 0.008f, 5, Chrome);
            b.Transform = Matrix4x4.Identity;
        }
        // Rear bench and the shelf over the boot.
        b.Frustum(V(0, 0.3f, 1.08f), new(1.5f, 0.5f), new(1.46f, 0.48f), 0.15f, Cloth);
        b.Transform = Matrix4x4.CreateRotationX(0.18f) * Matrix4x4.CreateTranslation(0, 0.44f, 1.34f);
        b.Frustum(Vector3.Zero, new(1.5f, 0.12f), new(1.4f, 0.09f), 0.46f, Cloth);
        foreach (float x in (float[])[-0.45f, 0f, 0.45f]) b.Frustum(V(x, 0.47f, 0), new(0.24f, 0.08f), new(0.2f, 0.06f), 0.11f, Cloth);
        b.Transform = Matrix4x4.Identity;
        b.Box(V(0, 0.9f, 1.84f), V(1.5f, 0.02f, 0.72f), DashLow);
        Dog(b, V(-0.26f, 0.91f, 1.9f));
        // Next to the dog, a football.
        b.Ellipsoid(V(0.36f, 1.02f, 1.88f), new(0.11f, 0.11f, 0.11f), 7, 10, Palette.White);
        foreach (var (x, y, z) in new[] { (0.36f, 1.1f, 1.95f), (0.28f, 1.04f, 1.95f), (0.44f, 1.0f, 1.96f), (0.36f, 1.0f, 1.98f) })
            b.Ellipsoid(V(x, y, z), new(0.03f, 0.03f, 0.03f), 4, 6, Palette.Black);
    }

    /// <summary>The nodding dog that belongs behind the rear window of every family estate.</summary>
    static void Dog(MeshBuilder b, Vector3 at)
    {
        Color fur = new(176, 118, 62, 255), dark = new(110, 70, 40, 255);
        b.Ellipsoid(at + V(0, 0.07f, -0.05f), new(0.07f, 0.065f, 0.13f), 6, 9, fur);
        b.Ellipsoid(at + V(0, 0.16f, 0.07f), new(0.062f, 0.058f, 0.065f), 6, 9, fur);
        b.Ellipsoid(at + V(0, 0.145f, 0.13f), new(0.032f, 0.026f, 0.035f), 5, 7, new(222, 180, 128, 255));
        b.Ellipsoid(at + V(0, 0.156f, 0.163f), new(0.013f, 0.011f, 0.01f), 4, 6, Palette.Black);
        foreach (int side in Util.Sides)
        {
            b.Ellipsoid(at + V(side * 0.062f, 0.15f, 0.06f), new(0.016f, 0.048f, 0.03f), 5, 7, dark);
            b.Ellipsoid(at + V(side * 0.026f, 0.178f, 0.123f), new(0.01f, 0.012f, 0.008f), 4, 6, Palette.Black);
            b.Cylinder(at + V(side * 0.045f, 0f, 0.05f), at + V(side * 0.04f, 0.07f, 0.03f), 0.02f, 0.02f, 6, fur);
        }
    }

    void InnerMirror(MeshBuilder b, Vector3 center)
    {
        const float w = BikeShape.InnerWidth, h = BikeShape.InnerHeight;
        b.Cylinder(center + V(0, 0.03f, -0.03f), center + V(0, 0.09f, -0.02f), 0.012f, 0.012f, 6, Trim);
        b.Transform = Matrix4x4.CreateScale(w + 0.012f, h + 0.012f, 1f) * Matrix4x4.CreateTranslation(center);
        b.Cylinder(V(0, 0, -0.035f), V(0, 0, -0.004f), 0.94f, 1f, 28, Trim);
        b.Transform = Matrix4x4.CreateScale(w, h, 1f) * Matrix4x4.CreateTranslation(center);
        b.Cylinder(V(0, 0, -0.03f), V(0, 0, -0.002f), 1f, 1f, 28, new(176, 212, 232, 255));
        b.Transform = Matrix4x4.Identity;
    }

    /// <summary>Lies in the x-y plane with the driver at +Z.</summary>
    void SteeringWheel(MeshBuilder b)
    {
        const float radius = 0.19f;
        const int parts = 24;
        for (int i = 0; i < parts; i++)
        {
            Vector3 p = At(i), q = At(i + 1);
            b.Cylinder(p, q, 0.017f, 0.017f, 7, i is 5 or 6 ? Palette.Red : Trim);
        }
        foreach (float angle in (float[])[0.12f, MathF.PI - 0.12f, -MathF.PI / 2])
            b.Cylinder(V(0, 0, -0.03f), V(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, 0), 0.026f, 0.014f, 6, DashLow);
        b.Cylinder(V(0, 0, -0.05f), V(0, 0, -0.005f), 0.065f, 0.055f, 14, DashLow);
        b.Cylinder(V(0, 0, -0.18f), V(0, 0, -0.05f), 0.04f, 0.04f, 8, Trim);

        static Vector3 At(int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / parts);
            return V(cos * radius, sin * radius, 0);
        }
    }
}
