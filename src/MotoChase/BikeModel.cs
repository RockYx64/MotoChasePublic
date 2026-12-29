using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What a motorbike is doing at the moment, as far as it can be seen.</summary>
/// <param name="Steer">Handlebar angle in radians, positive to the right.</param>
/// <param name="Light">Whether the headlight is on.</param>
/// <param name="Recoil">1 right after a shot, then back to 0.</param>
/// <param name="Flying">The jet is in the air, with its wheels folded away.</param>
/// <param name="Burn">How long the flame of the jet is; 1 is full throttle.</param>
/// <param name="Bank">How far the jet leans to the right, for its artificial horizon.</param>
/// <param name="LeftCase">How much of the suitcase under the left wing is there. It grows back after a shot.</param>
/// <param name="Rolled">How many metres the wheels have rolled, as far as the eye can follow.</param>
/// <param name="Brake">How hard the rider brakes, from 0 to 1. The same goes for the throttle.</param>
/// <param name="Live">What else moves or can be read. Without it, the vehicle stands somewhere with the ignition on.</param>
readonly record struct BikeState(float Steer, float Speed, float Rpm, int Gear, bool Light, float Recoil = 0f, bool Flying = false, float Burn = 0f,
    float Bank = 0f, float LeftCase = 1f, float RightCase = 1f, double Rolled = 0, float Brake = 0f, float Throttle = 0f, RideDetails? Live = null)
{
    public RideDetails Details => Live ?? RideDetails.Parked;
}

/// <summary>A wheel that rolls. Its mesh is measured from the middle of the wheel.</summary>
/// <param name="Steers">It also turns with the steering.</param>
sealed record Roller(Vector3 Middle, float Radius, bool Steers)
{
    public readonly MeshBuilder Shape = new();
    /// <summary>What its spokes look like at speed. Lies in front of them and turns, too.</summary>
    public readonly MeshBuilder Blur = new();
    /// <summary>The part of the brake disc that glows after hard braking.</summary>
    public readonly MeshBuilder Hot = new();
}

/// <summary>Something that hangs somewhere and swings. Its mesh is measured from there.</summary>
/// <param name="Aside">How much it swings to the sides, and to the front and back.</param>
/// <param name="OnBar">Hangs on the handlebar, and its place is measured like the parts of that.</param>
sealed record Pendulum(Vector3 Place, float Aside, float Along, bool OnBar)
{
    public readonly MeshBuilder Shape = new();
}

