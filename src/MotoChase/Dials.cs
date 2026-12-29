using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>A round scale for a needle. Angles are in radians: 0 points upwards, positive goes to the left.</summary>
/// <param name="Middle">Measured from the middle of the instruments, like everything on them.</param>
/// <param name="Most">The value at its end.</param>
/// <param name="From">Where zero is, and where the end is.</param>
readonly record struct Gauge(Vector2 Middle, float Radius, float Most, float From = 2.35f, float To = -2.35f)
{
    public float Angle(float value) => Util.Lerp(From, To, Math.Clamp(value / Most, 0f, 1f));

    /// <param name="reach">0 is the middle, 1 the edge.</param>
    public Vector3 At(float angle, float reach, float height) => new(Middle.X - MathF.Sin(angle) * reach * Radius, Middle.Y + MathF.Cos(angle) * reach * Radius, height);
}

/// <summary>The parts of the instruments that do not move. What moves is drawn with <see cref="Instruments"/>.</summary>
/// <param name="frame">Where the instruments are, see <see cref="BikeShape.DialFrame"/>.</param>
sealed class Dials(MeshBuilder b, Matrix4x4 frame)
{
    /// <summary>A box without any light in it, such as a housing or a switch.</summary>
    public void Solid(Vector3 middle, Vector3 size, Color color) => Draw(frame, false, () => b.Box(middle, size, color));

    /// <summary>A box that shines, such as a screen.</summary>
    public void Lit(Vector3 middle, Vector3 size, Color color) => Draw(frame, true, () => b.Box(middle, size, color));

    /// <summary>A round thing that sticks out: from its back to its front.</summary>
    public void Knob(Vector2 middle, float back, float front, float radius, float radiusFront, Color color, bool lit = false, int segments = 24) =>
        Draw(frame, lit, () => b.Cylinder(new(middle, back), new(middle, front), radius, radiusFront, segments, color));

    /// <summary>The face of a round instrument with a rim around it.</summary>
    /// <param name="rim">How much wider the rim is, in metres.</param>
    public void Face(Gauge gauge, Color face, Color edge, float rim = 0.009f, float depth = 0.02f)
    {
        float radius = gauge.Radius;
        Draw(frame, false, () =>
        {
            Vector3 back = new(gauge.Middle, -depth), front = new(gauge.Middle, 0.006f);
            b.Cylinder(back, front, radius + rim, radius + rim * 0.6f, 32, edge, caps: false);
            b.Ring(front, Vector3.UnitZ, radius, radius + rim * 0.6f, 32, Util.Mix(edge, Palette.White, 0.25f));
        });
        Draw(frame, true, () => b.Ring(new(gauge.Middle, 0f), Vector3.UnitZ, 0f, radius, 32, face));
    }

    /// <summary>Short lines around the scale, one for every step.</summary>
    /// <param name="length">As a share of the radius, like where they start.</param>
    public void Marks(Gauge gauge, float step, float length, float width, Color color, float edge = 0.95f, float height = 0.0015f)
    {
        for (float value = 0f; value <= gauge.Most + step * 0.01f; value += step)
            Draw(Matrix4x4.CreateRotationZ(gauge.Angle(value)) * Matrix4x4.CreateTranslation(new(gauge.Middle, height)) * frame, true,
                () => b.Box(new(0, gauge.Radius * (edge - length / 2f), 0), new(width, gauge.Radius * length, 0.001f), color));
    }

    /// <summary>Upright numbers around the scale.</summary>
    public void Numbers(Gauge gauge, float step, float pixel, Color color, float reach = 0.66f)
    {
        for (float value = 0f; value <= gauge.Most + step * 0.01f; value += step)
            Text(((int)MathF.Round(value)).ToString(System.Globalization.CultureInfo.InvariantCulture), gauge.At(gauge.Angle(value), reach, 0.0015f), pixel, color);
    }

    /// <summary>A coloured band along the scale, such as the red one of a rev counter.</summary>
    public void Zone(Gauge gauge, float from, float to, Color color, float inner = 0.88f, float outer = 0.97f)
    {
        // The angles of a ring start on the right side.
        float start = gauge.Angle(to) + MathF.PI / 2f, end = gauge.Angle(from) + MathF.PI / 2f;
        Draw(frame, true, () => b.Ring(new(gauge.Middle, 0.001f), Vector3.UnitZ, inner * gauge.Radius, outer * gauge.Radius, Math.Max(3, (int)((end - start) * 8f)), color, start, end));
    }

    /// <summary>A flat ring that shines, or a part of one. Its angles start on the right side and go to the left, as in a book about circles.</summary>
    public void Ring(Vector2 middle, float height, float inner, float outer, Color color, float from = 0f, float to = MathF.Tau) =>
        Draw(frame, true, () => b.Ring(new(middle, height), Vector3.UnitZ, inner, outer, 32, color, from, to));

    /// <summary>The cap over the middle of a needle.</summary>
    public void Hub(Gauge gauge, float radius, Color color) =>
        Draw(frame, false, () => b.Cylinder(new(gauge.Middle, 0f), new(gauge.Middle, 0.011f), radius, radius * 0.8f, 14, color));

    public void Text(string text, Vector3 middle, float pixel, Color color, bool lit = true) =>
        Draw(frame, lit, () => VehicleModels.PixelText(b, text, middle, pixel, color, 0.001f));

    /// <summary>An arrow for the indicators.</summary>
    public void Arrow(Vector3 tip, float size, Color color) => Draw(frame, true, () =>
    {
        Vector3 X = new(-size, 0, 0), y = new(0, MathF.Abs(size) * 0.62f, 0), inside = tip - Vector3.UnitZ;
        b.QuadOut(tip, tip + X * 0.6f + y, tip + X * 0.6f - y, tip, inside, color);
        b.QuadOut(tip + X * 0.6f + y * 0.45f, tip + X + y * 0.45f, tip + X - y * 0.45f, tip + X * 0.6f - y * 0.45f, inside, color);
    });

    /// <summary>A flat shape without dents that shines, seen from the front.</summary>
    public void Shape(Vector3[] corners, Color color) => Draw(frame, true, () => b.Polygon(corners, corners[0] - Vector3.UnitZ, color));

    void Draw(Matrix4x4 place, bool lit, Action draw)
    {
        (Matrix4x4 before, bool glow) = (b.Transform, b.Glow);
        (b.Transform, b.Glow) = (place, lit);
        draw();
        (b.Transform, b.Glow) = (before, glow);
    }
}
