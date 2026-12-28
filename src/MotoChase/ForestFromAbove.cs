using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The country road from above. Next to it stand single trees, further away the forest is one bumpy roof of leaves with
/// tips of firs sticking out, interrupted by lakes, meadows and clearings.
/// </summary>
sealed class ForestFromAbove() : Landscape(6)
{
    static readonly Color Floor = new(74, 116, 58, 255), Verge = new(100, 156, 66, 255), Grass = new(128, 188, 82, 255),
        Water = new(58, 134, 176, 255), Shore = new(196, 184, 132, 255);
    static readonly Color[] Leaves = [new(70, 134, 64, 255), new(82, 146, 68, 255), new(62, 122, 62, 255), new(96, 156, 72, 255), new(110, 158, 70, 255)];
    static readonly Color[] Firs = [new(46, 104, 66, 255), new(56, 116, 70, 255), new(40, 94, 64, 255)];

    /// <summary>Where the roof of leaves has its corners across the road. Coarser and coarser, because nobody is ever closer.</summary>
    static readonly float[] Columns =
        [44f, 58f, 73f, 89f, 106f, 124f, 143f, 163f, 184f, 206f, 230f, 256f, 284f, 316f, 354f, 400f, 456f, 526f, 616f, 732f, 884f, 1090f, 1380f, 1800f,
            2420f, 3400f, 4800f];
    /// <summary>In steps of this length along the road.</summary>
    const float Row = 20f;
    const int Rows = (int)(PieceLength / Row);

    /// <summary>A gap in the forest: distance from the road, place along it, and both half sizes.</summary>
    readonly record struct Gap(int Side, float X, float Z, float HalfX, float HalfZ, bool Lake)
    {
        public bool Has(float x, float z) => (x - X) * (x - X) / (HalfX * HalfX) + (z - Z) * (z - Z) / (HalfZ * HalfZ) < 1f;
    }

    static Gap[] Gaps(int kind) => kind switch
    {
        1 => [new(1, 245f, 180f, 150f, 125f, true)],
        2 => [new(-1, 130f, 170f, 76f, 90f, false), new(1, 520f, 190f, 130f, 110f, false)],
        3 => [new(-1, 620f, 180f, 330f, 140f, true), new(1, 95f, 200f, 46f, 60f, false)],
        5 => [new(1, 170f, 170f, 100f, 100f, false), new(-1, 330f, 190f, 90f, 110f, true)],
        _ => [],
    };

    protected override void Build(Piece piece)
    {
        SmallRoad(piece.Land, Track.Of(TrackKind.CountryRoad), Verge);
        foreach (int side in Util.Sides) Side(piece, side, [.. Gaps(piece.Kind).Where(g => g.Side == side)]);
    }

