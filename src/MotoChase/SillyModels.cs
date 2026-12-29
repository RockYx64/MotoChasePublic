using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The vehicles that should not be on a highway, and the people in them.</summary>
static partial class VehicleModels
{
    static readonly Color Skin = new(250, 198, 158, 255);
    static readonly Color Wood = new(178, 126, 78, 255);
    static readonly Color Cardigan = new(120, 96, 196, 255);

    /// <summary>Blocky letters, three to five pixels wide and five high.</summary>
    static readonly Dictionary<char, string[]> Letters = new()
    {
        ['A'] = ["111", "101", "111", "101", "101"], ['C'] = ["111", "100", "100", "100", "111"], ['E'] = ["111", "100", "110", "100", "111"],
        ['B'] = ["110", "101", "110", "101", "110"], ['D'] = ["110", "101", "101", "101", "110"], ['F'] = ["111", "100", "110", "100", "100"],
        ['G'] = ["111", "100", "101", "101", "111"], ['H'] = ["101", "101", "111", "101", "101"],
        ['I'] = ["1", "1", "1", "1", "1"], ['M'] = ["10001", "11011", "10101", "10001", "10001"],
        ['N'] = ["1001", "1101", "1011", "1001", "1001"], ['O'] = ["111", "101", "101", "101", "111"],
        ['P'] = ["111", "101", "111", "100", "100"],
        ['R'] = ["110", "101", "110", "101", "101"], ['S'] = ["111", "100", "111", "001", "111"],
        ['T'] = ["111", "010", "010", "010", "010"], ['W'] = ["10001", "10001", "10101", "11011", "10001"],
        ['Y'] = ["101", "101", "111", "010", "010"], ['Z'] = ["111", "001", "010", "100", "111"], [' '] = ["0", "0", "0", "0", "0"],
        ['K'] = ["101", "101", "110", "101", "101"], ['L'] = ["100", "100", "100", "100", "111"], ['U'] = ["101", "101", "101", "101", "111"],
        ['V'] = ["101", "101", "101", "101", "010"], ['X'] = ["101", "101", "010", "101", "101"], ['!'] = ["1", "1", "1", "0", "1"], ['?'] = ["111", "001", "011", "000", "010"],
        ['0'] = ["111", "101", "101", "101", "111"], ['1'] = ["01", "11", "01", "01", "01"], ['2'] = ["111", "001", "111", "100", "111"],
        ['3'] = ["111", "001", "111", "001", "111"], ['4'] = ["101", "101", "111", "001", "001"], ['5'] = ["111", "100", "111", "001", "111"],
        ['6'] = ["111", "100", "111", "101", "111"], ['7'] = ["111", "001", "001", "001", "001"], ['8'] = ["111", "101", "111", "101", "111"],
        ['9'] = ["111", "101", "111", "001", "111"], ['J'] = ["001", "001", "001", "101", "111"], ['Q'] = ["111", "101", "101", "111", "001"],
        ['.'] = ["0", "0", "0", "0", "1"], [':'] = ["0", "1", "0", "1", "0"], ['-'] = ["000", "000", "111", "000", "000"], ['/'] = ["001", "001", "010", "100", "100"],
        ['%'] = ["101", "001", "010", "100", "101"], ['+'] = ["000", "010", "111", "010", "000"],
    };

    public static int PixelWidth(string text) => text.Sum(c => Letters[c][0].Length + 1) - 1;

    /// <summary>The filled pixels of a text, counted from its top left corner.</summary>
    public static IEnumerable<(int Column, int Row)> Pixels(string text)
    {
        int left = 0;
        foreach (char c in text)
        {
            string[] rows = Letters[c];
            for (int row = 0; row < rows.Length; row++)
                for (int column = 0; column < rows[row].Length; column++)
                    if (rows[row][column] == '1') yield return (left + column, row);
            left += rows[0].Length + 1;
        }
    }

    /// <summary>Writes text that is readable from behind the vehicle.</summary>
    public static void PixelText(MeshBuilder b, string text, Vector3 center, float pixel, Color color, float depth = 0.05f)
    {
        float left = center.X - pixel * PixelWidth(text) / 2;
        foreach (var (column, row) in Pixels(text))
            b.Box(new(left + (column + 0.5f) * pixel, center.Y + (2 - row) * pixel, center.Z), new(pixel, pixel, depth), color);
    }