/// <summary>
/// The parts in which the motorbikes, the car and the tank differ. Bike coordinates: origin on the road between the
/// wheels, front towards -Z.
/// </summary>
sealed class BikeShape
{
    public readonly MeshBuilder Body = new(), Glass = new();
    public readonly List<Roller> Rollers = [];
    public readonly List<Pendulum> Pendulums = [];
    /// <summary>Only for bikes: fork, brakes and mudguard, which turn with the front wheel. In bike coordinates.</summary>
    public readonly MeshBuilder Fork = new();
    /// <summary>The middle of that wheel. It turns around the line from there to <see cref="SteeringPivot"/>.</summary>
    public Vector3? ForkFoot { get; init; }
    /// <summary>The tracks of a tank as a short film: in every picture they are a little further, and after the last one comes the first.</summary>
    public readonly List<MeshBuilder> Tracks = [];
    /// <summary>How many metres they move during the whole film.</summary>
    public float TracksStep { get; init; }
    /// <summary>The bright glass of the indicators, left and right.</summary>
    public readonly MeshBuilder[] Indicators = [new(), new()];
    /// <summary>Where the exhausts end, for the small flames that sometimes come out of them.</summary>
    public Vector3[] Exhausts { get; init; } = [];
    /// <summary>The bright glass of the brake lights, in front of the dark one. Only there while the rider brakes.</summary>
    public readonly MeshBuilder BrakeLights = new();
    /// <summary>The barrel of a cannon, which jumps back with every shot.</summary>
    public readonly MeshBuilder Barrel = new();
    /// <summary>What only a jet has: wheels that fold away, and a flame that starts at z = 0 and is one metre long.</summary>
    public readonly MeshBuilder Wheels = new(), Flame = new();
    public Vector3 Nozzle { get; init; }
    /// <summary>The suitcases under its wings, left and right. Each one leaves when it is fired.</summary>
    public readonly MeshBuilder[] Cases = [new(), new()];
    /// <summary>Its artificial horizon, and where that is on the instruments.</summary>
    public readonly MeshBuilder Horizon = new();
    public Vector3 HorizonPlace { get; init; }
    /// <summary>Everything that turns with the handlebar, measured from <see cref="SteeringPivot"/>.</summary>
    public readonly MeshBuilder Handlebar = new();
    public required Vector3 SteeringPivot { get; init; }
    /// <summary>How that turns. A handlebar goes round an upright axis.</summary>
    public Func<float, Matrix4x4> Turn { get; init; } = steer => Matrix4x4.CreateRotationY(-steer);
    /// <summary>Only for a steering wheel: where the hands hold it if it stands straight. The first one is the left hand.</summary>
    public WheelGrip[] Grips { get; init; } = [];
    /// <summary>The instruments in a dashboard do not turn with the steering wheel.</summary>
    public bool DialOnBody { get; init; }
    /// <summary>The mirror behind the windscreen of a car, measured from the steering pivot.</summary>
    public Vector3? InnerMirror { get; init; }
    /// <summary>Places the instruments, measured from the steering pivot. They look towards +Z.</summary>
    public required Matrix4x4 DialFrame { get; init; }
    /// <summary>Draws what moves on the instruments. What does not is a part of the handlebar or the body, see <see cref="Dials"/>.</summary>
    public required Action<Instruments, BikeState> Display { get; init; }
    /// <summary>The blue lamp that shows that the headlight is on, in front of the instruments.</summary>
    public required Vector3 LightIndicator { get; init; }
    /// <summary>The right mirror, measured from the steering pivot.</summary>
    public required Vector3 MirrorCenter { get; init; }
    /// <summary>Mirrors on a fairing do not turn with the handlebar.</summary>
    public bool MirrorsOnFairing { get; init; }
    /// <summary>Adds the glass of the headlights in the given colour.</summary>
    public required Action<MeshBuilder, Color> Lamps { get; init; }

    /// <summary>Adds a wheel that rolls, and returns what its parts have to be added to.</summary>
    /// <param name="middle">In bike coordinates. The parts are measured from here.</param>
    public MeshBuilder Roll(Vector3 middle, float radius, bool steers = false)
    {
        var roller = new Roller(middle, radius, steers);
        Rollers.Add(roller);
        return roller.Shape;
    }

    /// <summary>Adds something that swings, and returns what its parts have to be added to.</summary>
    public MeshBuilder Hang(Vector3 place, float aside = 1f, float along = 1f, bool onBar = false)
    {
        var pendulum = new Pendulum(place, aside, along, onBar);
        Pendulums.Add(pendulum);
        return pendulum.Shape;
    }

    /// <summary>How big the glass of the inner mirror is.</summary>
    public const float InnerWidth = 0.15f, InnerHeight = 0.05f;

    public void AddMirrors(float footX, float footY, float footZ, Color housing)
    {
        MeshBuilder b = MirrorsOnFairing ? Body : Handlebar;
        Vector3 origin = MirrorsOnFairing ? SteeringPivot : Vector3.Zero;
        foreach (int side in Util.Sides)
        {
            Vector3 center = origin + MeshBuilder.Mirror(MirrorCenter, side);
            // The glass is only filled with the real road while riding.
            b.Cylinder(origin + new Vector3(side * footX, footY, footZ), center + new Vector3(side * -0.055f, -0.035f, -0.02f), 0.008f, 0.008f, 6, Palette.Tyre);
            b.Ellipsoid(center - new Vector3(0, 0, 0.055f), new(0.138f, 0.08f, 0.04f), 8, 20, housing);
            Oval(0.14f, 0.082f, 0.004f, housing);
            Oval(0.124f, 0.066f, 0.002f, new(176, 212, 232, 255));

            void Oval(float x, float y, float behind, Color color)
            {
                b.Transform = Matrix4x4.CreateScale(x, y, 1) * Matrix4x4.CreateTranslation(center - new Vector3(0, 0, behind));
                b.Cylinder(new(0, 0, -0.03f), Vector3.Zero, 1f, 1f, 28, color);
                b.Transform = Matrix4x4.Identity;
            }
        }
    }
}

