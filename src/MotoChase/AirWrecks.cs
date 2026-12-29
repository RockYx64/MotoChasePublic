using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>How a part of an aircraft gets down, or away, after a hit.</summary>
enum Fall { Tumble, Chute, Rise, Flutter, Frisbee, Deflate }

/// <summary>Something that is left of an aircraft.</summary>
/// <param name="Meshes">What it looks like: any of them, or the one for the paint of the aircraft.</param>
/// <param name="Place">Where it was on the aircraft.</param>
/// <param name="Count">How many of them there are, and how far they are away from each other.</param>
/// <param name="Hook">How high above its middle a parachute is fixed.</param>
/// <param name="Chute">How big that parachute is: half of its width.</param>
/// <param name="ByPaint">There is one mesh for every paint.</param>
/// <param name="Tinted">White, and gets the main colour of the aircraft.</param>
readonly record struct AirRest(Mesh[] Meshes, Fall Fall, Vector3 Place, int Count = 1, Vector3 Spread = default, float Size = 1f, float Hook = 0f, float Chute = 0f,
    bool ByPaint = false, bool Tinted = false);

/// <summary>
/// What is left of an aircraft after a suitcase has arrived: a ball of fire, parts, a lot of laundry, and everybody who was
/// on board on a parachute. Only for the eye, so whoever has fired can fly right through it.
/// </summary>
sealed class AirWrecks(Random rng)
{
    struct Piece
    {
        public Mesh Mesh;
        public Color Color;
        public Fall Fall;
        public double S;
        public Vector2 Place;
        /// <summary>Across the way, up, and along the way.</summary>
        public Vector3 Velocity, Turn, Spin;
        public float Age, Life, Opens, Size, Hook, Chute, Phase;
        /// <summary>Whoever shouts something while hanging there.</summary>
        public Aircraft? Speaker;
    }

    /// <summary>A ball of fire or smoke, or a flash of light.</summary>
    struct Cloud
    {
        public double S;
        public Vector2 Place;
        public Vector3 Velocity;
        public float Age, Life, Size, Growth;
        public bool Fire, Flash;
        public Color Color;
    }

    /// <summary>Metres behind the jet after which nobody sees them any more.</summary>
    const float KeepBehind = 350f;
    /// <summary>How fast somebody comes down on a parachute, in m/s.</summary>
    const float Descent = 5.5f;

    readonly List<Piece> pieces = [];
    readonly List<Cloud> clouds = [];
    readonly Mesh[] chutes = [.. AirModels.ChuteColors.Select(AirModels.Parachute)], laundry = AirModels.Laundry();

    public int Count => pieces.Count + clouds.Count;

    public void Clear()
    {
        pieces.Clear();
        clouds.Clear();
    }

