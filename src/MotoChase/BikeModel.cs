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
readonly record struct BikeState(float Steer, float Speed, float Rpm, int Gear, bool Light, float Recoil = 0f, bool Flying = false, float Burn = 0f,
    float Bank = 0f, float LeftCase = 1f, float RightCase = 1f);

/// <summary>
/// The parts in which the motorbikes, the car and the tank differ. Bike coordinates: origin on the road between the
/// wheels, front towards -Z.
/// </summary>
sealed class BikeShape
{
    public readonly MeshBuilder Body = new(), Glass = new();
    /// <summary>The barrel of a cannon, which jumps back with every shot.</summary>
    public readonly MeshBuilder Barrel = new();
    /// <summary>What only a jet has: wheels that fold away, and a flame that starts at z = 0 and is one metre long.</summary>
    public readonly MeshBuilder Wheels = new(), Flame = new();
    public Vector3 Nozzle { get; init; }
    /// <summary>The suitcases under its wings, left and right. Each one leaves when it is fired.</summary>
    public readonly MeshBuilder[] Cases = [new(), new()];
    /// <summary>Its artificial horizon, and where that is on the instruments. Also means that the screen shows Mach numbers instead of gears.</summary>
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
    /// <summary>Speed in km/h at the end of the round dial, or 0 for a screen with digits.</summary>
    public float DialRange { get; init; }
    /// <summary>The blue lamp that shows that the headlight is on, in front of the instruments.</summary>
    public required Vector3 LightIndicator { get; init; }
    /// <summary>The right mirror, measured from the steering pivot.</summary>
    public required Vector3 MirrorCenter { get; init; }
    /// <summary>Mirrors on a fairing do not turn with the handlebar.</summary>
    public bool MirrorsOnFairing { get; init; }
    /// <summary>Adds the glass of the headlights in the given colour.</summary>
    public required Action<MeshBuilder, Color> Lamps { get; init; }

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