    /// <summary>The sleeve of a raised arm, pointing up from the shoulder; tinted per driver.</summary>
    public static Mesh BuildSleeve()
    {
        var b = new MeshBuilder();
        b.Cylinder(Vector3.Zero, new(0, 0.5f, 0), 0.085f, 0.075f, 8, Palette.White);
        return b.Build();
    }

    /// <summary>The clenched fist at the end of the sleeve.</summary>
    public static Mesh BuildFist()
    {
        var b = new MeshBuilder();
        b.Cylinder(new(0, 0.48f, 0), new(0, 0.6f, 0), 0.055f, 0.055f, 8, Skin);
        b.Ellipsoid(new(0, 0.68f, 0), new(0.115f, 0.12f, 0.115f), 6, 9, Skin);
        b.Box(new(0, 0.7f, -0.09f), new(0.2f, 0.05f, 0.08f), Util.Mix(Skin, Palette.Orange, 0.25f));
        return b.Build();
    }

    static Vector3 HotDogTruck(MeshBuilder b, float length, float width, Color paint)
    {
        CarBody(b, length, width, paint);
        float rear = length / 2;
        b.Box(new(0, 1.5f, 0.55f), new(width * 0.96f, 1.35f, length * 0.78f), new(255, 246, 222, 255));
        for (int i = 0; i < 5; i++)
            b.Box(new(0, 1.5f, -1.55f + i * 1.0f), new(width * 0.97f, 1.35f, 0.42f), Palette.Red);
        // Cab with windscreen and side windows.
        b.Frustum(new(0, 0.86f, -rear + 1.0f), new(width * 0.92f, 1.5f), new(width * 0.84f, 0.9f), 1.1f, Palette.Glass, paint, new(0, 0.3f));
        // Serving hatch on the kerb side.
        b.Box(new(width * 0.49f, 1.65f, 0.8f), new(0.06f, 0.6f, 1.7f), Palette.Black);
        b.Frustum(new(width * 0.49f + 0.3f, 1.98f, 0.8f), new(0.6f, 1.9f), new(0.5f, 1.9f), 0.08f, Palette.Yellow);
        b.Box(new(0, 1.62f, rear - 0.12f), new(width * 0.86f, 0.72f, 0.08f), Palette.Yellow);
        PixelText(b, "HOT DOG", new(0, 1.62f, rear - 0.06f), 0.075f, Palette.Red);

        Color bun = new(236, 172, 92, 255), sausage = new(206, 84, 50, 255);
        foreach (int side in Util.Sides)
            b.Ellipsoid(new(side * 0.42f, 2.5f, 0.45f), new(0.46f, 0.42f, 2.45f), 7, 12, bun);
        b.Cylinder(new(0, 2.78f, -2.25f), new(0, 2.78f, 3.0f), 0.34f, 0.34f, 12, sausage);
        b.Ellipsoid(new(0, 2.78f, -2.25f), new(0.34f, 0.34f, 0.4f), 7, 12, sausage);
        b.Ellipsoid(new(0, 2.78f, 3.0f), new(0.34f, 0.34f, 0.4f), 7, 12, sausage);
        for (int i = 0; i < 14; i++)
        {
            float x = i % 2 == 0 ? -0.13f : 0.13f, z = -2.1f + i * 0.36f;
            b.Cylinder(new(x, 3.1f, z), new(-x, 3.1f, z + 0.36f), 0.07f, 0.07f, 6, Palette.Yellow);
        }
        return Lights(b, length, width, 0.74f, 0.3f);
    }

