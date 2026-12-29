using System.Numerics;

namespace MotoChase;

/// <summary>Somebody on the radar of the jet: metres to the right, above and ahead of it.</summary>
/// <param name="Aimed">The one the next suitcase is for.</param>
readonly record struct Echo(Vector3 Place, bool Aimed);

/// <summary>
/// Everything about a ride that can only be seen: how far the wheels have turned, needles that take a moment, brake discs
/// that glow, dice that swing. It watches the ride, but never changes anything about it, not even the random numbers of the game.
/// </summary>
sealed class RideDetails
{
    /// <summary>A vehicle that stands somewhere with the ignition on.</summary>
    public static readonly RideDetails Parked = new() { Awake = 1f };

    /// <summary>How long one tank of fuel lasts, in metres. Nobody ever has to stop for more.</summary>
    const double Range = 260_000;
    /// <summary>How far the radar of the jet looks, in metres.</summary>
    public const float RadarReach = 3000f;
    /// <summary>Up to this speed the eye can follow a wheel, in m/s.</summary>
    const float WheelLimit = 4.5f, TrackLimit = 2.2f;

    float lastSpeed, lastSide, blinkTime, blinkHold, popTime = 9f, popSize, lastThrottle, swingSpeed, nodSpeed, swayNow, nodNow;

    /// <summary>What the instruments show of the real values. They wake up when the ride starts.</summary>
    public float Awake { get; private set; }
    /// <summary>The needles for speed (in m/s) and revs, which are a little heavier than the numbers.</summary>
    public float Speed { get; private set; }
    public float Revs { get; private set; }

    /// <summary>In metres, as far as the eye sees them move. See <see cref="Seen"/>.</summary>
    public double Rolled { get; private set; }
    public double TracksRolled { get; private set; }
    /// <summary>How fast the wheels turn, in m/s. After a crash they do not know yet that the ride is over.</summary>
    public float WheelSpeed { get; private set; }
    /// <summary>How far the front of the vehicle dips, in radians. The wheels stay on the road meanwhile.</summary>
    public float Dip { get; private set; }

    /// <summary>-1 or 1 while the rider changes lanes. The lamps are only on for half of the time.</summary>
    public int Turning { get; private set; }
    public bool BlinkOn => Turning != 0 && blinkTime % 0.62f < 0.36f;
    /// <summary>How much the brake discs glow, from 0 to 1.</summary>
    public float Glow => Util.SmoothStep((heat - 0.4f) / 0.6f);
    float heat;
    /// <summary>The size of the flame at the exhaust when the gas goes off at high revs, usually 0.</summary>
    public float Pop { get; private set; }
    /// <summary>What hangs from the mirror or the key swings to the right and to the back, in radians.</summary>
    public float Swing { get; private set; }
    public float Nod { get; private set; }

    public double Distance { get; private set; }
    /// <summary>Seconds since the start of the ride.</summary>
    public float Time { get; private set; }
    public float AverageSpeed => Time > 1f ? (float)(Distance / Time) : Speed;
    /// <summary>1 is full.</summary>
    public float Fuel => MathF.Max(0.06f, 0.97f - (float)(Distance / Range));
    /// <summary>The engine: 0 is cold, 0.5 is as warm as it should be, 1 is too hot.</summary>
    public float Warmth { get; private set; } = 0.12f;
    /// <summary>The tyres are at their limit.</summary>
    public bool Sliding { get; private set; }
    /// <summary>See <see cref="Bike.ShiftAdvice"/>.</summary>
    public int ShiftAdvice { get; private set; }
    /// <summary>Somebody is right there on the left or on the right, where a mirror hardly shows anybody.</summary>
    public bool BlindLeft { get; private set; }
    public bool BlindRight { get; private set; }
    /// <summary>How far the rider leans to the right, in radians.</summary>
    public float Lean { get; private set; }

    /// <summary>How far the cannon is loaded, or the suitcase of the jet. 1 is ready.</summary>
    public float Loaded { get; set; } = 1f;
    /// <summary>How many have been hit so far.</summary>
    public int Hits { get; set; }

    /// <summary>Only for the jet, in metres and m/s.</summary>
    public float Height { get; private set; }
    public float Climb { get; private set; }
    public readonly List<Echo> Radar = [];

    /// <summary>
    /// How fast a wheel at this speed may seem to turn. Between two pictures the spokes of a fast wheel move so far that it
    /// would seem to stand still or to go backwards, so beyond the limit it hardly gets any faster. By then its spokes are a blur anyway.
    /// </summary>
    public static float Seen(float speed, float limit = WheelLimit) => speed < limit ? speed : limit * (1f + 0.22f * MathF.Log(speed / limit));

    /// <summary>How much of the spokes is a blur at this speed, from 0 to 1.</summary>
    public static float Blur(float speed) => Util.SmoothStep((speed - 3f) / 9f);

    public void Reset(Bike bike)
    {
        Awake = Swing = Nod = swingSpeed = nodSpeed = swayNow = nodNow = heat = Pop = Time = blinkTime = blinkHold = Dip = 0f;
        (Distance, Hits, Turning, Warmth, popTime, Loaded) = (0, 0, 0, 0.12f, 9f, 1f);
        (Speed, Revs, WheelSpeed, lastSpeed, lastSide, lastThrottle) = (bike.Speed, bike.Rpm, bike.Speed, bike.Speed, bike.SideSpeed, bike.Throttle);
        (Lean, Height, Climb, ShiftAdvice) = (bike.Tilt, bike.Y, bike.ClimbSpeed, 0);
        Sliding = BlindLeft = BlindRight = false;
        Radar.Clear();
    }

