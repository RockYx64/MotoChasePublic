using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Sparks, smoke puffs and confetti-like crash bits, drawn as small glowing cubes.</summary>
sealed class Particles(Random rng)
{
    struct Particle
    {
        public double S;
        public float X, Y, Age, Life, Size, Gravity, Growth;
        public Vector3 Velocity;
        public Color Color;
        public bool Smoke, Fire;
    }

    readonly List<Particle> items = [];

    public void Clear() => items.Clear();

    public void Sparks(double s, float x, float y, float speed, int count)
    {
        for (int i = 0; i < count; i++)
            items.Add(new Particle
            {
                S = s, X = x, Y = y, Life = rng.Range(0.2f, 0.55f), Size = rng.Range(0.025f, 0.06f), Gravity = 9f,
                Velocity = new(rng.Range(-3f, 3f), rng.Range(0.5f, 4f), speed * rng.Range(0.55f, 0.95f)),
                Color = rng.Next(2) == 0 ? Palette.Yellow : Palette.Orange,
            });
    }

    public void Burst(double s, float x, float speed)
    {
        Color[] confetti = [Palette.Yellow, Palette.Orange, Palette.Red, Palette.White, Palette.BikePaint];
        for (int i = 0; i < 46; i++)
            items.Add(new Particle
            {
                S = s, X = x, Y = 0.8f, Life = rng.Range(0.6f, 1.6f), Size = rng.Range(0.06f, 0.2f), Gravity = 11f,
                Velocity = new(rng.Range(-6f, 6f), rng.Range(2f, 9f), speed + rng.Range(-7f, 9f)),
                Color = confetti[rng.Next(confetti.Length)],
            });
        for (int i = 0; i < 18; i++) Smoke(s, x, speed * 0.6f, 0.42f);
    }

    public void Smoke(double s, float x, float speed, float size)
    {
        byte shade = (byte)rng.Next(205, 250);
        items.Add(new Particle
        {
            S = s, X = x + rng.Range(-0.5f, 0.5f), Y = rng.Range(0.2f, 0.8f), Life = rng.Range(0.6f, 1.2f), Size = size * rng.Range(0.5f, 1f),
            Smoke = true, Gravity = -1.2f, Growth = 0.35f, Velocity = new(rng.Range(-2.2f, 2.2f), rng.Range(0.3f, 2f), speed + rng.Range(-2f, 2f)),
            Color = new(shade, shade, shade, (byte)255),
        });
    }

    /// <summary>What a tyre throws up on gravel.</summary>
    public void Dust(double s, float x, float speed)
    {
        items.Add(new Particle
        {
            S = s, X = x + rng.Range(-0.15f, 0.15f), Y = 0.1f, Life = rng.Range(0.4f, 0.9f), Size = rng.Range(0.1f, 0.2f),
            Smoke = true, Gravity = -0.6f, Growth = 0.9f, Velocity = new(rng.Range(-0.8f, 0.8f), rng.Range(0.3f, 1.4f), speed * 0.35f),
            Color = Util.Mix(new(176, 162, 134, 255), new(206, 194, 168, 255), rng.NextSingle()),
        });
    }

    /// <summary>A ball of fire with dark smoke above it.</summary>
    /// <param name="speed">How fast whatever explodes was driving.</param>
    /// <param name="size">About half as wide as the ball of fire.</param>
    public void Explosion(double s, float x, float y, float speed, float size)
    {
        for (int i = 0; i < 22; i++)
        {
            var way = new Vector3(rng.Range(-1f, 1f), rng.Range(-0.3f, 1.1f), rng.Range(-1f, 1f));
            Vector3 v = way * size * 3.4f;
            items.Add(new Particle
            {
                S = s + way.Z * size * 0.5f, X = x + way.X * size * 0.45f, Y = y + way.Y * size * 0.3f, Life = rng.Range(0.35f, 0.85f),
                Size = size * rng.Range(0.5f, 1.1f), Growth = size * 1.5f, Gravity = -3f, Fire = true, Velocity = v with { Z = speed * 0.8f + v.Z },
            });
        }
        for (int i = 0; i < 12; i++)
        {
            byte shade = (byte)rng.Next(62, 118);
            items.Add(new Particle
            {
                S = s + rng.Range(-0.5f, 0.5f) * size, X = x + rng.Range(-0.5f, 0.5f) * size, Y = y + rng.Range(0f, 0.6f) * size, Life = rng.Range(1.1f, 2.4f),
                Size = size * rng.Range(0.4f, 0.8f), Growth = size * 0.55f, Gravity = -2.4f, Smoke = true,
                Velocity = new(rng.Range(-1.6f, 1.6f), rng.Range(1.5f, 4.5f), speed * 0.45f + rng.Range(-2f, 2f)), Color = new(shade, shade, (byte)(shade + 6), (byte)255),
            });
        }
        for (int i = 0; i < 34; i++)
            items.Add(new Particle
            {
                S = s, X = x, Y = y, Life = rng.Range(0.5f, 1.3f), Size = rng.Range(0.05f, 0.17f), Gravity = 12f,
                Velocity = new(rng.Range(-9f, 9f), rng.Range(3f, 13f), speed + rng.Range(-10f, 10f)), Color = rng.Next(2) == 0 ? Palette.Yellow : Palette.Orange,
            });
    }