    static Vector3 Bathtub(MeshBuilder b, float length, float width, Color paint)
    {
        Wheels(b, width * 0.95f, 0.28f, 4, -length * 0.3f, length * 0.3f);
        b.Box(new(0, 0.34f, 0), new(width * 0.5f, 0.12f, length * 0.8f), Palette.DarkMetal);
        b.Frustum(new(0, 0.38f, 0), new(width * 0.66f, length * 0.74f), new(width * 0.94f, length * 0.95f), 0.68f, paint);
        foreach (int side in Util.Sides)
        {
            b.Cylinder(new(side * width * 0.46f, 1.08f, -length * 0.46f), new(side * width * 0.46f, 1.08f, length * 0.46f), 0.07f, 0.07f, 8, paint);
            b.Cylinder(new(-width * 0.46f, 1.08f, side * length * 0.46f), new(width * 0.46f, 1.08f, side * length * 0.46f), 0.07f, 0.07f, 8, paint);
        }
        b.Box(new(0, 1.05f, 0), new(width * 0.86f, 0.05f, length * 0.88f), new(120, 202, 240, 255));
        for (int i = 0; i < 16; i++)
        {
            float r = Util.Lerp(0.1f, 0.24f, Util.Hash01(i, 60));
            var foam = new Vector3((Util.Hash01(i, 61) - 0.5f) * width * 0.72f, 1.08f, (Util.Hash01(i, 62) - 0.5f) * length * 0.76f);
            b.Ellipsoid(foam, new(r, r * 0.8f, r), 5, 7, Palette.White);
        }
        // The driver: shower cap, back scrubber and a good view of the shoulders.
        b.Ellipsoid(new(0, 1.18f, 0.5f), new(0.34f, 0.3f, 0.24f), 7, 10, Skin);
        b.Ellipsoid(new(0, 1.6f, 0.44f), new(0.19f, 0.21f, 0.2f), 7, 10, Skin);
        b.Ellipsoid(new(0, 1.71f, 0.47f), new(0.23f, 0.17f, 0.24f), 6, 10, new(255, 120, 170, 255));
        b.Ellipsoid(new(0, 1.63f, 0.47f), new(0.225f, 0.04f, 0.235f), 4, 10, Palette.White);
        b.Cylinder(new(0.3f, 1.2f, 0.4f), new(0.42f, 1.62f, 0.15f), 0.06f, 0.05f, 7, Skin);
        b.Cylinder(new(0.42f, 1.5f, 0.2f), new(0.46f, 1.95f, 0.05f), 0.02f, 0.02f, 6, Wood);
        b.Box(new(0.47f, 1.98f, 0.03f), new(0.14f, 0.2f, 0.1f), Palette.Yellow);
        // Rubber duck on the bow, taps and shower.
        var duck = new Vector3(-0.32f, 1.16f, -0.72f);
        b.Ellipsoid(duck + new Vector3(0, 0.04f, 0), new(0.16f, 0.12f, 0.2f), 6, 9, Palette.Yellow);
        b.Ellipsoid(duck + new Vector3(0, 0.22f, -0.09f), new(0.11f, 0.11f, 0.11f), 6, 9, Palette.Yellow);
        b.Box(duck + new Vector3(0, 0.2f, -0.21f), new(0.09f, 0.04f, 0.1f), Palette.Orange);
        b.Cylinder(new(0.35f, 1.05f, -1.15f), new(0.35f, 1.75f, -1.15f), 0.03f, 0.03f, 7, Palette.Metal);
        b.Cylinder(new(0.35f, 1.75f, -1.15f), new(0.35f, 1.7f, -0.85f), 0.03f, 0.03f, 7, Palette.Metal);
        b.Cylinder(new(0.35f, 1.7f, -0.85f), new(0.35f, 1.6f, -0.82f), 0.04f, 0.12f, 9, Palette.Metal);
        Plate(b, length / 2 + 0.02f, 0.62f);
        return Lights(b, length * 0.98f, width * 0.95f, 0.86f, 0.24f);
    }

