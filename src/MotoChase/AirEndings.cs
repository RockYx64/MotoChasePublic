using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What is left of everything that flies, and what those on board say about it. Nobody is ever hurt.</summary>
static partial class AirModels
{
    static readonly string[] BalloonFarewells =
        ["IT WAS ONLY HOT AIR!", "THAT WAS OUR HONEYMOON!", "WHO THROWS A SUITCASE?!", "I STILL HAVE THE SANDWICHES!", "DOWN IS ALSO A DIRECTION!"];
    static readonly string[] AirlinerFarewells =
        ["THANK YOU FOR FLYING WITH US!", "SO THAT IS WHERE MY LUGGAGE WAS!", "ARE WE THERE YET?", "I WANTED A WINDOW SEAT!", "STILL FASTER THAN THE TRAIN!"];
    static readonly string[] BannerFarewells = ["NOW IT IS A LEAFLET!", "THAT WILL COST EXTRA!", "THE PAINT WAS STILL WET!", "SHE WOULD HAVE SAID YES!"];
    static readonly string[] PigFarewells = ["BACK TO WALKING, THEN!", "OINK! MY FEATHERS!", "I KNEW IT WAS TOO GOOD!", "PIGS CAN ALSO GLIDE!"];
    static readonly string[] SaucerFarewells = ["MOO! FINALLY!", "WE COME IN PIECES!", "THE COW IS FINE, THANKS!", "THIS GOES INTO MY REPORT!"];
    static readonly string[] SofaFarewells = ["THE CAT DID NOT NOTICE!", "MIND THE CUSHIONS!", "AT LEAST I AM SITTING!", "THAT WAS THE LIFT DOWN!"];

    /// <summary>What the banner planes have to say instead, in the order of their paints.</summary>
    static readonly (string First, string Second)[] Answers = [("WHAT", "GAP?"), ("STILL", "SINGLE"), ("BYE MOM", ""), ("I SAID", "DO NOT"), ("THIS WAS", "THE END")];

    public static readonly Color[] ChuteColors = [Palette.Red, new(255, 206, 64, 255), new(66, 150, 236, 255), new(120, 196, 90, 255)];

    static AirRest[] BalloonRests()
    {
        // Every other stripe is a bit darker, the rest is up to the paint of the balloon.
        Mesh skin = Make(b => Lathe(b, [(0.1f, 12.4f), (6f, 11.4f), (10.4f, 8f), (12.2f, 2.8f), (11f, -2.6f), (7.4f, -8.4f), (3.4f, -14f)], 14,
            (_, i) => i % 2 == 0 ? Palette.White : new(196, 196, 204, 255)));
        Mesh basket = Make(b =>
        {
            b.Transform = Matrix4x4.CreateTranslation(0, 15f, 0);
            BasketForTwo(b);
        });
        return [new([skin], Fall.Deflate, V(0, 3.4f, 0), Tinted: true), new([basket], Fall.Chute, V(0, -15f, 0), Size: 1.3f, Hook: 3.6f, Chute: 9f)];
    }