    public void Update(Bike bike, Score score, float dt)
    {
        (Distance, Time) = (score.Distance, (float)score.Time);
        Awake = MathF.Min(1f, Awake + dt * 1.8f);
        Speed = Util.Damp(Speed, bike.Speed, 16f, dt);
        Revs = Util.Damp(Revs, bike.Rpm, 22f, dt);
        WheelSpeed = bike.Speed;
        Roll(dt);
        Dip = bike.Pitch * (1f - bike.Lift);
        Lean = bike.Tilt;
        Sliding = bike.Squeal > 0.05f;
        ShiftAdvice = bike.ShiftAdvice;
        (Height, Climb) = (bike.Y, bike.ClimbSpeed);

        // Following a bend is no reason to indicate.
        int side = MathF.Abs(bike.Steer) > 0.75f && MathF.Abs(bike.Bend.Force) < 2f ? MathF.Sign(bike.Steer) : 0;
        if (side != 0)
        {
            if (side != Turning) blinkTime = 0f;
            (Turning, blinkHold) = (side, 0.45f);
        }
        else if ((blinkHold -= dt) < 0f) Turning = 0;
        blinkTime += dt;

        heat = Util.Damp(MathF.Min(1.2f, heat + bike.Brake * bike.Speed * 0.013f * dt), 0f, 0.35f, dt);
        Warmth = Util.Damp(Warmth, 0.5f + 0.16f * bike.Throttle * bike.Rpm, 0.035f, dt);
        Backfire(bike, dt);
        Pendulums((bike.SideSpeed - lastSide) / MathF.Max(dt, 0.001f) + bike.Bend.Force, (bike.Speed - lastSpeed) / MathF.Max(dt, 0.001f), dt);
        (lastSpeed, lastSide) = (bike.Speed, bike.SideSpeed);
    }

    /// <summary>The wheels of a wreck slowly run out.</summary>
    public void RunOut(float dt)
    {
        WheelSpeed *= MathF.Exp(-0.55f * dt);
        (Turning, Pop, Dip) = (0, 0f, 0f);
        heat = Util.Damp(heat, 0f, 0.35f, dt);
        Roll(dt);
        Pendulums(0f, 0f, dt);
    }

    /// <summary>Looks into the blind spots, which reach from the shoulder of the rider to a few metres behind.</summary>
    public void Watch(Bike bike, Traffic traffic)
    {
        BlindLeft = BlindRight = false;
        foreach (Vehicle v in traffic.Vehicles)
        {
            float ahead = (float)(v.S - bike.S), side = MathF.Abs(v.X - bike.X) - v.HalfWidth - bike.HalfWidth;
            if (v.Direction < 0 || side > 2.4f || ahead - v.HalfLength > -0.3f || ahead + v.HalfLength < -bike.HalfLength - 5f) continue;
            if (v.X < bike.X) BlindLeft = true; else BlindRight = true;
        }
    }

    void Roll(float dt)
    {
        Rolled += Seen(WheelSpeed) * dt;
        TracksRolled += Seen(WheelSpeed, TrackLimit) * dt;
    }

    /// <summary>Three small bangs, but only after full throttle at high revs.</summary>
    void Backfire(Bike bike, float dt)
    {
        popTime += dt;
        if (bike.Throttle < 0.55f && lastThrottle >= 0.55f && bike.Rpm > 0.72f && popTime > 0.8f && !bike.Type.Flies) (popTime, popSize) = (0f, (bike.Rpm - 0.5f) * 2f);
        lastThrottle = bike.Throttle;
        float Bang(float at, float size) => size * MathF.Max(0f, 1f - MathF.Abs(popTime - at) / 0.045f);
        Pop = popSize * MathF.Max(Bang(0.06f, 1f), MathF.Max(Bang(0.19f, 0.6f), Bang(0.27f, 0.85f)));
    }

    /// <param name="aside">How hard the vehicle is pushed to the right, in m/s². The other one is how much faster it gets.</param>
    void Pendulums(float aside, float ahead, float dt)
    {
        const float gravity = 9.8f, bounce = 55f, damping = 2.4f;
        // Whatever hits the vehicle would throw them through the window.
        swayNow = Util.Damp(swayNow, Math.Clamp(-aside / gravity, -1f, 1f), 12f, dt);
        nodNow = Util.Damp(nodNow, Math.Clamp(ahead / gravity, -1f, 1f), 12f, dt);
        for (float left = MathF.Min(dt, 0.1f); left > 0f; left -= 0.01f)
        {
            float step = MathF.Min(left, 0.01f);
            swingSpeed += ((swayNow - Swing) * bounce - swingSpeed * damping) * step;
            nodSpeed += ((nodNow - Nod) * bounce - nodSpeed * damping) * step;
            Swing = Math.Clamp(Swing + swingSpeed * step, -1.2f, 1.2f);
            Nod = Math.Clamp(Nod + nodSpeed * step, -1.2f, 1.2f);
        }
    }
}