    public static void Cow(MeshBuilder b, Vector3 position, float turn)
    {
        Matrix4x4 before = b.Transform;
        b.Transform = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(position) * before;
        b.Box(new(0, 0.75f, 0), new(0.72f, 0.72f, 1.35f), Palette.White);
        b.Box(new(0.03f, 0.85f, 0.25f), new(0.74f, 0.42f, 0.45f), Palette.Black);
        b.Box(new(-0.03f, 0.92f, -0.36f), new(0.74f, 0.36f, 0.3f), Palette.Black);
        b.Box(new(0, 1.22f, -0.86f), new(0.44f, 0.46f, 0.46f), Palette.White);
        b.Box(new(0, 1.1f, -1.12f), new(0.4f, 0.22f, 0.14f), new(255, 170, 170, 255));
        foreach (int side in Util.Sides)
        {
            b.Box(new(side * 0.13f, 1.32f, -1.1f), new(0.11f, 0.13f, 0.03f), Palette.White);
            b.Box(new(side * 0.12f, 1.31f, -1.12f), new(0.05f, 0.08f, 0.03f), Palette.Black);
            b.Box(new(side * 0.32f, 1.36f, -0.82f), new(0.22f, 0.1f, 0.06f), Palette.Black);
            b.Box(new(side * 0.15f, 1.5f, -0.8f), new(0.06f, 0.14f, 0.06f), new(240, 226, 190, 255));
        }
        b.Transform = before;
    }

    static Vector3 CowTrailer(MeshBuilder b, float length, float width, Color paint)
    {
        const float car = 4.9f;
        float rear = length / 2;
        b.Transform = Matrix4x4.CreateTranslation(0, 0, -rear + car / 2);
        CarBody(b, car, 1.95f, paint);
        Cabin(b, 0.15f, 2.6f, 1.95f, 0.72f, 0.1f, paint);
        Lights(b, car, 1.95f, 0.74f, 0.3f);
        b.Transform = Matrix4x4.Identity;

        const float trailer = 4.7f;
        float z = rear - trailer / 2;
        b.Box(new(0, 0.55f, rear - trailer - 0.3f), new(0.12f, 0.1f, 1.0f), Palette.DarkMetal);
        b.Box(new(0, 0.66f, z), new(width, 0.16f, trailer), Palette.DarkMetal);
        foreach (int side in Util.Sides)
        {
            foreach (float y in (float[])[0.95f, 1.3f, 1.65f])
                b.Box(new(side * width * 0.48f, y, z), new(0.07f, 0.2f, trailer), Wood);
            for (int i = 0; i < 4; i++)
                b.Box(new(side * width * 0.5f, 1.2f, z - trailer / 2 + 0.1f + i * (trailer - 0.2f) / 3), new(0.1f, 1.15f, 0.12f), Util.Mix(Wood, Palette.Black, 0.25f));
        }
        b.Box(new(0, 1.65f, rear - trailer), new(width, 0.2f, 0.07f), Wood);
        b.Box(new(0, 1.0f, rear - 0.04f), new(width, 0.62f, 0.08f), Wood);
        PixelText(b, "MOO", new(0, 1.02f, rear + 0.02f), 0.085f, Palette.White);
        // Two cows looking out at the traffic behind, one enjoying the view ahead.
        Cow(b, new(-0.52f, 0.72f, rear - 1.05f), MathF.PI + 0.18f);
        Cow(b, new(0.52f, 0.72f, rear - 1.25f), MathF.PI - 0.12f);
        Cow(b, new(0.1f, 0.72f, rear - 3.4f), 0.2f);
        Wheels(b, width + 0.1f, 0.36f, 0, z + 0.1f, z + 1.0f);
        Plate(b, rear + 0.03f, 0.52f);
        return Lights(b, length, width, 0.66f, 0.28f);
    }

