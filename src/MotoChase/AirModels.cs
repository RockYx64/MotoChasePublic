using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>A solid part of something that flies: a box with rounded edges, or a ball if the box has no size.</summary>
readonly record struct AirPart(Vector3 Center, Vector3 Half, float Radius);

/// <summary>A lamp that can be seen from miles away at night.</summary>
readonly record struct AirLamp(Vector3 Place, Color Color, float Size, bool Blinks = false);

/// <summary>
/// A kind of aircraft. Models face -Z like all vehicles, but the origin is in the middle of them, and the height is
/// counted from there.
/// </summary>
sealed class AircraftType : VehicleType
{
    public required AirPart[] Parts;
    /// <summary>The same paints at night, when some of them glow from the inside.</summary>
    public required Mesh[] Night;
    public AirLamp[] Lamps = [];
    /// <summary>In m/s. Always slower than the slowest jet, so nobody is ever hit from behind.</summary>
    public required (float Min, float Max) Cruise;
    /// <summary>Between which heights it likes to be.</summary>
    public required (float Low, float High) Band;
    /// <summary>How far it moves around its place sideways and up or down, and how many seconds that takes.</summary>
    public Vector2 Sway;
    public float SwayTime = 6f;
    /// <summary>How often one meets it, compared with the others.</summary>
    public required float Share;
    /// <summary>Also comes towards the player. Balloons and pigs have no idea where they are going anyway.</summary>
    public bool Oncoming;
    /// <summary>Something that turns or flaps: propellers, wings, a ring of lights.</summary>
    public Mesh? Moving;
    public Movement Moves;
    public Vector3[] MovingPlaces = [];
    /// <summary>Light one can see through, such as the beam of a flying saucer.</summary>
    public Mesh? Beam;
    public float FistScale = 4f;
    /// <summary>What is left after a suitcase has hit it, and what those who sat in it have to say about that.</summary>
    public required AirRest[] Rests;
    public required string[] Farewells;

    /// <summary>From its middle to the highest or lowest part.</summary>
    public float Reach => reach > 0f ? reach : reach = Parts.Max(p => MathF.Abs(p.Center.Y) + p.Half.Y + p.Radius);
    float reach;
}

enum Movement { None, Propeller, Wings, Ring }

/// <summary>Everything that is up there apart from the jet. All airlines are invented and hopefully stay so.</summary>
static partial class AirModels
{
    static readonly Color Skin = new(250, 198, 158, 255), Basket = new(178, 126, 78, 255), Rope = new(120, 96, 74, 255), Pig = new(248, 164, 178, 255),
        PigDark = new(232, 130, 150, 255);
    static readonly Color Lit = new(255, 214, 120, 255), RedLamp = new(255, 60, 50, 255), GreenLamp = new(70, 230, 100, 255), WhiteLamp = new(255, 250, 230, 255);

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static AircraftType[] BuildAll() => [Balloon(), Airliner(), BannerPlane(), FlyingPig(), Saucer(), FlyingSofa()];

    static (Mesh[] Day, Mesh[] Night) Paint(int count, Action<MeshBuilder, int, bool> build)
    {
        return ([.. Enumerable.Range(0, count).Select(i => Mesh(i, false))], [.. Enumerable.Range(0, count).Select(i => Mesh(i, true))]);

        Mesh Mesh(int paint, bool night)
        {
            var b = new MeshBuilder();
            build(b, paint, night);
            return b.Build();
        }
    }

    static Mesh Make(Action<MeshBuilder> build)
    {
        var b = new MeshBuilder();
        build(b);
        return b.Build();
    }

    /// <summary>A round body whose radius changes with the height.</summary>
    static void Lathe(MeshBuilder b, (float Radius, float Y)[] profile, int segments, Func<int, int, Color> color)
    {
        for (int ring = 0; ring + 1 < profile.Length; ring++)
            for (int i = 0; i < segments; i++)
                b.QuadOut(At(ring, i), At(ring, i + 1), At(ring + 1, i + 1), At(ring + 1, i), V(0, (profile[ring].Y + profile[ring + 1].Y) / 2f, 0), color(ring, i));

        Vector3 At(int ring, int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
            return V(sin * profile[ring].Radius, profile[ring].Y, cos * profile[ring].Radius);
        }
    }

