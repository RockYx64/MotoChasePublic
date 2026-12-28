using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The motorway from above: a patchwork of fields with hedges, farms, villages, a river and wind turbines.</summary>
sealed class FarmlandFromAbove() : Landscape(7)
{
    static readonly Color[] Fields =
    [
        new(134, 198, 82, 255), new(118, 184, 74, 255), new(230, 202, 96, 255), new(150, 208, 92, 255), new(180, 144, 100, 255), new(242, 218, 72, 255),
        new(104, 172, 76, 255), new(196, 212, 104, 255), new(204, 172, 110, 255),
    ];
    static readonly Color Verge = new(122, 187, 76, 255), Meadow = new(140, 202, 88, 255), Water = new(72, 150, 206, 255),
        Asphalt = new(88, 91, 102, 255), Lane = new(112, 112, 116, 255);
    static readonly Color[] Leaves = [new(84, 164, 72, 255), new(72, 148, 66, 255), new(104, 180, 80, 255), new(58, 134, 76, 255)];
    static readonly Color[] Walls = [new(250, 244, 230, 255), new(244, 222, 184, 255), new(236, 236, 240, 255), new(232, 190, 160, 255)];
    static readonly Color[] Roofs = [new(196, 82, 62, 255), new(170, 74, 60, 255), new(110, 88, 88, 255)];

    /// <summary>Where one field ends and the next one starts, next to the verge of the road. Exactly like this only at both ends of a piece.</summary>
    static readonly float[] Borders = [13f, 62f, 135f, 235f, 360f, 520f, 760f, 1100f, 1600f, 2300f, 3300f, 4800f];

    /// <summary>What a strip across the country is: fields, a small road or a river.</summary>
    enum Row { Fields, Road, River }

    protected override void Build(Piece piece)
    {
        Highway(piece.Land, piece.Kind);
        (Row What, float End)[] rows = piece.Kind switch
        {
            1 => [(Row.Fields, 116f), (Row.Road, 124f), (Row.Fields, 240f), (Row.Fields, 360f)],
            3 => [(Row.Fields, 140f), (Row.River, 180f), (Row.Fields, 360f)],
            _ => [(Row.Fields, 120f), (Row.Fields, 240f), (Row.Fields, 360f)],
        };
        if (piece.Kind == 1) Bridge(piece, 120f);
        // Where people live, the motorway has lamps.
        if (piece.Kind is 1 or 5)
            for (int i = 0; i < 8; i++) Lamp(piece, new((i % 2 * 2 - 1) * 10.6f, 0, -22.5f - i * 45f));
        foreach (int side in Util.Sides) Side(piece, side, rows);
    }

    static void Highway(MeshBuilder b, int kind)
    {
        Color shoulder = new(102, 105, 114, 255), line = new(246, 246, 240, 255), dashed = new(1, 2, 3, 255);
        Track track = Track.Of(TrackKind.Highway);
        float half = track.HalfWidth, rail = track.RailX;
        List<(float, Color)> strips = [(-rail, Verge), (-half - 0.25f, shoulder), (-half, line)];
        for (int lane = 1; lane < track.LaneCount; lane++)
        {
            float border = -half + lane * Track.LaneWidth;
            strips.Add((border - 0.13f, Asphalt));
            strips.Add((border + 0.13f, dashed));
        }
        Road(b, -13f, [.. strips, (half, Asphalt), (half + 0.25f, line), (rail, shoulder), (13f, kind == 3 ? shoulder : Verge)], dashed);
        Rails(b, rail + 0.14f, 0.68f, 0.14f, 0.36f, Palette.Metal);
    }

