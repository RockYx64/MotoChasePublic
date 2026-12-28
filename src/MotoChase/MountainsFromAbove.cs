using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// A valley between mountains, for a road that climbs up in hairpins. The road below the jet is the one of the valley, and
/// the hairpins lie on the slopes beside it, where the jet does not have to follow them.
/// </summary>
sealed class MountainsFromAbove() : Landscape(6)
{
    static readonly Color Meadow = new(132, 194, 86, 255), Pasture = new(116, 180, 78, 255), Wood = new(66, 122, 70, 255),
        Rock = new(150, 146, 150, 255), DarkRock = new(124, 120, 128, 255);
    static readonly Color Snow = new(246, 250, 255, 255), Asphalt = new(88, 90, 98, 255), Wall = new(206, 200, 188, 255),
        Verge = new(118, 182, 78, 255), Stream = new(92, 170, 214, 255);
    static readonly Color[] Firs = [new(46, 104, 66, 255), new(56, 116, 70, 255), new(40, 94, 64, 255)];

    /// <summary>The corners of the ground across the valley, and how high it is there at the ends of every piece.</summary>
    static readonly (float X, float Y)[] Profile =
    [
        (13f, 0f), (40f, 0f), (75f, 0.4f), (120f, 1.5f), (165f, 6f), (205f, 30f), (245f, 58f), (290f, 98f), (340f, 142f), (395f, 184f), (455f, 226f),
            (525f, 268f), (610f, 306f),
        (710f, 330f), (830f, 322f), (980f, 300f), (1180f, 330f), (1450f, 400f), (1800f, 420f), (2250f, 380f), (2900f, 420f), (3700f, 380f), (4800f, 340f),
    ];
    const float Row = 40f;
    const int Rows = (int)(PieceLength / Row);

    /// <summary>The stream stays on its side of the road.</summary>
    protected override bool Turns => false;

    protected override void Build(Piece piece)
    {
        SmallRoad(piece.Land, Track.Mountain, Verge);
        foreach (int side in Util.Sides) Side(piece, side);
    }