    static AircraftType Balloon()
    {
        Color[][] colors =
        [
            [new(236, 74, 66, 255), new(255, 206, 64, 255), new(66, 150, 236, 255), new(110, 200, 100, 255)],
            [new(232, 70, 74, 255), new(250, 246, 238, 255)],
            [new(255, 212, 60, 255)],
            [new(120, 88, 200, 255), new(255, 150, 60, 255), new(250, 232, 180, 255)],
            [new(64, 176, 176, 255), new(246, 250, 246, 255), new(30, 110, 130, 255)],
        ];
        (float, float)[] profile = [(0.1f, 16f), (5.5f, 15.1f), (9.6f, 12.4f), (12f, 8.2f), (12.7f, 3.6f), (11.6f, -1f), (8.8f, -5.6f), (5.6f, -9.6f),
            (3.4f, -12.2f)];
        var (day, night) = Paint(colors.Length, (b, paint, dark) =>
        {
            Color[] set = colors[paint];
            // At night the flame lights the balloon up like a lantern, most of all close to it. By day the sun shines through.
            (b.Glow, b.SoftGlow) = (dark, 0.4f);
            Lathe(b, profile, 16, (ring, i) =>
            {
                Color c = paint switch
                {
                    1 => set[(i / 2 + ring / 2) % 2],
                    3 => ring is 3 or 4 ? set[(i + ring) % 2 + 1] : set[ring < 3 ? 0 : 1],
                    4 => ring is 3 or 4 ? set[1] : set[ring % 2 * 2],
                    _ => set[i / 2 % set.Length],
                };
                return dark ? Util.Mix(Palette.Black, c, 0.42f + 0.055f * ring) : c;
            });
            if (paint == 2)
                foreach (int face in Util.Sides)
                {
                    // Smiles in both directions, whatever is coming.
                    foreach (int side in Util.Sides) b.Ellipsoid(V(side * 4.1f, 6.6f, face * 11.2f), new(1.5f, 2.3f, 0.9f), 6, 10, Palette.Black);
                    for (int i = 0; i < 8; i++)
                    {
                        float a0 = Util.Lerp(-1f, 1f, i / 8f), a1 = Util.Lerp(-1f, 1f, (i + 1) / 8f);
                        b.Cylinder(Mouth(a0), Mouth(a1), 0.55f, 0.55f, 6, Palette.Black);
                    }

                    Vector3 Mouth(float a)
                    {
                        float x = a * 6.4f, y = 0.2f + a * a * 2.6f;
                        return V(x, y, face * MathF.Sqrt(MathF.Max(1f, 12.2f * 12.2f - x * x)));
                    }
                }
            (b.Glow, b.SoftGlow) = (false, 0f);

            BasketForTwo(b);
            b.Glow = true;
            b.Cylinder(V(0, -13.6f, 0), V(0, -10.4f, 0), 0.75f, 0.1f, 7, new(255, 190, 80, 255), caps: false);
            b.Glow = false;
        });
        return new AircraftType
        {
            Name = "Hot air balloon", Class = VehicleClass.Van, Heavy = false, Length = 25f, Width = 25f, Height = 16f, Paints = day, Night = night,
            Colors = [.. colors.Select(c => c[0])], Lamp = default, Horn = HornSound.Jingle, Fist = V(-1.2f, -15.6f, 0.6f), FistScale = 5f, Sleeve = Palette.Red,
            Shouts = ["NO SHARP NOSES!", "WHO BRAKES FOR US?", "I HAVE NO STEERING WHEEL!", "MIND THE BASKET!", "IT IS SUNDAY, SLOW DOWN!", "OUR SANDWICHES!"],
            Quip = "Hot air was no match for hot steel.",
            Parts = [new(V(0, 3.4f, 0), Vector3.Zero, 12.4f), new(V(0, -7f, 0), Vector3.Zero, 6.5f), new(V(0, -17f, 0), new(1f, 1f, 1f), 0.6f)],
            Lamps = [new(V(0, -11f, 0), new(255, 170, 70, 255), 0.75f)],
            Rests = BalloonRests(), Farewells = BalloonFarewells,
            Cruise = (2f, 7f), Band = (62f, 205f), Sway = new(3f, 3.5f), SwayTime = 9f, Share = 1f,
        };
    }

    /// <summary>What hangs below a balloon.</summary>
    static void BasketForTwo(MeshBuilder b)
    {
        foreach (int x in Util.Sides)
            foreach (int z in Util.Sides) b.Cylinder(V(x * 1.25f, -16.2f, z * 1.25f), V(x * 2.4f, -12.2f, z * 2.4f), 0.09f, 0.09f, 5, Rope, caps: false);
        b.Frustum(V(0, -18.6f, 0), new(2.6f, 2.6f), new(3.1f, 3.1f), 2.4f, Basket, new(110, 76, 50, 255));
        b.Box(V(0, -16.2f, 0), V(3.4f, 0.4f, 3.4f), new(140, 94, 58, 255));
        Person(b, V(-0.7f, -15.9f, 0.3f), Palette.Red, 1.35f);
        Person(b, V(0.75f, -15.9f, -0.3f), new(66, 150, 236, 255), 1.25f);
    }

    /// <summary>Somebody from the chest upwards.</summary>
    static void Person(MeshBuilder b, Vector3 chest, Color shirt, float size)
    {
        b.Ellipsoid(chest, new(0.42f * size, 0.5f * size, 0.3f * size), 6, 9, shirt);
        b.Ellipsoid(chest + V(0, 0.75f * size, 0), new(0.3f * size, 0.33f * size, 0.3f * size), 6, 9, Skin);
        b.Ellipsoid(chest + V(0, 0.95f * size, 0.03f), new(0.32f * size, 0.2f * size, 0.32f * size), 5, 9, new(110, 72, 48, 255));
    }

