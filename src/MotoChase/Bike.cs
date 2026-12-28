namespace MotoChase;

/// <summary>
/// Riding physics. Deliberately arcade-like: the lean angle sets how fast the bike moves sideways. The car and the tank
/// follow the same rules, only that their lean is what the steering wheel does.
/// </summary>
sealed class Bike
{
    public const float MaxLean = 0.62f;
    /// <summary>The automatic gearbox shifts at these shares of the reach of a gear.</summary>
    public const float UpshiftAt = 0.97f, DownshiftAt = 0.82f;
    /// <summary>How steep a wheelie is, in radians.</summary>
    const float WheelieAngle = 0.45f;
    /// <summary>The front wheel comes up above 50 km/h and has to go down below 40 km/h.</summary>
    const float WheelieStart = 14f, WheelieEnd = 11f;
    /// <summary>Seconds it takes to pull the front wheel up and to put it down again.</summary>
    const float WheelieRise = 0.4f, WheelieFall = 0.5f;

    public BikeType Type = BikeType.All[0];
    /// <summary>Distance ridden in metres.</summary>
    public double S;
    /// <summary>Position across the road, 0 is the middle, positive to the right.</summary>
    public float X;
    public float Speed, SideSpeed, Lean;
    public float Throttle, Brake, Steer;
    /// <summary>1 right after a scrape, fades to 0.</summary>
    public float Wobble;
    /// <summary>How far the nose dips when braking or rises when accelerating.</summary>
    public float Pitch;
    public int Gear;
    public float Rpm;
    /// <summary>The player shifts gears with <see cref="Shift"/>.</summary>
    public bool Manual;

    float wobblePhase, limiterPhase, downshiftWait, rise;
    bool lifting;

    public float HalfWidth => Type.HalfWidth;
    public float HalfLength => Type.HalfLength;

    public float WobbleAngle => MathF.Sin(wobblePhase) * Wobble * 0.16f * Type.Stagger;

    /// <summary>How far the body tilts to the right.</summary>
    public float Roll => Lean * Type.Roll;

    /// <summary>Direction the bike points relative to the road.</summary>
    public float Heading => MathF.Atan2(SideSpeed, MathF.Max(Speed, 6f));

    /// <summary>How far the front wheel is up: 0 on the road, 1 all the way.</summary>
    public float Lift => Util.SmoothStep(rise);
    public float LiftAngle => Lift * WheelieAngle;
    /// <summary>True while a wheelie counts: the front wheel is up and the rider keeps it there.</summary>
    public bool Wheelie => lifting && Wobble < 0.3f && rise > 0.7f;

    /// <summary>How much of the current gear is used up; 1 is the limiter.</summary>
    float Revs => Speed / Type.GearTop[Gear];
    /// <summary>What the rider of a manual gearbox should do now: 1 to shift up, -1 to shift down.</summary>
    public int ShiftAdvice => !Manual ? 0 : Gear < Type.GearTop.Length - 1 && Revs > 0.9f && Throttle > 0.3f ? 1 : Gear > 0 && Revs < 0.42f ? -1 : 0;
    /// <summary>True while a gear is still too low for the speed.</summary>
    public bool ShiftPending => downshiftWait > 0f;

    /// <summary>
    /// Manual gearbox: +1 shifts up, -1 down. A gear that is still too low for the speed goes in as soon as the bike is
    /// slow enough, unless that takes too long.
    /// </summary>
    public void Shift(int direction)
    {
        downshiftWait = 0f;
        if (direction > 0 && Gear < Type.GearTop.Length - 1) Gear++;
        else if (direction < 0 && Gear > 0) downshiftWait = 0.7f;
        TryDownshift(0f);
    }

    void TryDownshift(float dt)
    {
        if (!ShiftPending) return;
        if (Speed > Type.GearTop[Gear - 1]) downshiftWait -= dt;
        else
        {
            Gear--;
            downshiftWait = 0f;
        }
    }