    static AirRest[] AirlinerRests()
    {
        Color grey = new(186, 192, 204, 255), glass = new(52, 70, 96, 255);
        Mesh wing = Make(b => b.Blade(V(-8.8f, 0, -5f), V(8.8f, 1f, 2f), V(8.8f, 1f, 4.2f), V(-8.8f, 0, 4.2f), 0.7f, grey));
        Mesh engine = Make(b =>
        {
            b.Cylinder(V(0, 0, -2.9f), V(0, 0, 2.9f), 1.7f, 1.35f, 12, Palette.White);
            b.Cylinder(V(0, 0, -3f), V(0, 0, -2.85f), 1.35f, 1.35f, 12, Palette.Black);
        });
        Mesh fin = Make(b => b.Blade(V(0, -4f, -5f), V(0, -4f, 3f), V(0, 4f, 5f), V(0, 4f, 1.6f), 0.55f, Palette.White));
        // Pieces of the cabin, with a row of windows on both sides.
        Mesh cabin = Make(b =>
        {
            b.Cylinder(V(0, 0, -3.6f), V(0, 0, 3.6f), 3f, 3f, 12, new(244, 246, 250, 255), caps: false);
            foreach (int end in Util.Sides) b.Cylinder(V(0, 0, end * 3.3f), V(0, 0, end * 3.35f), 2.95f, 2.95f, 12, Palette.DarkMetal);
            foreach (int side in Util.Sides)
                for (int i = 0; i < 5; i++) b.Box(V(side * 2.95f, 0.3f, (i - 2) * 1.3f), V(0.3f, 0.75f, 0.6f), glass);
        });
        Mesh trolley = Make(b =>
        {
            b.Box(Vector3.Zero, V(0.9f, 1.6f, 1.6f), Palette.Metal);
            b.Box(V(0, 0.85f, 0), V(1f, 0.1f, 1.7f), Palette.DarkMetal);
            for (int i = 0; i < 5; i++) b.Cylinder(V(-0.25f + i % 2 * 0.5f, 0.9f, -0.6f + i * 0.3f), V(-0.25f + i % 2 * 0.5f, 1.3f, -0.6f + i * 0.3f), 0.12f, 0.15f, 7, Palette.Red);
        });
        return
        [
            new([Jumper(Palette.White, cap: true)], Fall.Chute, V(0, 2f, -15f), Size: PersonSize, Hook: 1.8f, Chute: 5f),
            new(Passengers(), Fall.Chute, V(0, 1f, 0), Count: 6, Spread: V(6f, 4f, 16f), Size: PersonSize, Hook: 1.8f, Chute: 5f),
            new([trolley], Fall.Chute, V(0, 0, 6f), Size: 2f, Hook: 1.8f, Chute: 4.5f),
            new([wing], Fall.Tumble, V(-11f, -0.5f, 1f)), new([wing], Fall.Tumble, V(11f, -0.5f, 1f)), new([fin], Fall.Tumble, V(0, 6f, 18f), Tinted: true),
            new([engine], Fall.Tumble, V(-7.6f, -2.6f, -2f), Tinted: true), new([engine], Fall.Tumble, V(7.6f, -2.6f, -2f), Tinted: true),
            new([cabin], Fall.Tumble, V(0, 0, 2f), Count: 3, Spread: V(1f, 1f, 14f)),
        ];
    }

    static AirRest[] BannerRests()
    {
        Mesh[] cloths = [.. Answers.Select(answer => Make(b =>
        {
            const float width = 21f, height = 7.4f;
            Color letters = new(150, 40, 44, 255);
            b.Box(Vector3.Zero, V(width, height, 0.14f), new(252, 250, 240, 255));
            foreach (int face in Util.Sides)
            {
                b.Transform = Matrix4x4.CreateRotationY(face > 0 ? 0f : MathF.PI);
                Line(answer.First, answer.Second == "" ? 0f : 1.75f);
                if (answer.Second != "") Line(answer.Second, -1.75f);
            }

            void Line(string text, float y) => VehicleModels.PixelText(b, text, V(0, y, 0.12f), MathF.Min(0.56f, 18.6f / VehicleModels.PixelWidth(text)), letters, 0.1f);
        }))];
        Mesh wing = Make(b => b.Box(Vector3.Zero, V(8.2f, 0.36f, 2.9f), Palette.White));
        Mesh body = Make(b =>
        {
            b.Cylinder(V(0, 0, -3f), V(0, 0, 3f), 1.2f, 0.5f, 9, Palette.White);
            b.Box(V(0, 0.4f, 2.6f), V(6f, 0.24f, 1.4f), Palette.White);
        });
        Mesh wheel = Make(b => b.Cylinder(V(-0.2f, 0, 0), V(0.2f, 0, 0), 0.75f, 0.75f, 12, Palette.Tyre));
        // It does not need the rest of the plane.
        Mesh propeller = Make(b =>
        {
            b.Ellipsoid(Vector3.Zero, new(0.45f, 0.6f, 0.45f), 5, 9, Palette.White);
            b.Box(V(0, 0.2f, 0), V(5.6f, 0.14f, 0.5f), Palette.DarkMetal);
        });
        return
        [
            new([Jumper(new(120, 82, 54, 255), cap: true)], Fall.Chute, V(0, 1f, -1f), Size: PersonSize, Hook: 1.8f, Chute: 5f),
            new(cloths, Fall.Flutter, V(0, 0, 17f), Size: 1.25f, ByPaint: true), new([propeller], Fall.Rise, V(0, 1f, -5f), Size: 1.4f),
            new([wing], Fall.Tumble, V(-5f, 2f, -1f), Tinted: true), new([wing], Fall.Tumble, V(5f, 2f, -1f), Tinted: true), new([body], Fall.Tumble, V(0, 0, 2f), Tinted: true),
            new([wheel], Fall.Tumble, V(0, -1.9f, -2f), Count: 2, Spread: V(1.5f, 0, 0)),
        ];
    }