    static Vector3 SofaCar(MeshBuilder b, float length, float width, Color paint)
    {
        Vector3 lamp = Sedan(b, length, width, paint);
        Color fabric = new(196, 64, 92, 255), cushion = new(226, 98, 122, 255);
        const float roof = 1.42f, z = 0.25f;
        b.Box(new(0, roof + 0.08f, z), new(1.5f, 0.06f, 0.9f), Palette.DarkMetal);
        b.Box(new(0, roof + 0.3f, z), new(2.0f, 0.32f, 0.95f), fabric);
        // Backrest to the front, so everyone behind can admire the cushions.
        b.Box(new(0, roof + 0.62f, z - 0.4f), new(2.0f, 0.75f, 0.24f), fabric);
        foreach (int side in Util.Sides)
        {
            b.Box(new(side * 0.98f, roof + 0.46f, z), new(0.26f, 0.5f, 0.98f), fabric);
            b.Box(new(side * 0.42f, roof + 0.52f, z + 0.1f), new(0.8f, 0.16f, 0.74f), cushion);
            b.Box(new(side * 0.5f, 1.2f, z + 0.5f), new(0.05f, 0.9f, 0.04f), Palette.Yellow);
            b.Box(new(side * 0.5f, 1.2f, z - 0.55f), new(0.05f, 0.9f, 0.04f), Palette.Yellow);
        }
        // The cat has not noticed anything.
        Color fur = new(246, 150, 62, 255);
        var cat = new Vector3(0.38f, roof + 0.72f, z + 0.12f);
        b.Ellipsoid(cat, new(0.24f, 0.13f, 0.17f), 6, 9, fur);
        b.Ellipsoid(cat + new Vector3(-0.22f, 0.09f, 0.08f), new(0.12f, 0.11f, 0.11f), 6, 9, fur);
        foreach (int side in Util.Sides) b.Box(cat + new Vector3(-0.22f + side * 0.07f, 0.21f, 0.08f), new(0.05f, 0.08f, 0.04f), fur);
        b.Cylinder(cat + new Vector3(0.2f, 0, 0.05f), cat + new Vector3(0.34f, -0.08f, 0.22f), 0.035f, 0.03f, 6, fur);
        return lamp;
    }

