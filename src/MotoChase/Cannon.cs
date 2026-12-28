using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The gun of the tank: loading, shells on their way, and what is left of whatever they hit.</summary>
sealed class Cannon(Traffic traffic, Particles particles, Random rng)
{
    /// <summary>Seconds between two shots.</summary>
    public const float ReloadTime = 1.6f;

    /// <summary>The shell flies this much faster than the tank and is gone in the haze if it has not hit anything.</summary>
    const float ShellSpeed = 190f, Range = 400f;
    /// <summary>A shell also hits what it only just misses. Aiming with 40 tons is hard enough.</summary>
    const float Aim = 0.35f;

    sealed class Shell
    {
        public required double S;
        public required float X, Y, Speed;
        public float Flown, Trail;
    }

    /// <summary>A short flash of light, at the muzzle or in the middle of an explosion.</summary>
    record struct Flash(double S, float X, float Y, float Size, float Life, float Speed) { public float Age; }

    readonly List<Shell> shells = [];
    readonly List<Flash> flashes = [];
    readonly Debris debris = new(rng);
    readonly Mesh shell = BuildShell();
    float reload;

    /// <summary>0 right after a shot, 1 when the next shell is in.</summary>
    public float Loaded => 1f - reload / ReloadTime;
    /// <summary>1 right after a shot, then the barrel slides back to 0.</summary>
    public float Recoil { get; private set; }
    public int ShellsInFlight => shells.Count;

    /// <summary>Raised for everything that is blown up. It is no longer part of the traffic by then.</summary>
    public Action<Vehicle>? Hit;
    public Action? Reloaded;

    public void Reset()
    {
        shells.Clear();
        flashes.Clear();
        debris.Clear();
        reload = Recoil = 0f;
    }

    /// <summary>After a crash nobody aims or loads any more, but what is in the air still comes down.</summary>
    public void Silence()
    {
        shells.Clear();
        reload = 0f;
    }

    /// <returns>False while the next shell is still being loaded.</returns>
    public bool Fire(Bike bike, Vector3 muzzle)
    {
        if (reload > 0f) return false;
        reload = ReloadTime;
        Recoil = 1f;
        double s = bike.S - muzzle.Z;
        shells.Add(new Shell { S = s, X = muzzle.X, Y = muzzle.Y, Speed = bike.Speed + ShellSpeed });
        particles.MuzzleFlash(s, muzzle.X, muzzle.Y, bike.Speed);
        flashes.Add(new Flash(s, muzzle.X, muzzle.Y, 2.2f, 0.12f, bike.Speed));
        bike.Recoil();
        return true;
    }

    public void Update(float dt)
    {
        if (reload > 0f)
        {
            reload = MathF.Max(0f, reload - dt);
            if (reload == 0f) Reloaded?.Invoke();
        }
        Recoil = MathF.Max(0f, Recoil - dt * 3f);

        for (int i = shells.Count - 1; i >= 0; i--)
        {
            Shell shell = shells[i];
            double before = shell.S;
            float way = shell.Speed * dt;
            shell.S += way;
            shell.Flown += way;
            shell.Trail += way;
            // Starts a little further back, so nothing is safe right in front of the muzzle or between two steps.
            if (traffic.Shoot(before - 1.5, shell.S, shell.X, Aim) is Vehicle v)
            {
                shells.RemoveAt(i);
                Explode(v);
                Hit?.Invoke(v);
            }
            else if (shell.Flown > Range) shells.RemoveAt(i);
            else if (shell.Trail > 5f)
            {
                shell.Trail = 0f;
                particles.Trail(shell.S, shell.X, shell.Y);
            }
        }

        for (int i = flashes.Count - 1; i >= 0; i--)
        {
            Flash f = flashes[i];
            f.Age += dt;
            f.S += f.Speed * dt;
            flashes[i] = f;
            if (f.Age > f.Life) flashes.RemoveAt(i);
        }
        debris.Update(dt);
    }

    void Explode(Vehicle v)
    {
        float size = v.Type.Heavy ? 3.6f : v.Type.Length < 3f ? 1.9f : 2.5f, middle = v.Type.Height * 0.5f;
        // Long vehicles go off in several places.
        int parts = Math.Max(1, (int)MathF.Round(v.Type.Length / 5f));
        for (int i = 0; i < parts; i++)
            particles.Explosion(v.S + v.Type.Length * ((i + 0.5f) / parts - 0.5f), v.X, middle, v.Speed, size);
        flashes.Add(new Flash(v.S, v.X, middle, size * 3f, 0.3f, v.Speed));
        debris.Scatter(v);
    }

    public void Draw(Renderer r, double origin, Vector3 eye)
    {
        foreach (Shell s in shells) r.Draw(shell, Matrix4x4.CreateTranslation(s.X, s.Y, -(float)(s.S - origin)));
        debris.Draw(r, origin, eye);
    }

    /// <summary>Belongs between <see cref="Renderer.BeginGlow"/> and EndGlow.</summary>
    public void DrawLights(Renderer r, double origin)
    {
        foreach (Flash f in flashes)
            r.Halo(new(f.X, f.Y, -(float)(f.S - origin)), f.Size, Util.Fade(new(255, 214, 130, 255), 1f - f.Age / f.Life));
        foreach (Shell s in shells) r.Halo(new(s.X, s.Y, -(float)(s.S - origin) + 0.4f), 0.8f, new(255, 190, 90, 200));
    }

    /// <summary>Bigger than it should be, so it can be seen on its way.</summary>
    static Mesh BuildShell()
    {
        var b = new MeshBuilder { Glow = true };
        b.Cylinder(new(0, 0, 0.45f), new(0, 0, -0.35f), 0.11f, 0.12f, 10, Palette.Yellow);
        b.Cylinder(new(0, 0, -0.35f), new(0, 0, -0.8f), 0.12f, 0.02f, 10, Palette.Orange);
        b.Cylinder(new(0, 0, 0.47f), new(0, 0, 0.45f), 0.09f, 0.1f, 10, Palette.White);
        return b.Build();
    }
}
