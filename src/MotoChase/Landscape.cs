using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The country around a road as the jet sees it: up to the horizon instead of a few hundred metres, but without the small
/// things nobody recognises from up there. Made of long pieces that are a single mesh each, so miles of it cost no more
/// than a few metres of <see cref="Scenery"/>. Flat coordinates like everywhere: x across the road, -z along it.
/// </summary>
abstract class Landscape
{
    public const float PieceLength = 360f;
    /// <summary>The ground is known in steps of this length, so neighbours meet exactly wherever the way bends.</summary>
    protected const float Step = 40f;
    /// <summary>How many pieces are drawn on the side the camera does not look at.</summary>
    const int Behind = 1;
    /// <summary>Up to here one can see that a wind turbine turns.</summary>
    const float RotorRange = 1900f;

    static readonly Mesh[] clouds = [.. Enumerable.Range(0, 3).Select(BuildCloud)];
    static readonly Mesh rotor = Make(b =>
    {
        b.Ellipsoid(Vector3.Zero, new(1f, 1f, 1f), 5, 8, Palette.Red);
        for (int i = 0; i < 3; i++)
        {
            b.Transform = Matrix4x4.CreateRotationZ(MathF.Tau * i / 3);
            b.Frustum(new(0, 0.4f, 0), new(1.5f, 0.4f), new(0.5f, 0.2f), 17f, Palette.White);
        }
    });

    readonly Mesh[] pieces, lights;
    /// <summary>Where the wind turbines of every kind of piece are.</summary>
    readonly Vector3[][] turbines;

    /// <summary>One kind of piece while it is being built.</summary>
    protected sealed class Piece(int kind)
    {
        public readonly int Kind = kind;
        public readonly Random Rng = new(4000 + kind);
        public readonly MeshBuilder Land = new();
        /// <summary>Only there at night.</summary>
        public readonly MeshBuilder Lights = new() { Glow = true };
        public readonly List<Vector3> Turbines = [];
    }

    protected Landscape(int kinds)
    {
        var all = new Piece[kinds];
        for (int i = 0; i < kinds; i++) Build(all[i] = new Piece(i));
        pieces = [.. all.Select(p => p.Land.Build())];
        lights = [.. all.Select(p => p.Lights.Build())];
        turbines = [.. all.Select(p => p.Turbines.ToArray())];
    }

    /// <summary>
    /// Builds one kind of piece, from z = 0 to -<see cref="PieceLength"/>. All kinds have to look the same at both ends and
    /// on both sides of the road there, because any piece can follow any other one, also turned around.
    /// </summary>
    protected abstract void Build(Piece piece);

    /// <summary>False if something runs along one side of the road all the way, so no piece may be turned around.</summary>
    protected virtual bool Turns => true;

    protected static Mesh Make(Action<MeshBuilder> build)
    {
        var b = new MeshBuilder();
        build(b);
        return b.Build();
    }

