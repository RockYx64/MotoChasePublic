using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Assembles flat-shaded models from simple shapes and uploads them as a single mesh.</summary>
sealed class MeshBuilder
{
    readonly List<Vector3> positions = [];
    readonly List<Vector3> normals = [];
    readonly List<Color> colors = [];
    readonly List<Vector2> flags = [];
    /// <summary>Only filled once there is a wheel, see <see cref="Axle"/>.</summary>
    readonly List<Vector2> axles = [];

    /// <summary>Applied to every shape that is added while it is set.</summary>
    public Matrix4x4 Transform = Matrix4x4.Identity;

    /// <summary>Glowing surfaces ignore light and shadow, e.g. lamps.</summary>
    public bool Glow;

    /// <summary>Between 0 and 1: how much of the shading is taken away, e.g. for clouds.</summary>
    public float SoftGlow;

    /// <summary>Sky surfaces ignore fog and the bending of the road.</summary>
    public bool Sky;

    /// <summary>
    /// Everything that is added while it is set belongs to a wheel of the traffic, which the shader turns, see <see cref="Renderer.Wheels"/>.
    /// Its height, which is also its radius, and its place lengthwise, both without <see cref="Transform"/>. A negative height is
    /// for spokes, which get blurred at speed.
    /// </summary>
    public Vector2? Axle;

    public bool IsEmpty => positions.Count == 0;

    /// <summary>The corners of a box around everything.</summary>
    public (Vector3 Low, Vector3 High) Bounds => (positions.Aggregate(Vector3.Min), positions.Aggregate(Vector3.Max));

