namespace MotoChase;

/// <summary>
/// Riding physics. Deliberately arcade-like: the lean angle sets how fast the bike moves sideways, and as soon as the keys
/// are released it goes along the road again. In bends the road does not wait for that, see <see cref="Cornering"/>. The
/// car and the tank follow the same rules, only that their lean is what the steering wheel does.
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
    /// <summary>The steepest angle to the road that steering alone leads to, in radians. Only matters at low speed.</summary>
    const float MaxAngle = 0.42f;

    public BikeType Type = BikeType.All[0];
    /// <summary>Distance ridden in metres.</summary>
    public double S;
    /// <summary>Position across the road, 0 is the middle, positive to the right.</summary>
    public float X;
    public float Speed, Lean;
    /// <summary>Only for the jet: how high its middle is above the road, and how fast it climbs. See <see cref="Flight"/>.</summary>
    public float Y, ClimbSpeed;
    public float Throttle, Brake, Steer;
    /// <summary>1 right after a scrape, fades to 0.</summary>
    public float Wobble;
    /// <summary>How far the nose dips when braking or rises when accelerating.</summary>
    public float Pitch;
    public int Gear;
    public float Rpm;
    /// <summary>The player shifts gears with <see cref="Shift"/>.</summary>
    public bool Manual;

    /// <summary>What the bend does to the vehicle.</summary>
    public readonly Cornering Bend = new();

    /// <summary>The part of the sideways speed that comes from steering.</summary>
    float steered;
    /// <summary>How loose the ground was in the last step, from 0 to 1.</summary>
    float loose;
    float wobblePhase, limiterPhase, downshiftWait, rise;
    bool lifting;

    public float HalfWidth => Type.HalfWidth;
    public float HalfLength => Type.HalfLength;

    public float WobbleAngle => MathF.Sin(wobblePhase) * Wobble * 0.16f * Type.Stagger;

    /// <summary>Speed across the road, positive to the right. Setting it also ends any drift.</summary>
    public float SideSpeed
    {
        get => steered + Bend.Drift;
        set => (steered, Bend.Drift) = (value, 0f);
    }

    /// <summary>How far the rider leans to the right, for changing lanes and to follow a bend. Has a soft limit.</summary>
    public float Tilt
    {
        get
        {
            const float free = 0.5f, more = 0.42f;
            float tilt = Lean + 0.85f * MathF.Atan(Bend.Force / 9.8f), size = MathF.Abs(tilt);
            return size < free ? tilt : MathF.CopySign(free + more * MathF.Tanh((size - free) / more), tilt);
        }
    }

    /// <summary>How far the body tilts to the right.</summary>
    public float Roll => Tilt * Type.Roll;

    /// <summary>Direction in which the bike moves relative to the road.</summary>
    public float Heading => MathF.Atan2(SideSpeed, MathF.Max(Speed, 6f));

    /// <summary>How loudly the tyres complain, from 0 to 1: quietly just before the limit, loudly beyond it.</summary>
    public float Squeal => loose > 0f ? 0f : MathF.Max(Bend.Slide, 0.4f * Util.SmoothStep((Bend.Load * Bend.Follow - 0.8f) / 0.2f));

    /// <summary>How far the handlebar is turned, in radians.</summary>
    public float Bars => Steer * 0.12f + Math.Clamp(1.6f * Bend.Force / MathF.Max(Speed * Speed, 9f), -0.14f, 0.14f) + WobbleAngle * 1.5f;

    /// <summary>Where the front points. In a bend it goes ahead, and even more when the tyres slide.</summary>
    public float Nose { get; private set; }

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
    /// <param name="curvature">How tight the bend below the wheels is, see <see cref="Track.Curvature"/>.</param>
    /// <param name="better">How much better the tyres hold than elsewhere, see <see cref="Track.Grip"/>.</param>
    /// <param name="mercy">See <see cref="Track.Mercy"/>.</param>
    /// <param name="rail">See <see cref="Track.RailX"/>.</param>
    public void Update(float steer, float throttle, float brake, float dt, bool wheelie = false, float curvature = 0f,
        float better = 1f, float mercy = 0f, float rail = float.MaxValue)
    {
        Throttle = Util.Damp(Throttle, throttle, 12f, dt);
        Brake = Util.Damp(Brake, brake, 14f, dt);

        float topSpeed = Type.TopSpeed;
        float acceleration = Type.Curve.Length > 0
            ? Throttle * Type.PullAt(Speed) : Throttle * Type.Power * (1f - MathF.Pow(MathF.Min(Speed / topSpeed, 1f), 1.6f));
        // Tyres that are busy with a hairpin have little left for the gas.
        acceleration *= 1f - Bend.Busy;
        if (Manual) acceleration = InGear(acceleration);
        acceleration -= (1f - Throttle) * (1.2f + Type.Drag * Speed * Speed);
        acceleration -= Brake * Type.Brakes + 7f * (1f + mercy) * Bend.Slide;
        Speed = Math.Clamp(Speed + acceleration * dt, 0f, topSpeed);

        Steer = Util.Damp(Steer, steer, 9f, dt);
        // With only one wheel on the road the bike answers more slowly.
        Lean = Util.Damp(Lean, steer * Bend.Room(steer, rail - HalfWidth - X * MathF.Sign(steer)) * MaxLean, steer == 0f ? Type.Response + 1.5f : Type.Response - Lift, dt);
        // Barely moves sideways when rolling slowly, slightly heavier at top speed.
        float agility = Type.Agility * Util.SmoothStep(Speed / 14f) * (1f - 0.25f * Speed / topSpeed) * (1f - 0.25f * Lift);
        agility = MathF.Min(agility, MaxAngle * Speed);
        steered = Util.Damp(steered, Lean / MaxLean * agility, 8f, dt);
        // On the inside of a bend the way is shorter and the circle is smaller.
        float shorter = 1f / MathF.Max(1f - curvature * X, 0.5f);
        Bend.Update(steer, Speed, curvature * shorter, Type.GripAt(Speed) * better * (1f - 0.3f * Lift) * (1f - 0.35f * loose), dt, mercy);
        loose = 0f;

        Wobble = MathF.Max(Wobble, 0.22f * Bend.Slide);
        wobblePhase += 24f * dt;
        Wobble = MathF.Max(0f, Wobble - dt * 1.1f);
        X += (SideSpeed + MathF.Cos(wobblePhase) * Wobble * 1.4f * Type.Stagger) * dt;
        S += MathF.Cos(Heading) * Speed * shorter * dt;

        // Not even a guard rail turns the vehicle in an instant.
        Nose = Util.Damp(Nose, Heading + Math.Clamp(Bend.Force * 0.008f, -0.12f, 0.12f) + MathF.CopySign(0.16f * Bend.Slide, Bend.Force), 22f, dt);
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
        loose = depth;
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
        // Just a touch costs little. Whoever does not get around a hairpin at all is stopped by the guard rail.
        Speed *= MathF.Max(0.2f, 0.86f - 0.065f * Bend.Drift * Bend.Drift / MathF.Max(Speed, 1f));
        SideSpeed = direction * 3.2f;
        Lean = direction * 0.18f;
        Wobble = 1f;
    }

    /// <summary>Still touches what it has just brushed against.</summary>
    /// <param name="direction">Away from it: +1 is to the right, -1 to the left.</param>
    public void Rub(float direction)
    {
        if (SideSpeed * direction >= 0f) return;
        // The harder a bend pushes the vehicle against the guard rail, the more that holds it back.
        Speed = MathF.Max(0f, Speed - 0.5f * MathF.Max(0f, -direction * Bend.Drift));
        SideSpeed = 0f;
    }
}