    /// <summary>Thick smoke, for whatever falls from the sky and burns.</summary>
    public void Plume(double s, float x, float y, float speed)
    {
        byte shade = (byte)rng.Next(58, 120);
        items.Add(new Particle
        {
            S = s, X = x + rng.Range(-0.8f, 0.8f), Y = y + rng.Range(-0.4f, 1.2f), Life = rng.Range(1.6f, 3f), Size = rng.Range(1.4f, 2.6f), Growth = 1.7f, Gravity = -1.6f,
            Smoke = true, Velocity = new(rng.Range(-1.2f, 1.2f), rng.Range(1f, 3.5f), speed), Color = new(shade, shade, (byte)(shade + 8), (byte)255),
        });
        if (rng.Next(2) == 0)
            items.Add(new Particle
            {
                S = s, X = x + rng.Range(-0.8f, 0.8f), Y = y + rng.Range(0f, 1f), Life = rng.Range(0.3f, 0.6f), Size = rng.Range(1f, 2f), Growth = 1f, Gravity = -4f,
                Fire = true, Velocity = new(rng.Range(-1f, 1f), rng.Range(1f, 4f), speed),
            });
    }

    /// <summary>What comes out of a gun together with the shell.</summary>
    public void MuzzleFlash(double s, float x, float y, float speed)
    {
        for (int i = 0; i < 9; i++)
            items.Add(new Particle
            {
                S = s + rng.Range(0f, 0.5f), X = x + rng.Range(-0.12f, 0.12f), Y = y + rng.Range(-0.12f, 0.12f), Life = rng.Range(0.05f, 0.14f),
                Size = rng.Range(0.2f, 0.45f), Growth = 3f, Fire = true, Velocity = new(rng.Range(-3f, 3f), rng.Range(-2f, 3f), speed + rng.Range(4f, 22f)),
            });
        for (int i = 0; i < 6; i++)
            items.Add(new Particle
            {
                S = s, X = x + rng.Range(-0.2f, 0.2f), Y = y, Life = rng.Range(0.3f, 0.6f), Size = rng.Range(0.12f, 0.24f), Growth = 0.9f, Smoke = true, Gravity = -1f,
                Velocity = new(MathF.CopySign(rng.Range(2f, 5f), rng.Range(-1f, 1f)), rng.Range(0f, 1.5f), speed + rng.Range(-2f, 6f)), Color = new(214, 214, 218, 255),
            });
    }

    /// <summary>The trail behind a shell.</summary>
    public void Trail(double s, float x, float y) => items.Add(new Particle
    {
        S = s, X = x, Y = y, Life = 0.45f, Size = 0.16f, Growth = 0.3f, Smoke = true, Gravity = -0.4f, Color = new(232, 232, 236, 255),
    });

    /// <summary>From white hot over yellow and red to smoke.</summary>
    /// <param name="age">From 0 to 1.</param>
    public static Color Heat(float age) => age < 0.15f ? Util.Mix(new(255, 250, 214, 255), Palette.Yellow, age / 0.15f)
        : age < 0.45f ? Util.Mix(Palette.Yellow, Palette.Orange, (age - 0.15f) / 0.3f)
        : age < 0.75f ? Util.Mix(Palette.Orange, new(206, 56, 34, 255), (age - 0.45f) / 0.3f) : Util.Mix(new(206, 56, 34, 255), new(72, 58, 60, 255), (age - 0.75f) / 0.25f);

    public void Update(float dt)
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            Particle p = items[i];
            p.Age += dt;
            if (p.Age >= p.Life)
            {
                items[i] = items[^1];
                items.RemoveAt(items.Count - 1);
                continue;
            }
            p.Velocity.Y -= p.Gravity * dt;
            p.X += p.Velocity.X * dt;
            p.Y += p.Velocity.Y * dt;
            p.S += p.Velocity.Z * dt;
            if (p.Y < 0.05f)
            {
                p.Y = 0.05f;
                p.Velocity.Y *= -0.4f;
            }
            p.Size += p.Growth * dt;
            items[i] = p;
        }
    }

    public void Draw(Renderer r, double origin)
    {
        foreach (Particle p in items)
        {
            float size = p.Size * MathF.Min(1f, (1f - p.Age / p.Life) * 2.5f);
            Matrix4x4 m = Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromYawPitchRoll(p.Age * 5f + p.X, p.Age * 7f, 0.6f);
            r.Draw(p.Fire ? r.Flame : p.Smoke ? r.Puff : r.GlowCube, m * Matrix4x4.CreateTranslation(p.X, p.Y, -(float)(p.S - origin)),
                p.Fire ? Heat(p.Age / p.Life) : p.Color);
        }
    }
}