/// <summary>One hand on a steering wheel.</summary>
/// <param name="Place">Measured like the parts of the steering wheel itself.</param>
/// <param name="Twist">Turns the hand so that it follows the rim, in radians.</param>
/// <param name="Elbow">Where the arm comes from, in bike coordinates. It does not move with the wheel.</param>
/// <param name="Still">Holds something next to the steering, such as the throttle of the jet.</param>
readonly record struct WheelGrip(Vector3 Place, float Twist, Vector3 Elbow, bool Still = false);

/// <summary>A motorbike, the car or the tank without its rider.</summary>
sealed class BikeModel
{
    readonly BikeType type;
    BikeShape shape;
    VehiclePaint paint;
    Mesh body, glass, barrel, handlebar, wheels, flame, horizon, brakeLights, fork;
    readonly Mesh leftMirror, rightMirror, lampOn, lampOff;
    readonly Mesh? innerMirror;
    Mesh[] cases, rollers, blurs, hotDiscs, pendulums, tracks, indicators;
    readonly Instruments instruments = new();
    /// <summary>Where the brake lights shine, if there are any. The bike has one in the middle, everybody else has two.</summary>
    Vector3[] brakeGlow = [];

    public BikeModel(BikeType type, VehiclePaint paint)
    {
        this.type = type;
        Build(paint);
        // The picture is filmed looking backwards, so each mirror shows it flipped. Both include the middle.
        leftMirror = BuildMirror(-1, 1f, 0.4f);
        rightMirror = BuildMirror(1, 0.6f, 0f);
        if (shape.InnerMirror is Vector3 inner)
        {
            var m = new MeshBuilder();
            m.PictureOval(inner, BikeShape.InnerWidth, BikeShape.InnerHeight, 28, 0.94f, 0.06f);
            innerMirror = m.Build();
        }

        lampOn = LampGlass(true, new(255, 248, 214, 255));
        lampOff = LampGlass(false, new(150, 158, 166, 255));

        Mesh LampGlass(bool on, Color color)
        {
            var m = new MeshBuilder { Glow = on };
            shape.Lamps(m, color);
            return m.Build();
        }

        Mesh BuildMirror(int side, float u0, float u1)
        {
            var m = new MeshBuilder();
            m.PictureOval(MeshBuilder.Mirror(shape.MirrorCenter, side), 0.124f, 0.066f, 28, u0, u1);
            return m.Build();
        }
    }