    static void Side(Piece piece, int side)
    {
        MeshBuilder b = piece.Land;
        Random rng = piece.Rng;
        for (int i = 0; i + 1 < Profile.Length; i++)
            for (int j = 0; j < Rows; j++)
            {
                Vector3 p0 = Ground(i, j), p1 = Ground(i + 1, j), p2 = Ground(i + 1, j + 1), p3 = Ground(i, j + 1);
                Vector3 below = (p0 + p2) / 2f - new Vector3(0, 400f, 0);
                // Every slope is two triangles with their own colour. That is all the rock one needs.
                b.QuadOut(p0, p1, p2, p2, below, Colour(p0, p1, p2, i * 31 + j));
                b.QuadOut(p0, p2, p3, p3, below, Colour(p0, p2, p3, i * 31 + j + 1000));
            }

        // A stream runs next to the road, the forest starts on the slopes.
        if (side > 0)
            for (int j = 0; j < PieceLength / Step; j++)
                b.Quad(new(26f, 0.35f, -j * Step), new(33f, 0.35f, -j * Step), new(33f, 0.35f, -(j + 1) * Step), new(26f, 0.35f, -(j + 1) * Step),
                    j % 2 == 0 ? Stream : Util.Mix(Stream, Palette.White, 0.1f));
        for (int i = 0; i < 420; i++)
        {
            float x = Util.Lerp(150f, 640f, MathF.Pow(rng.NextSingle(), 1.2f)), z = rng.Range(2f, PieceLength - 2f), y = Height(x, z);
            if (y > 235f + rng.Range(-30f, 30f)) continue;
            Fir(b, new(side * x, y - 1f, -z), rng.Range(10f, 17f), Firs[rng.Next(3)]);
        }
        for (float z = 6f; z < PieceLength; z += rng.Range(14f, 36f))
        {
            float x = side > 0 ? rng.Range(38f, 60f) : rng.Range(17f, 40f);
            Fir(b, new(side * x, Height(x, z) - 0.5f, -z), rng.Range(7f, 12f), Firs[rng.Next(3)]);
        }

        // Wooden houses and cows on the meadows, a castle or a chapel where nobody can reach it.
        for (int i = 0; i < (piece.Kind % 2 == 0 ? 7 : 2); i++)
        {
            float x = rng.Range(62f, 150f), z = rng.Range(25f, PieceLength - 25f);
            House(piece, new(side * x, Height(x, z) - 0.6f, -z), rng.Range(-0.5f, 0.5f) + MathF.PI / 2, new(10f, 12f), new(222, 190, 150, 255),
                new(122, 76, 58, 255));
            if (i % 2 == 0) Lamp(piece, new(side * (x - 10f), Height(x - 10f, z), -z));
        }
        if ((piece.Kind + side) % 3 == 0) Hairpins(piece, side);

        // The peaks only grow in the middle of a piece, so all pieces fit together.
        Vector3 Ground(int i, int j)
        {
            var (x, y) = Profile[i];
            float middle = MathF.Sin(MathF.PI * j / Rows);
            middle *= middle;
            float wild = Util.SmoothStep((x - 180f) / 330f), size = x > 1000f ? 330f : 235f;
            float bump = Util.Hash01(piece.Kind * 20 + j, i, side + 3) - 0.35f, ridge = Util.Hash01(piece.Kind, side + 9) * 0.8f + 0.2f;
            y += wild * middle * size * (0.75f * bump + 0.75f * ridge);
            float shift = i is 0 || i == Profile.Length - 1 || j is 0 or Rows ? 0f
                : (Util.Hash01(piece.Kind * 20 + j, i, side + 5) - 0.5f) * 0.45f * (x - Profile[i - 1].X);
            float along = i is 0 || j is 0 or Rows ? 0f : (Util.Hash01(piece.Kind * 20 + j, i, side + 7) - 0.5f) * 18f;
            return new(side * (x + shift), y, -(j * Row + along));
        }

        // Close enough for things that stand on the ground.
        float Height(float x, float z)
        {
            int i = Math.Clamp(Array.FindIndex(Profile, p => p.X > x) - 1, 0, Profile.Length - 2), j = Math.Clamp((int)(z / Row), 0, Rows - 1);
            float u = (x - Profile[i].X) / (Profile[i + 1].X - Profile[i].X), v = z / Row - j;
            float near = Util.Lerp(Ground(i, j).Y, Ground(i + 1, j).Y, u), far = Util.Lerp(Ground(i, j + 1).Y, Ground(i + 1, j + 1).Y, u);
            return Util.Lerp(near, far, v);
        }

        Color Colour(Vector3 p, Vector3 q, Vector3 r, int seed)
        {
            float y = (p.Y + q.Y + r.Y) / 3f, chance = Util.Hash01(seed, piece.Kind, side);
            Vector3 normal = Vector3.Normalize(Vector3.Cross(q - p, r - p));
            float flat = MathF.Abs(normal.Y);
            if (y < 26f) return chance < 0.5f ? Meadow : Pasture;
            if (y > 330f + 60f * chance && flat > 0.42f) return Snow;
            if (y > 250f + 30f * chance || flat < 0.5f) return chance < 0.5f ? Rock : DarkRock;
            return y > 205f ? Util.Mix(Pasture, Rock, 0.3f * chance) : Util.Mix(Wood, Pasture, 0.35f * chance);
        }

        // The road up the mountain, seen from the side: straight pieces one above the other, joined by tight bends.
        void Hairpins(Piece piece, int side)
        {
            const float from = 236f, step = 23f, left = 70f, right = 290f;
            const int turns = 8;
            for (int k = 0; k < turns; k++)
            {
                float x = from + k * step;
                bool back = k % 2 == 1;
                const int parts = 11;
                for (int n = 0; n < parts; n++) Piece(x, Util.Lerp(left, right, (float)n / parts), x, Util.Lerp(left, right, (n + 1f) / parts));
                if (k + 1 == turns) break;
                float end = back ? left : right, way = back ? -1f : 1f;
                for (int n = 0; n < 5; n++)
                {
                    (float s0, float c0) = MathF.SinCos(MathF.PI * n / 5);
                    (float s1, float c1) = MathF.SinCos(MathF.PI * (n + 1) / 5);
                    float r = step / 2f;
                    Piece(x + r - c0 * r, end + way * s0 * r, x + r - c1 * r, end + way * s1 * r);
                }
                if (k % 2 == 0) Lamp(piece, new(side * (x + 8f), Height(x + 8f, end) + 6f, -end));
            }

            void Piece(float x0, float z0, float x1, float z1)
            {
                Vector3 p = new(side * x0, Height(x0, z0) + 5f, -z0), q = new(side * x1, Height(x1, z1) + 5f, -z1);
                Vector3 across = Vector3.Normalize(Vector3.Cross(q - p, Vector3.UnitY)) * 3.6f, down = new(0, -18f, 0);
                Vector3 a = p - across, c = p + across, d = q + across, e = q - across;
                b.QuadOut(a, c, d, e, (p + q) / 2f + down, Asphalt);
                b.QuadOut(a, e, e + down, a + down, (p + q) / 2f, Wall);
                b.QuadOut(c, d, d + down, c + down, (p + q) / 2f, Wall);
            }
        }
    }
}
