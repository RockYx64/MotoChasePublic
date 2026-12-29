using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Everything about a ride that is different in the jet: the way through the air, its traffic and how it looks.</summary>
sealed partial class Game
{
    /// <summary>How much further one can see from up there, and in the mirrors.</summary>
    const float SightFromAbove = 9.5f, MirrorSightFromAbove = 4.5f;
    /// <summary>The road below is only drawn up to where one can still recognise a car.</summary>
    const float RoadSightFromAbove = 2.6f;
    /// <summary>For the traffic below, nobody is there. It goes on as on any other day.</summary>
    static Obstacle Nobody(double s, float speed) => new(s, 1e6f, speed);

    /// <summary>What the drivers below think of the bang.</summary>
    static readonly string[] BangShouts =
        ["WHAT WAS THAT?!", "MY WINDOWS!", "WAS THAT ME?!", "MY EARS!", "THE BABY WAS ASLEEP!", "NOT AGAIN!"];

    static readonly string[] AirQuips =
        ["Your luggage will arrive separately.", "The sky was big enough for both of you.", "Please return your seat to the ground.",
            "You are now free to move about the sky."];

    readonly Flight flight = new();
    AirTraffic? airTraffic;
    readonly List<AirMark> marks = [];
    readonly Mesh vapour = BuildVapour(), trails = BuildTrails();
    float roughPause, sinceMach2;
    bool fasterThanMach2;

    /// <summary>True while the jet is in the air, also after it has met somebody there.</summary>
    bool Flying => Mode != Mode.Title && bike.Type.Flies;
    public Flight Flight => flight;
    /// <summary>Built when somebody flies for the first time.</summary>
    public AirTraffic AirTraffic => airTraffic ??= new AirTraffic(AirModels.BuildAll(), rng) { Sight = SightFromAbove };

    /// <summary>The ride starts high above the road, and at 900 km/h.</summary>
    void TakeOff()
    {
        flight.TakeOff(bike);
        sight = SightFromAbove;
        traffic.Sight = RoadSightFromAbove;
        // Down there is always somebody, whatever the player has chosen for the sky.
        traffic.Reset(Track, Nobody(bike.S, bike.Speed));
        AirTraffic.Reset(bike, Track, Density);
        Luggage.Reset();
        noLock = 0f;
        roughPause = 1f;
        fasterThanMach2 = false;
    }

    void UpdateFlight(in Controls controls, float dt)
    {
        Vector2 mouse = controls.Look * (0.0024f * settings.MouseSensitivity);
        if (!Outside) UpdateLook(mouse, dt);
        float difficulty = 1f - MathF.Exp(-(float)score.Distance * bike.Type.Worth / 5000f);
        double before = bike.S;
        bike.Manual = false;

        int steps = Math.Max(1, (int)MathF.Ceiling(dt * 120f - 0.01f));
        float step = dt / steps;
        for (int i = 0; i < steps && Mode == Mode.Riding; i++)
        {
            double s = bike.S;
            flight.Update(bike, Track, controls.Steer, controls.Climb, controls.Throttle, controls.Brake, step);
            score.Ride(bike.S - s, bike.Speed, step, share: bike.Type.Worth);
            AirTraffic.Update(bike, Track, difficulty, step);
            if (flight.Bang) BreakSoundBarrier();
            HandleAirContacts(step);
        }
        traffic.Update(Nobody(bike.S, bike.Speed), 0.4f, dt);
        if (Outside) chase.Update(bike, traffic, mouse, dt);
        if (Mode == Mode.Riding)
        {
            HandleOvertakes();
            Announce(dt);
            UseWeapon(controls, dt);
        }
        Luggage.Update(bike.S, dt);
        details.Update(bike, score, dt);
        (details.Loaded, details.Hits) = (Luggage.Loaded, score.Hits);
        Scan();
        world.Update(Track, bike.S, (float)(bike.S - before), dt);
        particles.Update(dt);
    }

    /// <summary>Shows everybody who is ahead on the radar.</summary>
    void Scan()
    {
        details.Radar.Clear();
        foreach (Aircraft a in AirTraffic.Aircraft)
        {
            float ahead = (float)(a.S - bike.S);
            if (ahead is > 0f and < RideDetails.RadarReach && !a.Wrecked) details.Radar.Add(new(new(a.X - bike.X, a.Y - bike.Y, ahead), a == Luggage.Target));
        }
    }