    /// <summary>Takes an aircraft apart that is no longer part of the traffic.</summary>
    public void Add(Aircraft a)
    {
        AircraftType type = a.Kind;
        float half = MathF.Max(a.HalfWidth, type.Reach), size = Math.Clamp(half, 9f, 16f);
        var middle = new Vector2(a.X, a.Y);
        Explode(a.S, middle, a.Speed, size);
        // Long ones go off in several places.
        if (a.HalfLength > 15f)
            foreach (int end in Util.Sides) Explode(a.S + end * a.HalfLength * 0.55f, middle, a.Speed, size * 0.7f);

        Aircraft? speaker = a;
        foreach (AirRest rest in type.Rests)
            for (int i = 0; i < rest.Count; i++)
            {
                Vector3 place = rest.Place + rest.Spread * new Vector3(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f));
                var away = new Vector3(place.X * a.Direction, place.Y, -place.Z * a.Direction);
                Vector3 push = away / MathF.Max(4f, away.Length());
                bool hangs = rest.Fall == Fall.Chute;
                pieces.Add(new Piece
                {
                    Mesh = rest.Meshes[rest.ByPaint ? a.Paint % rest.Meshes.Length : rng.Next(rest.Meshes.Length)], Fall = rest.Fall, Size = rest.Size,
                    Color = rest.Tinted ? type.Colors[a.Paint] : Palette.White, S = a.S + away.Z, Place = new(a.X + away.X, a.Y + away.Y),
                    Velocity = push * new Vector3(rng.Range(9f, 22f), rng.Range(5f, 14f), 12f)
                        + new Vector3(rng.Range(-5f, 5f), hangs ? rng.Range(11f, 19f) : rng.Range(4f, 15f), a.Speed * 0.7f),
                    Spin = new(rng.Range(-3f, 3f), rng.Range(-2f, 2f), rng.Range(-3f, 3f)), Hook = rest.Hook, Chute = rest.Chute, Opens = rng.Range(0.5f, 1f),
                    Life = rest.Fall switch { Fall.Tumble => rng.Range(3.5f, 5f), Fall.Deflate => 3.4f, _ => 14f },
                    Phase = rng.Range(0f, MathF.Tau), Speaker = hangs ? speaker : null,
                });
                if (hangs) speaker = null;
            }
        Unpack(a.S, middle, a.Speed * 0.7f, 4);
    }

    /// <summary>A suitcase opens. Nobody ever finds out whose underpants these are.</summary>
    public void Unpack(double s, Vector2 place, float speed, int count = 6)
    {
        for (int i = 0; i < count; i++)
            pieces.Add(new Piece
            {
                Mesh = laundry[rng.Next(laundry.Length)], Color = Palette.White, Fall = Fall.Flutter,
                S = s + rng.Range(-3f, 3f), Place = place + new Vector2(rng.Range(-2f, 2f), rng.Range(-2f, 2f)),
                Velocity = new(rng.Range(-14f, 14f), rng.Range(4f, 18f), speed + rng.Range(-8f, 8f)), Spin = new(rng.Range(-2f, 2f), rng.Range(-2f, 2f), 0f),
                Life = rng.Range(5f, 9f), Size = rng.Range(2.4f, 3.6f), Phase = rng.Range(0f, MathF.Tau),
            });
    }

    void Explode(double s, Vector2 place, float speed, float size)
    {
        clouds.Add(new Cloud { S = s, Place = place, Life = 0.35f, Size = size * 1.1f, Flash = true });
        for (int i = 0; i < 9; i++)
        {
            Vector3 way = Way() * new Vector3(1f, 0.9f, 0.8f);
            clouds.Add(new Cloud
            {
                S = s + way.Z * size * 0.5f, Place = place + new Vector2(way.X, way.Y) * size * 0.4f, Velocity = way * size * 1.7f + new Vector3(0f, 0f, speed * 0.6f),
                Life = rng.Range(0.55f, 1.15f), Size = size * rng.Range(0.8f, 1.35f), Growth = size * 0.8f, Fire = true,
            });
        }
        // The smoke goes up and everybody else comes down, so they can soon be seen.
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = Way();
            byte shade = (byte)rng.Next(176, 228);
            clouds.Add(new Cloud
            {
                S = s + way.Z * size * 0.6f, Place = place + new Vector2(way.X, way.Y + 0.5f) * size * 0.6f, Velocity = way * size * 0.5f + new Vector3(0f, 17f, speed * 0.3f),
                Life = rng.Range(1.5f, 2.8f), Size = size * rng.Range(0.5f, 0.9f), Growth = size * 0.1f, Color = new(shade, shade, (byte)(shade + 8), (byte)255),
            });
        }

        Vector3 Way() => new(rng.Range(-1f, 1f), rng.Range(-1f, 1f), rng.Range(-1f, 1f));
    }

    /// <param name="jetS">Where the player is.</param>
    public void Update(double jetS, float dt)
    {
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            Piece p = pieces[i];
            p.Age += dt;
            switch (p.Fall)
            {
                case Fall.Chute when p.Age > p.Opens:
                    p.Velocity = Util.Damp(p.Velocity, new(2.5f * MathF.Sin(p.Age * 0.9f + p.Phase), -Descent, 3f), 3f, dt);
                    // The parachute pulls them straight.
                    p.Spin *= MathF.Exp(-4f * dt);
                    (p.Turn.X, p.Turn.Z) = (Upright(p.Turn.X, dt), Upright(p.Turn.Z, dt));
                    break;
                case Fall.Rise:
                    p.Velocity = Util.Damp(p.Velocity, new(3f * MathF.Sin(p.Age * 1.3f + p.Phase), 9f, 2f), 1.6f, dt);
                    (p.Turn.X, p.Turn.Z, p.Spin.X, p.Spin.Z) = (0f, 0.2f * MathF.Sin(p.Age * 2f + p.Phase), 0f, 0f);
                    break;
                case Fall.Flutter:
                    // Like a leaf: from one side to the other.
                    p.Velocity = Util.Damp(p.Velocity, new(8f * MathF.Sin(p.Age * 1.9f + p.Phase), -4.5f - 2f * MathF.Cos(p.Age * 3.8f + 2f * p.Phase), 2f), 2.2f, dt);
                    p.Turn.Z = 0.55f * MathF.Sin(p.Age * 1.9f + p.Phase + 1f);
                    p.Turn.X = 0.35f * MathF.Sin(p.Age * 2.7f + p.Phase);
                    (p.Spin.X, p.Spin.Z) = (0f, 0f);
                    break;
                case Fall.Frisbee:
                    p.Velocity = Util.Damp(p.Velocity, new(30f * MathF.Cos(p.Phase), 7f * MathF.Cos(p.Age * 0.8f), 26f), 1.5f, dt);
                    (p.Spin, p.Turn.X, p.Turn.Z) = (new(0f, 9f, 0f), 0f, 0.32f * MathF.Sin(p.Age * 2.6f));
                    break;
                case Fall.Deflate:
                    // Whoever has let go of a balloon that nobody had tied up knows the way it takes.
                    p.Velocity = new(46f * MathF.Sin(p.Age * 6.1f + p.Phase), 26f + 34f * MathF.Sin(p.Age * 8.3f), 30f * MathF.Cos(p.Age * 5.2f + p.Phase));
                    p.Turn.Z = -MathF.Atan2(p.Velocity.X, p.Velocity.Y);
                    p.Spin = new(0f, 5f, 0f);
                    break;
                default:
                    p.Velocity.Y -= 15f * dt;
                    break;
            }
            p.S += p.Velocity.Z * dt;
            p.Place += new Vector2(p.Velocity.X, p.Velocity.Y) * dt;
            p.Turn += p.Spin * dt;
            // The speech bubble hangs where the parachute is.
            if (p.Speaker is Aircraft a) (a.S, a.X, a.Y) = (p.S, p.Place.X, p.Place.Y + p.Hook - a.Type.Height);
            if (p.Age > p.Life || p.Place.Y < 0f || p.S < jetS - KeepBehind) pieces.RemoveAt(i);
            else pieces[i] = p;
        }
        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            Cloud c = clouds[i];
            c.Age += dt;
            c.S += c.Velocity.Z * dt;
            c.Place += new Vector2(c.Velocity.X, c.Velocity.Y) * dt;
            c.Velocity *= MathF.Exp(-1.4f * dt);
            c.Size += c.Growth * dt;
            if (c.Age > c.Life || c.S < jetS - KeepBehind) clouds.RemoveAt(i);
            else clouds[i] = c;
        }
    }

    /// <summary>The shortest way back to standing upright.</summary>
    static float Upright(float angle, float dt) => MathF.IEEERemainder(angle, MathF.Tau) * MathF.Exp(-3.5f * dt);

    /// <param name="eye">Where the picture is made. Nothing may cover it.</param>
    public void Draw(Renderer r, double origin, Vector3 eye)
    {
        foreach (Cloud c in clouds)
        {
            if (c.Flash) continue;
            var place = new Vector3(c.Place, -(float)(c.S - origin));
            float size = c.Size * MathF.Min(1f, (1f - c.Age / c.Life) * 2.2f) * Clear(place, eye, c.Size * 0.6f);
            if (size > 0.05f) r.Draw(c.Fire ? r.Flame : r.Puff, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(c.Place.X) * Matrix4x4.CreateTranslation(place),
                c.Fire ? Particles.Heat(c.Age / c.Life) : c.Color);
        }
        foreach (Piece p in pieces)
        {
            var place = new Vector3(p.Place, -(float)(p.S - origin));
            float size = p.Size * Math.Clamp((p.Life - p.Age) * 3f, 0f, 1f) * Clear(place, eye, 5f + p.Chute);
            if (p.Fall == Fall.Deflate) size *= 1f - 0.8f * Util.SmoothStep(p.Age / p.Life);
            if (size < 0.02f) continue;
            float open = p.Chute > 0f ? Util.SmoothStep((p.Age - p.Opens) / 0.5f) : 0f, swing = 0.2f * open * MathF.Sin(p.Age * 1.7f + p.Phase);
            Matrix4x4 at = Matrix4x4.CreateRotationZ(swing) * Matrix4x4.CreateTranslation(place);
            r.Draw(p.Mesh, Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(p.Turn.Y, p.Turn.X, p.Turn.Z) * at, p.Color);
            if (open <= 0f) continue;
            float wide = p.Chute * size / p.Size;
            r.Draw(chutes[(int)(p.Phase * 100f) % chutes.Length], Matrix4x4.CreateScale(wide * open, wide * (0.5f + 0.5f * open), wide * open)
                * Matrix4x4.CreateTranslation(0f, p.Hook * size / p.Size, 0f) * at);
        }
    }

    /// <summary>Shrinks whatever the player flies through, because it would hide everything else.</summary>
    static float Clear(Vector3 place, Vector3 eye, float radius) => Math.Clamp(Vector3.Distance(place, eye) / radius - 1f, 0f, 1f);

    /// <summary>Belongs between <see cref="Renderer.BeginGlow"/> and EndGlow.</summary>
    public void DrawLights(Renderer r, double origin, bool night)
    {
        foreach (Cloud c in clouds)
            if (c.Flash) r.Halo(new(c.Place, -(float)(c.S - origin)), c.Size, Util.Fade(new(255, 222, 150, 255), 1f - c.Age / c.Life));
        if (!night) return;
        // A lamp under every parachute. Safety first.
        foreach (Piece p in pieces)
            if (p.Chute > 0f && p.Age > p.Opens) r.Halo(new(p.Place.X, p.Place.Y + p.Hook, -(float)(p.S - origin)), 0.6f, new(255, 226, 170, 255));
    }
}