    /// <param name="pigs">The pig without its wings, which do not belong to the model.</param>
    static AirRest[] PigRests(Mesh[] pigs)
    {
        Mesh feather = Make(b =>
        {
            b.Ellipsoid(Vector3.Zero, new(0.3f, 0.07f, 1f), 4, 7, Palette.White);
            b.Cylinder(V(0, 0, 0.8f), V(0, 0, 1.7f), 0.05f, 0.03f, 4, new(210, 214, 224, 255));
        });
        Mesh wing = Make(b =>
        {
            b.Ellipsoid(Vector3.Zero, new(2.6f, 0.32f, 1.5f), 6, 12, Palette.White);
            for (int i = 0; i < 4; i++) b.Ellipsoid(V(-1f + i * 1.1f, -0.05f, 1.4f - i * 0.12f), new(0.62f, 0.2f, 1.1f), 5, 8, new(232, 238, 246, 255));
        });
        return
        [
            new(pigs, Fall.Chute, Vector3.Zero, Hook: 4.2f, Chute: 11f, ByPaint: true), new([wing], Fall.Flutter, V(-4f, 2f, 0)), new([wing], Fall.Flutter, V(4f, 2f, 0)),
            new([feather], Fall.Flutter, V(0, 2f, 0), Count: 9, Spread: V(6f, 4f, 5f), Size: 1.5f),
        ];
    }

    static AirRest[] SaucerRests()
    {
        Mesh disc = Make(b => Lathe(b, [(0.1f, 2.4f), (4.2f, 2.3f), (8.4f, 1f), (11f, 0f), (8f, -1.4f), (3.4f, -2.2f), (0.1f, -2.3f)], 18,
            (ring, i) => ring == 0 ? new(70, 76, 92, 255) : i % 2 == 0 ? Palette.White : new(206, 210, 218, 255)));
        Mesh alien = Make(b =>
        {
            Color green = new(126, 226, 96, 255);
            b.Ellipsoid(V(0, -0.5f, 0), new(0.55f, 0.85f, 0.5f), 7, 10, green);
            b.Ellipsoid(V(0, 0.85f, 0), new(0.95f, 0.85f, 0.8f), 8, 12, green);
            foreach (int side in Util.Sides)
            {
                foreach (int face in Util.Sides) b.Ellipsoid(V(side * 0.42f, 0.9f, face * 0.66f), new(0.28f, 0.4f, 0.2f), 6, 9, Palette.Black);
                b.Cylinder(V(side * 0.4f, -0.2f, 0), V(side * 1.2f, 1.2f, 0), 0.13f, 0.1f, 6, green);
                b.Cylinder(V(side * 0.25f, -1.2f, 0), V(side * 0.4f, -2f, 0), 0.14f, 0.1f, 6, green);
                b.Cylinder(V(side * 0.35f, 1.5f, 0), V(side * 0.7f, 2.2f, 0), 0.06f, 0.05f, 5, green);
                b.Ellipsoid(V(side * 0.7f, 2.3f, 0), new(0.17f, 0.17f, 0.17f), 5, 7, green);
            }
        });
        Mesh cow = Make(b => Cow(b, Vector3.Zero, 1f));
        Mesh[] lamps = [.. new Color[] { new(255, 80, 80, 255), new(255, 220, 90, 255), new(100, 200, 255, 255) }.Select(color => Make(b =>
        {
            b.Glow = true;
            b.Ellipsoid(Vector3.Zero, new(0.8f, 0.8f, 0.8f), 5, 8, color);
        }))];
        return
        [
            // The cow has the bigger parachute. It deserves it.
            new([cow], Fall.Chute, V(0, -11f, 0), Size: 2.6f, Hook: 1.6f, Chute: 7.5f), new([alien], Fall.Chute, V(0, 5f, 0), Size: 1.9f, Hook: 2f, Chute: 5f),
            new([disc], Fall.Frisbee, Vector3.Zero, Tinted: true), new(lamps, Fall.Tumble, Vector3.Zero, Count: 6, Spread: V(9f, 1f, 9f)),
        ];
    }

