using System.Numerics;
using Raylib_cs;

namespace MotoChase;

enum VehicleClass { Car, Van, Heavy, Silly, Granny }

enum HornSound { Car, Truck, Jingle, Duck, Moo, Cucaracha }

/// <summary>A kind of vehicle: size, look and character. Models face -Z with the origin on the road.</summary>
class VehicleType
{
    public required string Name;
    public required float Length, Width, Height;
    public required Mesh[] Paints;
    /// <summary>The colours of these paints, for the parts that fly off.</summary>
    public required Color[] Colors;
    /// <summary>Rear lamp position for x &gt; 0; mirrored for the other side.</summary>
    public required Vector3 Lamp;
    public required VehicleClass Class;
    /// <summary>Slow and big: stays in the right lanes.</summary>
    public required bool Heavy;
    public required HornSound Horn;
    /// <summary>Where the driver sticks an arm out to shake a fist.</summary>
    public required Vector3 Fist;
    public required Color Sleeve;
    /// <summary>What the driver shouts after a close pass.</summary>
    public required string[] Shouts;
    /// <summary>Comment on the results screen after crashing into this vehicle.</summary>
    public string? Quip;
}

static partial class VehicleModels
{
    static readonly Color[] CarPaints =
    [
        new(240, 82, 66, 255), new(66, 150, 236, 255), new(250, 196, 52, 255), new(240, 240, 236, 255),
        new(96, 190, 120, 255), new(150, 104, 206, 255), new(92, 98, 116, 255), new(255, 140, 170, 255),
    ];

    static readonly Color[] TruckPaints =
        [new(238, 120, 48, 255), new(70, 172, 176, 255), new(208, 66, 90, 255), new(84, 116, 206, 255)];

    static readonly Color TailLamp = new(150, 28, 30, 255);
    /// <summary>What is dark between the spokes.</summary>
    static readonly Color Rim = new(62, 64, 74, 255);
    static readonly Color HeadLamp = new(255, 246, 210, 255);

    public static VehicleType[] BuildAll() =>
    [
        Make("Hatchback", VehicleClass.Car, 3.7f, 1.72f, 1.55f, CarPaints, Hatchback, new(-0.8f, 1.05f, 0f)),
        Make("Sedan", VehicleClass.Car, 4.6f, 1.82f, 1.42f, CarPaints, Sedan, new(-0.85f, 1.0f, -0.1f)),
        Make("Pickup", VehicleClass.Car, 5.2f, 1.95f, 1.75f, CarPaints, Pickup, new(-0.88f, 1.15f, -0.6f)),
        Make("Van", VehicleClass.Van, 5.4f, 2.05f, 2.35f, CarPaints, Van, new(-0.95f, 1.5f, -1.0f)),
        Make("Box truck", VehicleClass.Heavy, 8.6f, 2.45f, 3.5f, TruckPaints, BoxTruck, new(-1.2f, 1.7f, -3.4f), HornSound.Truck),
        Make("Semi", VehicleClass.Heavy, 14.5f, 2.5f, 3.9f, TruckPaints, Semi, new(-1.25f, 2.1f, -6.3f), HornSound.Truck),
        Make("Coach", VehicleClass.Heavy, 11.5f, 2.5f, 3.35f, TruckPaints, Coach, new(-1.25f, 1.9f, -4.9f), HornSound.Truck,
            ["MY PASSENGERS!", "WE HAVE A SCHEDULE!", "BACK SEAT, SIT DOWN!"]),

        Make("Hot dog truck", VehicleClass.Silly, 6.2f, 2.15f, 3.2f, [new(250, 206, 70, 255), new(238, 92, 72, 255)], HotDogTruck,
            new(-1.05f, 1.5f, -1.5f), HornSound.Jingle, ["MIND THE MUSTARD!", "YOU FORGOT THE KETCHUP!", "NO CUTTING THE LINE!"],
            "You met the wurst."),
        Make("Bathtub", VehicleClass.Silly, 2.7f, 1.5f, 1.8f, [Palette.White, new(255, 196, 214, 255), new(170, 224, 240, 255)], Bathtub,
            new(-0.25f, 1.3f, 0.45f), HornSound.Duck, ["I AM NOT DRESSED!", "MY RUBBER DUCK!", "CLOSE THE DOOR!"],
            "Clean hit.", sleeve: Skin),
        Make("Cow trailer", VehicleClass.Silly, 10.2f, 2.3f, 2.5f, CarPaints, CowTrailer,
            new(-0.95f, 1.15f, -3.1f), HornSound.Moo, ["MOOOOVE!", "THE LADIES ARE SHY!", "MOO?!"],
            "Udderly unlucky.", heavy: true),
        Make("Sofa car", VehicleClass.Silly, 4.6f, 1.85f, 2.45f, CarPaints, SofaCar,
            new(-0.85f, 1.0f, -0.1f), HornSound.Car, ["NOT THE SOFA!", "THAT IS AN ANTIQUE!", "THE CAT IS SLEEPING!"],
            "At least there was a sofa."),

        Make("Granny", VehicleClass.Granny, 2.7f, 1.5f, 1.95f, [new(236, 150, 214, 255)], GrannyCar,
            new(-0.28f, 1.2f, 0.32f), HornSound.Cucaracha, ["MOVE IT, SONNY!"],
            "Knocked out by a granny.", sleeve: Cardigan),
    ];

