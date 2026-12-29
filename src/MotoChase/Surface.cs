using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>A hole in a skin, from <paramref name="From"/> to <paramref name="To"/> across, with a curved edge above and below.</summary>
readonly record struct Opening(float From, float To, Func<float, float> Low, Func<float, float> High);

/// <summary>
/// The skin of a body: two numbers lead to a place on its right half, for example x and y on the front. Whatever is added to
/// it follows its shape, such as seams, lamps and frames.
/// </summary>
/// <param name="at">The place that belongs to the two numbers.</param>
/// <param name="inside">Any place behind the skin, so everything looks away from it.</param>
sealed class Surface(Func<float, float, Vector3> at, Vector3 inside)
{
    /// <param name="lift">How far above the skin, or below it if it is negative.</param>
    public Vector3 On(float u, float v, float lift = 0f)
    {
        const float d = 0.004f;
        Vector3 p = at(u, v);
        if (lift == 0f) return p;
        Vector3 n = Vector3.Normalize(Vector3.Cross(at(u + d, v) - at(u - d, v), at(u, v + d) - at(u, v - d)));
        return p + n * (Vector3.Dot(n, p - inside) < 0f ? -lift : lift);
    }

    /// <summary>A flat piece without dents that sits on the skin.</summary>
    /// <param name="depth">How thick it is. Without it, nobody may look at it from the side.</param>
    public void Patch(MeshBuilder b, int side, float lift, float depth, Color color, params ReadOnlySpan<Vector2> outline)
    {
        Span<Vector3> top = stackalloc Vector3[outline.Length], foot = stackalloc Vector3[outline.Length];
        Vector3 middle = default;
        for (int i = 0; i < outline.Length; i++)
        {
            (top[i], foot[i]) = (MeshBuilder.Mirror(On(outline[i].X, outline[i].Y, lift), side), MeshBuilder.Mirror(On(outline[i].X, outline[i].Y, lift - depth), side));
            middle += (top[i] + foot[i]) / (2 * outline.Length);
        }
        b.Polygon(top, MeshBuilder.Mirror(inside, side), color);
        for (int i = 0; i < outline.Length && depth > 0f; i++)
        {
            int next = (i + 1) % outline.Length;
            b.QuadOut(top[i], top[next], foot[next], foot[i], middle, color);
        }
    }

    /// <summary>A line along the skin, for example the gap around a door.</summary>
    public void Seam(MeshBuilder b, int side, float width, float lift, Color color, params ReadOnlySpan<Vector2> way)
    {
        Vector3 behind = MeshBuilder.Mirror(inside, side);
        for (int i = 0; i + 1 < way.Length; i++)
        {
            Vector2 along = way[i + 1] - way[i], step = Vector2.Normalize(along), across = new Vector2(-step.Y, step.X) * width / 2;
            // Short pieces, so it does not dive into the skin where that has an edge. A bit longer at the ends to close the corners.
            Vector2 from = way[i] - step * width / 2, to = way[i + 1] + step * width / 2;
            int pieces = Math.Max(1, (int)MathF.Ceiling(along.Length() / 0.03f));
            for (int k = 0; k < pieces; k++)
            {
                Vector2 p = Vector2.Lerp(from, to, (float)k / pieces), q = Vector2.Lerp(from, to, (k + 1f) / pieces);
                b.QuadOut(Place(p - across), Place(q - across), Place(q + across), Place(p + across), behind, color);
            }
        }

        Vector3 Place(Vector2 p) => MeshBuilder.Mirror(On(p.X, p.Y, lift), side);
    }

    /// <summary>A round bar along the skin.</summary>
    public void Bar(MeshBuilder b, int side, float radius, float lift, Color color, params ReadOnlySpan<Vector2> way)
    {
        for (int i = 0; i + 1 < way.Length; i++)
            b.Cylinder(MeshBuilder.Mirror(On(way[i].X, way[i].Y, lift), side), MeshBuilder.Mirror(On(way[i + 1].X, way[i + 1].Y, lift), side), radius, radius, 6, color);
    }