    /// <param name="wheelie">The rider pulls the front wheel up.</param>
    public void Update(float steer, float throttle, float brake, float dt, bool wheelie = false)
    {
        Throttle = Util.Damp(Throttle, throttle, 12f, dt);
        Brake = Util.Damp(Brake, brake, 14f, dt);

        float topSpeed = Type.TopSpeed;
        float acceleration = Type.Curve.Length > 0
            ? Throttle * Type.PullAt(Speed) : Throttle * Type.Power * (1f - MathF.Pow(MathF.Min(Speed / topSpeed, 1f), 1.6f));
        if (Manual) acceleration = InGear(acceleration);
        acceleration -= (1f - Throttle) * (1.2f + Type.Drag * Speed * Speed);
        acceleration -= Brake * Type.Brakes;
        Speed = Math.Clamp(Speed + acceleration * dt, 0f, topSpeed);

        Steer = Util.Damp(Steer, steer, 9f, dt);
        // With only one wheel on the road the bike answers more slowly.
        Lean = Util.Damp(Lean, steer * MaxLean, steer == 0f ? Type.Response + 1.5f : Type.Response - Lift, dt);
        // Barely moves sideways when rolling slowly, slightly heavier at top speed.
        float agility = Type.Agility * Util.SmoothStep(Speed / 14f) * (1f - 0.25f * Speed / topSpeed) * (1f - 0.25f * Lift);
        SideSpeed = Util.Damp(SideSpeed, Lean / MaxLean * agility, 8f, dt);

        wobblePhase += 24f * dt;
        Wobble = MathF.Max(0f, Wobble - dt * 1.1f);
        X += (SideSpeed + MathF.Cos(wobblePhase) * Wobble * 1.4f * Type.Stagger) * dt;
        S += Speed * dt;

        Pitch = Util.Damp(Pitch, Math.Clamp(acceleration * 0.0035f, -0.055f, 0.03f), 7f, dt);
        lifting = Type.IsBike && wheelie && brake < 0.1f && Wobble < 0.3f && Speed > (lifting ? WheelieEnd : WheelieStart);
        rise = Math.Clamp(rise + (lifting ? dt / WheelieRise : -dt / WheelieFall), 0f, 1f);
        ShiftGears(dt);
    }

    void ShiftGears(float dt)
    {
        float[] top = Type.GearTop;
        if (Manual) TryDownshift(dt);
        else
        {
            downshiftWait = 0f;
            if (Gear < top.Length - 1 && Speed > top[Gear] * UpshiftAt) Gear++;
            else if (Gear > 0 && Speed < top[Gear - 1] * DownshiftAt) Gear--;
        }
        float target = 0.18f + 0.82f * Math.Clamp(Revs, 0f, 1f);
        // At the limiter the engine stutters.
        limiterPhase = Manual && Throttle > 0.5f && Revs > 0.985f && Gear < top.Length - 1 ? (limiterPhase + 9f * dt) % 1f : 0f;
        Rpm = Util.Damp(Rpm, target - (limiterPhase > 0.5f ? 0.14f : 0f), 14f, dt);
    }

    /// <summary>What the chosen gear makes of the power. In the right one the bike pulls as hard as with the automatic gearbox.</summary>
    float InGear(float acceleration)
    {
        const float right = 0.58f;
        float revs = Revs;
        // Pulls best at high revs, weakly if the gear is too high and not at all beyond the limiter.
        float pull = Gear == 0 || revs > right ? 1f + 0.03f * Util.SmoothStep((revs - right) / 0.2f) : 0.12f + 0.88f * MathF.Pow(revs / right, 1.8f);
        acceleration *= pull * Math.Clamp((1f - revs) / 0.015f, 0f, 1f);
        // Without gas the engine brakes, a bit harder in the low gears.
        acceleration -= (1f - Throttle) * 2f * revs * revs * (1f - (float)Gear / (Type.GearTop.Length - 1));
        return revs > 1f ? acceleration - 6f : acceleration;
    }

    /// <summary>Loose ground slows the bike down to about 90 km/h and makes it twitchy.</summary>
    /// <param name="depth">1 for deep gravel, less for a bit of dirt.</param>
    public void Gravel(float dt, float depth = 1f)
    {
        if (Type.GravelDrag <= 0f) return;
        Speed = MathF.Max(0f, Speed - Type.GravelDrag * depth * Math.Clamp(Speed / 20f, 0f, 1f) * dt);
        Wobble = MathF.Max(Wobble, 0.16f * Math.Clamp(Speed / 25f, 0f, 1f));
    }

    /// <summary>What the cannon does to the tank that fires it.</summary>
    public void Recoil()
    {
        Speed = MathF.Max(0f, Speed - 1.5f);
        Pitch += 0.035f;
    }

    /// <summary>Pushes the bike away from something it brushed against.</summary>
    /// <param name="direction">+1 pushes to the right, -1 to the left.</param>
    public void Scrape(float direction)
    {
        Speed *= 0.86f;
        SideSpeed = direction * 3.2f;
        Lean = direction * 0.18f;
        Wobble = 1f;
    }
}
