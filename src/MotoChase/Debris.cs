using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// What flies around after an explosion: wheels, doors and bonnets, and the driver, who is fine and comes down on a
/// parachute. Only for the eye, nothing of it can be hit.
/// </summary>
sealed class Debris(Random rng)
{
    enum Kind { Wheel, Panel, Bumper, Driver }

    struct Piece
    {
        public Kind Kind;
        public double S;
        public float X, Y, Age, Life, Size;
        public Vector3 Velocity, Spin, Turn;
        public Color Color;
    }

    /// <summary>Seconds until the parachute opens.</summary>
    const float Jump = 0.75f;

    readonly List<Piece> pieces = [];
    readonly Mesh wheel = Build(b =>
    {
        b.Cylinder(new(-0.12f, 0, 0), new(0.12f, 0, 0), 0.33f, 0.33f, 12, Palette.Tyre);
        b.Cylinder(new(-0.135f, 0, 0), new(0.135f, 0, 0), 0.17f, 0.17f, 8, Palette.Metal);
    });
    readonly Mesh panel = Build(b =>
    {
        b.Frustum(new(0, -0.04f, 0), new(1.05f, 0.9f), new(0.95f, 0.8f), 0.08f, Palette.White);
        b.Box(new(0, 0, 0), new(0.4f, 0.1f, 0.1f), Palette.DarkMetal);
    });
    readonly Mesh bumper = Build(b => b.Box(Vector3.Zero, new(1.5f, 0.17f, 0.16f), Palette.DarkMetal));
    /// <summary>Hands up and legs apart; the clothes are tinted.</summary>
    readonly Mesh driver = Build(b =>
    {
        b.Frustum(new(0, -0.25f, 0), new(0.34f, 0.24f), new(0.42f, 0.24f), 0.55f, Palette.White);
        foreach (int side in Util.Sides)
        {
            b.Cylinder(new(side * 0.17f, 0.22f, 0), new(side * 0.36f, 0.7f, 0), 0.07f, 0.055f, 7, Palette.White);
            b.Cylinder(new(side * 0.1f, -0.22f, 0), new(side * 0.26f, -0.75f, 0.08f), 0.09f, 0.07f, 7, new(120, 124, 150, 255));
        }
    });
    readonly Mesh head = Build(b =>
    {
        b.Ellipsoid(new(0, 0.48f, 0), new(0.17f, 0.19f, 0.17f), 7, 10, new(250, 198, 158, 255));
        b.Ellipsoid(new(0, 0.56f, 0.03f), new(0.18f, 0.14f, 0.18f), 6, 10, new(112, 76, 52, 255));
        foreach (int side in Util.Sides) b.Ellipsoid(new(side * 0.38f, 0.75f, 0), new(0.07f, 0.07f, 0.07f), 5, 7, new(250, 198, 158, 255));
    });
    readonly Mesh parachute = Build(b =>
    {
        const int gores = 12;
        for (int i = 0; i < gores; i++)
        {
            Color color = i % 2 == 0 ? Palette.White : Palette.Red;
            for (int ring = 0; ring < 3; ring++)
            {
                Vector3 p0 = Point(i, ring), p1 = Point(i + 1, ring), p2 = Point(i + 1, ring + 1), p3 = Point(i, ring + 1);
                b.QuadOut(p0, p1, p2, p3, new(0, 2f, 0), color);
                b.QuadOut(p0, p1, p2, p3, new(0, 9f, 0), Util.Mix(color, Palette.Black, 0.25f));
            }
            if (i % 2 == 0) b.Cylinder(new(MathF.CopySign(0.36f, Point(i, 0).X), 0.75f, 0), Point(i, 0), 0.012f, 0.012f, 4, Palette.White);
        }

        static Vector3 Point(int gore, int ring)
        {
            float around = MathF.Tau * gore / gores, up = MathF.PI / 2 * ring / 3f;
            return new(MathF.Cos(around) * MathF.Cos(up) * 1.35f, 2.3f + MathF.Sin(up) * 0.85f, MathF.Sin(around) * MathF.Cos(up) * 1.35f);
        }
    });

    static Mesh Build(Action<MeshBuilder> build)
    {
        var b = new MeshBuilder();
        build(b);
        return b.Build();
    }

