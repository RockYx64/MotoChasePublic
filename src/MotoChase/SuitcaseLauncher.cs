using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What a press of the trigger has led to.</summary>
enum Shot { None, Homing, Blind, TooEarly }

/// <summary>
/// The weapon of the jet. Whoever is in the aiming circle for about a second is locked on, and then a suitcase with a
/// rocket at its back finds the way there by itself. It never misses: finding somebody at Mach 2 is hard enough.
/// </summary>
sealed class SuitcaseLauncher(AirTraffic traffic, Random rng)
{
    /// <summary>Seconds between two suitcases.</summary>
    public const float ReloadTime = 1.2f;
    /// <summary>
    /// The aiming circle: how far above the middle of the picture it is, which is where the jet flies to, and how big. Both
    /// compared with half the height of the picture.
    /// </summary>
    public const float CircleUp = 0.11f, CircleRadius = 0.52f;

    /// <summary>Seconds until somebody is locked on, at 900 km/h and at top speed, where there is less time.</summary>
    const float SlowLock = 1.3f, FastLock = 1f;
    /// <summary>Aircraft count from here on: the jet needs at most this many seconds to get there, but there are limits in metres.</summary>
    const float ReachSeconds = 7.5f, ShortestReach = 1500f, LongestReach = 3200f;
    /// <summary>Somebody who is already in the frame may leave the circle by this much, and for this many seconds even further.</summary>
    const float Tolerance = 1.45f, Patience = 0.5f, LockedPatience = 1.4f;
    /// <summary>A trigger that was pulled too early still counts for this many seconds.</summary>
    const float Memory = 1.5f;
    /// <summary>Seconds a suitcase just falls before its rocket starts.</summary>
    const float Ignition = 0.13f;
    /// <summary>How close to an aircraft a suitcase has to be that nobody guides, in metres, and how far those fly.</summary>
    const float BlindAim = 7f, BlindRange = 1500f;
    /// <summary>The puffs of the trail: metres between two of them, and the seconds they last.</summary>
    const float TrailStep = 60f, TrailLife = 1.5f;

    /// <summary>One on its way.</summary>
    sealed class Suitcase
    {
        public required double S, TrailS;
        /// <summary>Speed along the way when it was dropped, and what the rocket adds to it in the end.</summary>
        public required float Launch, Boost;
        public required int Side;
        public required Vector2 Place, Speed, TrailPlace;
        public Aircraft? Target;
        /// <summary>For those that nobody expects: metres sideways and up for every metre ahead.</summary>
        public Vector2? Aside;
        public float Age, Flown;
    }

    /// <summary>A piece of the trail, from one end to the other. It stays where it is in the air.</summary>
    record struct Smoke(double S, Vector2 Place, float Length, Vector2 Aside) { public float Age; }

    readonly List<Suitcase> flying = [];
    readonly List<Smoke> trail = [];
    readonly Mesh shell = BuildShell(), trim = BuildTrim(), flame = BuildFlame(), puffs = BuildPuffs();
    float reload, outside, wanted;
    int side = 1;
    bool trigger;

    /// <summary>What is left of whatever was hit.</summary>
    public readonly AirWrecks Wrecks = new(rng);

    /// <summary>The one in the frame.</summary>
    public Aircraft? Target { get; private set; }
    /// <summary>From 0 to 1, where the target is locked on.</summary>
    public float Progress { get; private set; }
    public bool Locked => Target != null && Progress >= 1f;
    /// <summary>0 right after a shot, 1 when the next suitcase is ready.</summary>
    public float Loaded => 1f - reload / ReloadTime;
    /// <summary>The trigger was pulled before the target was locked on. The suitcase leaves as soon as it is.</summary>
    public bool Waiting => wanted > 0f && Target != null;
    /// <summary>Suitcases that have been sent to somebody during this ride.</summary>
    public int Sent { get; private set; }
    /// <summary>Seconds since the trigger was last pulled.</summary>
    public float Idle { get; private set; }
    public int InFlight => flying.Count;

    /// <summary>Raised for everybody who gets a suitcase. They are no longer part of the traffic by then.</summary>
    public Action<Aircraft>? Hit;
    /// <summary>A quarter, half and three quarters of the time are over: 1, 2 or 3.</summary>
    public Action<int>? Tick;
    public Action? LockedOn, Reloaded;

    /// <summary>How much of the suitcase under a wing is there. The next one grows in.</summary>
    public float Rack(int which) => which == side ? Util.SmoothStep((Loaded - 0.45f) / 0.5f) : 1f;