    /// <summary>The small road of a village crosses the motorway.</summary>
    static void Bridge(Piece piece, float at)
    {
        MeshBuilder b = piece.Land;
        Color concrete = new(202, 200, 192, 255);
        b.Box(new(0, 6.9f, -at), new(64, 1.1f, 8f), Lane);
        foreach (int end in Util.Sides) b.Box(new(0, 7.9f, -at + end * 4f), new(64, 0.9f, 0.3f), concrete);
        foreach (int side in Util.Sides)
        {
            b.Box(new(side * 10.8f, 3.2f, -at), new(1.2f, 6.4f, 7), concrete);
            // The ramp, with the road on top of it.
            Vector3 low0 = new(side * 74f, 0.1f, -at + 4f), low1 = low0 with { Z = -at - 4f }, high0 = new(side * 32f, 7.45f, -at + 4f),
                high1 = high0 with { Z = -at - 4f };
            Vector3 below = new(side * 45f, -5f, -at);
            b.QuadOut(low0, low1, high1, high0, below, Lane);
            foreach (var (low, high, z) in new[] { (low0, high0, 13f), (low1, high1, -13f) })
                b.QuadOut(low, high, new(side * 26f, 0, -at + z), new(side * 74f, 0, -at + z * 0.3f), below, Verge);
            b.QuadOut(high0, high1, new(side * 24f, 0, -at - 5f), new(side * 24f, 0, -at + 5f), below, Verge);
        }
    }

    void Side(Piece piece, int side, (Row What, float End)[] rows)
    {
        MeshBuilder b = piece.Land;
        Random rng = piece.Rng;
        // The corners of all fields. Inside a piece they are not quite where they should be, that looks more like real farmland.
        var corners = new Vector3[rows.Length + 1, Borders.Length];
        for (int row = 0; row <= rows.Length; row++)
            for (int column = 0; column < Borders.Length; column++)
            {
                bool inside = row > 0 && row < rows.Length, first = column == 0, straight = inside && (rows[row - 1].What == Row.Road || rows[row].What == Row.Road);
                float x = Borders[column], z = row == 0 ? 0f : rows[row - 1].End;
                if (inside && !first && column < Borders.Length - 1) x += rng.Range(-0.16f, 0.16f) * (x - Borders[column - 1]);
                if (inside && !straight && !first) z += rng.Range(-17f, 17f);
                corners[row, column] = new(side * x, 0f, -z);
            }

        for (int row = 0; row < rows.Length; row++)
            for (int column = 0; column + 1 < Borders.Length; column++)
            {
                Vector3 p0 = corners[row, column], p1 = corners[row, column + 1], p2 = corners[row + 1, column + 1], p3 = corners[row + 1, column];
                if (rows[row].What == Row.River) Fill(b, p0, p1, p2, p3, 1, 1, Water, Water);
                else if (rows[row].What == Row.Road && column < 7) Fill(b, p0, p1, p2, p3, 2, 1, column == 0 ? Verge : Lane, column == 0 ? Verge : Lane);
                else Field(piece, side, column, row, p0, p1, p2, p3);
            }

        // Trees along the road give a constant feeling of speed.
        for (float z = 6f; z < PieceLength; z += rng.Range(15f, 34f))
        {
            if (rows.Any(r => r.What != Row.Fields && MathF.Abs(z - r.End) < 48f)) continue;
            var foot = new Vector3(side * rng.Range(16f, 22f), 0, -z);
            if (rng.NextSingle() < 0.45f) Fir(b, foot, rng.Range(6f, 10f), Leaves[3]);
            else Leafy(b, foot, rng.Range(2f, 3.4f), Leaves[rng.Next(3)]);
        }
        for (int row = 1; row < rows.Length; row++)
        {
            if (rows[row].What == Row.River || rows[row - 1].What == Row.River)
                for (int i = 0; i < 26; i++)
                {
                    float t = rng.NextSingle();
                    int column = rng.Next(6);
                    Vector3 shore = Vector3.Lerp(corners[row, column], corners[row, column + 1], t);
                    Leafy(b, shore + new Vector3(0, 0, (rows[row].What == Row.River ? 1f : -1f) * rng.Range(3f, 9f)), rng.Range(1.8f, 3.6f), Leaves[rng.Next(3)]);
                }
            else if (rows[row].What == Row.Fields && rows[row - 1].What == Row.Fields)
                for (int column = 1; column < 5; column++)
                    if (rng.NextSingle() < 0.55f) Hedge(corners[row, column], corners[row, column + 1]);
        }
        for (int row = 0; row < rows.Length; row++)
            for (int column = 1; column < 5; column++)
                if (rows[row].What == Row.Fields && rng.NextSingle() < 0.42f) Hedge(corners[row, column], corners[row + 1, column]);

        void Hedge(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            for (float at = 4f; at < length - 3f; at += rng.Range(5f, 12f))
                Leafy(b, Vector3.Lerp(from, to, at / length) + new Vector3(rng.Range(-1.5f, 1.5f), 0, rng.Range(-1.5f, 1.5f)), rng.Range(1.3f, 3.3f),
                    Leaves[rng.Next(3)]);
        }
    }