    public void Clear() => pieces.Clear();

    /// <summary>Takes a vehicle apart.</summary>
    public void Scatter(Vehicle v)
    {
        Color paint = v.Type.Colors[v.Paint];
        for (int i = 0; i < 4; i++) Throw(Kind.Wheel, 1f, Palette.White, 9f);
        for (int i = 0; i < 5; i++) Throw(Kind.Panel, rng.Range(0.6f, 1.1f), paint, 11f);
        for (int i = 0; i < 2; i++) Throw(Kind.Bumper, 1f, Palette.White, 8f);
        pieces.Add(new Piece
        {
            Kind = Kind.Driver, S = v.S, X = v.X, Y = v.Type.Height, Life = 9f, Size = 1.15f, Color = v.Type.Sleeve,
            Velocity = new(rng.Range(-1.5f, 1.5f), 15f, v.Speed), Spin = new(0, rng.Range(-1f, 1f), 0),
        });

        void Throw(Kind kind, float size, Color color, float force) => pieces.Add(new Piece
        {
            Kind = kind, S = v.S + rng.Range(-0.5f, 0.5f) * v.Type.Length, X = v.X + rng.Range(-0.5f, 0.5f) * v.Type.Width, Y = rng.Range(0.4f, v.Type.Height),
            Life = rng.Range(1.6f, 2.6f), Size = size, Color = color, Velocity = new(rng.Range(-6f, 6f), rng.Range(0.5f, 1.2f) * force, v.Speed + rng.Range(-8f, 12f)),
            Spin = new(rng.Range(-9f, 9f), rng.Range(-6f, 6f), rng.Range(-9f, 9f)),
        });
    }

    public void Update(float dt)
    {
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            Piece p = pieces[i];
            p.Age += dt;
            bool gliding = p.Kind == Kind.Driver && p.Age > Jump;
            p.Velocity.Y -= 13f * dt;
            if (gliding)
            {
                p.Velocity.Y = Util.Damp(p.Velocity.Y, -1.4f, 5f, dt);
                p.Velocity.Z = Util.Damp(p.Velocity.Z, 0f, 1.6f, dt);
            }
            p.X += p.Velocity.X * dt;
            p.Y += p.Velocity.Y * dt;
            p.S += p.Velocity.Z * dt;
            p.Turn += p.Spin * dt;
            const float ground = 0.3f;
            if (p.Kind != Kind.Driver && p.Y < ground)
            {
                p.Y = ground;
                p.Velocity.Y = MathF.Abs(p.Velocity.Y) * 0.45f;
                p.Velocity.Z *= 0.75f;
                p.Spin *= 0.7f;
            }
            pieces[i] = p;
            if (p.Age > p.Life || p.Y < 0f) pieces.RemoveAt(i);
        }
    }

    public void Draw(Renderer r, double origin, Vector3 eye)
    {
        foreach (Piece p in pieces)
        {
            // Shrinks away at the end instead of just disappearing.
            float size = p.Size * Math.Clamp((p.Life - p.Age) * 4f, 0f, 1f);
            var position = new Vector3(p.X, p.Y, -(float)(p.S - origin));
            // So does a part that would hit the camera, because it would hide the whole road.
            size *= Math.Clamp(Vector3.Distance(position, eye) / 1.5f - 1f, 0f, 1f);
            Matrix4x4 place = Matrix4x4.CreateTranslation(position);
            if (p.Kind != Kind.Driver)
            {
                Mesh mesh = p.Kind switch { Kind.Wheel => wheel, Kind.Panel => panel, _ => bumper };
                r.Draw(mesh, Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(p.Turn.Y, p.Turn.X, p.Turn.Z) * place, p.Color);
                continue;
            }
            float open = Util.SmoothStep((p.Age - Jump) / 0.4f), swing = MathF.Sin(p.Age * 3f) * 0.22f * open;
            Matrix4x4 m = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(swing + (1f - open) * p.Age * 5f) * Matrix4x4.CreateRotationY(p.Turn.Y) * place;
            r.Draw(driver, m, p.Color);
            r.Draw(head, m);
            if (open > 0f) r.Draw(parachute, Matrix4x4.CreateScale(open, 0.4f + 0.6f * open, open) * m);
        }
    }
}