    static AircraftType Airliner()
    {
        (string Name, Color Paint, Color Second)[] lines =
        [
            ("AIR SCARE", new(255, 146, 48, 255), new(236, 74, 66, 255)), ("AIR SICK", new(120, 200, 80, 255), new(40, 120, 90, 255)),
            ("NO WAY AIR", new(74, 160, 240, 255), new(255, 206, 64, 255)), ("AIR SORRY", new(255, 140, 180, 255), new(130, 90, 200, 255)),
        ];
        const float r = 3f, front = -20f, back = 21f;
        var (day, night) = Paint(lines.Length, (b, paint, dark) =>
        {
            var (name, color, second) = lines[paint];
            Color white = new(244, 246, 250, 255), grey = new(186, 192, 204, 255);
            // The body: round rings from the nose to the tail, which goes up at the end.
            (float Z, float Radius, float Up)[] rings =
                [(front, 0.3f, -0.6f), (front + 1f, 1.35f, -0.45f), (front + 3f, 2.35f, -0.2f), (front + 6f, r, 0f), (8f, r, 0f), (14f, 2.3f, 0.6f),
                    (back, 0.5f, 1.9f)];
            const int segments = 14;
            for (int i = 0; i + 1 < rings.Length; i++)
                for (int j = 0; j < segments; j++)
                {
                    Vector3 middle = V(0, (rings[i].Up + rings[i + 1].Up) / 2f, (rings[i].Z + rings[i + 1].Z) / 2f);
                    bool belly = j is >= 9 and <= 11;
                    b.QuadOut(Round(i, j), Round(i, j + 1), Round(i + 1, j + 1), Round(i + 1, j), middle,
                        i >= 4 && !belly ? i == 5 ? color : white : belly ? grey : white);
                }

            Vector3 Round(int ring, int j)
            {
                (float sin, float cos) = MathF.SinCos(MathF.Tau * (j + 0.5f) / segments);
                return V(cos * rings[ring].Radius, rings[ring].Up + sin * rings[ring].Radius, rings[ring].Z);
            }

            Color glass = dark ? Lit : new(52, 70, 96, 255);
            b.Box(V(0, 1.15f, front + 3.4f), V(3.4f, 0.95f, 2.2f), Palette.Black);
            b.Glow = dark;
            foreach (int side in Util.Sides)
                for (int i = 0; i < 17; i++)
                    if (i != 8) b.Box(V(side * (r - 0.08f), 0f, front + 7.5f + i * 1.25f), V(0.3f, 0.75f, 0.6f), glass);
            b.Glow = false;

            foreach (int side in Util.Sides)
            {
                Vector3 P(float x, float y, float z) => V(side * x, y, z);
                b.Blade(P(2.4f, -1.5f, -5.5f), P(20f, 0.4f, 5.4f), P(20f, 0.4f, 7.6f), P(2.4f, -1.5f, 3.6f), 0.75f, grey);
                b.Blade(P(20f, 0.4f, 5.4f), P(20.9f, 3.2f, 7.4f), P(20.9f, 3.2f, 8.6f), P(20f, 0.4f, 7.6f), 0.4f, color);
                // Engines that are far too big, as people like them.
                b.Cylinder(P(7.6f, -2.6f, -5.2f), P(7.6f, -2.6f, 0.6f), 1.7f, 1.35f, 14, color);
                b.Cylinder(P(7.6f, -2.6f, -5.35f), P(7.6f, -2.6f, -5.15f), 1.35f, 1.35f, 14, Palette.Black);
                b.Ellipsoid(P(7.6f, -2.6f, -5.4f), new(0.4f, 0.4f, 0.5f), 5, 8, Palette.White);
                b.Blade(P(0.6f, 1.7f, 15.5f), P(7.4f, 2.4f, 19.4f), P(7.4f, 2.4f, 21f), P(0.6f, 1.7f, 20f), 0.45f, grey);
                // The name, readable from both sides, big enough for people who are in a hurry.
                b.Transform = Matrix4x4.CreateRotationX(-0.52f) * Matrix4x4.CreateRotationY(side * MathF.PI / 2) * Matrix4x4.CreateTranslation(P(r * 0.85f, r * 0.51f, -3.5f));
                VehicleModels.PixelText(b, name, Vector3.Zero, 0.42f, second, 0.5f);
                b.Transform = Matrix4x4.Identity;
            }
            b.Blade(V(0, 2.4f, 12.5f), V(0, 2.2f, 20f), V(0, 10.4f, 22f), V(0, 10.4f, 18.6f), 0.55f, color);
            // The crest of the airline: somebody who does not feel well at all.
            foreach (int side in Util.Sides)
            {
                Vector3 face = V(side * 0.3f, 7f, 18.2f);
                b.Ellipsoid(face, new(0.25f, 1.7f, 1.7f), 7, 14, second);
                foreach (int eye in Util.Sides) b.Ellipsoid(face + V(side * 0.22f, 0.45f, eye * 0.55f), new(0.12f, 0.4f, 0.22f), 5, 8, Palette.Black);
                b.Box(face + V(side * 0.22f, -0.7f, 0), V(0.14f, 0.22f, 1.3f), Palette.Black);
            }
            // Seen from behind, this is what most people read.
            b.Glow = dark;
            b.Cylinder(V(0, 1.85f, back - 0.2f), V(0, 1.9f, back + 0.1f), 0.42f, 0.34f, 10, dark ? WhiteLamp : Palette.DarkMetal);
            b.Glow = false;
        });
        return new AircraftType
        {
            Name = "Airliner", Class = VehicleClass.Heavy, Heavy = true, Length = 42f, Width = 42f, Height = 10.4f, Paints = day, Night = night,
            Colors = [.. lines.Select(l => l.Paint)], Lamp = default, Horn = HornSound.Truck, Fist = V(-2.6f, 1.1f, front + 4.4f), FistScale = 6f,
                Sleeve = new(40, 60, 110, 255),
            Shouts = ["MY TOMATO JUICE!", "THIS IS YOUR CAPTAIN: DUCK!", "SEAT BELTS, EVERYBODY!", "ARE THOSE SUITCASES?!", "WE ARE NOT LANDING HERE!",
                "CHICKEN OR PASTA?!"],
            Quip = "Now boarding: your parachute.",
            Parts =
            [
                new(V(0, 0, 0), new(0, 0, 18f), 2.9f), new(V(0, -0.6f, 1.5f), new(19.8f, 0.5f, 5f), 0.5f), new(V(-7.6f, -2.6f, -2.3f), new(0, 0, 1.6f), 1.6f),
                new(V(7.6f, -2.6f, -2.3f), new(0, 0, 1.6f), 1.6f), new(V(0, 5.6f, 18f), new(0, 4.4f, 2.5f), 0.4f), new(V(0, 2.1f, 18.5f), new(7f, 0.2f, 2f), 0.3f),
            ],
            Lamps =
            [
                new(V(-20.8f, 3f, 7.4f), RedLamp, 0.5f), new(V(20.8f, 3f, 7.4f), GreenLamp, 0.5f), new(V(0, 1.9f, 21.4f), WhiteLamp, 0.6f),
                new(V(0, 3.4f, 0), RedLamp, 0.8f, Blinks: true), new(V(0, -3.2f, -8f), WhiteLamp, 0.9f, Blinks: true),
            ],
            Rests = AirlinerRests(), Farewells = AirlinerFarewells,
            Cruise = (88f, 108f), Band = (95f, 215f), Sway = new(2f, 1.5f), SwayTime = 7f, Share = 0.55f, Oncoming = true,
        };
    }