    /// <summary>The skin itself, with holes in it.</summary>
    /// <param name="columns">Where it bends from the middle to the outside. Every hole has to begin and end at one of them.</param>
    /// <param name="folds">Heights at which it bends.</param>
    public void Skin(MeshBuilder b, int side, float[] columns, Func<float, float> low, Func<float, float> high, float[] folds, Opening[] holes, Color color)
    {
        Vector3 behind = MeshBuilder.Mirror(inside, side);
        for (int i = 0; i + 1 < columns.Length; i++)
        {
            float u0 = columns[i], u1 = columns[i + 1], middle = (u0 + u1) / 2;
            (float A, float B) from = (low(u0), low(u1));
            foreach (Opening hole in holes.Where(h => h.From < middle && h.To > middle).OrderBy(h => h.Low(middle)))
            {
                Strip(from, (hole.Low(u0), hole.Low(u1)));
                from = (hole.High(u0), hole.High(u1));
            }
            Strip(from, (high(u0), high(u1)));

            // Two edges that may bend in different places, joined like a zip so there is no gap between them.
            void Strip((float A, float B) from, (float A, float B) to)
            {
                if (to.A - from.A < 0.001f && to.B - from.B < 0.001f) return;
                List<float> left = Edge(u0, from.A, to.A), right = Edge(u1, from.B, to.B);
                int l = 0, r = 0;
                while (l + 1 < left.Count || r + 1 < right.Count)
                {
                    bool climbLeft = r + 1 == right.Count || (l + 1 < left.Count && left[l + 1] <= right[r + 1]);
                    Vector3 a = Place(u0, left[l]), c = Place(u1, right[r]), next = climbLeft ? Place(u0, left[++l]) : Place(u1, right[++r]);
                    if (Vector3.Dot(Vector3.Cross(c - a, next - a), a - behind) < 0f) b.Triangle(next, c, a, color);
                    else b.Triangle(a, c, next, color);
                }
            }
        }

        List<float> Edge(float u, float from, float to)
        {
            // Where a hole ends next to it, there has to be a corner as well.
            var bends = folds.Concat(holes.Where(h => h.From == u || h.To == u).SelectMany(h => (float[])[h.Low(u), h.High(u)]));
            return [from, .. bends.Where(v => v > from + 0.001f && v < to - 0.001f).Order(), to];
        }

        Vector3 Place(float u, float v) => MeshBuilder.Mirror(at(u, v), side);
    }

    /// <summary>What can be seen inside a hole: its edges, going back by <paramref name="depth"/>, and the ground.</summary>
    /// <param name="edge">Added to every place on the edge to get to the ground.</param>
    public void Recess(MeshBuilder b, int side, float[] columns, Opening hole, Vector3 depth, Color wall, Color ground)
    {
        float[] here = [.. columns.Where(u => u >= hole.From && u <= hole.To)];
        for (int i = 0; i + 1 < here.Length; i++)
        {
            float u0 = here[i], u1 = here[i + 1], middle = (u0 + u1) / 2;
            Vector3 l0 = Place(u0, hole.Low(u0)), l1 = Place(u1, hole.Low(u1)), h0 = Place(u0, hole.High(u0)), h1 = Place(u1, hole.High(u1));
            Vector3 back = MeshBuilder.Mirror(depth, side), centre = (l0 + l1 + h0 + h1) / 4 + back / 2;
            // Everything looks towards the middle of the hole, so "inside" is on the other side of it.
            b.QuadOut(l0, l1, l1 + back, l0 + back, l0 + l1 - centre, wall);
            b.QuadOut(h0, h1, h1 + back, h0 + back, h0 + h1 - centre, wall);
            b.QuadOut(l0 + back, l1 + back, h1 + back, h0 + back, centre + back, ground);
            if (i == 0 && hole.From > 0f) b.QuadOut(l0, h0, h0 + back, l0 + back, l0 + h0 - centre, wall);
            if (i + 2 == here.Length) b.QuadOut(l1, h1, h1 + back, l1 + back, l1 + h1 - centre, wall);
        }

        Vector3 Place(float u, float v) => MeshBuilder.Mirror(at(u, v), side);
    }
}