    [MemberNotNull(nameof(shape), nameof(paint), nameof(cases), nameof(rollers), nameof(blurs), nameof(hotDiscs), nameof(pendulums), nameof(tracks),
        nameof(indicators))]
    void Build(VehiclePaint wanted)
    {
        paint = wanted;
        shape = type.Kind switch
        {
            BikeKind.Cc600 => SportBikes.SixHundred(paint),
            BikeKind.Cc1000 => SportBikes.Thousand(paint),
            BikeKind.Tank => PoliteTank.Create(paint),
            BikeKind.Emma => SportsCoupe.Create(paint),
            BikeKind.Nussat => EstateCar.Create(paint),
            BikeKind.JetLag => FighterJet.Create(paint),
            _ => BeginnerBike.Create(paint),
        };
        body = shape.Body.Build();
        glass = shape.Glass.Build();
        barrel = shape.Barrel.Build();
        (wheels, flame, horizon) = (shape.Wheels.Build(), shape.Flame.Build(), shape.Horizon.Build());
        cases = [.. shape.Cases.Select(b => b.Build())];
        rollers = [.. shape.Rollers.Select(wheel => wheel.Shape.Build())];
        blurs = [.. shape.Rollers.Select(wheel => wheel.Blur.Build())];
        hotDiscs = [.. shape.Rollers.Select(wheel => wheel.Hot.Build())];
        pendulums = [.. shape.Pendulums.Select(thing => thing.Shape.Build())];
        tracks = [.. shape.Tracks.Select(picture => picture.Build())];
        indicators = [.. shape.Indicators.Select(b => b.Build())];
        (brakeLights, fork) = (shape.BrakeLights.Build(), shape.Fork.Build());
        if (!shape.BrakeLights.IsEmpty)
        {
            // Another one near the roof does not count.
            (Vector3 low, Vector3 high) = shape.BrakeLights.Bounds;
            var right = new Vector3(high.X * 0.8f, low.Y + MathF.Min((high.Y - low.Y) / 2f, 0.08f), high.Z + 0.05f);
            brakeGlow = high.X < 0.2f ? [right with { X = 0f }] : [MeshBuilder.Mirror(right, -1), right];
        }
        handlebar = shape.Handlebar.Build();
    }

    /// <summary>Has to be called before drawing. As long as the paint is the same, it does nothing.</summary>
    public void Paint(VehiclePaint wanted)
    {
        if (wanted == paint) return;
        foreach (Mesh old in (Mesh[])[body, glass, barrel, handlebar, wheels, flame, horizon, brakeLights, fork, .. cases, .. rollers, .. blurs, .. hotDiscs, .. pendulums,
            .. tracks, .. indicators]) Raylib.UnloadMesh(old);
        Build(wanted);
    }

    /// <summary>Places the origin in the middle of the handlebar.</summary>
    Matrix4x4 Handlebar(Matrix4x4 transform, float steer) =>
        shape.Turn(steer) * Matrix4x4.CreateTranslation(shape.SteeringPivot) * transform;

    /// <summary>Where a hand that holds the straight handlebar or steering wheel ends up when it is turned. In bike coordinates.</summary>
    public Vector3 Turned(Vector3 hand, float steer)
    {
        Matrix4x4.Invert(Handlebar(Matrix4x4.Identity, 0f), out Matrix4x4 straight);
        return Vector3.Transform(hand, straight * Handlebar(Matrix4x4.Identity, steer));
    }

    /// <summary>Where the mirror on the left (-1) or right side is.</summary>
    public Vector3 Mirror(Matrix4x4 transform, int side) =>
        Vector3.Transform(shape.SteeringPivot + (side > 0 && shape.InnerMirror is Vector3 inner ? inner : MeshBuilder.Mirror(shape.MirrorCenter, side)), transform);

    /// <summary>What <see cref="RiderModel.DrawArms"/> needs to know: where the arms are on the handlebar or the steering wheel.</summary>
    public Matrix4x4[] Arms(Matrix4x4 transform, float steer)
    {
        Matrix4x4 bar = Handlebar(transform, steer);
        if (shape.Grips.Length == 0) return [bar, bar];
        Matrix4x4 turned = Handlebar(Matrix4x4.Identity, steer), straight = Handlebar(Matrix4x4.Identity, 0f);
        return [.. shape.Grips.Select((grip, i) =>
        {
            // The arms are made for a handlebar. Each one is moved to the rim and then turned towards its elbow.
            int side = Util.Sides[i];
            Vector3 hand = new(side * 0.35f, 0.036f, 0.062f), arm = Vector3.Normalize(new(side * 0.115f, -0.286f, 0.84f));
            Vector3 place = Vector3.Transform(grip.Place, grip.Still ? straight : turned), wanted = Vector3.Normalize(grip.Elbow - place);
            Matrix4x4 twist = Matrix4x4.CreateRotationZ(grip.Twist);
            arm = Vector3.Transform(arm, twist);
            Quaternion aim = Quaternion.Normalize(new(Vector3.Cross(arm, wanted), 1f + Vector3.Dot(arm, wanted)));
            return Matrix4x4.CreateTranslation(-hand) * twist * Matrix4x4.CreateFromQuaternion(aim) * Matrix4x4.CreateTranslation(place) * transform;
        })];
    }

