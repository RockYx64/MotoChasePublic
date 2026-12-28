using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>One cross-section of a <see cref="RoundBody"/>: how far it reaches from the middle to the front (-Z), back and sides.</summary>
/// <param name="Nose">1 is an oval. More makes the front pointed, less makes it blunt.</param>
readonly record struct Ring(float Y, float Front, float Back, float Side, float Nose = 1f);

/// <summary>
/// A rounded shape along the y axis, for helmets, torsos, arms and legs. Places on it are given as an angle in degrees
/// (0 is the front, 90 the right side, 180 the back, negative angles are on the left) and a height. Everything painted
/// or mounted on it follows its curves.
/// </summary>
sealed class RoundBody(MeshBuilder b, Ring[] rings)
{
    float Bottom => rings[0].Y;
    float Top => rings[^1].Y;

    /// <param name="lift">Distance from the surface.</param>
    public Vector3 Point(float angle, float y, float lift = 0f)
    {
        y = Math.Clamp(y, Bottom, Top);
        Vector3 p = Surface(angle, y);
        return lift == 0f ? p : p + Normal(angle, y) * lift;
    }

    Vector3 Surface(float angle, float y)
    {
        int i = 0;
        while (i < rings.Length - 2 && y > rings[i + 1].Y) i++;
        float t = (y - rings[i].Y) / (rings[i + 1].Y - rings[i].Y);
        float front = Smooth(r => r.Front), back = Smooth(r => r.Back), side = Smooth(r => r.Side), nose = Smooth(r => r.Nose);
        (float sin, float cos) = MathF.SinCos(angle * (MathF.PI / 180f));
        float x = cos > 0f ? MathF.CopySign(MathF.Pow(MathF.Abs(sin), nose), sin) : sin;
        return new Vector3(x * side, y, -cos * (cos > 0f ? front : back));

        // A curve through all cross-sections.
        float Smooth(Func<Ring, float> of)
        {
            Ring a = rings[i], c = rings[i + 1];
            float width = c.Y - a.Y;
            float from = Slope(i), to = Slope(i + 1), t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * of(a) + (t3 - 2 * t2 + t) * from * width + (3 * t2 - 2 * t3) * of(c) + (t3 - t2) * to * width;

            float Slope(int k)
            {
                Ring before = rings[Math.Max(k - 1, 0)], after = rings[Math.Min(k + 1, rings.Length - 1)];
                return (of(after) - of(before)) / (after.Y - before.Y);
            }
        }
    }

    Vector3 Normal(float angle, float y)
    {
        const float dy = 0.002f;
        float low = MathF.Max(y - dy, Bottom), high = MathF.Min(y + dy, Top);
        Vector3 around = Surface(angle + 1f, y) - Surface(angle - 1f, y), up = Surface(angle, high) - Surface(angle, low);
        Vector3 n = Vector3.Cross(up, around);
        return n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : Vector3.UnitY;
    }

    /// <summary>The surface itself, closed at both ends.</summary>
    /// <param name="steps">How many rows of areas there are between two cross-sections.</param>
    /// <param name="color">Colour at an angle (0 to 180, the same on both sides) and a height.</param>
    public void Skin(int steps, int columns, Func<float, float, Color> color)
    {
        int rows = (rings.Length - 1) * steps;
        for (int row = 0; row < rows; row++)
        {
            float y0 = Height(row), y1 = Height(row + 1);
            for (int column = 0; column < columns; column++)
            {
                float a0 = Angle(column), a1 = Angle(column + 1);
                b.Quad(Point(a1, y0), Point(a0, y0), Point(a0, y1), Point(a1, y1), color(MathF.Abs(a0 + a1) / 2, (y0 + y1) / 2));
            }
        }
        for (int column = 0; column < columns; column++)
        {
            float a0 = Angle(column), a1 = Angle(column + 1);
            Vector3 bottom = new(0, Bottom, 0), top = new(0, Top, 0);
            b.Quad(bottom, Point(a0, Bottom), Point(a1, Bottom), bottom, color(180f, Bottom));
            b.Quad(top, Point(a1, Top), Point(a0, Top), top, color(180f, Top));
        }

        float Height(int row) => Util.Lerp(rings[row / steps].Y, rings[Math.Min(row / steps + 1, rings.Length - 1)].Y, row % steps / (float)steps);
        float Angle(int column) => column * 360f / columns - 180f;
    }

    /// <summary>
    /// Paints a band that changes its height and width along the way. With both sides it is mirrored to the left, too.
    /// </summary>
    public void Band(ReadOnlySpan<(float Angle, float Low, float High)> way, Color color, float lift = 0.004f, int side = 0) =>
        Band(way, (_, _) => color, lift, side);

    /// <param name="color">Colour at a share of the way and of the width, both from 0 to 1.</param>
    /// <param name="side">1 for the right, -1 for the left or 0 for both sides.</param>
    public void Band(ReadOnlySpan<(float Angle, float Low, float High)> way, Func<float, float, Color> color, float lift = 0.004f, int side = 0)
    {
        const float maxAngle = 11f, maxHeight = 0.035f;
        for (int i = 0; i + 1 < way.Length; i++)
        {
            var (from, to) = (way[i], way[i + 1]);
            int columns = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(to.Angle - from.Angle) / maxAngle));
            int rows = Math.Max(1, (int)MathF.Ceiling(MathF.Max(from.High - from.Low, to.High - to.Low) / maxHeight));
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    Color paint = color((i + (c + 0.5f) / columns) / (way.Length - 1), (r + 0.5f) / rows);
                    foreach (int s in side == 0 ? Util.Sides : [side])
                    {
                        Vector3 p0 = At(c, r, s), p1 = At(c + 1, r, s), p2 = At(c + 1, r + 1, s), p3 = At(c, r + 1, s);
                        if (s > 0 == to.Angle > from.Angle) b.Quad(p1, p0, p3, p2, paint);
                        else b.Quad(p0, p1, p2, p3, paint);
                    }
                }

            Vector3 At(int column, int row, int s)
            {
                float t = (float)column / columns, h = (float)row / rows;
                float low = Util.Lerp(from.Low, to.Low, t), high = Util.Lerp(from.High, to.High, t);
                return Point(s * Util.Lerp(from.Angle, to.Angle, t), Util.Lerp(low, high, h), lift);
            }
        }
    }

    /// <summary>Mounts something on the surface: x runs around the body, y along it and z points away from it.</summary>
    public void Mount(float angle, float y, float lift, Action<MeshBuilder> build)
    {
        Vector3 z = Normal(angle, y), x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)), up = Vector3.Cross(z, x), p = Point(angle, y, lift);
        Matrix4x4 outer = b.Transform;
        b.Transform = new Matrix4x4(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1) * outer;
        build(b);
        b.Transform = outer;
    }
}