    static AircraftType BannerPlane()
    {
        (string First, string Second, Color Paint)[] banners =
        [
            ("MIND", "THE GAP", new(236, 74, 66, 255)), ("MARRY ME", "SHE SAID NO", new(255, 206, 64, 255)), ("HI MOM", "", new(66, 150, 236, 255)),
            ("DO NOT", "READ THIS", new(110, 196, 100, 255)), ("THE END", "IS NEAR", new(255, 146, 48, 255)),
        ];
        const float banner = 17f;
        var (day, night) = Paint(banners.Length, (b, paint, dark) =>
        {
            var (first, second, color) = banners[paint];
            Color dim = Util.Mix(color, Palette.Black, 0.2f), glass = dark ? Lit : Palette.Glass;
            // A fat little plane with its wing on top.
            b.Shell([Ring(-5.2f, 0.75f, 0.05f), Ring(-4.6f, 1.05f, 0.1f), Ring(-2.4f, 1.2f, 0.15f), Ring(1.2f, 1.15f, 0.2f), Ring(6.4f, 0.3f, 0.75f)],
                (i, j) => j >= 3 ? dim : color, dim, dim);
            b.Glow = dark;
            b.Frustum(V(0, 1.1f, -1.1f), new(2f, 3.4f), new(1.7f, 2.2f), 1.1f, glass, color);
            b.Glow = false;
            b.Box(V(0, 2.3f, -1f), V(17f, 0.34f, 2.9f), color);
            foreach (int side in Util.Sides)
            {
                b.Box(V(side * 7.3f, 2.3f, -1f), V(2.4f, 0.37f, 2.95f), Palette.White);
                b.Cylinder(V(side * 0.9f, -0.5f, -1f), V(side * 5f, 2.2f, -1f), 0.11f, 0.11f, 6, Palette.Metal);
                b.Cylinder(V(side * 0.7f, -0.8f, -2f), V(side * 1.3f, -1.9f, -2f), 0.12f, 0.12f, 6, Palette.Metal);
                b.Cylinder(V(side * 1.15f, -1.9f, -2f), V(side * 1.5f, -1.9f, -2f), 0.6f, 0.6f, 12, Palette.Tyre);
            }
            b.Box(V(0, 0.95f, 5.9f), V(6f, 0.24f, 1.5f), color);
            b.Blade(V(0, 0.9f, 4.9f), V(0, 0.9f, 6.7f), V(0, 3.2f, 7.1f), V(0, 3.2f, 6.1f), 0.24f, Palette.White);
            // The banner hangs across its way like a sail, so that people behind can read it. It works against the wind and for love.
            const float width = 21f, height = 7.4f;
            Color cloth = new(252, 250, 240, 255), letters = Util.Mix(color, Palette.Black, 0.35f);
            // Lit up at night, because advertising never sleeps.
            (b.Glow, b.SoftGlow) = (dark, 0.5f);
            for (int i = 0; i < 8; i++)
            {
                float x0 = (i / 8f - 0.5f) * width, x1 = ((i + 1) / 8f - 0.5f) * width;
                b.Blade(V(x0, -height / 2f, Belly(x0)), V(x1, -height / 2f, Belly(x1)), V(x1, height / 2f, Belly(x1)), V(x0, height / 2f, Belly(x0)),
                    0.12f, dark ? Util.Mix(cloth, Palette.Black, 0.45f) : cloth);
            }
            foreach (int face in Util.Sides)
            {
                float turn = face > 0 ? 0f : MathF.PI;
                Write(first, second == "" ? 0f : 1.75f);
                if (second != "") Write(second, -1.75f);

                void Write(string text, float y)
                {
                    float pixel = MathF.Min(0.56f, 18.6f / VehicleModels.PixelWidth(text)), left = -pixel * VehicleModels.PixelWidth(text) / 2f;
                    foreach (var (column, row) in VehicleModels.Pixels(text))
                    {
                        float x = left + (column + 0.5f) * pixel;
                        b.Transform = Matrix4x4.CreateRotationY(turn);
                        Vector3 place = V(x, y + (2 - row) * pixel, 0);
                        b.Transform = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(0, 0, Belly(x * face) + face * 0.08f);
                        b.Box(place, V(pixel, pixel, 0.1f), letters);
                    }
                }
            }
            b.Transform = Matrix4x4.Identity;
            (b.Glow, b.SoftGlow) = (false, 0f);
            foreach (int side in Util.Sides)
                foreach (int up in Util.Sides) b.Cylinder(V(0, 0.8f, 6.4f), V(side * width / 2f, up * height / 2f, banner), 0.06f, 0.06f, 4, Rope, caps: false);

            static float Belly(float x) => banner + 1.5f * (1f - x * x / 110f);

            static Vector3[] Ring(float z, float radius, float up)
            {
                var ring = new Vector3[6];
                for (int i = 0; i < 6; i++)
                {
                    (float sin, float cos) = MathF.SinCos(MathF.PI * i / 5f);
                    ring[i] = V(sin * radius, up + cos * radius, z);
                }
                return ring;
            }
        });
        Mesh propeller = Make(b =>
        {
            b.Ellipsoid(Vector3.Zero, new(0.35f, 0.35f, 0.5f), 5, 9, Palette.White);
            b.Box(V(0, 0, -0.1f), V(4.6f, 0.4f, 0.12f), Palette.DarkMetal);
        });
        return new AircraftType
        {
            Name = "Banner plane", Class = VehicleClass.Car, Heavy = false, Length = 26f, Width = 21f, Height = 4f, Paints = day, Night = night,
            Colors = [.. banners.Select(p => p.Paint)], Lamp = default, Horn = HornSound.Car, Fist = V(-1.1f, 1.7f, -1.4f), FistScale = 3.6f,
                Sleeve = new(120, 82, 54, 255),
            Shouts = ["CAN YOU NOT READ?!", "I AM WORKING HERE!", "MY PROPELLER!", "SHE HAS NOT SEEN IT YET!", "THAT WAS HAND PAINTED!", "WATCH THE ROPE!"],
            Quip = "You should have read the banner.",
            Parts = [new(V(0, 0.3f, -0.5f), new(0, 0, 4.5f), 1.2f), new(V(0, 2.3f, -1f), new(8.3f, 0.1f, 1.4f), 0.2f),
                new(V(0, 0, banner + 1f), new(10.3f, 3.5f, 0.8f), 0.2f)],
            Lamps =
            [
                new(V(-8.5f, 2.3f, -1f), RedLamp, 0.4f), new(V(8.5f, 2.3f, -1f), GreenLamp, 0.4f), new(V(0, 3.4f, 6.6f), WhiteLamp, 0.5f, Blinks: true),
                new(V(0, 3.9f, banner), new(255, 220, 150, 255), 0.5f),
            ],
            Moving = propeller, Moves = Movement.Propeller, MovingPlaces = [V(0, 0.05f, -5.5f)],
            Rests = BannerRests(), Farewells = BannerFarewells,
            Cruise = (48f, 66f), Band = (58f, 200f), Sway = new(10f, 4f), SwayTime = 7.5f, Share = 0.7f, Oncoming = true,
        };
    }