    static AirRest[] SofaRests(Color[] sofas, Color[] party)
    {
        Mesh[] seats = [.. sofas.Select(sofa => Make(b =>
        {
            b.Transform = Matrix4x4.CreateTranslation(0, 8f, 0);
            SofaWithCat(b, sofa);
        }))];
        Mesh[] balloons = [.. party.Select(color => Make(b =>
        {
            b.Ellipsoid(Vector3.Zero, new(1.45f, 1.7f, 1.45f), 6, 9, color);
            b.Cylinder(V(0, -1.6f, 0), V(0.3f, -4.6f, 0), 0.04f, 0.04f, 3, Palette.White, caps: false);
        }))];
        return
        [
            new(seats, Fall.Chute, V(0, -8f, 0), Size: 1.15f, Hook: 2.4f, Chute: 9f, ByPaint: true),
            new(balloons, Fall.Rise, V(0, 3.4f, 0), Count: 9, Spread: V(5f, 4f, 5f)),
        ];
    }

    /// <summary>Whoever hangs on a parachute is bigger than in the seat. Nobody would see them otherwise.</summary>
    const float PersonSize = 2.3f;

    static Mesh[] Passengers() =>
        [Jumper(Palette.Red), Jumper(new(66, 150, 236, 255)), Jumper(new(255, 206, 64, 255)), Jumper(new(196, 120, 210, 255)), Jumper(new(110, 196, 100, 255))];

    /// <summary>Somebody with the hands on the lines of a parachute.</summary>
    static Mesh Jumper(Color shirt, bool cap = false) => Make(b =>
    {
        b.Frustum(V(0, -0.35f, 0), new(0.34f, 0.24f), new(0.44f, 0.26f), 0.6f, shirt);
        b.Ellipsoid(V(0, 0.46f, 0), new(0.19f, 0.21f, 0.19f), 7, 10, Skin);
        if (cap)
        {
            b.Cylinder(V(0, 0.55f, 0), V(0, 0.7f, 0), 0.2f, 0.24f, 10, new(40, 52, 88, 255));
            b.Box(V(0, 0.56f, -0.2f), V(0.3f, 0.04f, 0.2f), Palette.Black);
        }
        else b.Ellipsoid(V(0, 0.55f, 0.03f), new(0.2f, 0.15f, 0.2f), 6, 10, new(112, 76, 52, 255));
        foreach (int side in Util.Sides)
        {
            b.Cylinder(V(side * 0.19f, 0.18f, 0), V(side * 0.3f, 0.68f, 0), 0.08f, 0.06f, 7, shirt);
            b.Ellipsoid(V(side * 0.31f, 0.74f, 0), new(0.08f, 0.08f, 0.08f), 5, 7, Skin);
            b.Cylinder(V(side * 0.1f, -0.32f, 0), V(side * 0.2f, -0.95f, -0.1f), 0.1f, 0.075f, 7, new(70, 78, 110, 255));
            b.Box(V(side * 0.2f, -0.98f, -0.15f), V(0.13f, 0.1f, 0.26f), Palette.Black);
        }
    });

