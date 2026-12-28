using System.Numerics;

namespace MotoChase;

/// <summary>
/// How the jet flies. It has its own rules next to those in <see cref="Bike.Update"/>: it banks instead of steering, keeps
/// drifting until somebody banks the other way, climbs and dives, and cannot stop. The sky is as wide as a big valley, and
/// at its edges the air gets rough instead of hitting a guard rail.
/// </summary>
sealed class Flight
{
    /// <summary>1,235 km/h.</summary>
    public const float SoundSpeed = 343.05f;
    /// <summary>From the middle of the way to the sides, and from the lowest to the highest place, in metres.</summary>
    public const float HalfWidth = 160f, Bottom = 45f, Top = 235f;
    /// <summary>A ride starts in the air at 900 km/h. Below 450 km/h nothing would fly any more, so brakes end there.</summary>
    public const float StartSpeed = 250f, StartHeight = 115f, LowestSpeed = 125f;
    /// <summary>How deep the rough air at the edges is.</summary>
    const float RoughAir = 16f;
    const float MaxBank = 1.05f;
    /// <summary>How fast a drift ends by itself, sideways and up or down.</summary>
    const float SideDamping = 0.75f, ClimbDamping = 1f;
    /// <summary>How hard the engine can pull the jet up, in m/s².</summary>
    const float ClimbPower = 56f;
    /// <summary>
    /// What a bend does to somebody who flies straight on. Real physics would throw the jet out of the picture at Mach 2,
    /// so this grows with the speed and not with its square.
    /// </summary>
    const float BendForce = 235f;
    /// <summary>Only somebody who has been clearly slower than sound hears the bang again.</summary>
    const float QuietAgain = 0.9f;

    float shakePhase, shudder, climb, rise;
    bool supersonic;

    /// <summary>How rough the air is: 0 in the middle of the sky, 1 at its very edge.</summary>
    public float Roughness { get; private set; }
    /// <summary>Seconds since the jet has broken the sound barrier.</summary>
    public float SinceBang { get; private set; } = float.MaxValue;
    /// <summary>True in the moment in which it happens.</summary>
    public bool Bang { get; private set; }

    public static float Mach(float speed) => speed / SoundSpeed;

    /// <summary>Puts the jet into the air at the start of a ride.</summary>
    public void TakeOff(Bike jet)
    {
        (jet.X, jet.Y, jet.Speed, jet.Gear, jet.Rpm) = (0f, StartHeight, StartSpeed, 0, 0.6f);
        shudder = climb = rise = Roughness = 0f;
        SinceBang = float.MaxValue;
        supersonic = Bang = false;
    }