    static AircraftType FlyingPig()
    {
        Color[] scarves = [new(236, 74, 66, 255), new(66, 150, 236, 255), new(255, 206, 64, 255)];
        var (day, night) = Paint(scarves.Length, (b, paint, dark) =>
        {
            b.Ellipsoid(Vector3.Zero, new(4.2f, 4f, 5.6f), 10, 16, Pig);
            b.Ellipsoid(V(0, 1.4f, -5.2f), new(2.9f, 2.7f, 2.6f), 9, 14, Pig);
            b.Cylinder(V(0, 0.9f, -7.2f), V(0, 0.8f, -8.5f), 1.25f, 1.15f, 14, PigDark);
            foreach (int side in Util.Sides)
            {
                b.Ellipsoid(V(side * 0.45f, 0.85f, -8.5f), new(0.24f, 0.38f, 0.12f), 5, 8, new(150, 70, 90, 255));
                b.Blade(V(side * 1f, 3.4f, -5.4f), V(side * 2.4f, 3f, -5.2f), V(side * 2.7f, 5f, -5.9f), V(side * 1.9f, 5.1f, -6f), 0.3f, PigDark);
                // Goggles, because nobody has windscreen wipers for eyes.
                b.Cylinder(V(side * 1.15f, 2.3f, -7.1f), V(side * 1.2f, 2.35f, -7.75f), 0.95f, 0.9f, 12, new(110, 76, 50, 255));
                b.Cylinder(V(side * 1.2f, 2.35f, -7.7f), V(side * 1.2f, 2.36f, -7.82f), 0.72f, 0.72f, 12, new(196, 232, 250, 255));
                b.Ellipsoid(V(side * 1.1f, 2.3f, -7.85f), new(0.28f, 0.34f, 0.1f), 5, 8, Palette.Black);
                foreach (float z in (float[])[-2.8f, 2.8f])
                {
                    b.Cylinder(V(side * 2f, -2.6f, z), V(side * 2.3f, -5f, z + 1.2f), 0.95f, 0.75f, 9, Pig);
                    b.Cylinder(V(side * 2.3f, -5f, z + 1.2f), V(side * 2.35f, -5.5f, z + 1.45f), 0.8f, 0.72f, 9, new(150, 80, 96, 255));
                }
            }
            b.Cylinder(V(-2.7f, 2.2f, -5.5f), V(2.7f, 2.2f, -5.5f), 0.3f, 0.3f, 6, new(110, 76, 50, 255));
            // A scarf in the wind and a tail that has seen better hairdressers.
            for (int i = 0; i < 10; i++)
            {
                float a0 = MathF.Tau * i / 10, a1 = MathF.Tau * (i + 1) / 10;
                b.Cylinder(V(MathF.Sin(a0) * 2.9f, 0.9f + MathF.Cos(a0) * 2.7f, -3.5f), V(MathF.Sin(a1) * 2.9f, 0.9f + MathF.Cos(a1) * 2.7f, -3.5f),
                    0.6f, 0.6f, 6, scarves[paint]);
            }
            b.Blade(V(1.2f, 3.6f, -3f), V(2.6f, 3.4f, -3f), V(3.4f, 5.4f, 4.5f), V(2.2f, 5.9f, 4.5f), 0.25f, scarves[paint]);
            for (int i = 0; i < 9; i++)
            {
                float a0 = i * 1.1f, a1 = (i + 1) * 1.1f;
                b.Cylinder(V(MathF.Sin(a0) * 0.6f, 0.8f + MathF.Cos(a0) * 0.6f, 5.4f + i * 0.24f),
                    V(MathF.Sin(a1) * 0.6f, 0.8f + MathF.Cos(a1) * 0.6f, 5.4f + (i + 1) * 0.24f), 0.24f, 0.22f, 6, PigDark);
            }
        });
        // One wing. Far too small for a pig, but nobody has told it.
        Mesh wing = Make(b =>
        {
            b.Ellipsoid(V(2.4f, 0, 0.2f), new(2.6f, 0.32f, 1.5f), 6, 12, Palette.White);
            for (int i = 0; i < 4; i++) b.Ellipsoid(V(1.4f + i * 1.1f, -0.05f, 1.6f - i * 0.12f), new(0.62f, 0.2f, 1.1f), 5, 8, new(232, 238, 246, 255));
        });
        return new AircraftType
        {
            Name = "Flying pig", Class = VehicleClass.Silly, Heavy = false, Length = 16f, Width = 9f, Height = 5.4f, Paints = day, Night = night,
            Colors = [Pig, Pig, Pig], Lamp = default, Horn = HornSound.Duck, Fist = V(-2.2f, 3f, -4f), FistScale = 5.5f, Sleeve = Pig,
            Shouts = ["OINK?!", "TOLD YOU IT WOULD HAPPEN!", "NOW YOU OWE THEM ALL MONEY!", "I AM ON A DIET!", "MAKE WAY FOR BACON!"],
            Quip = "You always said: when pigs fly.",
            Parts = [new(V(0, 0, 0), new(0, 0, 1.4f), 4.1f), new(V(0, 1.4f, -5.6f), new(0, 0, 1f), 2.6f)],
            // Lights of a bicycle, as the law demands.
            Lamps = [new(V(0, 1.2f, 7.8f), RedLamp, 0.7f), new(V(0, 4.6f, -6f), WhiteLamp, 0.6f)],
            Moving = wing, Moves = Movement.Wings, MovingPlaces = [V(3.4f, 1.8f, -0.4f)],
            Rests = PigRests(day), Farewells = PigFarewells,
            Cruise = (18f, 30f), Band = (58f, 170f), Sway = new(6f, 7f), SwayTime = 5f, Share = 0.24f,
        };
    }

