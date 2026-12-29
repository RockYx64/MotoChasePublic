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
    static readonly Color DimLamp = new(132, 14, 22, 255), BrakeLamp = new(255, 58, 46, 255), Amber = new(176, 98, 32, 255), Blink = new(255, 170, 52, 255);
    static readonly Color Needle = new(255, 112, 44, 255), Ink = new(236, 238, 230, 255), Soft = new(150, 156, 170, 255), Face = new(20, 22, 30, 255);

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
    /// <summary>Two round dials like in the good old days: thousands of revs on the left, and km/h on the right. There is no typing error in the last number.</summary>
    static readonly Gauge Revs = new(new(-0.067f, 0f), 0.06f, 9f, 2.05f, -2.05f), Kmh = new(new(0.067f, 0f), 0.06f, 800f, 2.05f, -2.05f);
    /// <summary>Small ones for the temperature and the fuel, in the lower part of the big ones.</summary>
    static readonly Gauge Heat = new(new(-0.067f, -0.042f), 0.021f, 1f, 1f, -1f), Fuel = new(new(0.067f, -0.042f), 0.021f, 1f, 1f, -1f);
    /// <summary>The screen in the middle of the dashboard, in bike coordinates.</summary>
    static readonly Matrix4x4 ScreenPlace = Matrix4x4.CreateRotationX(-0.25f) * Matrix4x4.CreateRotationY(-0.16f) * Matrix4x4.CreateTranslation(0.045f, 0.978f, -0.665f);
    static readonly Vector3 Pivot = V(0, 0.86f, -0.54f);
    static readonly Matrix4x4 DialPlace = Matrix4x4.CreateRotationX(-0.4f) * Matrix4x4.CreateTranslation(DriverX, 0.066f, -0.105f);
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
    const int WingSection = 2, CowlSection = 4;

    /// <summary>The edge of the roof on the right side. In front of it, the windscreen goes on at the same height.</summary>
    static readonly Vector3[] RoofEdge = [V(0.62f, 1.4f, RoofFront), V(0.655f, 1.445f, 0.35f), V(0.65f, 1.44f, 1.1f), V(0.61f, 1.405f, RoofRear)];

    public static BikeShape Create(VehiclePaint paint) => new EstateCar(paint).Build();

    BikeShape Build()
    {
        const float tilt = -0.42f;
        var shape = new BikeShape
        {
            SteeringPivot = Pivot,
            Turn = steer => Matrix4x4.CreateRotationZ(-steer * 6f) * Matrix4x4.CreateRotationX(tilt) * Matrix4x4.CreateTranslation(DriverX, 0, 0),
            Grips =
            [
                new(new(-0.182f, 0.056f, 0f), 1.25f, V(DriverX - 0.33f, 0.66f, 0.1f)),
                new(new(0.182f, 0.056f, 0f), -1.25f, V(DriverX + 0.33f, 0.66f, 0.1f)),
            ],
            DialFrame = DialPlace,
            DialOnBody = true,
            LightIndicator = V(0f, 0.052f, 0.003f),
            MirrorCenter = V(0.99f, 0.16f, -0.32f),
            MirrorsOnFairing = true,
            InnerMirror = V(-0.03f, 0.475f, 0.04f),
            Lamps = Headlights,
            Exhausts = [V(-0.5f, 0.27f, 2.38f), V(0.5f, 0.27f, 2.38f)],
            Display = Show,
        };
        MeshBuilder b = shape.Body;
        LowerBody(b);
        Greenhouse(b, shape.Glass);
        Front(b);
        Rear(b);
        RearLights(shape);
        Indicators(shape);
        foreach (int side in Util.Sides)
        {
            Lettering(b, side);
            foreach (float z in (float[])[FrontAxle, RearAxle]) Wheel(shape, side, z);
        }
        Cockpit(b);
        Dashboard(new Dials(b, shape.DialFrame * Matrix4x4.CreateTranslation(shape.SteeringPivot)), new Dials(b, ScreenPlace));
        Stalks(b, Matrix4x4.CreateRotationX(tilt) * Matrix4x4.CreateTranslation(Pivot + V(DriverX, 0, 0)));
        Seats(b);
        Dog(shape, V(-0.26f, 0.91f, 1.9f));
        shape.AddMirrors(0.8f, 0.09f, -0.34f, Paint);
        InnerMirror(b, shape.SteeringPivot + shape.InnerMirror.Value);
        Dice(shape, shape.SteeringPivot + shape.InnerMirror.Value);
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
                // The front wheels need room to turn, so there the sides have a hole.
                if (i == WingSection) Wing(b, side, lower);
                if (i is < WingSection or >= CowlSection)
                {
                    b.QuadOut(front[1], front[2], back[2], back[1], inside, Paint);
                    b.QuadOut(front[2], front[3], back[3], back[2], inside, lower);
                }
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
            b.Cylinder(V(side * 0.36f + 0.28f, 0.975f, -1.05f), V(side * 0.36f + 0.02f, 0.997f, -1.0f), 0.011f, 0.009f, 6, Trim);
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
            // Door handles above the lettering, and the flap for the fuel on the right.
            Vector3 Door(float z, float t, float sticksOut) =>
                MeshBuilder.Mirror(Vector3.Lerp(Edge([.. Sections.Select(s => s[2])], z), Edge([.. Sections.Select(s => s[1])], z), t) + V(sticksOut, 0, 0), side);
            foreach (float z in (float[])[0.12f, 1.02f])
            {
                b.Blade(Door(z - 0.09f, 0.85f, 0.002f), Door(z + 0.07f, 0.85f, 0.002f), Door(z + 0.07f, 0.96f, 0.002f), Door(z - 0.09f, 0.96f, 0.002f), 0.006f, gap);
                b.Blade(Door(z - 0.08f, 0.88f, 0.022f), Door(z + 0.06f, 0.88f, 0.022f), Door(z + 0.06f, 0.94f, 0.022f), Door(z - 0.08f, 0.94f, 0.022f), 0.014f, Chrome);
            }
            if (side < 0) continue;
            b.Blade(Door(1.74f, 0.36f, 0.002f), Door(1.94f, 0.36f, 0.002f), Door(1.94f, 0.86f, 0.002f), Door(1.74f, 0.86f, 0.002f), 0.006f, gap);
            b.Blade(Door(1.748f, 0.38f, 0.005f), Door(1.932f, 0.38f, 0.005f), Door(1.932f, 0.84f, 0.005f), Door(1.748f, 0.84f, 0.005f), 0.006f, Paint);
        }
    }

    /// <summary>How far the points of the hole above a front wheel are from the axle, as shares of half its length.</summary>
    static readonly float[] ArchPlaces = [-1f, -1f, -0.97f, -0.89f, -0.766f, -0.574f, -0.36f, -0.123f, 0.12f, 0.36f, 0.574f, 0.72f, 0.875f, 0.966f, 1f, 1f];
    /// <summary>These two are where it crosses the crease, and with it the border between two colours.</summary>
    const int CreaseInFront = 4, CreaseBehind = 11;

    /// <summary>The side of the body around a front wheel, with a black lip around the hole and a dark box behind it.</summary>
    void Wing(MeshBuilder b, int side, Color lower)
    {
        const float outside = 0.924f, inside = 0.52f;
        Vector3 M(Vector3 p) => MeshBuilder.Mirror(p, side);
        Vector3 At(int corner, float z) => Edge([.. Sections.Select(s => s[corner])], z);
        Vector3 hub = V(side * 0.7f, WheelRadius, FrontAxle), middle = V(0, 0.5f, FrontAxle);
        // Around the hole: on the body, on the edge of the lip and on its inner side.
        int count = ArchPlaces.Length;
        Vector3[] skin = new Vector3[count], lip = new Vector3[count], hole = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float z = FrontAxle + ArchPlaces[i] * 0.405f, high = 0.48f * MathF.Sqrt(MathF.Max(0f, 1f - ArchPlaces[i] * ArchPlaces[i]));
            Vector3 crease = At(2, z), sill = At(3, z), shoulder = At(1, z);
            float y = i == 0 || i == count - 1 ? sill.Y : i is CreaseInFront or CreaseBehind ? crease.Y : 0.24f + high;
            Vector3 p = y < crease.Y ? Vector3.Lerp(sill, crease, (y - sill.Y) / (crease.Y - sill.Y)) : Vector3.Lerp(crease, shoulder, (y - crease.Y) / (shoulder.Y - crease.Y));
            (skin[i], lip[i], hole[i]) = (M(p), V(side * outside, y, z), V(side * outside, y - 0.055f * high, FrontAxle + (z - FrontAxle) * 0.94f));
        }
        for (int i = 0; i + 1 < count; i++)
        {
            Vector3 a = skin[i], c = skin[i + 1];
            if (a.Z < c.Z)
            {
                bool low = i is < CreaseInFront or >= CreaseBehind;
                b.QuadOut(low ? M(At(2, a.Z)) : a, low ? M(At(2, c.Z)) : c, M(At(1, c.Z)), M(At(1, a.Z)), middle, Paint);
                if (low) b.QuadOut(a, c, M(At(2, c.Z)), M(At(2, a.Z)), middle, lower);
            }
            Vector3 wall = V(side * inside, 0, 0), h0 = hole[i], h1 = hole[i + 1];
            b.QuadOut(a, c, lip[i + 1], lip[i], hub, Trim);
            b.QuadOut(lip[i], lip[i + 1], h1, h0, middle, Trim);
            b.QuadOut(h0, h1, h1 with { X = wall.X }, h0 with { X = wall.X }, h0 + h1 - hub with { X = h0.X }, Palette.Black);
            b.QuadOut(h0 with { X = wall.X }, h1 with { X = wall.X }, V(wall.X, hole[0].Y, h1.Z), V(wall.X, hole[0].Y, h0.Z), V(0, 0.4f, FrontAxle), Palette.Black);
        }
        // What is left between the hole and the next sections.
        for (int corner = 1; corner < 3; corner++)
        {
            Color color = corner == 1 ? Paint : lower;
            b.QuadOut(M(Sections[WingSection][corner]), M(Sections[WingSection][corner + 1]), M(At(corner + 1, skin[0].Z)), M(At(corner, skin[0].Z)), middle, color);
            b.QuadOut(M(At(corner, skin[^1].Z)), M(At(corner + 1, skin[^1].Z)), M(Sections[CowlSection][corner + 1]), M(Sections[CowlSection][corner]), middle, color);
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
            // Tailpipes.
            b.Box(M(0.5f, 0.27f, 2.33f), V(0.2f, 0.07f, 0.08f), Chrome);
            b.Box(M(0.5f, 0.27f, 2.372f), V(0.16f, 0.04f, 0.01f), Palette.Black);
        }
        b.Box(V(0, 0.33f, 2.32f), V(1.5f, 0.2f, 0.08f), Trim);
        b.Box(V(0, 0.92f, 2.29f), V(0.8f, 0.018f, 0.04f), Chrome);
        b.Box(V(0, 0.74f, 2.32f), V(0.6f, 0.16f, 0.03f), DarkPaint);
        b.Box(V(0, 0.74f, 2.335f), V(0.5f, 0.11f, 0.02f), Palette.White);
        VehicleModels.PixelText(b, "FAST 1", V(0, 0.74f, 2.345f), 0.017f, Plastic, 0.01f);
        // Good advice for whoever is still close enough to read it, and a hook for the trailer.
        b.Box(V(-0.56f, 0.6f, 2.343f), V(0.27f, 0.1f, 0.006f), Palette.Yellow);
        VehicleModels.PixelText(b, "DOG ON", V(-0.56f, 0.62f, 2.347f), 0.0085f, Palette.Black, 0.003f);
        VehicleModels.PixelText(b, "BOARD", V(-0.56f, 0.576f, 2.347f), 0.0085f, Palette.Black, 0.003f);
        b.Cylinder(V(0, 0.27f, 2.3f), V(0, 0.29f, 2.44f), 0.016f, 0.016f, 7, Palette.DarkMetal);
        b.Cylinder(V(0, 0.28f, 2.43f), V(0, 0.34f, 2.43f), 0.014f, 0.014f, 7, Palette.Metal);
        b.Ellipsoid(V(0, 0.355f, 2.43f), new(0.026f, 0.026f, 0.026f), 6, 9, Palette.Metal);
        // A short aerial at the end of the roof.
        b.Cylinder(V(0, 1.45f, 1.66f), V(0, 1.6f, 1.8f), 0.011f, 0.006f, 6, Trim);
    }

    /// <summary>Dark red as long as nobody brakes. The third brake light is below the spoiler.</summary>
    static void RearLights(BikeShape shape)
    {
        Lights(shape.Body, DimLamp, 0f);
        Lights(shape.BrakeLights, BrakeLamp, 0.004f);
        MeshBuilder body = shape.Body;
        body.Glow = true;
        foreach (int side in Util.Sides)
            body.Blade(V(side * 0.46f, 0.835f, 2.327f), V(side * 0.74f, 0.835f, 2.312f), V(side * 0.75f, 0.805f, 2.314f), V(side * 0.47f, 0.805f, 2.329f), 0.03f, new(226, 214, 204, 255));
        body.Glow = false;

        static void Lights(MeshBuilder b, Color color, float back)
        {
            b.Glow = true;
            foreach (int side in Util.Sides)
            {
                Vector3 M(float x, float y, float z) => V(side * x, y, z + back);
                b.Blade(M(0.4f, 0.9f, 2.3f), M(0.77f, 0.9f, 2.285f), M(0.82f, 0.74f, 2.3f), M(0.44f, 0.74f, 2.325f), 0.04f, color);
                b.Blade(M(0.75f, 0.9f, 2.29f), M(0.835f, 0.9f, 2.1f), M(0.88f, 0.74f, 2.1f), M(0.8f, 0.74f, 2.305f), 0.04f, color);
            }
            b.Box(V(0, 1.4f, 2.068f + back), V(0.36f, 0.022f, 0.02f), color);
            b.Glow = false;
        }
    }

    /// <summary>One next to each headlight, one in the wing behind it and one in the rear lights.</summary>
    static void Indicators(BikeShape shape)
    {
        foreach (int side in Util.Sides)
        {
            Lamps(shape.Body, Amber, 0f);
            Lamps(shape.Indicators[side < 0 ? 0 : 1], Blink, 0.005f);

            void Lamps(MeshBuilder b, Color color, float lift)
            {
                Vector3 M(float x, float y, float z) => V(side * x, y, z);
                b.Glow = true;
                b.Blade(M(0.715f + lift, 0.515f, -2.292f - lift), M(0.835f + lift, 0.585f, -2.165f), M(0.84f + lift, 0.555f, -2.165f), M(0.715f + lift, 0.485f, -2.292f - lift), 0.02f, color);
                b.Box(M(0.905f + lift, 0.7f, -1.02f), V(0.012f, 0.03f, 0.07f), color);
                b.Blade(M(0.5f, 0.785f, 2.342f + lift), M(0.74f, 0.785f, 2.326f + lift), M(0.75f, 0.758f, 2.328f + lift), M(0.51f, 0.758f, 2.344f + lift), 0.012f, color);
                b.Glow = false;
            }
        }
    }

    /// <summary>FAST, in slanted letters across both doors, readable from both sides.</summary>
    void Lettering(MeshBuilder b, int side)
    {
        const string text = "FAST";
        Color color = VehiclePaint.Readable(paint[PaintPart.Lettering], Paint);
        const float pixel = 0.092f, high = 0.057f, slant = 0.3f, middle = -0.02f;
        float width = VehicleModels.PixelWidth(text) * pixel;
        // Stays white on the side that is turned away from the sun as well.
        b.SoftGlow = 0.6f;
        foreach (var (column, row) in VehicleModels.Pixels(text))
        {
            // On the left side the text starts at the front, on the right side at the back. Letters always lean forward in reading direction.
            Vector3 At(float x, float y)
            {
                float z = middle - side * (x - width / 2 + (y - 2.5f * high) * slant), height = 0.565f + y;
                Vector3 shoulder = Edge([.. Sections.Select(s => s[1])], z), crease = Edge([.. Sections.Select(s => s[2])], z);
                float t = (height - crease.Y) / (shoulder.Y - crease.Y);
                return MeshBuilder.Mirror(Vector3.Lerp(crease, shoulder, t) with { Z = z } + V(0.014f, 0, 0), side);
            }
            float left = column * pixel, bottom = (4 - row) * high;
            b.QuadOut(At(left, bottom), At(left + pixel, bottom), At(left + pixel, bottom + high), At(left, bottom + high), V(0, 0.6f, middle), color);
        }
        b.SoftGlow = 0f;
    }

    void Wheel(BikeShape shape, int side, float z)
    {
        const float width = 0.24f, outside = 0.935f;
        // The arch behind: a dark half disc that sticks out of the paint. In front, the wheel turns, see Wing.
        const int parts = 12;
        var arch = new Vector2[parts + 1];
        for (int i = 0; i <= parts; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.PI * i / parts);
            arch[i] = new(z - cos * 0.405f, WheelRadius - 0.09f + sin * 0.48f);
        }
        if (z > 0f) shape.Body.Plate(arch, side * 0.6f, side * 0.924f, Trim);
        // Everything else rolls, and is measured from the middle of the wheel.
        MeshBuilder b = shape.Roll(V(side * (outside - width / 2), WheelRadius, z), WheelRadius, steers: z < 0f);
        Roller wheel = shape.Rollers[^1];
        float x0 = -side * width / 2, x1 = side * width / 2;
        Vector3 way = V(side, 0, 0);
        Vector3 Out(float sticksOut) => V(x1 + side * sticksOut, 0, 0);
        Color behind = VehiclePaint.BehindRim(Alloy), disc = new(112, 114, 122, 255);
        b.Cylinder(V(x0, 0, 0), Out(-0.03f), WheelRadius, WheelRadius, 24, Palette.Tyre);
        b.Cylinder(Out(-0.03f), Out(0f), WheelRadius, WheelRadius * 0.9f, 24, Palette.Tyre);
        b.Ring(Out(0.002f), way, WheelRadius * 0.74f, WheelRadius * 0.8f, 24, Alloy);
        b.Ring(Out(0.003f), way, 0f, WheelRadius * 0.74f, 24, behind);
        // The brake disc shines through between the spokes.
        b.Ring(Out(0.0045f), way, WheelRadius * 0.24f, WheelRadius * 0.56f, 20, disc);
        wheel.Hot.Glow = true;
        wheel.Hot.Ring(Out(0.0055f), way, WheelRadius * 0.26f, WheelRadius * 0.56f, 20, new(255, 92, 22, 255));
        for (int i = 0; i < 5; i++)
        {
            b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / 5) * Matrix4x4.CreateTranslation(Out(0.008f));
            foreach (int half in Util.Sides) b.Frustum(V(0, 0.02f, half * 0.022f), new(0.014f, 0.032f), new(0.012f, 0.045f), WheelRadius * 0.72f, Alloy, topShift: new(0, half * 0.028f));
            b.Cylinder(V(side * 0.006f, 0.034f, 0), V(side * 0.014f, 0.034f, 0), 0.0085f, 0.007f, 6, Palette.DarkMetal);
            b.Transform = Matrix4x4.Identity;
        }
        b.Cylinder(Out(0f), Out(0.017f), 0.026f, 0.024f, 12, Palette.DarkMetal);
        b.Ring(Out(0.0175f), way, 0f, 0.013f, 10, DarkRed);
        BikeParts.Blur(wheel.Blur, Out(0.0165f), way, 0.05f, WheelRadius * 0.745f, Util.Mix(behind, Alloy, 0.5f));
    }

    /// <summary>Everything in front of the driver except for what can be read: dashboard, vents, pedals, console and doors.</summary>
    void Cockpit(MeshBuilder b)
    {
        Color seam = new(176, 58, 58, 255);
        b.Plate([new(-1.05f, 0.95f), new(-0.78f, 0.945f), new(-0.7f, 0.92f), new(-0.67f, 0.86f), new(-0.7f, 0.74f), new(-0.86f, 0.56f), new(-1.05f, 0.5f)], -0.8f, 0.8f, Dash);
        b.Plate([new(-0.685f, 0.862f), new(-0.66f, 0.85f), new(-0.665f, 0.825f), new(-0.69f, 0.815f)], -0.79f, 0.79f, Chrome);
        // A red seam along the edge, which must be worth at least 20 km/h.
        for (float x = -0.76f; x < 0.77f; x += 0.04f)
            if (MathF.Abs(x - DriverX) > 0.2f) b.Box(V(x, 0.923f, -0.7015f), V(0.022f, 0.0035f, 0.006f), seam);
        b.Box(V(0, 0.42f, -1.03f), V(1.6f, 0.4f, 0.04f), DashLow);
        // Hood over the instruments.
        b.Plate([new(-0.98f, 0.94f), new(-0.93f, 0.99f), new(-0.66f, 1.006f), new(-0.64f, 0.994f), new(-0.72f, 0.982f), new(-0.75f, 0.92f)], DriverX - 0.185f, DriverX + 0.185f, DashLow);
        foreach (int side in Util.Sides)
            b.Plate([new(-0.8f, 0.985f), new(-0.64f, 0.996f), new(-0.62f, 0.865f), new(-0.72f, 0.85f)], DriverX + side * 0.172f, DriverX + side * 0.185f, DashLow);

        // Round vents at the sides, a wide one in the middle, and a glove box for everything but gloves.
        foreach (float x in (float[])[-0.7f, 0.7f])
        {
            b.Transform = Matrix4x4.CreateRotationX(-0.3f) * Matrix4x4.CreateTranslation(x, 0.895f, -0.683f);
            b.Cylinder(V(0, 0, -0.01f), V(0, 0, 0.006f), 0.047f, 0.045f, 18, Chrome);
            b.Cylinder(V(0, 0, 0.005f), V(0, 0, 0.007f), 0.039f, 0.039f, 18, Palette.Black);
            foreach (float y in (float[])[-0.018f, 0f, 0.018f]) b.Box(V(0, y, 0.008f), V(MathF.Sqrt(0.038f * 0.038f - y * y) * 2f, 0.005f, 0.004f), Dash);
            b.Cylinder(V(0, 0, 0.006f), V(0, 0, 0.013f), 0.009f, 0.008f, 9, Chrome);
            b.Transform = Matrix4x4.Identity;
        }
        b.Box(V(0.06f, 0.783f, -0.688f), V(0.29f, 0.052f, 0.012f), Palette.Black);
        for (int i = 0; i < 3; i++) b.Box(V(0.06f, 0.798f - i * 0.016f, -0.681f), V(0.28f, 0.004f, 0.012f), Dash);
        foreach (int side in Util.Sides) b.Box(V(0.06f + side * 0.07f, 0.783f, -0.674f), V(0.012f, 0.018f, 0.012f), Chrome);
        b.Plate([new(-0.692f, 0.8f), new(-0.683f, 0.8f), new(-0.822f, 0.6f), new(-0.831f, 0.6f)], 0.28f, 0.76f, DashLow);
        b.Box(V(0.52f, 0.778f, -0.69f), V(0.09f, 0.014f, 0.02f), Chrome);

        // Radio with two knobs. It only knows one song, and that is the engine.
        b.Transform = Matrix4x4.CreateRotationX(-0.7f) * Matrix4x4.CreateTranslation(0.06f, 0.708f, -0.728f);
        b.Box(V(0, 0, 0), V(0.27f, 0.062f, 0.02f), Palette.Black);
        foreach (int side in Util.Sides) b.Cylinder(V(side * 0.112f, 0, 0.01f), V(side * 0.112f, 0, 0.026f), 0.017f, 0.015f, 14, Chrome);
        for (int i = 0; i < 6; i++) b.Box(V(-0.07f + i * 0.028f, -0.018f, 0.012f), V(0.022f, 0.011f, 0.006f), i == 5 ? DarkRed : Palette.DarkMetal);
        b.Glow = true;
        b.Box(V(0, 0.011f, 0.0105f), V(0.164f, 0.026f, 0.002f), new(26, 54, 48, 255));
        VehicleModels.PixelText(b, "VROOM FM", V(0, 0.011f, 0.012f), 0.0031f, new(120, 236, 190, 255), 0.001f);
        b.Glow = false;
        // Heating below it: cold, warm, summer.
        b.Transform = Matrix4x4.CreateRotationX(-0.7f) * Matrix4x4.CreateTranslation(0.06f, 0.64f, -0.785f);
        b.Box(Vector3.Zero, V(0.25f, 0.06f, 0.012f), DashLow);
        for (int i = -1; i <= 1; i++)
        {
            b.Cylinder(V(i * 0.08f, 0, 0.006f), V(i * 0.08f, 0, 0.022f), 0.022f, 0.02f, 14, Palette.Black);
            b.Box(V(i * 0.08f, 0.012f, 0.0225f), V(0.004f, 0.014f, 0.002f), i < 0 ? new(110, 180, 250, 255) : i > 0 ? Palette.Red : Palette.White);
        }
        b.Transform = Matrix4x4.Identity;

        // The console between the seats: gear lever in its leather bag, handbrake, and a cup of tea that has never spilled a drop.
        b.Frustum(V(0, 0.27f, -0.1f), new(0.26f, 1.3f), new(0.2f, 1.2f), 0.24f, DashLow);
        b.Box(V(0, 0.512f, -0.33f), V(0.13f, 0.008f, 0.17f), Chrome);
        b.Frustum(V(0, 0.514f, -0.33f), new(0.1f, 0.13f), new(0.022f, 0.022f), 0.075f, Palette.Black, topShift: new(0, -0.012f));
        b.Cylinder(V(0, 0.57f, -0.337f), V(0, 0.655f, -0.352f), 0.009f, 0.009f, 7, Chrome);
        b.Ellipsoid(V(0, 0.675f, -0.355f), V(0.029f, 0.031f, 0.029f), 7, 11, Palette.Black);
        b.Ellipsoid(V(0, 0.699f, -0.355f), V(0.013f, 0.008f, 0.013f), 4, 8, Palette.Red);
        b.Box(V(0.052f, 0.512f, 0.12f), V(0.045f, 0.012f, 0.3f), Palette.Black);
        b.Cylinder(V(0.052f, 0.52f, 0.24f), V(0.052f, 0.585f, 0.03f), 0.012f, 0.012f, 8, Palette.DarkMetal);
        b.Cylinder(V(0.052f, 0.57f, 0.08f), V(0.052f, 0.592f, 0.01f), 0.017f, 0.016f, 9, Palette.Black);
        b.Cylinder(V(0.052f, 0.592f, 0.01f), V(0.052f, 0.595f, 0.001f), 0.008f, 0.008f, 7, Chrome);
        b.Cylinder(V(-0.045f, 0.51f, -0.13f), V(-0.045f, 0.514f, -0.13f), 0.046f, 0.046f, 16, Palette.Black);
        b.Cylinder(V(-0.045f, 0.512f, -0.13f), V(-0.045f, 0.605f, -0.13f), 0.03f, 0.038f, 14, Palette.White);
        b.Cylinder(V(-0.045f, 0.535f, -0.13f), V(-0.045f, 0.575f, -0.13f), 0.0335f, 0.0372f, 14, DarkRed, caps: false);
        b.Cylinder(V(-0.045f, 0.605f, -0.13f), V(-0.045f, 0.613f, -0.13f), 0.041f, 0.039f, 14, Palette.Black);

        // Three pedals. Two of them have hardly been used.
        foreach (var (x, wide, high) in new[] { (-0.47f, 0.06f, 0.07f), (-0.37f, 0.07f, 0.065f), (-0.25f, 0.045f, 0.15f) })
        {
            b.Transform = Matrix4x4.CreateRotationX(-0.6f) * Matrix4x4.CreateTranslation(x, 0.39f, -0.86f);
            b.Box(Vector3.Zero, V(wide, high, 0.014f), Palette.Metal);
            for (int i = -1; i <= 1; i++) b.Box(V(0, i * high * 0.28f, 0.009f), V(wide * 0.8f, 0.007f, 0.006f), Palette.Black);
            b.Cylinder(V(0, 0, -0.008f), V(0, 0.16f, -0.05f), 0.009f, 0.009f, 6, Palette.DarkMetal);
            b.Transform = Matrix4x4.Identity;
        }

        // Doors: arm rests, handles, switches for the windows, a speaker and a pocket with a map of the garden centre.
        foreach (int side in Util.Sides)
        {
            foreach (float z in (float[])[-0.3f, 0.75f])
            {
                b.Box(V(side * 0.81f, 0.68f, z), V(0.09f, 0.05f, 0.5f), DashLow);
                b.Box(V(side * 0.77f, 0.7f, z), V(0.012f, 0.012f, 0.48f), Cloth);
                b.Box(V(side * 0.81f, 0.8f, z - 0.16f), V(0.012f, 0.045f, 0.15f), Palette.Black);
                b.Box(V(side * 0.803f, 0.8f, z - 0.16f), V(0.014f, 0.02f, 0.12f), Chrome);
                b.Cylinder(V(side * 0.825f, 0.94f, z + 0.2f), V(side * 0.825f, 0.972f, z + 0.2f), 0.006f, 0.008f, 7, Palette.Black);
            }
            for (int i = 0; i < (side < 0 ? 4 : 1); i++) b.Box(V(side * 0.81f, 0.709f, -0.42f + i * 0.036f), V(0.03f, 0.012f, 0.026f), Palette.Black);
            b.Cylinder(V(side * 0.86f, 0.47f, -0.56f), V(side * 0.835f, 0.47f, -0.56f), 0.085f, 0.08f, 18, Palette.Black);
            b.Cylinder(V(side * 0.835f, 0.47f, -0.56f), V(side * 0.832f, 0.47f, -0.56f), 0.03f, 0.026f, 12, Chrome);
            b.Box(V(side * 0.835f, 0.4f, -0.1f), V(0.03f, 0.12f, 0.5f), Dash);
            // Sun visors, folded up, and a handle for whoever sits next to the driver.
            b.Box(V(side * 0.32f, 1.388f, -0.2f), V(0.34f, 0.016f, 0.15f), Lining);
            b.Cylinder(V(side * 0.14f, 1.39f, -0.265f), V(side * 0.5f, 1.39f, -0.265f), 0.005f, 0.005f, 5, Palette.DarkMetal);
        }
        b.Cylinder(V(0.58f, 1.36f, 0.0f), V(0.58f, 1.36f, 0.2f), 0.009f, 0.009f, 6, Lining);
        b.Box(V(0, 1.425f, 0.1f), V(0.14f, 0.02f, 0.09f), new(226, 222, 206, 255));
    }

    /// <summary>Whatever can be read, as long as it does not move.</summary>
    static void Dashboard(Dials dials, Dials screen)
    {
        dials.Solid(V(0, -0.002f, -0.022f), V(0.3f, 0.15f, 0.022f), Palette.Black);
        foreach (Gauge big in (Gauge[])[Revs, Kmh]) dials.Face(big, Face, Chrome, rim: 0.005f, depth: 0.012f);
        dials.Zone(Revs, 7.6f, 9f, Palette.Red, 0.86f, 0.97f);
        dials.Marks(Revs, 0.5f, 0.07f, 0.0011f, Ink);
        dials.Marks(Revs, 1f, 0.14f, 0.0022f, Ink);
        dials.Numbers(Revs, 1f, 0.0024f, Ink, reach: 0.66f);
        dials.Marks(Kmh, 20f, 0.05f, 0.0008f, Soft);
        dials.Marks(Kmh, 100f, 0.14f, 0.0022f, Ink);
        dials.Numbers(Kmh, 200f, 0.0025f, Ink, reach: 0.6f);
        foreach (Gauge small in (Gauge[])[Heat, Fuel])
        {
            dials.Marks(small, 0.5f, 0.3f, 0.0014f, Ink);
            dials.Zone(small, small == Heat ? 0.85f : 0f, small == Heat ? 1f : 0.14f, Palette.Red, 0.7f, 0.95f);
        }
        foreach (var (small, low, high) in new[] { (Heat, "C", "H"), (Fuel, "E", "F") })
        {
            dials.Text(low, small.At(1.75f, 0.72f, 0.0015f), 0.0013f, Soft);
            dials.Text(high, small.At(-1.75f, 0.72f, 0.0015f), 0.0013f, Soft);
        }
        dials.Hub(Revs, 0.0085f, Palette.Black);
        dials.Hub(Kmh, 0.0085f, Palette.Black);
        // The small screen for the gear is between the two, and the arrows are above it.
        foreach (int side in Util.Sides) dials.Arrow(V(side * 0.0275f, 0.053f, 0.0005f), side * 0.0115f, new(24, 54, 32, 255));
        dials.Lit(V(0, 0.0265f, 0.0005f), V(0.019f, 0.023f, 0.003f), new(34, 40, 52, 255));

        // The middle one shows the way to the garden centre: straight on.
        screen.Solid(V(0, 0, 0), V(0.296f, 0.132f, 0.02f), Palette.Black);
        screen.Lit(V(0, 0, 0.011f), V(0.274f, 0.114f, 0.002f), new(22, 28, 38, 255));
        screen.Lit(V(-0.078f, -0.0095f, 0.0122f), V(0.118f, 0.095f, 0.001f), new(38, 62, 60, 255));
        screen.Shape([V(-0.114f, -0.057f, 0.0135f), V(-0.042f, -0.057f, 0.0135f), V(-0.067f, 0.038f, 0.0135f), V(-0.089f, 0.038f, 0.0135f)], new(150, 156, 166, 255));
        foreach (int side in Util.Sides)
            screen.Shape([V(-0.078f + side * 0.02f, -0.045f, 0.015f), V(-0.078f, -0.034f, 0.015f), V(-0.078f, 0.002f, 0.015f)], new(90, 190, 255, 255));
        screen.Lit(V(-0.056f, 0.026f, 0.0142f), V(0.013f, 0.013f, 0.001f), new(120, 220, 100, 255));
        screen.Text("GARDEN CENTRE", V(-0.067f, 0.0475f, 0.0125f), 0.0024f, new(190, 224, 200, 255));
        screen.Lit(V(0.058f, 0.0355f, 0.0122f), V(0.134f, 0.0014f, 0.001f), new(60, 70, 88, 255));
        foreach (var (text, row) in new[] { ("KM", 0), ("AVG", 1), ("TIME", 2) })
            screen.Text(text, V(VehicleModels.PixelWidth(text) * 0.0021f / 2f, RowY(row), 0.0125f), 0.0021f, Soft);
        for (int i = 0; i < 4; i++) screen.Solid(V(0.1415f, 0.039f - i * 0.026f, 0.0095f), V(0.006f, 0.016f, 0.004f), Palette.DarkMetal);
    }

    /// <summary>The rows of the trip computer.</summary>
    static float RowY(int row) => 0.02f - row * 0.0265f;

    static readonly Matrix4x4 ScreenOnDials = ScreenPlace * Inverse(DialPlace * Matrix4x4.CreateTranslation(Pivot));

    static Matrix4x4 Inverse(Matrix4x4 m) => Matrix4x4.Invert(m, out Matrix4x4 inverse) ? inverse : Matrix4x4.Identity;

    static void Show(Instruments show, BikeState now)
    {
        RideDetails live = show.Live;
        bool test = live.Awake < 1f, stands = now.Speed <= 0f;
        show.Point(Heat, live.Warmth, Needle, 0.0026f, to: 0.95f);
        show.Point(Fuel, live.Fuel, Needle, 0.0026f, to: 0.95f);
        show.Point(Revs, stands ? 0f : live.Revs * 8f, Needle, 0.0048f, to: 0.88f);
        show.Point(Kmh, stands ? 0f : live.Speed * 3.6f, Needle, 0.0048f, to: 0.88f);
        show.Number(now.Gear + 1, V(0, 0.0265f, 0.003f), 0.0036f, 0f, live.ShiftAdvice != 0 ? Palette.Orange : Palette.White);
        foreach (int side in Util.Sides)
            if (test || live.BlinkOn && live.Turning == side) show.Lamp(V(side * 0.0335f, 0.053f, 0.002f), V(0.011f, 0.009f, 0.002f), Palette.Green);
        // Lamps that hopefully stay off: the handbrake that is a real brake here, the tyres, the fuel and somebody next to the car.
        Warn(0.006f, test || now.Brake > 0.05f, Palette.Red);
        Warn(-0.0045f, test || live.Sliding, Palette.Orange);
        Warn(-0.015f, test || live.Fuel < 0.1f, Palette.Orange);
        Warn(-0.0255f, test || live.Warmth > 0.8f, Palette.Red);

        show.MoveTo(ScreenOnDials);
        const float pixel = 0.0034f, step = 0.0138f, right = 0.119f;
        show.Clock(V(0.107f, 0.0475f, 0.0125f), 0.0028f, 0.0115f, Palette.White);
        show.Decimal((int)(live.Distance / 100.0) % 100000, V(right, RowY(0), 0.0125f), pixel, step, Palette.White);
        show.Number(Hud.Kmh(live.AverageSpeed), V(right, RowY(1), 0.0125f), pixel, step, Palette.White);
        int seconds = (int)live.Time;
        show.Number(seconds % 10, V(right, RowY(2), 0.0125f), pixel, 0f, Palette.White);
        show.Number(seconds % 60 / 10, V(right - step, RowY(2), 0.0125f), pixel, 0f, Palette.White);
        show.Letter(':', V(right - 1.8f * step, RowY(2), 0.0125f), pixel, Palette.White);
        show.Number(seconds / 60, V(right - 2.6f * step, RowY(2), 0.0125f), pixel, step, Palette.White);

        void Warn(float y, bool on, Color color)
        {
            if (on) show.Lamp(V(0, y, 0.002f), V(0.011f, 0.0075f, 0.002f), color);
        }
    }

    /// <summary>Behind the steering wheel, one on each side. They do not turn with it.</summary>
    static void Stalks(MeshBuilder b, Matrix4x4 place)
    {
        b.Transform = place;
        foreach (int side in Util.Sides)
        {
            b.Cylinder(V(side * 0.03f, 0.01f, -0.075f), V(side * 0.15f, 0.028f, -0.066f), 0.0075f, 0.0075f, 7, Palette.Black);
            b.Cylinder(V(side * 0.12f, 0.0235f, -0.068f), V(side * 0.158f, 0.029f, -0.0655f), 0.011f, 0.0105f, 8, Palette.Black);
            b.Cylinder(V(side * 0.138f, 0.0262f, -0.067f), V(side * 0.142f, 0.0268f, -0.0667f), 0.0116f, 0.0116f, 8, Palette.White);
        }
        b.Transform = Matrix4x4.Identity;
    }

    void Seats(MeshBuilder b)
    {
        Color seam = Util.Mix(Cloth, Palette.Black, 0.28f);
        foreach (int side in Util.Sides)
        {
            float x = side * 0.38f;
            b.Frustum(V(x, 0.3f, 0.22f), new(0.5f, 0.52f), new(0.48f, 0.5f), 0.14f, Cloth);
            b.Transform = Matrix4x4.CreateRotationX(0.2f) * Matrix4x4.CreateTranslation(x, 0.42f, 0.5f);
            b.Frustum(Vector3.Zero, new(0.48f, 0.14f), new(0.4f, 0.1f), 0.56f, Cloth);
            b.Frustum(V(0, 0.61f, 0), new(0.24f, 0.09f), new(0.2f, 0.07f), 0.13f, Cloth);
            foreach (int post in Util.Sides) b.Cylinder(V(post * 0.06f, 0.55f, 0), V(post * 0.06f, 0.64f, 0), 0.008f, 0.008f, 5, Chrome);
            // Side supports for whoever takes the exit to the garden centre a little too fast, and a pocket at the back.
            foreach (int edge in Util.Sides) b.Frustum(V(edge * 0.21f, 0.04f, -0.075f), new(0.05f, 0.08f), new(0.035f, 0.05f), 0.4f, seam);
            for (int i = 0; i < 3; i++) b.Box(V(0, 0.14f + i * 0.12f, -0.064f + i * 0.004f), V(0.32f - i * 0.02f, 0.006f, 0.01f), seam);
            b.Box(V(0, 0.2f, 0.07f), V(0.34f, 0.18f, 0.02f), seam);
            b.Transform = Matrix4x4.Identity;
            foreach (int edge in Util.Sides) b.Frustum(V(x + edge * 0.23f, 0.4f, 0.2f), new(0.05f, 0.44f), new(0.035f, 0.4f), 0.07f, seam);
            // The belt runs from the pillar down to its red buckle.
            b.Blade(V(side * 0.76f, 1.24f, 0.33f), V(side * 0.76f, 1.24f, 0.37f), V(side * 0.72f, 0.42f, 0.44f), V(side * 0.72f, 0.42f, 0.4f), 0.006f, Palette.Black);
            b.Box(V(side * 0.765f, 1.25f, 0.35f), V(0.03f, 0.05f, 0.06f), Palette.DarkMetal);
            b.Cylinder(V(side * 0.13f, 0.4f, 0.36f), V(side * 0.14f, 0.5f, 0.33f), 0.008f, 0.008f, 6, Palette.Black);
            b.Box(V(side * 0.14f, 0.52f, 0.325f), V(0.02f, 0.045f, 0.035f), Palette.Black);
            b.Box(V(side * 0.14f, 0.543f, 0.325f), V(0.014f, 0.006f, 0.022f), Palette.Red);
        }
        // Rear bench and the shelf over the boot.
        b.Frustum(V(0, 0.3f, 1.08f), new(1.5f, 0.5f), new(1.46f, 0.48f), 0.15f, Cloth);
        b.Transform = Matrix4x4.CreateRotationX(0.18f) * Matrix4x4.CreateTranslation(0, 0.44f, 1.34f);
        b.Frustum(Vector3.Zero, new(1.5f, 0.12f), new(1.4f, 0.09f), 0.46f, Cloth);
        foreach (float x in (float[])[-0.45f, 0f, 0.45f]) b.Frustum(V(x, 0.47f, 0), new(0.24f, 0.08f), new(0.2f, 0.06f), 0.11f, Cloth);
        b.Transform = Matrix4x4.Identity;
        b.Box(V(0, 0.9f, 1.84f), V(1.5f, 0.02f, 0.72f), DashLow);
        // Next to the dog, a football.
        b.Ellipsoid(V(0.36f, 1.02f, 1.88f), new(0.11f, 0.11f, 0.11f), 7, 10, Palette.White);
        foreach (var (x, y, z) in new[] { (0.36f, 1.1f, 1.95f), (0.28f, 1.04f, 1.95f), (0.44f, 1.0f, 1.96f), (0.36f, 1.0f, 1.98f) })
            b.Ellipsoid(V(x, y, z), new(0.03f, 0.03f, 0.03f), 4, 6, Palette.Black);
    }

    /// <summary>The nodding dog that belongs behind the rear window of every family estate. It agrees with everything the driver does.</summary>
    static void Dog(BikeShape shape, Vector3 at)
    {
        MeshBuilder b = shape.Body;
        Color fur = new(176, 118, 62, 255), dark = new(110, 70, 40, 255);
        b.Ellipsoid(at + V(0, 0.07f, -0.05f), new(0.07f, 0.065f, 0.13f), 6, 9, fur);
        foreach (int side in Util.Sides) b.Cylinder(at + V(side * 0.045f, 0f, 0.05f), at + V(side * 0.04f, 0.07f, 0.03f), 0.02f, 0.02f, 6, fur);
        b.Cylinder(at + V(0, 0.115f, 0.035f), at + V(0, 0.13f, 0.045f), 0.04f, 0.038f, 10, Palette.Red);
        // The head hangs in the neck, and is measured from there.
        MeshBuilder head = shape.Hang(at + V(0, 0.15f, 0.045f), aside: 0.35f, along: 1.6f);
        Vector3 off = V(0, -0.15f, -0.045f);
        head.Ellipsoid(off + V(0, 0.16f, 0.07f), new(0.062f, 0.058f, 0.065f), 6, 9, fur);
        head.Ellipsoid(off + V(0, 0.145f, 0.13f), new(0.032f, 0.026f, 0.035f), 5, 7, new(222, 180, 128, 255));
        head.Ellipsoid(off + V(0, 0.156f, 0.163f), new(0.013f, 0.011f, 0.01f), 4, 6, Palette.Black);
        foreach (int side in Util.Sides)
        {
            head.Ellipsoid(off + V(side * 0.062f, 0.15f, 0.06f), new(0.016f, 0.048f, 0.03f), 5, 7, dark);
            head.Ellipsoid(off + V(side * 0.026f, 0.178f, 0.123f), new(0.01f, 0.012f, 0.008f), 4, 6, Palette.Black);
        }
    }

    /// <summary>Two fluffy dice on the mirror. They hang so high that they are never in front of the road.</summary>
    static void Dice(BikeShape shape, Vector3 mirror)
    {
        MeshBuilder b = shape.Hang(mirror + V(0.01f, -BikeShape.InnerHeight - 0.008f, -0.02f), 1.3f, 1.3f);
        Color plush = new(238, 238, 244, 255);
        foreach (var (x, low, turn) in new[] { (-0.013f, -0.03f, 0.5f), (0.014f, -0.036f, -0.35f) })
        {
            b.Cylinder(V(x * 0.3f, 0, 0), V(x, low, 0), 0.0012f, 0.0012f, 4, DarkRed);
            b.Transform = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, low - 0.0095f, 0);
            b.Box(Vector3.Zero, V(0.019f, 0.019f, 0.019f), plush);
            foreach (var (u, v) in new[] { (-0.005f, 0.005f), (0f, 0f), (0.005f, -0.005f) }) b.Box(V(u, v, 0.0098f), V(0.0036f, 0.0036f, 0.0006f), Palette.Black);
            b.Transform = Matrix4x4.Identity;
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
        b.Cylinder(V(0, 0, -0.005f), V(0, 0, -0.002f), 0.02f, 0.018f, 12, Chrome);
        VehicleModels.PixelText(b, "F", V(0, 0, -0.0015f), 0.0045f, DarkRed, 0.002f);
        // Buttons nobody has ever read the manual for.
        foreach (int side in Util.Sides)
        {
            b.Box(V(side * 0.098f, 0.011f, 0.007f), V(0.034f, 0.021f, 0.012f), Palette.Black);
            foreach (int half in Util.Sides)
                b.Box(V(side * 0.098f + half * 0.0085f, 0.011f, 0.0135f), V(0.012f, 0.012f, 0.004f), side < 0 && half > 0 ? Palette.Red : Palette.Metal);
        }
        b.Cylinder(V(0, 0, -0.18f), V(0, 0, -0.05f), 0.04f, 0.04f, 8, Trim);

        static Vector3 At(int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / parts);
            return V(cos * radius, sin * radius, 0);
        }
    }
}