    static void Side(Piece piece, int side, Gap[] gaps)
    {
        MeshBuilder b = piece.Land;
        Random rng = piece.Rng;
        var high = new bool[Columns.Length - 1, Rows];
        for (int i = 0; i < Columns.Length - 1; i++)
            for (int j = 0; j < Rows; j++)
                high[i, j] = j is 0 or Rows - 1 || !gaps.Any(g => g.Has((Columns[i] + Columns[i + 1]) / 2f, (j + 0.5f) * Row));

        // Below the trees next to the road.
        for (int j = 0; j < PieceLength / Step; j++) Ground(13f, Columns[0], j * Step, (j + 1) * Step, Floor);
        for (int i = 0; i < Columns.Length - 1; i++)
            for (int j = 0; j < Rows; j++)
            {
                float x0 = Columns[i], x1 = Columns[i + 1], z0 = j * Row, z1 = z0 + Row;
                Vector3 below = P((x0 + x1) / 2f, -50f, z0);
                if (high[i, j])
                {
                    // Two triangles in slightly different greens each, so it does not look like a carpet.
                    Color leaves = Util.Mix(Leaves[(int)(Util.Hash01(piece.Kind * 40 + j, i, side) * Leaves.Length)], Firs[1], 0.25f);
                    Vector3 a = Top(i, j), c = Top(i + 1, j + 1);
                    b.QuadOut(a, Top(i + 1, j), c, c, below, leaves);
                    b.QuadOut(a, c, Top(i, j + 1), Top(i, j + 1), below, Util.Mix(leaves, Palette.Black, 0.07f));
                    if (i == 0) Wall(i, j, i, j + 1);
                    continue;
                }
                bool lake = gaps.Any(g => g.Lake && g.Has((x0 + x1) / 2f, (j + 0.5f) * Row));
                if (!lake) Ground(x0, x1, z0, z1, Util.Hash01(piece.Kind * 40 + j, i + 60, side) < 0.5f ? Grass : Util.Mix(Grass, Floor, 0.16f));
                else
                {
                    bool edge = i > 0 && high[i - 1, j] || i + 2 < Columns.Length && high[i + 1, j] || high[i, j - 1] || high[i, j + 1];
                    Ground(x0, x1, z0, z1, edge ? Shore : Util.Mix(Water, Palette.White, 0.05f * Util.Hash01(j, i, piece.Kind)));
                }
                if (i > 0 && high[i - 1, j]) Wall(i, j, i, j + 1);
                if (i + 2 < Columns.Length && high[i + 1, j]) Wall(i + 1, j, i + 1, j + 1);
                if (high[i, j - 1]) Wall(i, j, i + 1, j);
                if (high[i, j + 1]) Wall(i, j + 1, i + 1, j + 1);
            }

        // Single trees next to the road, and tips of firs above the roof.
        for (float z = 3f; z < PieceLength - 2f; z += 2.6f)
        {
            float x = Util.Lerp(16f, Columns[0] - 2f, MathF.Pow(rng.NextSingle(), 0.8f));
            if (rng.NextSingle() < 0.7f) Fir(b, P(x, 0, z), rng.Range(9f, 15f), Firs[rng.Next(3)]);
            else Leafy(b, P(x, 0, z), rng.Range(3f, 4.6f), Leaves[rng.Next(Leaves.Length)]);
        }
        for (float z = 3f; z < PieceLength - 2f; z += 5f)
        {
            // Hides the edge of the roof.
            float x = Columns[0] + rng.Range(-4f, 3f);
            if (!gaps.Any(g => g.Has(x + 6f, z))) Leafy(b, P(x, 1f, z), rng.Range(3.6f, 5.4f), Leaves[rng.Next(Leaves.Length)]);
        }
        for (int i = 0; i < 640; i++)
        {
            float x = Util.Lerp(Columns[0] + 3f, 560f, MathF.Pow(rng.NextSingle(), 1.5f)), z = rng.Range(3f, PieceLength - 3f);
            if (gaps.Any(g => g.Has(x, z))) continue;
            Color color = Firs[rng.Next(3)];
            Tip(b, P(x, 6f, z), rng.Range(9f, 15f), rng.NextSingle() < 0.4f ? Util.Mix(color, Leaves[3], 0.4f) : color);
        }
        foreach (Gap gap in gaps) Furnish(piece, side, gap);

        Vector3 P(float x, float y, float z) => new(side * x, y, -z);

        // The same on both ends of every piece and on both sides, because every piece may follow every other one.
        Vector3 Top(int i, int j)
        {
            bool end = j is 0 or Rows;
            float bump = end ? Util.Hash01(i, 5) : Util.Hash01(piece.Kind * 40 + j, i, 20 + side),
                wide = i + 1 < Columns.Length ? Columns[i + 1] - Columns[i] : 1000f;
            float height = 9f + 4.5f * bump + MathF.Min(22f, wide * 0.06f) * bump;
            float aside = end || i is 0 or > 24 ? 0f : (Util.Hash01(piece.Kind * 40 + j, i, 30 + side) - 0.5f) * 0.5f * (Columns[i] - Columns[i - 1]);
            return P(Columns[i] + aside, height, j * Row + (end ? 0f : (Util.Hash01(piece.Kind * 40 + j, i, 40 + side) - 0.5f) * 9f));
        }

        void Wall(int i0, int j0, int i1, int j1)
        {
            Vector3 p = Top(i0, j0), q = Top(i1, j1), p0 = P(Columns[i0], 0, j0 * Row), q0 = P(Columns[i1], 0, j1 * Row);
            b.Quad(p0, q0, q, p, Firs[2]);
            b.Quad(p, q, q0, p0, Firs[2]);
        }

        void Ground(float x0, float x1, float z0, float z1, Color color) =>
            b.QuadOut(P(x0, 0, z0), P(x1, 0, z0), P(x1, 0, z1), P(x0, 0, z1), P(x0, -50f, z0), color);
    }

    /// <summary>What one finds in a gap: a jetty and a boat on the lake, or tents and a fire on the meadow.</summary>
    static void Furnish(Piece piece, int side, Gap gap)
    {
        MeshBuilder b = piece.Land;
        Random rng = piece.Rng;
        Color wood = new(158, 116, 76, 255);
        var middle = new Vector3(side * gap.X, 0, -gap.Z);
        if (gap.Lake)
        {
            var shore = new Vector3(side * (gap.X - gap.HalfX * 0.7f), 0, -gap.Z);
            b.Box(shore + new Vector3(side * 12f, 0.7f, 0), new(26f, 0.4f, 3f), wood);
            House(piece, shore + new Vector3(side * -3f, 0, 9f), 0.3f, new(8, 10), wood, new(150, 62, 52, 255));
            for (int i = 0; i < 3; i++)
            {
                Vector3 boat = middle + new Vector3(rng.Range(-0.45f, 0.45f) * gap.HalfX, 0, rng.Range(-0.5f, 0.5f) * gap.HalfZ);
                b.Frustum(boat, new(1.6f, 6f), new(2.6f, 8f), 1.1f, Palette.White);
                b.Blade(boat + new Vector3(0, 1.6f, -3f), boat + new Vector3(0.6f, 1.6f, 3f), boat + new Vector3(0.1f, 11f, 0.2f),
                    boat + new Vector3(0, 11f, 0), 0.1f, i switch { 0 => Palette.Red, 1 => Palette.White, _ => Palette.Yellow });
            }
            Lamp(piece, shore + new Vector3(0, 0, -7f));
            return;
        }
        for (int i = 0; i < 6; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 6f + 0.3f);
            Vector3 tent = middle + new Vector3(cos * 20f, 0, sin * 18f);
            b.Transform = Matrix4x4.CreateRotationY(MathF.Tau * i / 6f) * Matrix4x4.CreateTranslation(tent);
            b.Gable(Vector3.Zero, new(5f, 6.5f), 0.1f, 4f, i % 2 == 0 ? Palette.Orange : new(66, 150, 236, 255),
                i % 2 == 0 ? new(255, 176, 60, 255) : new(96, 176, 250, 255));
            b.Transform = Matrix4x4.Identity;
        }
        for (int i = 0; i < 5; i++) b.Box(middle + new Vector3(rng.Range(-1f, 1f), 0.4f, rng.Range(-1f, 1f)), new(3f, 0.6f, 0.6f), wood);
        piece.Lights.Cylinder(middle, middle + new Vector3(0, 3.4f, 0), 1.3f, 0.1f, 6, new(255, 170, 60, 255));
        Lamp(piece, middle);
    }
}