    static AircraftType Saucer()
    {
        Color[] bodies = [new(176, 186, 204, 255), new(150, 206, 176, 255)];
        var (day, night) = Paint(bodies.Length, (b, paint, dark) =>
        {
            Color body = bodies[paint], alien = new(126, 226, 96, 255);
            Lathe(b, [(4.2f, 2.3f), (8.4f, 1f), (11f, 0f), (8f, -1.4f), (3.4f, -2.2f), (0.1f, -2.3f)], 20,
                (ring, i) => ring == 2 ? Util.Mix(body, Palette.Black, 0.22f) : i % 2 == 0 ? body : Util.Mix(body, Palette.White, 0.12f));
            b.Glow = true;
            b.Cylinder(V(0, -2.25f, 0), V(0, -2.5f, 0), 2.6f, 2.6f, 16, new(190, 255, 170, 255));
            b.Glow = false;
            // The driver, too curious to look at the road.
            b.Ellipsoid(V(0, 3f, 0), new(1.1f, 1.3f, 1f), 7, 10, alien);
            b.Ellipsoid(V(0, 5f, 0), new(1.6f, 1.45f, 1.4f), 8, 12, alien);
            foreach (int face in Util.Sides)
                foreach (int side in Util.Sides) b.Ellipsoid(V(side * 0.7f, 5.1f, face * 1.15f), new(0.46f, 0.66f, 0.35f), 6, 9, Palette.Black);
            foreach (int side in Util.Sides)
            {
                b.Cylinder(V(side * 0.6f, 6.2f, 0), V(side * 1.2f, 7.6f, 0), 0.1f, 0.08f, 5, alien);
                b.Ellipsoid(V(side * 1.2f, 7.7f, 0), new(0.28f, 0.28f, 0.28f), 5, 7, alien);
            }
            // Its lunch, or its new friend. Not even the cow knows.
            Cow(b, V(0, -13.5f, 0), 2.1f);
        });
        Mesh ring = Make(b =>
        {
            Color[] lamps = [new(255, 80, 80, 255), new(255, 220, 90, 255), new(100, 200, 255, 255)];
            b.Glow = true;
            for (int i = 0; i < 12; i++)
            {
                (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 12);
                b.Ellipsoid(V(sin * 10.6f, 0.1f, cos * 10.6f), new(0.62f, 0.62f, 0.62f), 5, 8, lamps[i % 3]);
            }
        });
        Mesh beam = Make(b =>
        {
            b.Glow = true;
            Color near = new(180, 255, 160, 120), far = new(180, 255, 160, 0);
            const int segments = 18;
            for (int i = 0; i < segments; i++) b.Quad(At(i, 2.5f, -2.5f), At(i + 1, 2.5f, -2.5f), At(i + 1, 9f, -34f), At(i, 9f, -34f), near, far);
            // The bubble the driver breathes in.
            Color glass = new(190, 240, 255, 70);
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < segments; i++)
                    b.QuadOut(Dome(i, row), Dome(i + 1, row), Dome(i + 1, row + 1), Dome(i, row + 1), V(0, 2f, 0), glass);

            Vector3 At(int i, float radius, float y)
            {
                (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
                return V(sin * radius, y, cos * radius);
            }

            Vector3 Dome(int i, int row)
            {
                (float sin, float cos) = MathF.SinCos(MathF.PI / 2 * row / 5f);
                return At(i, 4.2f * cos, 2.2f + 6f * sin);
            }
        });
        return new AircraftType
        {
            Name = "Flying saucer", Class = VehicleClass.Silly, Heavy = false, Length = 22f, Width = 22f, Height = 8.4f, Paints = day, Night = night,
            Colors = bodies, Lamp = default, Horn = HornSound.Moo, Fist = V(-2.4f, 3.4f, 0), FistScale = 5.5f, Sleeve = new(126, 226, 96, 255),
            Shouts = ["WE COME IN PEACE!", "TAKE US TO YOUR DRIVING TEACHER!", "JUST A WEATHER BALLOON!", "ONLY BORROWING THE COW!", "MOO!"],
            Quip = "First contact. A bit too hard.",
            Parts = [new(V(0, 0, 0), new(8.6f, 0.4f, 8.6f), 1.9f), new(V(0, 4.4f, 0), Vector3.Zero, 3.4f), new(V(0, -13.5f, 0), new(0.6f, 0.2f, 2f), 1.7f)],
            Lamps = [new(V(0, -3f, 0), new(170, 255, 150, 255), 0.9f), new(V(0, 7.8f, 0), new(255, 120, 220, 255), 0.6f, Blinks: true)],
            Moving = ring, Moves = Movement.Ring, MovingPlaces = [Vector3.Zero], Beam = beam,
            Rests = SaucerRests(), Farewells = SaucerFarewells,
            Cruise = (10f, 40f), Band = (85f, 200f), Sway = new(14f, 5f), SwayTime = 4.5f, Share = 0.22f,
        };
    }