    /// <summary>Half as wide as 1, with its lines together at the origin.</summary>
    public static Mesh Parachute(Color color) => Make(b =>
    {
        const int gores = 12, rings = 3;
        for (int i = 0; i < gores; i++)
        {
            Color stripe = i % 2 == 0 ? Palette.White : color;
            for (int ring = 0; ring < rings; ring++)
            {
                Vector3 p0 = At(i, ring), p1 = At(i + 1, ring), p2 = At(i + 1, ring + 1), p3 = At(i, ring + 1);
                b.QuadOut(p0, p1, p2, p3, V(0, 1.1f, 0), stripe);
                // Also seen from below, where it is a little darker.
                b.QuadOut(p0, p1, p2, p3, V(0, 9f, 0), Util.Mix(stripe, Palette.Black, 0.2f));
            }
            if (i % 2 == 0) b.Cylinder(Vector3.Zero, At(i, 0), 0.01f, 0.01f, 3, Palette.White, caps: false);
        }

        static Vector3 At(int gore, int ring)
        {
            float around = MathF.Tau * gore / gores, up = MathF.PI / 2f * ring / rings;
            return V(MathF.Cos(around) * MathF.Cos(up), 1.3f + MathF.Sin(up) * 0.62f, MathF.Sin(around) * MathF.Cos(up));
        }
    });

    /// <summary>What people really have in their suitcases: a shirt, underpants, a sock and a rubber duck.</summary>
    public static Mesh[] Laundry() =>
    [
        Make(b =>
        {
            Color shirt = new(90, 180, 240, 255);
            b.Box(Vector3.Zero, V(0.9f, 1.1f, 0.12f), shirt);
            foreach (int side in Util.Sides) b.Blade(V(side * 0.45f, 0.55f, 0), V(side * 0.95f, 0.15f, 0), V(side * 0.75f, -0.1f, 0), V(side * 0.45f, 0.15f, 0), 0.12f, shirt);
            b.Box(V(0, 0.1f, 0), V(0.92f, 0.16f, 0.13f), Palette.White);
        }),
        Make(b =>
        {
            b.Box(V(0, 0.2f, 0), V(1f, 0.4f, 0.14f), Palette.White);
            foreach (int side in Util.Sides) b.Box(V(side * 0.28f, -0.15f, 0), V(0.42f, 0.4f, 0.14f), Palette.White);
            for (int i = 0; i < 5; i++) b.Ellipsoid(V((i - 2) * 0.2f, i % 2 * 0.24f - 0.06f, 0), new(0.075f, 0.075f, 0.1f), 4, 6, Palette.Red);
        }),
        Make(b =>
        {
            Color sock = new(255, 150, 36, 255);
            b.Box(V(0, 0.3f, 0), V(0.32f, 0.9f, 0.14f), sock);
            b.Box(V(0.18f, -0.25f, 0), V(0.68f, 0.3f, 0.14f), sock);
            b.Box(V(0, 0.7f, 0), V(0.34f, 0.12f, 0.16f), Palette.White);
        }),
        Make(b =>
        {
            b.Ellipsoid(V(0, -0.1f, 0.1f), new(0.42f, 0.34f, 0.55f), 6, 10, Palette.Yellow);
            b.Ellipsoid(V(0, 0.35f, -0.25f), new(0.27f, 0.27f, 0.27f), 6, 9, Palette.Yellow);
            b.Box(V(0, 0.32f, -0.55f), V(0.24f, 0.08f, 0.2f), Palette.Orange);
        }),
    ];
}