    /// <param name="steer">-1 banks to the left, +1 to the right.</param>
    /// <param name="lift">+1 climbs, -1 dives.</param>
    public void Update(Bike jet, Track track, float steer, float lift, float throttle, float brake, float dt)
    {
        BikeType type = jet.Type;
        jet.Throttle = Util.Damp(jet.Throttle, throttle, 5f, dt);
        jet.Brake = Util.Damp(jet.Brake, brake, 10f, dt);
        jet.Steer = Util.Damp(jet.Steer, steer, 9f, dt);

        float bank = jet.Lean / MaxBank, fast = jet.Speed / type.TopSpeed;
        float acceleration = jet.Throttle * type.PullAt(jet.Speed)
            - (1f - jet.Throttle) * (3f + type.Drag * jet.Speed * jet.Speed)
            - jet.Brake * type.Brakes
            // Hard turns and rough air cost speed, and so does climbing. A dive gives it back.
            - 2.5f * fast * MathF.Max(0f, MathF.Abs(bank) - 0.6f)
            - 24f * Roughness * MathF.Max(0f, fast - 0.22f)
            - 30f * jet.ClimbSpeed / jet.Speed;
        jet.Speed = Math.Clamp(jet.Speed + acceleration * dt, LowestSpeed, type.TopSpeed);

        jet.Lean = Util.Damp(jet.Lean, steer * MaxBank, steer == 0f ? type.Response - 0.4f : type.Response, dt);
        float grip = type.Agility * Util.Lerp(0.62f, 1f, fast), bend = -track.Curvature(jet.S) * jet.Speed * BendForce;
        jet.SideSpeed = (jet.SideSpeed + (bank * grip + bend) * dt) * MathF.Exp(-SideDamping * dt);
        climb = Util.Damp(climb, lift, 4.5f, dt);
        jet.ClimbSpeed = (jet.ClimbSpeed + climb * ClimbPower * dt) * MathF.Exp(-ClimbDamping * dt);

        jet.SideSpeed = Easing(jet.SideSpeed, jet.X, -HalfWidth, HalfWidth);
        jet.ClimbSpeed = Easing(jet.ClimbSpeed, jet.Y, Bottom, Top);
        jet.X = Math.Clamp(jet.X + jet.SideSpeed * dt, -HalfWidth, HalfWidth);
        jet.Y = Math.Clamp(jet.Y + jet.ClimbSpeed * dt, Bottom, Top);
        jet.S += jet.Speed * dt;

        // Below it is only the warm air above the ground, which is a little friendlier.
        float edge = MathF.Min(HalfWidth - MathF.Abs(jet.X), MathF.Min(Top - jet.Y, jet.Y - Bottom + 0.35f * RoughAir));
        Roughness = Math.Clamp(1f - edge / RoughAir, 0f, 1f);
        rise = Util.Damp(rise, acceleration, 3f, dt);
        jet.Pitch = Math.Clamp(rise * 0.0014f, -0.06f, 0.035f) + climb * 0.13f + 0.03f * MathF.Abs(bank) + MathF.Atan2(jet.ClimbSpeed, jet.Speed) * 0.9f;
        jet.Rpm = Util.Damp(jet.Rpm, 0.42f + 0.3f * jet.Throttle + 0.28f * fast, 4f, dt);

        jet.Wobble = MathF.Max(jet.Wobble - dt * 1.1f, 0.4f * Roughness);
        shakePhase += 31f * dt;
        shudder = MathF.Sin(shakePhase) * jet.Wobble * 0.05f + MathF.Sin(shakePhase * 0.37f + 1f) * jet.Wobble * 0.035f;

        Bang = !supersonic && jet.Speed >= SoundSpeed;
        if (Bang) (supersonic, SinceBang) = (true, 0f);
        else SinceBang += dt;
        if (jet.Speed < SoundSpeed * QuietAgain) supersonic = false;
    }

    /// <summary>The closer to the edge of the sky, the slower the jet may still get closer to it. So nobody ever hits a wall.</summary>
    static float Easing(float speed, float place, float low, float high) =>
        Math.Clamp(speed, (low - place) * 1.5f, (high - place) * 1.5f);

    /// <summary>Pushes the jet away from something it brushed against.</summary>
    public static void Scrape(Bike jet, Vector2 away)
    {
        jet.Speed = MathF.Max(LowestSpeed, jet.Speed * 0.88f);
        (jet.SideSpeed, jet.ClimbSpeed) = (away.X * 34f, away.Y * 26f);
        jet.Lean = away.X * 0.5f;
        jet.Wobble = 1f;
    }

    /// <summary>Where the jet is in the picture. It rolls around its middle, not around its wheels.</summary>
    public Matrix4x4 Place(Bike jet) =>
        Matrix4x4.CreateTranslation(0, -FighterJet.Middle, 0)
        * Matrix4x4.CreateRotationX(jet.Pitch)
        * Matrix4x4.CreateRotationZ(-jet.Lean + shudder)
        * Matrix4x4.CreateRotationY(-MathF.Atan2(jet.SideSpeed, jet.Speed))
        * Matrix4x4.CreateTranslation(jet.X, jet.Y, 0);
}