    static readonly string[] CommonShouts =
        ["HEY!", "MY MIRROR!", "ARE YOU NUTS?!", "I JUST WASHED IT!", "WHOA!", "WATCH IT!", "MY COFFEE!", "NICE HELMET, CLOWN!"];

    delegate Vector3 Builder(MeshBuilder b, float length, float width, Color paint);

    static VehicleType Make(string name, VehicleClass kind, float length, float width, float height, Color[] paints, Builder build,
        Vector3 fist, HornSound horn = HornSound.Car, string[]? shouts = null, string? quip = null, bool heavy = false, Color? sleeve = null)
    {
        var meshes = new Mesh[paints.Length];
        Vector3 lamp = default;
        for (int i = 0; i < paints.Length; i++)
        {
            var b = new MeshBuilder();
            float sx = width / 2 + 0.12f, sz = length / 2 + 0.15f;
            b.Quad(new(-sx, 0.04f, sz), new(sx, 0.04f, sz), new(sx, 0.04f, -sz), new(-sx, 0.04f, -sz), Palette.Shadow);
            lamp = build(b, length, width, paints[i]);
            meshes[i] = b.Build();
        }
        return new VehicleType
        {
            Name = name, Class = kind, Length = length, Width = width, Height = height, Paints = meshes, Colors = paints, Lamp = lamp,
            Heavy = heavy || kind == VehicleClass.Heavy, Horn = horn, Fist = fist, Shouts = shouts ?? CommonShouts, Quip = quip,
            Sleeve = sleeve ?? new Color(96, 170, 226, 255),
        };
    }

    /// <summary>Wheels that turn, see <see cref="MeshBuilder.Axle"/>.</summary>
    /// <param name="spokes">Heavy vehicles have none, but a ring of holes and bolts.</param>
    static void Wheels(MeshBuilder b, float width, float radius, int spokes, params ReadOnlySpan<float> zs)
    {
        const float w = 0.26f;
        Matrix4x4 before = b.Transform;
        foreach (float z in zs)
            foreach (int side in Util.Sides)
            {
                float x = side * (width / 2 - w / 2 + 0.03f), outside = x + side * w / 2;
                Vector3 way = Vector3.UnitX * side;
                Vector2 axle = new(radius, Vector3.Transform(new(0, radius, z), before).Z);
                b.Axle = axle;
                b.Cylinder(new(x - w / 2, radius, z), new(x + w / 2, radius, z), radius, radius, 14, Palette.Tyre);
                b.Ring(At(0.004f), way, 0f, radius * 0.66f, 14, spokes > 0 ? Rim : Palette.Metal);
                b.Axle = axle with { X = -radius };
                // Light spokes on a dark rim, or dark holes in a steel one.
                int count = spokes > 0 ? spokes : 8;
                for (int i = 0; i < count; i++)
                {
                    b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / count) * Matrix4x4.CreateTranslation(At(0f)) * before;
                    if (spokes > 0) Flat(0.012f, 0.1f, 0.62f, 0.075f, 0.055f, Palette.Metal);
                    else Flat(0.008f, 0.36f, 0.52f, 0.06f, 0.07f, Rim);
                }
                b.Axle = axle;
                b.Transform = before;
                b.Ring(At(0.02f), way, 0f, radius * (spokes > 0 ? 0.17f : 0.24f), 10, spokes > 0 ? Palette.Metal : Palette.DarkMetal);
                if (spokes == 0)
                    for (int i = 0; i < 6; i++)
                    {
                        b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / 6) * Matrix4x4.CreateTranslation(At(0f)) * before;
                        Flat(0.03f, 0.13f, 0.2f, 0.04f, 0.04f, Palette.White);
                    }
                b.Transform = before;
                b.Axle = null;