    /// <summary>Corners run counter-clockwise when seen from the visible side.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) => Quad(a, b, c, d, color, color);

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colorAB, Color colorCD) => Quad(a, b, c, d, colorAB, colorAB, colorCD, colorCD);

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colorA, Color colorB, Color colorC, Color colorD)
    {
        a = Vector3.Transform(a, Transform);
        b = Vector3.Transform(b, Transform);
        c = Vector3.Transform(c, Transform);
        d = Vector3.Transform(d, Transform);
        Vector3 n = Vector3.Cross(c - a, d - b);
        n = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : Vector3.UnitY;
        Add(a, n, colorA); Add(b, n, colorB); Add(c, n, colorC);
        Add(a, n, colorA); Add(c, n, colorC); Add(d, n, colorD);
    }

    /// <summary>Half a <see cref="Quad(Vector3, Vector3, Vector3, Vector3, Color)"/>.</summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        a = Vector3.Transform(a, Transform);
        b = Vector3.Transform(b, Transform);
        c = Vector3.Transform(c, Transform);
        Vector3 n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        Add(a, n, color); Add(b, n, color); Add(c, n, color);
    }

    /// <summary>
    /// An upright oval facing +Z that shows part of a picture, from <paramref name="u0"/> at the left edge to
    /// <paramref name="u1"/> at the right edge. Only for <see cref="Renderer.DrawTextured"/>.
    /// </summary>
    public void PictureOval(Vector3 center, float radiusX, float radiusY, int segments, float u0, float u1)
    {
        for (int i = 0; i < segments; i++)
        {
            Corner(0f, 0f);
            Corner(MathF.Cos(MathF.Tau * i / segments), MathF.Sin(MathF.Tau * i / segments));
            Corner(MathF.Cos(MathF.Tau * (i + 1) / segments), MathF.Sin(MathF.Tau * (i + 1) / segments));
        }

        void Corner(float x, float y)
        {
            positions.Add(center + new Vector3(x * radiusX, y * radiusY, 0));
            normals.Add(Vector3.UnitZ);
            colors.Add(Palette.White);
            flags.Add(new Vector2(Util.Lerp(u0, u1, x * 0.5f + 0.5f), y * 0.5f + 0.5f));
        }
    }

    void Add(Vector3 p, Vector3 n, Color c)
    {
        positions.Add(p);
        normals.Add(n);
        colors.Add(c);
        flags.Add(new Vector2(Glow ? 1 : SoftGlow, Sky ? 1 : 0));
        if (Axle is not Vector2 axle) return;
        while (axles.Count < positions.Count - 1) axles.Add(Vector2.Zero);
        axles.Add(axle);
    }

    /// <summary>A quad whose visible side faces away from <paramref name="inside"/>, whichever way the corners run.</summary>
    public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, Color color)
    {
        if (Vector3.Dot(Vector3.Cross(c - a, d - b), (a + b + c + d) / 4 - inside) < 0f) Quad(d, c, b, a, color);
        else Quad(a, b, c, d, color);
    }

    /// <summary>A flat shape without dents, visible from the side that faces away from <paramref name="inside"/>.</summary>
    public void Polygon(ReadOnlySpan<Vector3> corners, Vector3 inside, Color color)
    {
        for (int i = 1; i + 1 < corners.Length; i++) QuadOut(corners[0], corners[i], corners[i + 1], corners[i + 1], inside, color);
    }

    /// <summary>
    /// A skin over several cross-sections from front to back, the same on both sides. Every section lists the corners of
    /// the right half from the top to the bottom, starting and ending in the middle.
    /// </summary>
    /// <param name="color">Colour of the area between two sections (first number) and two corners (second number).</param>
    public void Shell(Vector3[][] sections, Func<int, int, Color> color, Color front, Color back)
    {
        for (int i = 0; i + 1 < sections.Length; i++)
        {
            Vector3 inside = (Middle(sections[i]) + Middle(sections[i + 1])) / 2;
            for (int j = 0; j + 1 < sections[i].Length; j++)
                foreach (int side in Util.Sides)
                    QuadOut(Mirror(sections[i][j], side), Mirror(sections[i][j + 1], side),
                        Mirror(sections[i + 1][j + 1], side), Mirror(sections[i + 1][j], side), inside, color(i, j));
        }
        Cap(sections[0], sections[1], front);
        Cap(sections[^1], sections[^2], back);

        void Cap(Vector3[] section, Vector3[] neighbour, Color cap)
        {
            foreach (int side in Util.Sides) Polygon([.. section.Select(p => Mirror(p, side))], Middle(neighbour), cap);
        }

        static Vector3 Middle(Vector3[] half) => new(0, (half[0].Y + half[^1].Y) / 2, half.Average(p => p.Z));
    }

    public static Vector3 Mirror(Vector3 p, int side) => p with { X = p.X * side };

    /// <summary>A flat piece standing upright along the bike or car, given by its side view (z, y).</summary>
    public void Plate(ReadOnlySpan<Vector2> outline, float x0, float x1, Color color)
    {
        var a = new Vector3[outline.Length];
        var b = new Vector3[outline.Length];
        Vector3 middle = default;
        for (int i = 0; i < outline.Length; i++)
        {
            (a[i], b[i]) = (new(x0, outline[i].Y, outline[i].X), new(x1, outline[i].Y, outline[i].X));
            middle += (a[i] + b[i]) / (2 * outline.Length);
        }
        Polygon(a, middle, color);
        Polygon(b, middle, color);
        for (int i = 0; i < a.Length; i++)
        {
            int next = (i + 1) % a.Length;
            QuadOut(a[i], a[next], b[next], b[i], middle, color);
        }
    }

    /// <summary>A quad with some thickness, visible from everywhere.</summary>
    public void Blade(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thickness, Color color)
    {
        Vector3 half = Vector3.Normalize(Vector3.Cross(c - a, d - b)) * (thickness / 2), middle = (a + b + c + d) / 4;
        Vector3[] corners = [a, b, c, d];
        QuadOut(a + half, b + half, c + half, d + half, middle, color);
        QuadOut(a - half, b - half, c - half, d - half, middle, color);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = corners[i], q = corners[(i + 1) % 4];
            QuadOut(p + half, q + half, q - half, p - half, middle, color);
        }
    }

    public void Box(Vector3 center, Vector3 size, Color color) =>
        Frustum(center - new Vector3(0, size.Y / 2, 0), new(size.X, size.Z), new(size.X, size.Z), size.Y, color);

    /// <summary>A box whose top can be smaller than its base and shifted by <paramref name="topShift"/> (x, z).</summary>
    public void Frustum(Vector3 baseCenter, Vector2 baseSize, Vector2 topSize, float height, Color side,
        Color? top = null, Vector2 topShift = default)
    {
        Vector3 Corner(float sx, float sz, bool upper)
        {
            Vector2 size = upper ? topSize : baseSize;
            Vector2 shift = upper ? topShift : Vector2.Zero;
            return baseCenter + new Vector3(sx * size.X / 2 + shift.X, upper ? height : 0, sz * size.Y / 2 + shift.Y);
        }

        Vector3 b0 = Corner(-1, -1, false), b1 = Corner(1, -1, false), b2 = Corner(1, 1, false), b3 = Corner(-1, 1, false);
        Vector3 t0 = Corner(-1, -1, true), t1 = Corner(1, -1, true), t2 = Corner(1, 1, true), t3 = Corner(-1, 1, true);
        Quad(t0, t3, t2, t1, top ?? side);
        Quad(b0, b1, b2, b3, side);
        Quad(b3, b2, t2, t3, side);
        Quad(b1, b0, t0, t1, side);
        Quad(b2, b1, t1, t2, side);
        Quad(b0, b3, t3, t0, side);
    }

    /// <summary>House shape with the ridge along the z axis.</summary>
    public void Gable(Vector3 baseCenter, Vector2 size, float wallHeight, float roofHeight, Color wall, Color roof)
    {
        Box(baseCenter + new Vector3(0, wallHeight / 2, 0), new(size.X, wallHeight, size.Y), wall);
        float x = size.X / 2, z = size.Y / 2, y = wallHeight;
        Vector3 P(float px, float py, float pz) => baseCenter + new Vector3(px, py, pz);
        Vector3 front = P(0, y + roofHeight, -z), back = P(0, y + roofHeight, z);
        Quad(P(-x, y, z), P(x, y, z), back, back, wall);
        Quad(P(x, y, -z), P(-x, y, -z), front, front, wall);
        const float o = 0.4f;
        Quad(P(x + o, y - o * 0.7f, z + o), P(x + o, y - o * 0.7f, -z - o), front - new Vector3(0, 0, o), back + new Vector3(0, 0, o), roof);
        Quad(P(-x - o, y - o * 0.7f, -z - o), P(-x - o, y - o * 0.7f, z + o), back + new Vector3(0, 0, o), front - new Vector3(0, 0, o), roof);
    }

    public void Cylinder(Vector3 a, Vector3 b, float radiusA, float radiusB, int segments, Color color, bool caps = true)
    {
        Vector3 axis = Vector3.Normalize(b - a);
        Vector3 u = Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX, axis));
        Vector3 v = Vector3.Cross(axis, u);
        for (int i = 0; i < segments; i++)
        {
            Vector3 d0 = Direction(i), d1 = Direction(i + 1);
            Quad(a + d0 * radiusA, a + d1 * radiusA, b + d1 * radiusB, b + d0 * radiusB, color);
            if (!caps) continue;
            // A cone has nothing to close at its tip.
            if (radiusB > 0f) Triangle(b, b + d0 * radiusB, b + d1 * radiusB, color);
            if (radiusA > 0f) Triangle(a, a + d1 * radiusA, a + d0 * radiusA, color);
        }

        Vector3 Direction(int i)
        {
            float angle = MathF.Tau * i / segments;
            return u * MathF.Cos(angle) + v * MathF.Sin(angle);
        }
    }

    /// <summary>A flat ring, visible from the side its axis points to. With an inner radius of zero it is a disc.</summary>
    /// <param name="from">Where it starts and ends, in radians.</param>
    /// <param name="shade">Only for rings with a hole: the colour at an angle, if that is not always the same.</param>
    public void Ring(Vector3 center, Vector3 axis, float inner, float outer, int segments, Color color, float from = 0f, float to = MathF.Tau, Func<float, Color>? shade = null)
    {
        Vector3 u = Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX, axis)), v = Vector3.Cross(axis, u);
        for (int i = 0; i < segments; i++)
        {
            float a0 = Util.Lerp(from, to, (float)i / segments), a1 = Util.Lerp(from, to, (i + 1f) / segments);
            Vector3 d0 = u * MathF.Cos(a0) + v * MathF.Sin(a0), d1 = u * MathF.Cos(a1) + v * MathF.Sin(a1);
            if (inner <= 0f)
            {
                Triangle(center, center + d0 * outer, center + d1 * outer, color);
                continue;
            }
            Color c0 = shade?.Invoke(a0) ?? color, c1 = shade?.Invoke(a1) ?? color;
            Quad(center + d0 * inner, center + d0 * outer, center + d1 * outer, center + d1 * inner, c0, c0, c1, c1);
        }
    }

    public void Ellipsoid(Vector3 center, Vector3 radius, int rings, int segments, Color color)
    {
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < segments; j++)
                Quad(Point(i, j + 1), Point(i, j), Point(i + 1, j), Point(i + 1, j + 1), color);

        Vector3 Point(int ring, int segment)
        {
            float lat = MathF.PI * ((float)ring / rings - 0.5f);
            float lon = MathF.Tau * segment / segments;
            return center + radius * new Vector3(MathF.Cos(lat) * MathF.Cos(lon), MathF.Sin(lat), MathF.Cos(lat) * MathF.Sin(lon));
        }
    }

    public Mesh Build()
    {
        var mesh = new Mesh { VertexCount = positions.Count, TriangleCount = positions.Count / 3 };
        mesh.AllocVertices();
        mesh.AllocNormals();
        mesh.AllocColors();
        mesh.AllocTexCoords();
        positions.CopyTo(mesh.VerticesAs<Vector3>());
        normals.CopyTo(mesh.NormalsAs<Vector3>());
        colors.CopyTo(mesh.ColorsAs<Color>());
        flags.CopyTo(mesh.TexCoordsAs<Vector2>());
        if (axles.Count > 0)
        {
            while (axles.Count < positions.Count) axles.Add(Vector2.Zero);
            mesh.AllocTexCoords2();
            axles.CopyTo(mesh.TexCoords2As<Vector2>());
        }
        Raylib.UploadMesh(ref mesh, false);
        return mesh;
    }
}