    /// <param name="rearView">What the mirrors show; without it they just reflect the sky.</param>
    public void Draw(Renderer r, Matrix4x4 transform, in BikeState state, Texture2D? rearView = null)
    {
        r.Draw(body, transform);
        r.Draw(state.Light ? lampOn : lampOff, transform);
        Matrix4x4 bar = Handlebar(transform, state.Steer), still = Matrix4x4.CreateTranslation(shape.SteeringPivot) * transform;
        Matrix4x4 dial = shape.DialFrame * (shape.DialOnBody ? still : bar);
        r.Draw(handlebar, bar);
        if (barrel.VertexCount > 0) r.Draw(barrel, Matrix4x4.CreateTranslation(0, 0, 0.55f * state.Recoil * state.Recoil) * transform);
        if (wheels.VertexCount > 0 && !state.Flying) r.Draw(wheels, transform);
        RideDetails live = state.Details;
        DrawWheels(r, transform, state, live);
        if (state.Brake > 0.05f && brakeLights.VertexCount > 0) r.Draw(brakeLights, transform);
        if (live.BlinkOn && indicators[live.Turning < 0 ? 0 : 1] is { VertexCount: > 0 } blinking) r.Draw(blinking, transform);
        for (int i = 0; i < pendulums.Length; i++)
        {
            Pendulum thing = shape.Pendulums[i];
            r.Draw(pendulums[i], Matrix4x4.CreateRotationX(-live.Nod * thing.Along) * Matrix4x4.CreateRotationZ(live.Swing * thing.Aside)
                * Matrix4x4.CreateTranslation(thing.Place) * (thing.OnBar ? bar : transform));
        }
        if (live.Pop > 0.05f)
            foreach (Vector3 exhaust in shape.Exhausts)
            {
                // White in the middle and orange around it, a little longer than wide.
                Matrix4x4 there = Matrix4x4.CreateTranslation(0, 0, 0.4f) * Matrix4x4.CreateScale(new Vector3(0.09f, 0.09f, 0.26f) * live.Pop)
                    * Matrix4x4.CreateTranslation(exhaust) * transform;
                r.Draw(r.Flame, Matrix4x4.CreateScale(0.55f) * there, new(255, 244, 206, 255));
                r.Draw(r.Flame, there, new(255, 140, 40, 150));
            }
        for (int i = 0; i < cases.Length; i++)
            if (cases[i].VertexCount > 0 && (i == 0 ? state.LeftCase : state.RightCase) is > 0.01f and float there)
                r.Draw(cases[i], Matrix4x4.CreateScale(there, MeshBuilder.Mirror(FighterJet.Rack, Util.Sides[i]) + new Vector3(0, 0.33f, 0)) * transform);
        if (state.Burn > 0f)
        {
            // One can see through it, so it must not hide what is drawn behind it later.
            Rlgl.DisableDepthMask();
            r.Draw(flame, Matrix4x4.CreateScale(0.8f + 0.2f * state.Burn, 0.8f + 0.2f * state.Burn, state.Burn) * Matrix4x4.CreateTranslation(shape.Nozzle) * transform);
            Rlgl.EnableDepthMask();
        }
        if (horizon.VertexCount > 0) r.Draw(horizon, Matrix4x4.CreateRotationZ(state.Bank) * Matrix4x4.CreateTranslation(shape.HorizonPlace) * dial);
        instruments.Begin(r, dial, live);
        instruments.Lamp(shape.LightIndicator, new(0.024f, 0.024f, 0.006f), state.Light ? new(70, 150, 255, 255) : new(26, 40, 66, 255));
        shape.Display(instruments, state);

        if (rearView is not Texture2D picture) return;
        Matrix4x4 mirrors = shape.MirrorsOnFairing ? still : bar;
        if (live.BlindLeft) BlindSpot(MeshBuilder.Mirror(shape.MirrorCenter, -1), 0.124f, 0.066f);
        if (live.BlindRight && shape.InnerMirror is Vector3 middle) BlindSpot(middle, BikeShape.InnerWidth, BikeShape.InnerHeight);
        else if (live.BlindRight) BlindSpot(shape.MirrorCenter, 0.124f, 0.066f);
        r.DrawTextured(leftMirror, mirrors, picture);
        r.DrawTextured(rightMirror, mirrors, picture);
        if (innerMirror is Mesh inner) r.DrawTextured(inner, mirrors, picture);

        // A small orange lamp in the lower edge of the mirror.
        void BlindSpot(Vector3 mirror, float width, float height) =>
            r.Draw(r.GlowCube, Matrix4x4.CreateScale(width * 0.42f, 0.009f, 0.004f) * Matrix4x4.CreateTranslation(mirror - new Vector3(0, height * 1.12f, -0.004f)) * mirrors,
                Palette.Orange);
    }