    /// <param name="viewZ">Forward direction of the camera along z: -1 looks ahead, +1 looks back.</param>
    /// <param name="sight">How much further than on the ground one can see. Beyond that everything is haze.</param>
    public void Draw(Renderer r, double origin, float viewZ, float time, Lighting light, float sight)
    {
        int current = (int)Math.Floor(origin / PieceLength);
        int far = (int)MathF.Ceiling(450f * sight / PieceLength) + 1, ahead = viewZ < 0.6f ? far : Behind, behind = viewZ > -0.6f ? far : Behind;
        for (int k = current - behind; k < current + ahead; k++)
        {
            float start = -(float)(k * (double)PieceLength - origin);
            Matrix4x4 place = Matrix4x4.CreateTranslation(0, 0, start);
            DrawClouds(r, k, place, light);
            int kind = Kind(k);
            if (Turns && Util.Hash01(k, 71) < 0.5f) place = Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, 0, -PieceLength) * place;
            r.Draw(pieces[kind], place);
            if (light.IsNight) r.Draw(lights[kind], place);
            if (MathF.Abs(start) > RotorRange) continue;
            foreach (Vector3 hub in turbines[kind])
                r.Draw(rotor, Matrix4x4.CreateRotationZ(time * 0.9f + hub.X) * Matrix4x4.CreateTranslation(hub) * place);
        }
    }

    /// <summary>The number of a piece alone decides what it looks like. Never the same kind twice in a row.</summary>
    int Kind(int k)
    {
        int kind = Raw(k);
        return kind == Raw(k - 1) ? (kind + 1) % pieces.Length : kind;

        int Raw(int i) => (int)(Util.Hash01(i, 70) * pieces.Length);
    }

    /// <summary>
    /// Fat little clouds beside and above the way of the jet, never on it: they show how fast one is, but nobody may
    /// hide behind them.
    /// </summary>
    static void DrawClouds(Renderer r, int k, Matrix4x4 place, Lighting light)
    {
        for (int i = 0; i < 4; i++)
        {
            float side = Util.Hash01(k, 80 + i) < 0.5f ? -1f : 1f, size = Util.Lerp(0.6f, 1.5f, Util.Hash01(k, 84 + i));
            bool above = i == 0;
            float x = above ? side * 150f * Util.Hash01(k, 88) : side * Util.Lerp(255f, 1100f, MathF.Pow(Util.Hash01(k, 88 + i), 1.6f));
            float y = above ? Util.Lerp(330f, 480f, Util.Hash01(k, 92)) : Util.Lerp(120f, 420f, Util.Hash01(k, 92 + i));
            r.Draw(clouds[(k * 5 + i & int.MaxValue) % clouds.Length], Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(MathF.Tau * Util.Hash01(k, 96 + i))
                * Matrix4x4.CreateTranslation(x, y, -PieceLength * Util.Hash01(k, 100 + i)) * place, light.CloudTint);
        }
    }

    static Mesh BuildCloud(int kind)
    {
        var b = new MeshBuilder { SoftGlow = 0.72f };
        for (int i = -2; i <= 2; i++)
        {
            float radius = (1f - MathF.Abs(i) * 0.24f) * Util.Lerp(20f, 28f, Util.Hash01(kind, 50, i));
            b.Ellipsoid(new(i * 22f, radius * 0.25f, 14f * (Util.Hash01(kind, 51, i) - 0.5f)), new(radius, radius * 0.68f, radius), 6, 10, Palette.White);
        }
        return b.Build();
    }

    /// <summary>The road itself: strips next to each other from the left to the right, each up to an x and in one colour.</summary>
    /// <param name="dashed">Strips in this colour are interrupted: six metres of line, twelve metres of the colour before.</param>
    protected static void Road(MeshBuilder b, float from, (float X, Color Color)[] strips, Color dashed)
    {
        float x = from;
        for (int i = 0; i < strips.Length; i++)
        {
            var (to, color) = strips[i];
            bool dash = color.A == dashed.A && color.R == dashed.R && color.B == dashed.B;
            float step = dash ? 6f : Step;
            for (int j = 0; j < PieceLength / step; j++)
                b.Quad(new(x, 0, -j * step), new(to, 0, -j * step), new(to, 0, -(j + 1) * step), new(x, 0, -(j + 1) * step),
                    dash ? j % 3 == 0 ? Palette.White : strips[i - 1].Color : color);
            x = to;
        }
    }

    /// <summary>Two narrow lanes with gravel and a wooden rail on both sides, and the ground up to 13 metres from the middle.</summary>
    protected static void SmallRoad(MeshBuilder b, Track track, Color verge)
    {
        Color asphalt = new(80, 82, 91, 255), line = new(240, 240, 232, 255), gravel = new(168, 154, 126, 255), dashed = new(1, 2, 3, 255);
        float edge = MathF.Min(track.GravelX, track.HalfWidth), rail = MathF.Min(track.RailX, 12f);
        Road(b, -13f, [(-rail, verge), (-edge, gravel), (-edge + 0.25f, line), (-0.11f, asphalt), (0.11f, dashed), (edge - 0.25f, asphalt),
            (edge, line), (rail, gravel), (13f, verge)], dashed);
        Rails(b, rail + 0.12f, 0.64f, 0.16f, 0.3f, new(158, 116, 76, 255));
    }

    /// <summary>A rail along both sides of the road.</summary>
    protected static void Rails(MeshBuilder b, float x, float y, float width, float height, Color color)
    {
        for (int i = 0; i < PieceLength / Step; i++)
            foreach (int side in Util.Sides) b.Box(new(side * x, y, -(i + 0.5f) * Step), new(width, height, Step), color);
    }

    /// <summary>A leafy tree without a trunk. Nobody can see that from above.</summary>
    protected static void Leafy(MeshBuilder b, Vector3 foot, float size, Color color) =>
        b.Ellipsoid(foot + new Vector3(0, size * 0.95f, 0), new(size, size * 1.05f, size), 4, 6, color);

    protected static void Fir(MeshBuilder b, Vector3 foot, float height, Color color)
    {
        b.Cylinder(foot + new Vector3(0, height * 0.08f, 0), foot + new Vector3(0, height * 0.66f, 0), height * 0.27f, height * 0.05f, 6,
            Util.Mix(color, Palette.Black, 0.14f), caps: false);
        b.Cylinder(foot + new Vector3(0, height * 0.42f, 0), foot + new Vector3(0, height, 0), height * 0.2f, 0.02f, 6, color, caps: false);
    }

    /// <summary>All that can be seen of a fir in the middle of a forest.</summary>
    protected static void Tip(MeshBuilder b, Vector3 foot, float height, Color color) =>
        b.Cylinder(foot, foot + new Vector3(0, height, 0), height * 0.3f, 0.02f, 6, color, caps: false);

    /// <summary>A house with light behind its windows at night.</summary>
    protected static void House(Piece piece, Vector3 foot, float turn, Vector2 size, Color wall, Color roof)
    {
        Matrix4x4 place = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(foot);
        piece.Land.Transform = piece.Lights.Transform = place;
        piece.Land.Gable(Vector3.Zero, size, 4.4f, size.X * 0.42f, wall, roof);
        for (int i = 0; i < 4; i++)
        {
            if (piece.Rng.NextSingle() < 0.35f) continue;
            int side = i % 2 * 2 - 1;
            piece.Lights.Box(new(side * size.X / 2, 2.4f, (i / 2 - 0.5f) * size.Y * 0.5f), new(0.2f, 1.5f, 1.7f), new(255, 214, 120, 255));
        }
        piece.Land.Transform = piece.Lights.Transform = Matrix4x4.Identity;
    }

    /// <summary>A lamp on a pole and its light on the ground. The pole only exists for those who fly past at night.</summary>
    protected static void Lamp(Piece piece, Vector3 foot)
    {
        MeshBuilder b = piece.Lights;
        b.Box(foot + new Vector3(0, 7f, 0), new(1.1f, 0.6f, 1.1f), new(255, 236, 180, 255));
        const int segments = 10;
        Color near = new(255, 206, 120, 90), far = new(255, 206, 120, 0);
        for (int i = 0; i < segments; i++)
        {
            (float s0, float c0) = MathF.SinCos(MathF.Tau * i / segments);
            (float s1, float c1) = MathF.SinCos(MathF.Tau * (i + 1) / segments);
            Vector3 middle = foot + new Vector3(0, 0.5f, 0);
            b.Quad(middle, middle + new Vector3(s0, 0, c0) * 12f, middle + new Vector3(s1, 0, c1) * 12f, middle, near, far, far, near);
        }
    }

    protected static void Turbine(Piece piece, Vector3 foot)
    {
        const float height = 38f;
        piece.Land.Cylinder(foot, foot + new Vector3(0, height, 0), 1.3f, 0.7f, 8, Palette.White, caps: false);
        piece.Land.Box(foot + new Vector3(0, height + 0.4f, 0), new(1.7f, 1.7f, 4f), Palette.White);
        piece.Turbines.Add(foot + new Vector3(0, height + 0.4f, 2.4f));
        piece.Lights.Box(foot + new Vector3(0, height + 1.8f, 0), new(1.3f, 1.3f, 1.3f), Palette.Red);
    }

    /// <summary>A shore of eight corners inside a four-cornered area. Fills the space between them and returns the water.</summary>
    protected static void Lake(MeshBuilder b, ReadOnlySpan<Vector3> area, Random rng, Color shore, Color water)
    {
        Vector3 middle = (area[0] + area[1] + area[2] + area[3]) / 4f;
        Span<Vector3> outside = stackalloc Vector3[8], inside = stackalloc Vector3[8];
        for (int i = 0; i < 4; i++)
        {
            outside[2 * i] = area[i];
            outside[2 * i + 1] = (area[i] + area[(i + 1) % 4]) / 2f;
        }
        for (int i = 0; i < 8; i++) inside[i] = Vector3.Lerp(middle, outside[i], i % 2 == 0 ? rng.Range(0.5f, 0.66f) : rng.Range(0.62f, 0.84f));
        Vector3 above = middle with { Y = -50f };
        for (int i = 0; i < 8; i++)
        {
            int next = (i + 1) % 8;
            b.QuadOut(outside[i], outside[next], inside[next], inside[i], above, shore);
            b.QuadOut(middle, inside[i], inside[next], middle, above, i % 2 == 0 ? water : Util.Mix(water, Palette.White, 0.06f));
        }
    }
}