                Vector3 At(float sticksOut) => new(outside + side * sticksOut, radius, z);

                // From one radius to another, flat on the wheel. Widths are shares of the radius as well.
                void Flat(float sticksOut, float from, float to, float half, float halfEnd, Color color)
                {
                    float sx = side * sticksOut;
                    b.QuadOut(new(sx, from * radius, -half * radius), new(sx, from * radius, half * radius), new(sx, to * radius, halfEnd * radius), new(sx, to * radius, -halfEnd * radius),
                        new(-side, 0, 0), color);
                }
            }
    }

    static Vector3 Lights(MeshBuilder b, float length, float width, float y, float size)
    {
        float x = width * 0.38f;
        foreach (int side in Util.Sides)
        {
            b.Box(new(side * x, y, length / 2), new(size, size * 0.62f, 0.08f), TailLamp);
            b.Glow = true;
            b.Box(new(side * x, y, -length / 2), new(size, size * 0.62f, 0.08f), HeadLamp);
            b.Glow = false;
        }
        return new Vector3(x, y, length / 2);
    }

    static void Plate(MeshBuilder b, float z, float y)
    {
        b.Box(new(0, y, z), new(0.52f, 0.13f, 0.04f), Palette.White);
        b.Box(new(-0.23f, y, z + 0.005f), new(0.05f, 0.12f, 0.04f), new(40, 80, 190, 255));
        for (int i = 0; i < 5; i++) b.Box(new(-0.13f + i * 0.075f, y, z + 0.01f), new(0.04f, 0.07f, 0.04f), Palette.Black);
    }

    /// <summary>Chunky lower body shared by all cars.</summary>
    static void CarBody(MeshBuilder b, float length, float width, Color paint)
    {
        Color dark = Util.Mix(paint, Palette.Black, 0.18f);
        b.Frustum(new(0, 0.26f, 0), new(width * 0.92f, length * 0.95f), new(width, length), 0.26f, dark);
        b.Frustum(new(0, 0.52f, 0), new(width, length), new(width * 0.92f, length * 0.94f), 0.34f, paint);
        b.Box(new(0, 0.36f, length / 2 - 0.02f), new(width * 0.96f, 0.17f, 0.16f), Palette.DarkMetal);
        b.Box(new(0, 0.36f, -length / 2 + 0.02f), new(width * 0.96f, 0.17f, 0.16f), Palette.DarkMetal);
        Wheels(b, width, 0.33f, 5, -length * 0.31f, length * 0.31f);
        Plate(b, length / 2 + 0.05f, 0.54f);
    }

    static void Cabin(MeshBuilder b, float z, float length, float width, float height, float rearSlope, Color roof)
    {
        var top = new Vector2(width * 0.80f, length * 0.62f);
        var shift = new Vector2(0, rearSlope);
        b.Frustum(new(0, 0.86f, z), new(width * 0.9f, length), top, height, Palette.Glass, roof, shift);
        b.Box(new(0, 0.86f + height + 0.02f, z + rearSlope), new(top.X + 0.05f, 0.07f, top.Y + 0.05f), roof);
        foreach (int side in Util.Sides)
            b.Box(new(side * (width / 2 + 0.06f), 0.94f, z - length * 0.36f), new(0.16f, 0.13f, 0.1f), roof);
    }

    static Vector3 Hatchback(MeshBuilder b, float length, float width, Color paint)
    {
        CarBody(b, length, width, paint);
        Cabin(b, 0.42f, 2.5f, width, 0.6f, 0.2f, paint);
        b.Box(new(0, 1.0f, length / 2 + 0.02f), new(0.5f, 0.03f, 0.03f), Palette.DarkMetal);
        return Lights(b, length, width, 0.73f, 0.3f);
    }

    static Vector3 Sedan(MeshBuilder b, float length, float width, Color paint)
    {
        CarBody(b, length, width, paint);
        Cabin(b, 0.2f, 2.5f, width, 0.47f, 0.05f, paint);
        return Lights(b, length, width, 0.71f, 0.34f);
    }

    static Vector3 Pickup(MeshBuilder b, float length, float width, Color paint)
    {
        CarBody(b, length, width, paint);
        Cabin(b, -0.5f, 1.8f, width, 0.75f, 0.1f, paint);
        // Load bed with a few crates.
        float z = length / 2 - 0.95f;
        foreach (int side in Util.Sides) b.Box(new(side * width * 0.43f, 1.0f, z), new(0.1f, 0.32f, 1.7f), paint);
        b.Box(new(0, 1.0f, length / 2 - 0.12f), new(width * 0.88f, 0.32f, 0.1f), paint);
        b.Box(new(-0.35f, 1.12f, z), new(0.6f, 0.55f, 0.6f), new(196, 142, 84, 255));
        b.Box(new(0.38f, 1.06f, z + 0.2f), new(0.5f, 0.42f, 0.5f), new(214, 164, 104, 255));
        return Lights(b, length, width, 0.74f, 0.3f);
    }

    static Vector3 Van(MeshBuilder b, float length, float width, Color paint)
    {
        CarBody(b, length, width, paint);
        b.Frustum(new(0, 0.86f, 0.35f), new(width * 0.95f, length * 0.84f), new(width * 0.86f, length * 0.68f), 1.45f, paint, topShift: new(0, 0.32f));
        // Slanted windscreen and rear windows.
        b.Box(new(0, 1.65f, length / 2 - 0.13f), new(width * 0.72f, 0.5f, 0.12f), Palette.Glass);
        b.Box(new(0, 1.4f, length / 2 - 0.08f), new(0.03f, 1.3f, 0.1f), Palette.DarkMetal);
        foreach (int side in Util.Sides)
            b.Box(new(side * width * 0.455f, 1.6f, -length * 0.2f), new(0.08f, 0.5f, 0.9f), Palette.Glass);
        b.Box(new(0, 1.55f, -length * 0.27f - 0.26f), new(width * 0.74f, 0.55f, 0.35f), Palette.Glass);
        return Lights(b, length, width, 0.78f, 0.28f);
    }

    static void Cab(MeshBuilder b, float front, float width, float height, Color paint)
    {
        const float depth = 2.1f;
        float z = front + depth / 2;
        b.Frustum(new(0, 0.55f, z), new(width, depth), new(width * 0.95f, depth * 0.88f), height - 0.55f, paint, topShift: new(0, 0.1f));
        b.Box(new(0, height * 0.66f, front + 0.08f), new(width * 0.86f, height * 0.25f, 0.14f), Palette.Glass);
        b.Box(new(0, 0.62f, front + 0.02f), new(width * 0.98f, 0.35f, 0.2f), Palette.DarkMetal);
        foreach (int side in Util.Sides)
        {
            b.Box(new(side * width * 0.485f, height * 0.66f, z - 0.15f), new(0.08f, height * 0.22f, 1.0f), Palette.Glass);
            b.Box(new(side * (width / 2 + 0.12f), height * 0.66f, front + 0.15f), new(0.2f, 0.5f, 0.12f), Palette.DarkMetal);
        }
    }

    static void UnderrunBar(MeshBuilder b, float rear, float width)
    {
        const int stripes = 8;
        float w = width * 0.94f / stripes;
        for (int i = 0; i < stripes; i++)
            b.Box(new(-width * 0.47f + w * (i + 0.5f), 0.55f, rear - 0.04f), new(w, 0.2f, 0.1f), i % 2 == 0 ? Palette.Red : Palette.White);
        Plate(b, rear + 0.04f, 0.78f);
    }

    /// <summary>The box truck greets everyone behind it with a big smile.</summary>
    static Vector3 BoxTruck(MeshBuilder b, float length, float width, Color paint)
    {
        float rear = length / 2;
        Cab(b, -rear, width, 2.6f, paint);
        var box = new Color(250, 246, 234, 255);
        b.Box(new(0, 0.75f, 0.9f), new(width * 0.7f, 0.3f, length - 2.2f), Palette.DarkMetal);
        b.Box(new(0, 2.2f, 1.15f), new(width, 2.6f, length - 2.35f), box);
        b.Box(new(0, 1.05f, 1.15f), new(width + 0.02f, 0.28f, length - 2.33f), paint);
        foreach (int side in Util.Sides)
        {
            b.Ellipsoid(new(side * 0.5f, 2.72f, rear), new(0.2f, 0.32f, 0.05f), 6, 12, Palette.Black);
            b.Ellipsoid(new(side * 0.5f + 0.06f, 2.84f, rear + 0.04f), new(0.06f, 0.09f, 0.03f), 5, 8, Palette.White);
            b.Ellipsoid(new(side * 0.88f, 2.25f, rear), new(0.17f, 0.1f, 0.04f), 5, 10, new(255, 150, 150, 255));
        }
        for (int i = -5; i <= 5; i++)
        {
            float t = i / 5f;
            b.Box(new(t * 0.62f, 1.82f + 0.32f * t * t, rear), new(0.17f, 0.13f, 0.08f), Palette.Black);
        }
        Wheels(b, width, 0.46f, 0, -rear + 1.1f, rear - 1.6f);
        UnderrunBar(b, rear, width);
        return Lights(b, length, width, 0.98f, 0.32f);
    }

    static Vector3 Semi(MeshBuilder b, float length, float width, Color paint)
    {
        float rear = length / 2;
        Cab(b, -rear, width, 3.3f, paint);
        float trailer = length - 2.8f, z = rear - trailer / 2;
        b.Box(new(0, 0.95f, 0.3f), new(width * 0.6f, 0.3f, length - 1.5f), Palette.DarkMetal);
        b.Box(new(0, 2.5f, z), new(width, 2.75f, trailer), paint);
        b.Box(new(0, 2.5f, z), new(width + 0.03f, 0.55f, trailer - 0.6f), Palette.White);
        // Rear doors.
        b.Box(new(0, 2.5f, rear), new(width * 0.92f, 2.5f, 0.05f), Util.Mix(paint, Palette.White, 0.25f));
        b.Box(new(0, 2.5f, rear + 0.02f), new(0.04f, 2.5f, 0.06f), Palette.DarkMetal);
        foreach (int side in Util.Sides)
        {
            b.Cylinder(new(side * 0.3f, 1.3f, rear + 0.05f), new(side * 0.3f, 3.7f, rear + 0.05f), 0.03f, 0.03f, 6, Palette.Metal);
            b.Box(new(side * 0.42f, 2.2f, rear + 0.06f), new(0.3f, 0.06f, 0.06f), Palette.Metal);
            b.Cylinder(new(side * width * 0.42f, 1.2f, -rear + 2.3f), new(side * width * 0.42f, 3.7f, -rear + 2.3f), 0.08f, 0.08f, 8, Palette.Metal);
        }
        Wheels(b, width, 0.5f, 0, -rear + 1.0f, -rear + 3.3f, rear - 3.6f, rear - 2.4f, rear - 1.2f);
        UnderrunBar(b, rear, width);
        return Lights(b, length, width, 1.0f, 0.34f);
    }

    static Vector3 Coach(MeshBuilder b, float length, float width, Color paint)
    {
        float rear = length / 2;
        b.Frustum(new(0, 0.4f, 0), new(width * 0.97f, length * 0.985f), new(width, length), 1.2f, paint);
        b.Frustum(new(0, 1.6f, 0), new(width, length), new(width * 0.93f, length * 0.97f), 1.7f, Palette.White, paint);
        b.Box(new(0, 2.35f, 0), new(width * 0.99f, 0.75f, length * 0.9f), Palette.Glass);
        b.Box(new(0, 2.4f, 0.1f), new(width * 0.82f, 0.8f, length * 0.985f), Palette.Glass);
        b.Box(new(0, 1.65f, 0), new(width + 0.02f, 0.12f, length * 0.99f), Palette.Yellow);
        for (int i = 0; i < 4; i++) b.Box(new(0, 0.95f + i * 0.13f, rear), new(1.0f, 0.05f, 0.05f), Palette.DarkMetal);
        Wheels(b, width, 0.48f, 0, -rear + 2.3f, rear - 2.9f);
        Plate(b, rear + 0.03f, 0.68f);
        return Lights(b, length, width, 1.15f, 0.32f);
    }
}