    static void Cow(MeshBuilder b, Vector3 middle, float size)
    {
        Matrix4x4 before = b.Transform;
        b.Transform = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(0.35f) * Matrix4x4.CreateRotationY(0.5f) * Matrix4x4.CreateTranslation(middle) * before;
        Color pink = new(246, 180, 180, 255);
        b.Ellipsoid(Vector3.Zero, new(0.72f, 0.68f, 1.25f), 8, 12, Palette.White);
        b.Ellipsoid(V(0.4f, 0.25f, 0.4f), new(0.42f, 0.42f, 0.5f), 6, 9, Palette.Black);
        b.Ellipsoid(V(-0.42f, 0.1f, -0.4f), new(0.38f, 0.45f, 0.42f), 6, 9, Palette.Black);
        b.Ellipsoid(V(0, 0.55f, -1.5f), new(0.42f, 0.45f, 0.5f), 7, 10, Palette.White);
        b.Ellipsoid(V(0, 0.42f, -1.95f), new(0.34f, 0.27f, 0.24f), 6, 9, pink);
        b.Ellipsoid(V(0, -0.62f, 0.5f), new(0.32f, 0.24f, 0.32f), 5, 8, pink);
        foreach (int side in Util.Sides)
        {
            b.Ellipsoid(V(side * 0.22f, 0.72f, -1.88f), new(0.13f, 0.15f, 0.1f), 5, 7, Palette.White);
            b.Ellipsoid(V(side * 0.22f, 0.74f, -1.96f), new(0.06f, 0.07f, 0.05f), 4, 6, Palette.Black);
            b.Ellipsoid(V(side * 0.52f, 0.75f, -1.4f), new(0.22f, 0.1f, 0.1f), 4, 7, Palette.Black);
            b.Cylinder(V(side * 0.18f, 0.95f, -1.5f), V(side * 0.3f, 1.25f, -1.5f), 0.07f, 0.02f, 5, new(236, 224, 196, 255));
            // All four legs look for the ground.
            b.Cylinder(V(side * 0.4f, -0.4f, -0.8f), V(side * 0.7f, -1.2f, -1.2f), 0.15f, 0.12f, 6, Palette.White);
            b.Cylinder(V(side * 0.4f, -0.4f, 0.8f), V(side * 0.75f, -1.15f, 1.2f), 0.15f, 0.12f, 6, Palette.White);
        }
        b.Cylinder(V(0, 0.3f, 1.2f), V(0.2f, 0.9f, 1.8f), 0.06f, 0.05f, 5, Palette.White);
        b.Ellipsoid(V(0.2f, 0.95f, 1.85f), new(0.12f, 0.16f, 0.12f), 4, 6, Palette.Black);
        b.Transform = before;
    }