    /// <summary>A black box with a round speedometer.</summary>
    public void AddDial()
    {
        MeshBuilder b = Handlebar;
        b.Transform = DialFrame;
        b.Box(new(0, -0.005f, -0.02f), new(0.3f, 0.15f, 0.03f), Palette.Black);
        b.Cylinder(new(0, 0, -0.03f), new(0, 0, 0.004f), 0.088f, 0.088f, 24, Palette.Metal);
        b.Glow = true;
        b.Cylinder(new(0, 0, 0), new(0, 0, 0.006f), 0.079f, 0.079f, 24, new(30, 34, 46, 255));
        int marks = (int)(DialRange / 20f);
        for (int i = 0; i <= marks; i++)
        {
            float angle = Util.Lerp(2.35f, -2.35f, (float)i / marks);
            b.Transform = Matrix4x4.CreateRotationZ(angle) * DialFrame;
            b.Box(new(0, 0.066f, 0.007f), new(0.005f, i % 2 == 0 ? 0.018f : 0.01f, 0.003f), i * 13 >= marks * 10 ? Palette.Red : Palette.White);
        }
        b.Transform = DialFrame;
        b.Box(new(-0.118f, 0.03f, -0.003f), new(0.022f, 0.022f, 0.006f), Palette.Green);
        b.Box(new(0.118f, 0.03f, -0.003f), new(0.022f, 0.022f, 0.006f), Palette.Orange);
        b.Transform = Matrix4x4.Identity;
        b.Glow = false;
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
    Mesh body, glass, barrel, handlebar, wheels, flame, horizon;
    readonly Mesh leftMirror, rightMirror, needle, lampOn, lampOff;
    readonly Mesh? innerMirror;
    Mesh[] cases;
    readonly Mesh[] digits = [];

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

        var b = new MeshBuilder { Glow = true };
        b.Box(new(0, 0.026f, 0.012f), new(0.007f, 0.07f, 0.004f), Palette.Red);
        needle = b.Build();
        lampOn = LampGlass(true, new(255, 248, 214, 255));
        lampOff = LampGlass(false, new(150, 158, 166, 255));
        if (shape.DialRange > 0f) return;
        digits = [.. Enumerable.Range(0, 10).Select(digit =>
        {
            var d = new MeshBuilder { Glow = true };
            VehicleModels.PixelText(d, digit.ToString(), Vector3.Zero, 1f, Palette.White, 0.1f);
            return d.Build();
        })];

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

    [MemberNotNull(nameof(shape), nameof(paint), nameof(cases))]
    void Build(VehiclePaint wanted)
    {
        paint = wanted;
        shape = type.Kind switch
        {
            BikeKind.Cc600 => SportBikes.SixHundred(paint),
            BikeKind.Cc1000 => SportBikes.Thousand(paint),
            BikeKind.Tank => PoliteTank.Create(paint),
            BikeKind.Nussat => EstateCar.Create(paint),
            BikeKind.JetLag => FighterJet.Create(paint),
            _ => BeginnerBike.Create(paint),
        };
        body = shape.Body.Build();
        glass = shape.Glass.Build();
        barrel = shape.Barrel.Build();
        (wheels, flame, horizon) = (shape.Wheels.Build(), shape.Flame.Build(), shape.Horizon.Build());
        cases = [.. shape.Cases.Select(b => b.Build())];
        handlebar = shape.Handlebar.Build();
    }

    /// <summary>Has to be called before drawing. As long as the paint is the same, it does nothing.</summary>
    public void Paint(VehiclePaint wanted)
    {
        if (wanted == paint) return;
        foreach (Mesh old in (Mesh[])[body, glass, barrel, handlebar, wheels, flame, horizon, .. cases]) Raylib.UnloadMesh(old);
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
        Lamp(shape.LightIndicator, new(0.024f, 0.024f, 0.006f), state.Light ? new(70, 150, 255, 255) : new(26, 40, 66, 255));
        if (shape.DialRange > 0f)
        {
            float angle = Util.Lerp(2.35f, -2.35f, Math.Clamp(state.Speed * 3.6f / shape.DialRange, 0f, 1f));
            r.Draw(needle, Matrix4x4.CreateRotationZ(angle) * dial);
        }
        else DrawScreen(state);

        if (rearView is not Texture2D picture) return;
        Matrix4x4 mirrors = shape.MirrorsOnFairing ? still : bar;
        r.DrawTextured(leftMirror, mirrors, picture);
        r.DrawTextured(rightMirror, mirrors, picture);
        if (innerMirror is Mesh inner) r.DrawTextured(inner, mirrors, picture);

        void Lamp(Vector3 position, Vector3 size, Color color) =>
            r.Draw(r.GlowCube, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position) * dial, color);

        // Rev counter as a bar on top, speed in the middle, gear on the right.
        void DrawScreen(in BikeState s)
        {
            const float width = 0.196f;
            float revs = Math.Clamp(s.Rpm, 0.02f, 1f) * width;
            Lamp(new(revs / 2 - width / 2, 0.041f, 0.003f), new(revs, 0.013f, 0.004f), s.Rpm > 0.93f ? Palette.Red : new(120, 200, 255, 255));
            int kmh = Hud.Kmh(s.Speed);
            if (horizon.VertexCount > 0)
            {
                for (int place = 0; place < 4 && (place == 0 || kmh > 0); place++, kmh /= 10) Digit(kmh % 10, 0.052f - place * 0.044f, -0.008f, 0.0108f, Palette.White);
                return;
            }
            for (int place = 0; place < 3 && (place == 0 || kmh > 0); place++, kmh /= 10) Digit(kmh % 10, 0.012f - place * 0.044f, -0.008f, 0.0108f, Palette.White);
            Digit(s.Gear + 1, 0.077f, 0.002f, 0.0072f, Palette.Orange);
        }

        void Digit(int digit, float x, float y, float pixel, Color color) =>
            r.Draw(digits[digit], Matrix4x4.CreateScale(pixel, pixel, 0.02f) * Matrix4x4.CreateTranslation(x, y, 0.004f) * dial, color);
    }

    /// <summary>The windscreen. It is see-through, so it has to be drawn after the rider.</summary>
    public void DrawGlass(Renderer r, Matrix4x4 transform)
    {
        if (glass.VertexCount > 0) r.Draw(glass, transform);
    }
}