    void BreakSoundBarrier()
    {
        hud.AddSign("SOUND BARRIER", "BROKEN", SignStyle.Strong);
        audio?.SonicBoom();
        bike.Wobble = MathF.Max(bike.Wobble, 0.7f);
        // The first one ahead who can still be seen well.
        Vehicle? witness = null;
        foreach (Vehicle v in traffic.Vehicles)
            if (v.S > bike.S + 380 && v.S < bike.S + 900 && (witness == null || v.S < witness.S)) witness = v;
        if (witness != null) Say(witness, BangShouts[rng.Next(BangShouts.Length)]);
    }

    /// <summary>Signs for Mach 2 and for those who leave the part of the sky that is any fun.</summary>
    void Announce(float dt)
    {
        float mach = Flight.Mach(bike.Speed);
        sinceMach2 += dt;
        if (mach >= 2f && !fasterThanMach2 && sinceMach2 > 20f)
        {
            hud.AddSign("MACH 2", "", SignStyle.Strong);
            sinceMach2 = 0f;
        }
        fasterThanMach2 = mach >= 2f || (fasterThanMach2 && mach > 1.9f);

        roughPause -= dt;
        if (flight.Roughness < 0.45f || roughPause > 0f) return;
        roughPause = 5f;
        string way = bike.Y < Flight.Bottom + 20f ? "PULL UP" : bike.Y > Flight.Top - 20f ? "GO DOWN" : bike.X < 0f ? "TURN RIGHT" : "TURN LEFT";
        hud.AddSign("ROUGH AIR", way, SignStyle.Warning);
    }

    void HandleAirContacts(float dt)
    {
        scrapePause -= dt;
        Contact contact = AirTraffic.Collide(bike, out Aircraft? other, out Vector2 away);
        if (contact == Contact.Crash) Crash(other!);
        if (contact != Contact.Scrape || scrapePause > 0f) return;
        scrapePause = 0.4f;
        Flight.Scrape(bike, away);
        LoseCombo("SCRAPE");
        other!.AngryTime = 2.6f;
        particles.Sparks(bike.S + 0.4, bike.X - away.X * 2f, bike.Y - away.Y, bike.Speed, 34);
        audio?.Scrape(-away.X * 0.6f);
        Say(other, other.Type.Shouts[rng.Next(other.Type.Shouts.Length)]);
    }