    /// <summary>A tiny open car with an angry face. She is mostly seen from the front, in the mirrors.</summary>
    static Vector3 GrannyCar(MeshBuilder b, float length, float width, Color paint)
    {
        float front = -length / 2, rear = length / 2;
        Color dark = Util.Mix(paint, Palette.Black, 0.18f);
        b.Frustum(new(0, 0.24f, 0), new(width * 0.9f, length * 0.92f), new(width, length), 0.24f, dark);
        b.Frustum(new(0, 0.48f, 0), new(width, length), new(width * 0.9f, length * 0.9f), 0.36f, paint);
        b.Ellipsoid(new(0, 0.74f, front + 0.62f), new(width * 0.43f, 0.24f, 0.6f), 6, 12, paint);
        b.Ellipsoid(new(0, 0.76f, rear - 0.45f), new(width * 0.43f, 0.22f, 0.42f), 6, 12, paint);
        Wheels(b, width, 0.27f, 6, front + 0.55f, rear - 0.55f);
        b.Box(new(0, 0.34f, rear), new(width * 0.92f, 0.12f, 0.12f), Palette.Metal);

        // Face: furious eyebrows, round headlights and bared teeth.
        b.Box(new(0, 0.42f, front - 0.02f), new(width * 0.66f, 0.2f, 0.08f), Palette.Black);
        for (int i = 0; i < 6; i++) b.Box(new(-0.4f + i * 0.16f, 0.43f, front - 0.05f), new(0.11f, 0.13f, 0.06f), Palette.White);
        foreach (int side in Util.Sides)
        {
            b.Glow = true;
            b.Ellipsoid(new(side * 0.46f, 0.72f, front + 0.04f), new(0.17f, 0.17f, 0.1f), 7, 12, HeadLamp);
            b.Glow = false;
            b.Ellipsoid(new(side * 0.42f, 0.71f, front - 0.04f), new(0.06f, 0.07f, 0.04f), 5, 8, Palette.Black);
            Matrix4x4 brow = Matrix4x4.CreateRotationZ(side * 0.42f) * Matrix4x4.CreateTranslation(side * 0.42f, 0.9f, front - 0.02f);
            b.Transform = brow;
            b.Box(Vector3.Zero, new(0.38f, 0.08f, 0.12f), Palette.Black);
            b.Transform = Matrix4x4.Identity;
            // Flowers on the doors.
            foreach (float z in (float[])[-0.25f, 0.4f])
            {
                for (int p = 0; p < 5; p++)
                {
                    (float sin, float cos) = MathF.SinCos(MathF.Tau * p / 5);
                    b.Ellipsoid(new(side * width * 0.485f, 0.64f + sin * 0.09f, z + cos * 0.09f), new(0.02f, 0.06f, 0.06f), 4, 6, Palette.White);
                }
                b.Ellipsoid(new(side * width * 0.49f, 0.64f, z), new(0.03f, 0.05f, 0.05f), 4, 6, Palette.Yellow);
            }
            b.Cylinder(new(side * 0.55f, 0.85f, -0.42f), new(side * 0.5f, 1.2f, -0.3f), 0.025f, 0.025f, 6, Palette.Metal);
        }
        b.Cylinder(new(-0.5f, 1.2f, -0.3f), new(0.5f, 1.2f, -0.3f), 0.025f, 0.025f, 6, Palette.Metal);
        b.Box(new(0, 0.86f, 0.3f), new(0.95f, 0.06f, 0.8f), new(120, 84, 70, 255));

        // Granny herself.
        Color hair = new(226, 226, 236, 255);
        b.Ellipsoid(new(0, 1.1f, 0.4f), new(0.33f, 0.34f, 0.24f), 7, 10, Cardigan);
        for (int i = -2; i <= 2; i++) b.Ellipsoid(new(i * 0.07f, 1.33f - 0.02f * (2 - Math.Abs(i)), 0.2f), new(0.035f, 0.035f, 0.035f), 4, 6, Palette.White);
        b.Ellipsoid(new(0, 1.6f, 0.34f), new(0.22f, 0.24f, 0.21f), 8, 12, Skin);
        b.Ellipsoid(new(0, 1.72f, 0.42f), new(0.25f, 0.18f, 0.22f), 7, 11, hair);
        b.Ellipsoid(new(0, 1.9f, 0.46f), new(0.13f, 0.12f, 0.13f), 6, 9, hair);
        b.Box(new(0, 1.49f, 0.14f), new(0.13f, 0.07f, 0.04f), new(130, 36, 44, 255));
        b.Ellipsoid(new(0, 1.58f, 0.12f), new(0.04f, 0.04f, 0.05f), 5, 7, new(255, 150, 130, 255));
        foreach (int side in Util.Sides)
        {
            b.Cylinder(new(side * 0.1f, 1.64f, 0.14f), new(side * 0.1f, 1.64f, 0.11f), 0.085f, 0.085f, 12, Palette.Red);
            b.Cylinder(new(side * 0.1f, 1.64f, 0.13f), new(side * 0.1f, 1.64f, 0.1f), 0.065f, 0.065f, 12, Palette.White);
            b.Cylinder(new(side * 0.085f, 1.635f, 0.11f), new(side * 0.085f, 1.635f, 0.09f), 0.026f, 0.026f, 8, Palette.Black);
            b.Transform = Matrix4x4.CreateRotationZ(side * 0.5f) * Matrix4x4.CreateTranslation(side * 0.1f, 1.75f, 0.12f);
            b.Box(Vector3.Zero, new(0.15f, 0.035f, 0.04f), Palette.DarkMetal);
            b.Transform = Matrix4x4.Identity;
        }
        b.Cylinder(new(0.28f, 1.15f, 0.3f), new(0.12f, 1.05f, -0.08f), 0.075f, 0.06f, 7, Cardigan);
        b.Ellipsoid(new(0.12f, 1.05f, -0.1f), new(0.065f, 0.065f, 0.065f), 5, 7, Skin);
        b.Cylinder(new(0, 1.0f, -0.1f), new(0, 1.03f, -0.14f), 0.17f, 0.17f, 12, Palette.Black);

        // Number plates: one for the victims in front, one for everybody else.
        b.Transform = Matrix4x4.CreateRotationY(MathF.PI);
        b.Box(new(0, 0.24f, -front + 0.05f), new(0.66f, 0.17f, 0.05f), Palette.White);
        PixelText(b, "BINGO", new(0, 0.24f, -front + 0.08f), 0.026f, Palette.Black);
        b.Transform = Matrix4x4.Identity;
        b.Box(new(0, 0.52f, rear + 0.02f), new(0.66f, 0.17f, 0.05f), Palette.White);
        PixelText(b, "BINGO", new(0, 0.52f, rear + 0.05f), 0.026f, Palette.Black);

        var lamp = new Vector3(0.5f, 0.66f, rear);
        foreach (int side in Util.Sides) b.Box(new(side * lamp.X, lamp.Y, rear), new(0.18f, 0.16f, 0.08f), TailLamp);
        return lamp;
    }
}
