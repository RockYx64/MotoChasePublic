using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The way the road takes around the place where the picture is made. The game itself always thinks of a straight road
/// along -Z ("flat" coordinates: x across the road, y up, -z along it). This knows where every place on that straight road
/// really is, with all curves and hills. The place of the picture stays at zero and looks along -Z, also uphill, so close
/// to it both are the same.
/// </summary>
sealed unsafe class RoadPath
{
    /// <summary>How many points of the road are known, and how many of them are behind the place of the picture.</summary>
    public const int Points = 1024, Behind = 288;

    /// <summary>First the places, then the directions, as the shader wants them.</summary>
    readonly Vector4[] data = new Vector4[2 * Points];
    Track? track;
    double origin = double.NaN;
    float first;

    /// <summary>Metres between two points. Whoever wants to see further needs longer ones.</summary>
    public float Step { get; private set; }
    /// <summary>Metres from the place of the picture to the first point, negative because that is behind it.</summary>
    public float First => first;
    /// <summary>How steeply the road goes up at the place of the picture, in radians.</summary>
    public float Slope { get; private set; }
    /// <summary>What is really up while the picture is tilted together with the road.</summary>
    public Vector3 Up { get; private set; } = Vector3.UnitY;
    /// <summary>Turns something that does not care about the road, such as the sky, into the picture.</summary>
    public Matrix4x4 Tilt => Matrix4x4.CreateRotationX(-Slope);
    public ReadOnlySpan<Vector4> Data => data;

    /// <summary>Works out the road around a place. Returns false if it is already known.</summary>
    public bool Follow(Track track, double origin, float step = 2f)
    {
        if (track == this.track && origin == this.origin && step == Step) return false;
        (this.track, this.origin, Step) = (track, origin, step);
        Slope = track.Slope(origin);
        Up = new(0f, MathF.Cos(Slope), -MathF.Sin(Slope));
        // The points always lie on the same places of the road, so nothing trembles while the picture moves on.
        double grid = Math.Floor(origin / step) * step;
        int middle = Behind;
        first = (float)(grid - origin) - middle * step;

        Vector3 place = Vector3.Zero;
        float turn = 0f;
        double s = origin;
        for (int i = middle + 1; i < Points; i++) Walk(i, grid + (i - middle) * step);
        (place, turn, s) = (Vector3.Zero, 0f, origin);
        for (int i = middle; i >= 0; i--) Walk(i, grid + (i - middle) * step);
        return true;

        void Walk(int i, double next)
        {
            // Never more than two metres at once, so tight curves stay round. The way of the jet has none.
            int parts = Math.Max(1, (int)Math.Ceiling(Math.Abs(next - s) / (track.FromAbove ? step : 2.0)));
            double part = (next - s) / parts;
            for (int k = 0; k < parts; k++)
            {
                float half = track.Curvature(s + part / 2) * (float)part / 2;
                place += Direction(turn + half, track.Slope(s + part / 2)) * (float)part;
                turn += 2f * half;
                s += part;
            }
            s = next;
            data[i] = new(place, 0f);
            data[Points + i] = new(Direction(turn, track.Slope(s)), 0f);
        }
    }

    /// <param name="turn">To the right, measured from the direction at the place of the picture.</param>
    Vector3 Direction(float turn, float slope)
    {
        var (sin, cos) = MathF.SinCos(turn);
        var (up, along) = MathF.SinCos(slope);
        return Vector3.TransformNormal(new(sin * along, up, -cos * along), Tilt);
    }

    /// <summary>Where a flat place really is. The shader does the same with everything that is drawn.</summary>
    public Vector3 Place(Vector3 flat)
    {
        Matrix4x4 frame = Frame(flat.Z);
        return Vector3.Transform(flat with { Z = 0f }, frame);
    }

    /// <summary>Puts something that stands at x = z = 0 onto the middle of the road at a flat z, and turns it along the road.</summary>
    public Matrix4x4 Frame(float z)
    {
        float at = Math.Clamp((-z - first) / Step, 0f, Points - 1);
        int i = Math.Min((int)at, Points - 2);
        float t = at - i, beyond = -z - first - at * Step;
        Vector3 a = Xyz(data[i]), b = Xyz(data[i + 1]), da = Xyz(data[Points + i]), db = Xyz(data[Points + i + 1]);
        Vector3 forward = Vector3.Normalize(Vector3.Lerp(da, db, t));
        float t2 = t * t, t3 = t2 * t;
        Vector3 place = a * (2f * t3 - 3f * t2 + 1f) + da * (Step * (t3 - 2f * t2 + t)) + b * (3f * t2 - 2f * t3) + db * (Step * (t3 - t2)) + forward * beyond;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Up)), up = Vector3.Cross(right, forward);
        return new(right.X, right.Y, right.Z, 0f, up.X, up.Y, up.Z, 0f, -forward.X, -forward.Y, -forward.Z, 0f, place.X, place.Y, place.Z, 1f);

        static Vector3 Xyz(Vector4 v) => new(v.X, v.Y, v.Z);
    }

    /// <summary>
    /// Puts everything around a flat place onto the real road without bending it, like a truck that stands on its axles in a
    /// hairpin. To be used with <see cref="Renderer.BeginRigid"/>.
    /// </summary>
    /// <param name="axle">Distance from the middle to the axles in front and at the back.</param>
    public Matrix4x4 Stand(Vector3 flat, float axle = 0f)
    {
        Matrix4x4 frame = Frame(flat.Z), away = Matrix4x4.CreateTranslation(-flat);
        if (axle == 0f) return away * Matrix4x4.CreateTranslation(flat with { Z = 0f }) * frame;
        Vector3 front = Place(flat with { Z = flat.Z - axle }), back = Place(flat with { Z = flat.Z + axle });
        Vector3 forward = Vector3.Normalize(front - back), right = Vector3.Normalize(Vector3.Cross(forward, Up)), up = Vector3.Cross(right, forward);
        Vector3 place = (front + back) / 2f;
        return away * new Matrix4x4(right.X, right.Y, right.Z, 0f, up.X, up.Y, up.Z, 0f, -forward.X, -forward.Y, -forward.Z, 0f, place.X, place.Y, place.Z, 1f);
    }

    /// <summary>A camera that was placed on the flat road and looks at something nearby, which this many metres away.</summary>
    public Camera3D Place(Camera3D camera, float reach)
    {
        Vector3 look = Vector3.Normalize(camera.Target - camera.Position) * reach;
        camera.Target = Place(camera.Position + look);
        camera.Position = Place(camera.Position);
        return camera;
    }
}