    static AircraftType FlyingSofa()
    {
        Color[] sofas = [new(200, 70, 84, 255), new(70, 140, 130, 255)];
        Color[] party = [new(255, 80, 80, 255), new(255, 206, 64, 255), new(80, 170, 255, 255), new(120, 220, 110, 255), new(255, 140, 190, 255),
            new(180, 120, 240, 255)];
        var (day, night) = Paint(sofas.Length, (b, paint, dark) =>
        {
            SofaWithCat(b, sofas[paint]);
            for (int i = 0; i < 26; i++)
            {
                float y = Util.Lerp(-1f, 8.2f, Util.Hash01(i, 1)), wide = 5.4f * MathF.Sqrt(MathF.Max(0.1f, 1f - MathF.Pow((y - 3.2f) / 6f, 2f)));
                (float sin, float cos) = MathF.SinCos(i * 2.4f);
                Vector3 p = V(sin * wide * 0.8f, y, cos * wide * 0.8f);
                Color c = party[i % party.Length];
                b.Glow = dark;
                b.Ellipsoid(p, new(1.45f, 1.7f, 1.45f), 6, 9, dark ? Util.Mix(Palette.Black, c, 0.5f) : c);
                b.Glow = false;
                if (i % 2 == 0) b.Cylinder(p - V(0, 1.6f, 0), V(MathF.Sign(sin) * 3.6f, -7.2f, -0.4f), 0.035f, 0.035f, 3, Palette.White, caps: false);
            }
        });
        return new AircraftType
        {
            Name = "Flying sofa", Class = VehicleClass.Silly, Heavy = false, Length = 12f, Width = 13f, Height = 10f, Paints = day, Night = night,
            Colors = sofas, Lamp = default, Horn = HornSound.Cucaracha, Fist = V(-2.6f, -6.6f, 0.4f), FistScale = 3.2f, Sleeve = new(120, 96, 196, 255),
            Shouts = ["THE CAT IS STILL SLEEPING!", "I ONLY WANTED A BETTER VIEW!", "DO YOU HAVE A LADDER?", "NOTHING SHARP, PLEASE!", "I AM WATCHING THE ROAD!"],
            Quip = "The cat did not even wake up.",
            Parts = [new(V(0, 3.4f, 0), new(0.4f, 1.4f, 0.4f), 5.2f), new(V(0, -7.9f, 0), new(3.9f, 1.9f, 1.5f), 0.3f)],
            Lamps = [new(V(0, 3.4f, 0), new(255, 190, 120, 255), 0.7f)],
            Rests = SofaRests(sofas, party), Farewells = SofaFarewells,
            Cruise = (2f, 8f), Band = (60f, 195f), Sway = new(4f, 5f), SwayTime = 7f, Share = 0.22f,
        };
    }

    static void SofaWithCat(MeshBuilder b, Color sofa)
    {
        Color dim = Util.Mix(sofa, Palette.Black, 0.2f), light = Util.Mix(sofa, Palette.White, 0.14f);
        // The seat looks back, so everybody behind can see who is sitting on it.
        b.Box(V(0, -9.6f, 0), V(8f, 1.1f, 3.4f), dim);
        foreach (int side in Util.Sides)
        {
            b.Box(V(side * 1.75f, -8.75f, 0.25f), V(3.3f, 0.75f, 2.9f), light);
            b.Box(V(side * 3.8f, -8.5f, 0.1f), V(1f, 2f, 3.6f), sofa);
            b.Cylinder(V(side * 3.8f, -7.5f, 1.9f), V(side * 3.8f, -7.5f, -1.7f), 0.55f, 0.55f, 10, sofa);
        }
        b.Box(V(0, -7.5f, -1.4f), V(8f, 3.6f, 0.9f), sofa);
        Person(b, V(-1.6f, -7.2f, 0f), new(120, 96, 196, 255), 1.7f);
        foreach (int side in Util.Sides) b.Cylinder(V(-1.6f + side * 0.35f, -8.1f, 0.4f), V(-1.6f + side * 0.35f, -9.4f, 1.9f), 0.3f, 0.26f, 8,
            new(66, 84, 130, 255));
        // The cat has not noticed anything.
        Color cat = new(255, 160, 70, 255);
        b.Ellipsoid(V(1.8f, -7.95f, 0.3f), new(1.1f, 0.55f, 0.8f), 7, 12, cat);
        b.Ellipsoid(V(1.05f, -7.75f, 0.9f), new(0.48f, 0.42f, 0.42f), 6, 10, cat);
        foreach (int side in Util.Sides) b.Cylinder(V(1.05f + side * 0.26f, -7.45f, 0.85f), V(1.05f + side * 0.32f, -7.05f, 0.85f), 0.16f, 0.02f, 4, cat);
        b.Cylinder(V(2.7f, -8f, 0.7f), V(1.7f, -8.1f, 1.3f), 0.17f, 0.14f, 6, new(236, 130, 50, 255));
    }
}