    /// <summary>The pilot is under a parachute, the jet is not.</summary>
    void UpdateBailOut(float slow, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            crash!.Update(slow / steps);
            AirTraffic.Update(bike, Track, 0f, slow / steps);
        }
        Luggage.Update(crash!.RiderS, slow);
        bool landed = crash.RiderPosition.Y < 3f;
        traffic.Update(landed ? new Obstacle(crash.RiderS, crash.RiderPosition.X, crash.RiderSpeed) : Nobody(crash.RiderS, crash.RiderSpeed), 0.4f, slow);
        double s = bike.S - crash.WreckPosition.Z;
        if (crash.WreckHits)
        {
            particles.Explosion(s, crash.WreckPosition.X, 2f, 20f, 9f);
            audio?.Explosion(0f, 0.7f);
        }
        else if (rng.NextSingle() < slow * 70f) particles.Plume(s, crash.WreckPosition.X, crash.WreckPosition.Y,
            crash.WreckSliding || crash.WreckPosition.Y < 4f ? 0f : 12f);
    }

    /// <summary>The pilot sits in the jet and rolls with it, so it is the world that tilts.</summary>
    Camera3D PilotCamera()
    {
        float ratio = MathF.Min(bike.Speed / bike.Type.FastSpeed, 2f), usual = MathF.Min(ratio, 1f), beyond = ratio - usual;
        float shake = 0.001f + 0.003f * usual * usual + 0.003f * beyond + 0.016f * bike.Wobble;
        Vector3 eye = Eye + new Vector3(MathF.Sin(time * 47f), MathF.Sin(time * 61f + 1f), 0) * shake;
        Matrix4x4 head = Matrix4x4.CreateRotationX(-0.075f - look.Y) * Matrix4x4.CreateRotationY(-look.X);
        // The head stays a little more upright than the jet.
        Matrix4x4 rotation = head * Matrix4x4.CreateRotationX(bike.Pitch * 0.85f) * Matrix4x4.CreateRotationZ(-bike.Lean * 0.9f) * Matrix4x4.CreateRotationY(-bike.Heading * 0.8f);
        return Camera(eye, eye + Vector3.Transform(-Vector3.UnitZ, rotation), Vector3.Transform(Vector3.UnitY, rotation),
            66f + bike.Type.ViewGrowth * (18f * MathF.Pow(usual, 1.6f) + 14f * beyond));
    }

    /// <summary>Hangs next to the parachute, with the road and the falling jet in the picture.</summary>
    Camera3D BailOutCamera()
    {
        Vector3 rider = crash!.RiderPosition;
        rider.Z += crash.OffsetTo(crash.RiderS);
        // From the side of the road, so that one looks at it.
        float side = rider.X > 0f ? 1f : -1f, angle = 0.62f + modeTime * 0.05f, distance = Util.Lerp(9f, 15f, Util.SmoothStep((modeTime - 1f) / 2f));
        var outside = new Vector3(rider.X + side * MathF.Sin(angle) * distance, rider.Y + 4.5f, MathF.Cos(angle) * distance);
        outside.Y = MathF.Max(outside.Y, 3f);
        AirTraffic.PushOut(ref outside, crash.RiderS);

        float blend = Util.SmoothStep(modeTime / 0.6f);
        Vector3 eye = crashEye with { Z = crashEye.Z + crash.OffsetTo(crash.RiderS) }, position = Vector3.Lerp(eye, outside, blend);
        if (modeTime > 0.6f) position = Util.Damp(cameraPosition - crashShift, outside, 7f, frameTime);
        Vector3 target = Vector3.Lerp(eye + crashView * 6f, rider + new Vector3(0, 1.5f * Util.SmoothStep(modeTime - 1f), 0), blend);
        // Make room for the results on the left.
        Vector3 left = Vector3.Normalize(Vector3.Cross(position - target, Vector3.UnitY));
        crashShift = left * (distance * 0.26f * Util.SmoothStep((modeTime - 1.1f) / 0.9f));
        return Camera(position + crashShift, target + crashShift, Vector3.UnitY, Util.Lerp(crashFov, 56f, blend));
    }

    /// <summary>What shines around the jet: wind, trails behind the wings and the cloud it breaks through at Mach 1.</summary>
    void DrawFlightLights(double origin)
    {
        AirTraffic.DrawLights(renderer, origin, settings.Night);
        Luggage.DrawLights(renderer, origin, settings.Night);
        if (Mode != Mode.Riding) return;
        Matrix4x4 place = BikeTransform();
        float white = settings.Night ? 0.35f : 1f, mach = Flight.Mach(bike.Speed);
        float cloud = MathF.Max(0.75f * MathF.Exp(-flight.SinceBang * 3f), 0.22f * Util.SmoothStep((mach - 0.95f) / 0.04f) * Util.SmoothStep((1.06f - mach) / 0.05f));
        if (cloud > 0.02f && Outside)
        {
            float grown = flight.SinceBang < 2f ? 1f + 0.35f * Util.SmoothStep(flight.SinceBang * 1.6f) : 1f;
            float flicker = 0.85f + 0.15f * MathF.Sin(time * 53f);
            renderer.Draw(vapour, Matrix4x4.CreateScale(grown, grown, 1f, new(0, FighterJet.Middle, 0)) * place, Util.Fade(Palette.White, cloud * flicker * white));
        }
        float bank = MathF.Abs(bike.Lean);
        if (Outside && bank > 0.35f) renderer.Draw(trails, place, Util.Fade(Palette.White, white * Math.Clamp((bank - 0.35f) * 0.8f, 0f, 0.42f)));

        // Specks of dust in the wind. They stand still, so everybody can see how fast the jet is.
        float strength = white * 0.5f * Util.SmoothStep((bike.Speed - 180f) / 420f), length = bike.Speed * 0.03f;
        const float spacing = 34f;
        int first = (int)Math.Floor(bike.S / spacing);
        for (int k = first; k < first + 15 && strength > 0.01f; k++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * Util.Hash01(k, 7));
            float away = Util.Lerp(9f, 34f, Util.Hash01(k, 8)), z = -(float)(k * (double)spacing - bike.S);
            float far = Util.SmoothStep((-z - 6f) / 40f) * Util.SmoothStep((spacing * 14f + z) / 120f);
            renderer.Draw(renderer.GlowCube, Matrix4x4.CreateScale(0.07f, 0.07f, length) * Matrix4x4.CreateTranslation(bike.X + cos * away, bike.Y + sin * away, z),
                Util.Fade(Palette.White, strength * far));
        }
    }

    /// <summary>
    /// Puts brackets around everybody the jet will reach within a few seconds. At Mach 2 the eye alone would find them too
    /// late.
    /// </summary>
    void MarkAircraft(Camera3D camera, Vector3 view, double origin, int width, int height)
    {
        const float seconds = 5f;
        marks.Clear();
        foreach (Aircraft a in AirTraffic.Aircraft)
        {
            float ahead = (float)(a.S - origin) - a.HalfLength, closing = MathF.Max(40f, bike.Speed - a.Speed);
            // Whoever is a target has a frame of its own.
            if (ahead < 60f || ahead / closing > seconds || a.Wrecked || a.Expecting || a == Luggage.Target) continue;
            Vector3 middle = renderer.Path.Place(new(a.X, a.Y, -(float)(a.S - origin)));
            if (Vector3.Dot(middle - camera.Position, view) < 20f) continue;
            Vector2 p = Raylib.GetWorldToScreenEx(middle, camera, width, height);
            float distance = Vector3.Distance(middle, camera.Position), half = height / (2f * MathF.Tan(camera.FovY * MathF.PI / 360f)) * a.Kind.Reach / distance;
            // Right in the way if nobody does anything about it. The others only matter once they are close.
            bool danger = MathF.Abs(a.X - bike.X) < a.HalfWidth + bike.HalfWidth + 3f && MathF.Abs(a.Y - bike.Y) < a.Kind.Reach + 3f;
            if (!danger && ahead / closing > 2.4f) continue;
            marks.Add(new(p, half, ahead, danger, Math.Clamp(((danger ? seconds : 2.4f) - ahead / closing) / 0.5f, 0f, 1f)));
        }
        hud.DrawMarks(marks);
        DrawAim(camera, view, origin, width, height);
    }

    /// <summary>The cloud that surrounds a jet for a moment when it becomes faster than its own noise: a wide cone, open at the back.</summary>
    static Mesh BuildVapour()
    {
        var b = new MeshBuilder { Glow = true };
        const int segments = 28;
        (float Radius, float Z, float Alpha)[] rings = [(1.3f, -0.6f, 0f), (2.2f, 0.3f, 0.3f), (3.4f, 1.3f, 0.7f), (4.4f, 2.1f, 0.5f), (5.2f, 2.6f, 0f)];
        for (int ring = 0; ring + 1 < rings.Length; ring++)
            for (int i = 0; i < segments; i++)
            {
                Color near = Util.Fade(Palette.White, rings[ring].Alpha), far = Util.Fade(Palette.White, rings[ring + 1].Alpha);
                b.Quad(At(ring, i), At(ring, i + 1), At(ring + 1, i + 1), At(ring + 1, i), near, far);
                b.Quad(At(ring, i + 1), At(ring, i), At(ring + 1, i), At(ring + 1, i + 1), near, far);
            }
        return b.Build();

        Vector3 At(int ring, int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
            return new(cos * rings[ring].Radius, FighterJet.Middle + sin * rings[ring].Radius, rings[ring].Z);
        }
    }

    /// <summary>Two white lines behind the tips of the wings.</summary>
    static Mesh BuildTrails()
    {
        var b = new MeshBuilder { Glow = true };
        const float length = 17f;
        const int parts = 6;
        foreach (int side in Util.Sides)
            for (int i = 0; i < parts; i++)
            {
                float t0 = (float)i / parts, t1 = (i + 1f) / parts, z0 = 2.6f + t0 * length, z1 = 2.6f + t1 * length, w0 = 0.03f + 0.07f * t0,
                    w1 = 0.03f + 0.07f * t1;
                Color near = Util.Fade(Palette.White, 1f - t0), far = Util.Fade(Palette.White, 1f - t1);
                foreach (var across in (Vector3[])[Vector3.UnitX, Vector3.UnitY])
                    foreach (int face in Util.Sides)
                    {
                        Vector3 tip = new(side * 2.76f, 1.42f, 0), w = across * face;
                        b.Quad(tip - w * w0 + Vector3.UnitZ * z0, tip + w * w0 + Vector3.UnitZ * z0, tip + w * w1 + Vector3.UnitZ * z1,
                            tip - w * w1 + Vector3.UnitZ * z1, near, far);
                    }
            }
        return b.Build();
    }
}