    /// <summary>One area between four corners, near ones with furrows and everything that belongs to a farm.</summary>
    static void Field(Piece piece, int side, int column, int row, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        MeshBuilder b = piece.Land;
        Random rng = piece.Rng;
        Color color = Fields[(int)(Util.Hash01(piece.Kind * 16 + row, 31 + column, side) * Fields.Length)];
        Vector3 middle = (p0 + p1 + p2 + p3) / 4f;
        bool village = (piece.Kind, side) is (1, 1) or (5, -1) && column is 3 or 4;
        if ((piece.Kind, side, column, row) is (2, 1, 3, 1) or (6, -1, 4, 1))
        {
            Lake(b, [p0, p1, p2, p3], rng, Meadow, Water);
            for (int i = 0; i < 22; i++)
            {
                Vector3 edge = (i % 4) switch { 0 => Vector3.Lerp(p0, p1, rng.NextSingle()), 1 => Vector3.Lerp(p1, p2, rng.NextSingle()),
                    2 => Vector3.Lerp(p2, p3, rng.NextSingle()), _ => Vector3.Lerp(p3, p0, rng.NextSingle()) };
                Leafy(b, Vector3.Lerp(edge, middle, 0.08f), rng.Range(2f, 4f), Leaves[rng.Next(3)]);
            }
            return;
        }
        if (village)
        {
            Fill(b, p0, p1, p2, p3, 3, 3, Meadow, Util.Mix(Meadow, Verge, 0.5f));
            Village(piece, p0, p1, p2, p3, church: column == 3 && row == 0);
            return;
        }

        int furrows = column < 4 ? 9 : column < 6 ? 5 : 1;
        // Tractors either follow the road or drive away from it.
        bool along = Util.Hash01(piece.Kind * 16 + row, 47 + column, side) < 0.5f;
        Color shade = Util.Mix(color, Palette.Black, column < 6 ? 0.055f : 0f);
        Fill(b, p0, p1, p2, p3, along ? furrows : 2, along ? 3 : Math.Max(3, furrows), color, shade, along);

        float what = Util.Hash01(piece.Kind * 16 + row, 62 + column, side);
        if (column is 0 or > 5) return;
        if (what < 0.2f)
        {
            // A small wood.
            float radius = MathF.Min(48f, 0.36f * Vector3.Distance(p0, p1));
            for (int i = 0; i < 34; i++)
            {
                (float sin, float cos) = MathF.SinCos(rng.Range(0f, MathF.Tau));
                float r = MathF.Sqrt(rng.NextSingle()) * radius;
                Vector3 foot = middle + new Vector3(cos * r * 1.2f, 0, sin * r);
                if (rng.NextSingle() < 0.5f) Fir(b, foot, rng.Range(8f, 14f), Leaves[3]);
                else Leafy(b, foot, rng.Range(3f, 5f), Leaves[rng.Next(3)]);
            }
        }
        else if (what < 0.34f && column is 2 or 3)
        {
            // A farm: barn, silo and house.
            Vector3 yard = Vector3.Lerp(middle, p0, 0.3f);
            float turn = rng.Range(-0.5f, 0.5f);
            House(piece, yard, turn, new(11, 19), new(206, 70, 56, 255), new(104, 76, 74, 255));
            House(piece, yard + new Vector3(side * 21f, 0, 7f), turn + 1.5f, new(9, 12), Walls[0], Roofs[0]);
            b.Cylinder(yard + new Vector3(side * 12f, 0, -9f), yard + new Vector3(side * 12f, 12f, -9f), 2.6f, 2.6f, 9, Palette.Metal, caps: false);
            b.Ellipsoid(yard + new Vector3(side * 12f, 12f, -9f), new(2.6f, 1.8f, 2.6f), 4, 9, Palette.White);
            Lamp(piece, yard + new Vector3(side * 9f, 0, 10f));
        }
        else if (what < 0.5f)
        {
            // Cows, or what is left of the grass they did not get.
            bool cows = color.G > 180 && color.R < 160;
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = Vector3.Lerp(Vector3.Lerp(p0, p1, rng.Range(0.12f, 0.88f)), Vector3.Lerp(p3, p2, rng.Range(0.12f, 0.88f)), rng.Range(0.12f, 0.88f));
                if (!cows) b.Cylinder(p + new Vector3(-0.9f, 1f, 0), p + new Vector3(0.9f, 1f, 0), 1f, 1f, 8, new(236, 200, 96, 255));
                else
                {
                    b.Box(p + new Vector3(0, 1.2f, 0), new(1f, 1f, 2.2f), Palette.White);
                    b.Box(p + new Vector3(0, 1.3f, 0.3f), new(1.04f, 0.9f, 0.8f), Palette.Black);
                    b.Box(p + new Vector3(0, 1.7f, -1.4f), new(0.6f, 0.7f, 0.7f), Palette.White);
                }
            }
        }
        if ((piece.Kind == 4 || piece.Kind == 0 && side > 0) && column is 4 or 5 && row is 0 or 2) Turbine(piece, middle);
    }

    static void Village(Piece piece, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, bool church)
    {
        Random rng = piece.Rng;
        const int across = 3, along = 3;
        for (int i = 0; i < across; i++)
            for (int j = 0; j < along; j++)
            {
                Vector3 place = Vector3.Lerp(Vector3.Lerp(p0, p1, (i + 0.5f) / across), Vector3.Lerp(p3, p2, (i + 0.5f) / across), (j + 0.5f) / along);
                place += new Vector3(rng.Range(-5f, 5f), 0, rng.Range(-4f, 4f));
                if (church && i == 1 && j == 1)
                {
                    House(piece, place, 0f, new(10, 22), Walls[0], Roofs[2]);
                    piece.Land.Box(place + new Vector3(0, 9f, 12f), new(6f, 18f, 6f), Walls[0]);
                    piece.Land.Cylinder(place + new Vector3(0, 18f, 12f), place + new Vector3(0, 29f, 12f), 4.4f, 0.1f, 4, Roofs[2], caps: false);
                    piece.Lights.Box(place + new Vector3(0, 14f, 15.1f), new(1.6f, 2.4f, 0.2f), new(255, 214, 120, 255));
                    continue;
                }
                House(piece, place, rng.Range(-0.35f, 0.35f) + (rng.Next(2) == 0 ? 0f : MathF.PI / 2), new(rng.Range(8f, 11f), rng.Range(10f, 15f)),
                    Walls[rng.Next(Walls.Length)], Roofs[rng.Next(Roofs.Length)]);
                Leafy(piece.Land, place + new Vector3(rng.Range(9f, 13f), 0, rng.Range(-9f, 9f)), rng.Range(2f, 3.6f), Leaves[rng.Next(3)]);
                if ((i + j) % 2 == 0) Lamp(piece, place + new Vector3(-10f, 0, 9f));
            }
    }

    /// <summary>A four-cornered area in strips of two colours, cut into parts so that it follows the bends.</summary>
    static void Fill(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int across, int along, Color a, Color c, bool stripes = false)
    {
        Vector3 below = (p0 + p2) / 2f - new Vector3(0, 50f, 0);
        for (int i = 0; i < across; i++)
            for (int j = 0; j < along; j++)
                b.QuadOut(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1), below, (stripes ? i : j) % 2 == 0 ? a : c);

        Vector3 At(int i, int j) => Vector3.Lerp(Vector3.Lerp(p0, p1, (float)i / across), Vector3.Lerp(p3, p2, (float)i / across), (float)j / along);
    }
}