    /// <summary>What rolls. The body may dip in front, but the wheels stay on the road.</summary>
    void DrawWheels(Renderer r, Matrix4x4 transform, in BikeState state, RideDetails live)
    {
        Matrix4x4 turned = Matrix4x4.Identity;
        if (shape.ForkFoot is Vector3 foot)
        {
            Vector3 pivot = shape.SteeringPivot;
            turned = Matrix4x4.CreateTranslation(-pivot) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(pivot - foot), -state.Steer) * Matrix4x4.CreateTranslation(pivot);
            if (fork.VertexCount > 0) r.Draw(fork, turned * Settled(foot.Z) * transform);
        }
        // The wheels of a tank run on its tracks, and all of that dips together with it.
        double rolled = tracks.Length > 0 ? live.TracksRolled : state.Rolled;
        float blur = RideDetails.Blur(live.WheelSpeed);
        for (int i = 0; i < rollers.Length; i++)
        {
            Roller wheel = shape.Rollers[i];
            Matrix4x4 place = Matrix4x4.CreateRotationX(-(float)(rolled / wheel.Radius % Math.Tau));
            if (wheel.Steers && shape.ForkFoot == null) place *= Matrix4x4.CreateRotationY(-state.Steer);
            place *= Matrix4x4.CreateTranslation(wheel.Middle);
            if (wheel.Steers && shape.ForkFoot != null) place *= turned;
            place *= Settled(wheel.Middle.Z) * transform;
            r.Draw(rollers[i], place);
            if (live.Glow > 0.02f && hotDiscs[i].VertexCount > 0) r.Draw(hotDiscs[i], place, Util.Fade(Palette.White, live.Glow));
            if (blur > 0.02f && blurs[i].VertexCount > 0) r.Draw(blurs[i], place, Util.Fade(Palette.White, 0.82f * blur));
        }
        if (tracks.Length > 0)
        {
            double pictures = rolled / shape.TracksStep * tracks.Length;
            r.Draw(tracks[(int)(pictures % tracks.Length)], transform);
        }

        Matrix4x4 Settled(float z) => tracks.Length > 0 ? Matrix4x4.Identity : Matrix4x4.CreateTranslation(0f, Math.Clamp(z * MathF.Sin(live.Dip), -0.045f, 0.045f), 0f);
    }

    /// <summary>What shines out of the brake lights at night. Belongs between <see cref="Renderer.BeginGlow"/> and EndGlow.</summary>
    public void DrawBrakeGlow(Renderer r, Matrix4x4 transform)
    {
        foreach (Vector3 lamp in brakeGlow) r.Halo(Vector3.Transform(lamp, transform), brakeGlow.Length == 1 ? 0.6f : 0.95f, new(255, 60, 44, 255));
    }

    /// <summary>The windscreen. It is see-through, so it has to be drawn after the rider.</summary>
    public void DrawGlass(Renderer r, Matrix4x4 transform)
    {
        if (glass.VertexCount > 0) r.Draw(glass, transform);
    }
}