    public void Reset()
    {
        Silence();
        trail.Clear();
        Wrecks.Clear();
        (Sent, Idle, trigger) = (0, 0f, false);
    }

    /// <summary>After a crash nobody aims any more, but what has been hit still comes down.</summary>
    public void Silence()
    {
        foreach (Suitcase c in flying)
            if (c.Target != null) c.Target.Expecting = false;
        flying.Clear();
        reload = wanted = 0f;
        Forget();
    }

    void Forget()
    {
        Target = null;
        Progress = outside = 0f;
    }

    static float LockTime(Bike jet) => Util.Lerp(SlowLock, FastLock, Math.Clamp((jet.Speed - Flight.StartSpeed) / (jet.Type.TopSpeed - Flight.StartSpeed), 0f, 1f));

    /// <summary>
    /// Finds out who is in the circle, and for how long. Takes whoever is closest to its middle and to the jet, and does not
    /// let go of them because of a wobble.
    /// </summary>
    /// <param name="view">The picture the player sees, at its real place.</param>
    public void Aim(Camera3D view, RoadPath path, Bike jet, float dt)
    {
        Vector3 forward = Vector3.Normalize(view.Target - view.Position), right = Vector3.Normalize(Vector3.Cross(forward, view.Up)),
            up = Vector3.Cross(right, forward);
        float zoom = 1f / MathF.Tan(view.FovY * MathF.PI / 360f), lockTime = LockTime(jet), best = float.MaxValue;
        Aircraft? choice = null;
        bool inside = false, possible = false;
        foreach (Aircraft a in traffic.Aircraft)
        {
            float ahead = (float)(a.S - jet.S) - a.HalfLength, closing = MathF.Max(40f, jet.Speed - a.Speed), seconds = ahead / closing;
            bool mine = a == Target;
            if (a.Wrecked || a.Expecting || ahead < 0f || ahead > Math.Clamp(closing * ReachSeconds, ShortestReach, LongestReach)) continue;
            // Nobody can be locked on who is gone before that.
            if (!mine && seconds < lockTime + 0.15f) continue;
            possible |= mine;
            Vector3 way = path.Place(new(a.X, a.Y, -(float)(a.S - jet.S))) - view.Position;
            float deep = Vector3.Dot(way, forward);
            if (deep < 10f) continue;
            // Compared with half the height of the picture. It is enough if a part of them is in the circle.
            var place = new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, up)) * (zoom / deep) - new Vector2(0f, CircleUp);
            float off = MathF.Max(0f, place.Length() - 0.6f * a.Kind.Reach * zoom / deep) / CircleRadius;
            if (off > (mine ? Tolerance : 1f)) continue;
            inside |= mine;
            // The big ones are what the player looks at. To change to somebody else, that one has to be clearly better.
            float effort = off + 0.7f * ahead / (jet.Speed * ReachSeconds) - (mine ? Locked ? 0.55f : 0.3f : 0f);
            if (effort >= best) continue;
            (choice, best) = (a, effort);
        }

        if (choice != Target)
        {
            // Lost out of sight for a moment only: wait for it.
            if (possible && !inside && (outside += dt) < (Locked ? LockedPatience : Patience)) return;
            Forget();
            Target = choice;
        }
        if (Target == null) return;
        outside = 0f;
        if (Locked) return;
        float before = Progress;
        Progress = MathF.Min(1f, Progress + dt / lockTime);
        if (Locked) LockedOn?.Invoke();
        else if ((int)(before * 4f) != (int)(Progress * 4f)) Tick?.Invoke((int)(Progress * 4f));
    }

    /// <summary>
    /// The trigger can be held or pulled. If somebody is in the frame, the suitcase waits until it knows the way, so no
    /// shot is wasted. If nobody is there, it flies where the circle is.
    /// </summary>
    /// <param name="racks">Where the suitcases hang: left and right.</param>
    /// <param name="aside">Where the circle points: how many metres sideways and up for every metre ahead.</param>
    public Shot Fire(bool held, Bike jet, Vector3 leftRack, Vector3 rightRack, Vector2 aside, float dt)
    {
        bool pulled = held && !trigger;
        trigger = held;
        wanted = pulled ? Memory : MathF.Max(0f, wanted - dt);
        Idle = held ? 0f : Idle + dt;
        bool ready = reload <= 0f, blind = pulled && Target == null;
        if (!ready || !(blind || Locked && (held || wanted > 0f))) return pulled ? Shot.TooEarly : Shot.None;

        wanted = 0f;
        reload = ReloadTime;
        side = -side;
        Vector3 rack = side < 0 ? leftRack : rightRack;
        double s = jet.S - rack.Z;
        var place = new Vector2(rack.X, rack.Y);
        var suitcase = new Suitcase
        {
            S = s, TrailS = s, Place = place, TrailPlace = place, Side = side, Launch = jet.Speed, Boost = 620f + 0.3f * jet.Speed,
            Speed = new(jet.SideSpeed, jet.ClimbSpeed - 4f), Target = Target,
        };
        flying.Add(suitcase);
        if (Target is not Aircraft target)
        {
            suitcase.Aside = aside;
            return Shot.Blind;
        }
        target.Expecting = true;
        Sent++;
        Forget();
        return Shot.Homing;
    }

    /// <param name="jetS">Where the jet is. Whatever is far behind it is forgotten.</param>
    public void Update(double jetS, float dt)
    {
        if (reload > 0f && (reload = MathF.Max(0f, reload - dt)) == 0f) Reloaded?.Invoke();
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            Suitcase c = flying[i];
            c.Age += dt;
            double before = c.S;
            float boost = c.Boost * Util.SmoothStep((c.Age - Ignition) / 0.3f), way = (c.Launch + boost) * dt;
            c.S += way;
            c.Flown += way;
            // Somebody else's suitcase was faster.
            if (c.Target != null && !traffic.Aircraft.Contains(c.Target)) c.Target = null;
            Aircraft? hit;
            if (c.Target is Aircraft target)
            {
                hit = c.S >= target.S - target.HalfLength * 0.5 ? target : null;
                // Straight to where the other one will be. The turn starts gently, together with the rocket.
                float left = MathF.Max(0.02f, (float)(target.S - c.S) / (c.Launch + c.Boost - target.Speed));
                Vector2 wish = (new Vector2(target.X, target.Y) - c.Place) / left;
                c.Speed += (wish - c.Speed) * (1f - MathF.Exp(-dt * (9f * Util.SmoothStep(c.Age / 0.4f) + 1f / left)));
                if (c.Age < Ignition) c.Speed.Y -= 26f * dt;
            }
            else
            {
                c.Aside ??= c.Speed / (c.Launch + c.Boost);
                c.Speed = c.Aside.Value * (c.Launch + boost);
                hit = traffic.Shoot(before, c.S, c.Place, BlindAim);
            }
            c.Place += c.Speed * dt;
            if (c.Age > Ignition) LeaveTrail(c);
            if (hit == null && c.Flown < (c.Target == null ? BlindRange + c.Launch * 1.5f : float.MaxValue) && c.Place.Y > 1f) continue;

            flying.RemoveAt(i);
            if (hit == null) Wrecks.Unpack(c.S, c.Place, c.Launch * 0.3f);
            else
            {
                traffic.Aircraft.Remove(hit);
                Wrecks.Add(hit);
                Hit?.Invoke(hit);
            }
        }

        for (int i = trail.Count - 1; i >= 0; i--)
        {
            Smoke t = trail[i];
            t.Age += dt;
            trail[i] = t;
            if (t.Age > TrailLife) trail.RemoveAt(i);
        }
        Wrecks.Update(jetS, dt);
    }

    void LeaveTrail(Suitcase c)
    {
        float length = (float)(c.S - c.TrailS);
        if (length < TrailStep) return;
        trail.Add(new(c.TrailS, c.TrailPlace, length, c.Place - c.TrailPlace));
        (c.TrailS, c.TrailPlace) = (c.S, c.Place);
    }

    /// <param name="eye">Where the picture is made. Nothing may cover it.</param>
    /// <param name="paint">The colours of the jet, and so of its suitcases.</param>
    public void Draw(Renderer r, double origin, Vector3 eye, VehiclePaint paint)
    {
        foreach (Suitcase c in flying)
        {
            Matrix4x4 m = Place(c, origin);
            r.Draw(shell, m, paint[c.Side < 0 ? PaintPart.LeftCase : PaintPart.RightCase]);
            r.Draw(trim, m);
        }
        foreach (Smoke t in trail)
        {
            // Whoever flies through a trail does not want to see it from the inside.
            float z = -(float)(t.S - origin), clear = Util.SmoothStep((eye.Z - z - 30f) / 60f), old = t.Age / TrailLife;
            float wide = clear * (0.7f + 2.6f * old) * Math.Clamp((1f - old) * 2.2f, 0f, 1f);
            if (wide < 0.05f) continue;
            r.Draw(puffs, new Matrix4x4(wide, 0f, 0f, 0f, 0f, wide, 0f, 0f, t.Aside.X, t.Aside.Y, -t.Length, 0f, t.Place.X, t.Place.Y, z, 1f));
        }
        Wrecks.Draw(r, origin, eye);
    }

    /// <summary>Belongs between <see cref="Renderer.BeginGlow"/> and EndGlow.</summary>
    public void DrawLights(Renderer r, double origin, bool night)
    {
        foreach (Suitcase c in flying)
        {
            float burn = Util.SmoothStep((c.Age - Ignition) / 0.1f) * (0.85f + 0.15f * MathF.Sin(c.Age * 90f));
            if (burn <= 0f) continue;
            Matrix4x4 m = Place(c, origin);
            r.Draw(flame, Matrix4x4.CreateScale(1f, 1f, burn) * Matrix4x4.CreateTranslation(0f, 0f, 0.6f) * m);
            r.Halo(Vector3.Transform(new(0f, 0f, 0.9f), m), 1.1f * burn, new(255, 190, 100, 255));
        }
        Wrecks.DrawLights(r, origin, night);
    }

    /// <summary>It rolls like a drill, and it grows on the way so that it can be seen for longer.</summary>
    static Matrix4x4 Place(Suitcase c, double origin)
    {
        float flight = MathF.Max(0f, c.Age - Ignition);
        return Matrix4x4.CreateScale(1f + 3.2f * Util.SmoothStep(flight / 0.5f)) * Matrix4x4.CreateRotationX(-0.25f * MathF.Exp(-flight * 6f) * Util.SmoothStep(c.Age * 12f))
            * Matrix4x4.CreateRotationZ(flight * 7f * c.Side) * Matrix4x4.CreateTranslation(c.Place.X, c.Place.Y, -(float)(c.S - origin));
    }

    /// <summary>The same luggage that hangs under the wings. White, because every wing has its own colour.</summary>
    static Mesh BuildShell()
    {
        var b = new MeshBuilder();
        b.Box(Vector3.Zero, new(0.4f, 0.62f, 1.05f), Palette.White);
        foreach (float z in (float[])[-0.33f, 0.33f]) b.Box(new(0f, 0f, z), new(0.425f, 0.645f, 0.09f), new(178, 178, 178, 255));
        return b.Build();
    }

    static Mesh BuildTrim()
    {
        var b = new MeshBuilder();
        foreach (int x in Util.Sides)
        {
            b.Box(new(x * 0.205f, 0.1f, 0.02f), new(0.02f, 0.2f, 0.26f), Palette.White);
            b.Box(new(x * 0.21f, 0.1f, 0.02f), new(0.02f, 0.11f, 0.17f), Palette.Orange);
            b.Box(new(x * 0.205f, -0.14f, 0.09f), new(0.02f, 0.14f, 0.2f), Palette.Yellow);
        }
        // The handle leads the way, and where the wheels are is now a rocket.
        b.Box(new(0f, 0f, -0.6f), new(0.06f, 0.3f, 0.05f), Palette.DarkMetal);
        b.Cylinder(new(0f, 0f, 0.5f), new(0f, 0f, 0.72f), 0.12f, 0.19f, 9, Palette.DarkMetal);
        return b.Build();
    }

    static Mesh BuildFlame()
    {
        var b = new MeshBuilder { Glow = true };
        const int segments = 8;
        foreach (var (radius, length, near) in new[] { (0.13f, 1.6f, new Color(255, 250, 220, 255)), (0.24f, 2.9f, new Color(255, 160, 60, 170)) })
            for (int i = 0; i < segments; i++)
                b.Quad(At(i, radius), At(i + 1, radius), new(0f, 0f, length), new(0f, 0f, length), near, Util.Fade(near, 0f));
        return b.Build();

        static Vector3 At(int i, float radius)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
            return new(cos * radius, sin * radius, 0f);
        }
    }

    /// <summary>A row of puffs, from z = 0 to 1. One mesh for all of them, because there are a lot in the air.</summary>
    static Mesh BuildPuffs()
    {
        var b = new MeshBuilder { SoftGlow = 0.6f };
        const int count = 9;
        for (int i = 0; i < count; i++)
        {
            float size = Util.Lerp(0.62f, 1.05f, Util.Hash01(i, 3));
            b.Ellipsoid(new(Util.Lerp(-0.3f, 0.3f, Util.Hash01(i, 1)), Util.Lerp(-0.3f, 0.3f, Util.Hash01(i, 2)), (i + 0.5f) / count),
                new(size, size, 0.075f), 5, 7, Util.Mix(new(222, 224, 230, 255), Palette.White, Util.Hash01(i, 4)));
        }
        return b.Build();
    }
}
