using System.Numerics;

namespace MotoChase;

/// <summary>Something the player can own. What costs nothing belongs to everybody.</summary>
abstract class ShopItem
{
    /// <summary>How the item is called in the save file.</summary>
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Title { get; init; }
    public required string Text { get; init; }
    public long Price { get; init; }
}

enum BikeKind { Cc200, Cc600, Cc1000, Tank, Emma, Nussat, JetLag }

/// <summary>What sort of vehicle it is. Only bikes do wheelies, only a tank has a cannon, and only a jet flies and throws suitcases.</summary>
enum BikeClass { Bike, Car, Tank, Jet }

/// <summary>What an engine sounds like.</summary>
/// <param name="Pitch">Higher means faster vibrations.</param>
/// <param name="Rumble">The deep part of the sound.</param>
/// <param name="Bite">The sharp part of the sound.</param>
/// <param name="Roar">How much of a jet engine it is: 0 has pistons, 1 only roars and whistles.</param>
readonly record struct EngineTone(float Pitch, float Rumble, float Bite, float Roar = 0f);

/// <summary>
/// Performance, size, price and riding position of whatever the player rides or drives. The bikes were here first, hence
/// the name; everything that is not said otherwise is as it is on a bike.
/// </summary>
sealed class BikeType : ShopItem
{
    public required BikeKind Kind { get; init; }
    public BikeClass Class { get; init; }
    public bool IsBike => Class == BikeClass.Bike;
    public bool HasCannon => Class == BikeClass.Tank;
    /// <summary>The key for the wheelie and the left mouse button fire something.</summary>
    public bool Shoots => Class is BikeClass.Tank or BikeClass.Jet;
    /// <summary>High above the road, where <see cref="Flight"/> replaces everything that has to do with wheels.</summary>
    public bool Flies => Class == BikeClass.Jet;
    /// <summary>How the shop calls it.</summary>
    public string Noun => Class.ToString().ToUpperInvariant();

    /// <summary>Everything that can be painted. The first part is the body.</summary>
    public required PaintJob[] Parts { get; init; }

    /// <summary>What the player should know about it, when riding for points and in free roam.</summary>
    public string PointsHint { get; init; } = "Points count double as long as you hold a wheelie.";
    public string FreeHint { get; init; } = "Hold a wheelie for as long as you like. Nobody will stop you.";

    /// <summary>In m/s.</summary>
    public required float TopSpeed { get; init; }
    /// <summary>The speed at which the world looks and sounds fast. The pictures get wider up to twice of it.</summary>
    public float FastSpeed { get; init; } = Game.FastSpeed;
    /// <summary>
    /// The share of its speed and of its way that earns points. At more than ten times the speed of a bike, a jet would
    /// otherwise fill every high score within a minute.
    /// </summary>
    public float Worth { get; init; } = 1f;
    /// <summary>How far away a pass still counts as close, compared with the ones on the road.</summary>
    public float Closeness { get; init; } = 1f;
    /// <summary>Acceleration from standstill, in m/s². It fades away towards the top speed.</summary>
    public float Power { get; init; }
    /// <summary>
    /// Instead of <see cref="Power"/>: the acceleration at full throttle for some speeds, with straight lines in between.
    /// As long as the last one is above zero, the top speed is really reached.
    /// </summary>
    public (float Speed, float Acceleration)[] Curve { get; init; } = [];
    /// <summary>How hard it brakes, in m/s².</summary>
    public required float Brakes { get; init; }
    /// <summary>How much the wind slows it down without gas.</summary>
    public float Drag { get; init; } = 0.0009f;
    /// <summary>Up to where every gear reaches, in m/s.</summary>
    public required float[] GearTop { get; init; }
    public required EngineTone Tone { get; init; }

    /// <summary>Half of the size in metres, without the mirrors.</summary>
    public float HalfWidth { get; init; } = 0.36f;
    public float HalfLength { get; init; } = 1f;
    public float Height { get; init; } = 1.1f;
    /// <summary>Distance from the middle to the wheels on one side. They can get onto gravel before the middle does.</summary>
    public float WheelX { get; init; }
    /// <summary>How fast it can move sideways, in m/s, and how quickly it answers to the steering.</summary>
    public float Agility { get; init; } = 10.5f;
    public float Response { get; init; } = 5.5f;
    /// <summary>
    /// How hard the tyres can push sideways in a bend, in m/s², and how much more of that there is for every m/s times m/s.
    /// Without this second part nobody would get around the gentlest bend at 800 km/h.
    /// </summary>
    public float Grip { get; init; } = 13f;
    public float Downforce { get; init; } = 0.0008f;
    /// <summary>How much gravel slows it down, in m/s².</summary>
    public float GravelDrag { get; init; } = 9f;
    /// <summary>How much of the lean can be seen. Below zero the body rolls a little to the outside of the curve.</summary>
    public float Roll { get; init; } = 1f;
    /// <summary>How much it staggers after a scrape.</summary>
    public float Stagger { get; init; } = 1f;
    /// <summary>How much wider the picture gets with the speed. A cockpit would cover too much of a very wide one.</summary>
    public float ViewGrowth { get; init; } = 1f;

    /// <summary>Where the rider's eyes are, in bike coordinates.</summary>
    public required Vector3 Eye { get; init; }
    /// <summary>The headlight, in bike coordinates. If it is not in the middle, there is a second one on the other side.</summary>
    public required Vector3 Lamp { get; init; }
    /// <summary>The middle of the rear wheel, in bike coordinates. The bike turns around it during a wheelie.</summary>
    public Vector3 RearAxle { get; init; } = new(0, 0.325f, 0.7f);
    /// <summary>The joints of the rider in the order given by <see cref="Rider"/>, in bike coordinates.</summary>
    public required Vector3[] Pose { get; init; }

    /// <summary>Bent over the tank, with the feet further back.</summary>
    static readonly Vector3[] SportPose =
    [
        new(0, 1.50f, -0.08f), new(0, 1.29f, 0.03f), new(0, 0.97f, 0.42f),
        new(-0.42f, 1.04f, -0.10f), new(-0.35f, 1.04f, -0.41f),
        new(0.42f, 1.04f, -0.10f), new(0.35f, 1.04f, -0.41f),
        new(-0.28f, 0.77f, 0.02f), new(-0.22f, 0.43f, 0.38f),
        new(0.28f, 0.77f, 0.02f), new(0.22f, 0.43f, 0.38f),
    ];

    public static readonly BikeType[] All =
    [
        new()
        {
            Kind = BikeKind.Cc200, Id = "200cc", Name = "200 CC", Title = "THE BEGINNER BIKE",
            Text = "Small, simple and patient. Everybody starts on this one.",
            TopSpeed = 69.5f, Power = 11f, Brakes = 15f,
            GearTop = [15f, 25f, 36f, 47f, 58f, 71f],
            Tone = new(1f, 0.7f, 1f),
            Parts = BeginnerBike.Parts,
            Eye = new(0, 1.42f, 0.25f), Lamp = new(0, 0.95f, -0.83f), RearAxle = new(0, 0.33f, 0.7f),
            Pose =
            [
                new(0, 1.56f, 0.02f), new(0, 1.33f, 0.12f), new(0, 0.92f, 0.42f),
                new(-0.42f, 1.08f, -0.08f), new(-0.35f, 1.09f, -0.43f),
                new(0.42f, 1.08f, -0.08f), new(0.35f, 1.09f, -0.43f),
                new(-0.25f, 0.74f, -0.02f), new(-0.22f, 0.4f, 0.32f),
                new(0.25f, 0.74f, -0.02f), new(0.22f, 0.4f, 0.32f),
            ],
        },
        new()
        {
            Kind = BikeKind.Cc600, Id = "600cc", Name = "600 CC", Title = "THE SPORTS BIKE",
            Text = "Pulls harder, brakes harder and screams the whole time.",
            Price = 10_000,
            TopSpeed = 83.4f, Power = 13.5f, Brakes = 17f, Grip = 14f,
            GearTop = [21f, 33f, 45f, 57f, 70f, 85.5f],
            Tone = new(1.32f, 0.45f, 1.5f),
            Parts = SportBikes.PartsOfSixHundred,
            Eye = new(0, 1.39f, 0.2f), Lamp = new(0, 0.9f, -0.93f), Pose = SportPose,
        },
        new()
        {
            Kind = BikeKind.Cc1000, Id = "1000cc", Name = "1000 CC", Title = "THE SUPERBIKE",
            Text = "The big one. At this speed every metre and every close pass is worth a lot more.",
            Price = 100_000,
            TopSpeed = 111.2f, Power = 17f, Brakes = 20f, Grip = 15f,
            GearTop = [30f, 46f, 62f, 78f, 95f, 114f],
            Tone = new(1.14f, 0.95f, 1.8f),
            Parts = SportBikes.PartsOfThousand,
            Eye = new(0, 1.39f, 0.2f), Lamp = new(0, 0.9f, -0.94f), Pose = SportPose,
        },
        new()
        {
            Kind = BikeKind.Tank, Class = BikeClass.Tank, Id = "tank", Name = "TANK YOU", Title = "THE POLITE TANK",
            Text = "Slow, wide and very polite: whoever is in the way gets a loud thank you and is gone.",
            Price = 250_000,
            PointsHint = $"Shoot whoever is in the way. Every hit is worth {Score.HitPoints} points.",
            FreeHint = "The cannon works here, too. Just for fun.",
            TopSpeed = 77.8f, Brakes = 15f,
            Curve = [(0f, 8.5f), (20f, 7.5f), (40f, 4.6f), (60f, 2.2f), (77.8f, 0.6f)],
            GearTop = [17f, 28f, 41f, 57f, 80f],
            Tone = new(0.55f, 1.5f, 1.1f),
            Parts = PoliteTank.Parts,
            HalfWidth = 1.2f, HalfLength = 2.95f, Height = 2.05f, WheelX = 0.95f,
            // Tracks do not mind gravel.
            Grip = 11f, Downforce = 0.0007f, GravelDrag = 0f, Agility = 6.8f, Response = 3.6f, Roll = -0.05f, Stagger = 0.3f, ViewGrowth = 0.8f,
            Eye = new(0, 2.55f, 0.34f), Lamp = new(0.52f, 1.12f, -1.5f),
            Pose =
            [
                new(0, 2.52f, 0.34f), new(0, 2.3f, 0.42f), new(0, 1.8f, 0.5f),
                new(-0.42f, 2.06f, 0.12f), new(-0.35f, 2.07f, -0.36f),
                new(0.42f, 2.06f, 0.12f), new(0.35f, 2.07f, -0.36f),
                new(-0.16f, 1.32f, 0.3f), new(-0.16f, 0.86f, 0.46f),
                new(0.16f, 1.32f, 0.3f), new(0.16f, 0.86f, 0.46f),
            ],
        },
        new()
        {
            Kind = BikeKind.Emma, Class = BikeClass.Car, Id = "emma", Name = "EMMA FOUR", Title = "THE INCOMPETITION",
            Text = "Eight gears, four seats and no indicators. It wins every race that nobody else knows about.",
            PointsHint = "It loves bends and needs a whole lane. It would rather have all of them.",
            FreeHint = "It loves bends and needs a whole lane. It would rather have all of them.",
            Price = 500_000, Parts = SportsCoupe.Parts,
            TopSpeed = 166.7f, Brakes = 26f, Drag = 0.0003f,
            Curve = [(0f, 18f), (30f, 19.5f), (60f, 16.5f), (84f, 11f), (110f, 4.2f), (130f, 2.3f), (150f, 1.35f), (166.7f, 0.5f)],
            GearTop = [24f, 40f, 58f, 78f, 100f, 124f, 148f, 171f], Tone = new(1.02f, 1.2f, 1.75f),
            HalfWidth = 0.96f, HalfLength = 2.4f, Height = 1.42f, WheelX = 0.8f, Grip = 17f, Downforce = 0.0012f, GravelDrag = 17f,
            Agility = 10.4f, Response = 8f, Roll = -0.045f, Stagger = 0.25f, ViewGrowth = 0.6f,
            Eye = new(-0.36f, 1.155f, -0.03f), Lamp = new(0.6f, 0.62f, -2.36f),
            Pose =
            [
                new(-0.36f, 1.06f, 0.22f), new(-0.36f, 0.85f, 0.29f), new(-0.36f, 0.4f, 0.38f),
                new(-0.67f, 0.68f, 0.08f), new(-0.54f, 0.854f, -0.5f),
                new(-0.05f, 0.68f, 0.08f), new(-0.18f, 0.854f, -0.5f),
                new(-0.5f, 0.54f, -0.18f), new(-0.46f, 0.32f, -0.66f),
                new(-0.22f, 0.54f, -0.18f), new(-0.26f, 0.32f, -0.66f),
            ],
        },
        new()
        {
            Kind = BikeKind.Nussat, Class = BikeClass.Car, Id = "nussat", Name = "NUSSAT", Title = "THE FAMILY ESTATE",
            Text = "Looks like a trip to the garden centre, goes 800 km/h. The last few hundred take patience and a free lane.",
            Price = 750_000,
            PointsHint = "A car needs a whole lane, and patience for the top speed.",
            FreeHint = "A car needs a whole lane, and patience for the top speed.",
            TopSpeed = 222.3f, Brakes = 24f, Drag = 0.0003f,
            // Up to 500 km/h it is quick, after that every single km/h has to be earned.
            Curve = [(0f, 16f), (30f, 17f), (60f, 14.5f), (90f, 11f), (112f, 6.2f), (139f, 2.7f), (167f, 1.35f), (195f, 0.88f), (222.3f, 0.45f)],
            GearTop = [38f, 64f, 98f, 138f, 181f, 228f],
            Tone = new(0.86f, 1.05f, 1.35f),
            Parts = EstateCar.Parts,
            HalfWidth = 0.92f, HalfLength = 2.36f, Height = 1.52f, WheelX = 0.78f,
            Grip = 14f, Downforce = 0.00104f, GravelDrag = 17f, Agility = 9.6f, Response = 5f, Roll = -0.07f, Stagger = 0.25f, ViewGrowth = 0.6f,
            Eye = new(-0.36f, 1.225f, -0.04f), Lamp = new(0.64f, 0.58f, -2.36f),
            Pose =
            [
                new(-0.36f, 1.15f, 0.2f), new(-0.36f, 0.94f, 0.27f), new(-0.36f, 0.48f, 0.38f),
                new(-0.68f, 0.76f, 0.06f), new(-0.52f, 0.95f, -0.5f),
                new(-0.06f, 0.76f, 0.06f), new(-0.2f, 0.95f, -0.5f),
                new(-0.5f, 0.62f, -0.16f), new(-0.46f, 0.36f, -0.6f),
                new(-0.22f, 0.62f, -0.16f), new(-0.26f, 0.36f, -0.6f),
            ],
        },
        new()
        {
            Kind = BikeKind.JetLag, Class = BikeClass.Jet, Id = "jet", Name = "JET LAG", Title = "THE SLEEPY FIGHTER",
            Text = "Flies above the road at Mach 2.7 and arrives before its own noise. Its suitcases find their way all by themselves.",
            Price = 2_000_000,
            PointsHint = $"Pass balloons and planes as closely as you can, or send them a suitcase. Every hit is worth {Score.HitPoints} points.",
            FreeHint = "The traffic you choose is up in the air, and you can send it your suitcases. The road far below always has some.",
            // 3,333 km/h. Fast up to the sound barrier, which has to be broken first. After that the last bit takes patience.
            TopSpeed = 925.83f, FastSpeed = 480f, Brakes = 48f, Drag = 0.00001f, Worth = 0.15f, Closeness = 14f,
            Curve = [(125f, 26f), (250f, 21f), (300f, 13f), (343f, 8f), (372f, 14f), (500f, 12.5f), (620f, 8.2f), (740f, 4.6f), (840f, 2.4f), (925.83f, 0.8f)],
            GearTop = [930f],
            Tone = new(1.7f, 0.9f, 0.5f, 1f),
            Parts = FighterJet.Parts,
            HalfWidth = 2.9f, HalfLength = 4.4f, Height = 3.2f, WheelX = 0.95f,
            GravelDrag = 0f, Agility = 95f, Response = 3.2f, Stagger = 0.25f, ViewGrowth = 0.75f,
            Eye = new(0, 2.5f, -1.26f), Lamp = new(0, 0.78f, -2.62f),
            Pose =
            [
                new(0, 2.5f, -1.12f), new(0, 2.28f, -1.05f), new(0, 1.82f, -0.98f),
                new(-0.36f, 2.04f, -1.22f), new(-0.4f, 2.16f, -1.6f),
                new(0.34f, 2.02f, -1.2f), new(0.05f, 2.12f, -1.62f),
                new(-0.2f, 1.86f, -1.45f), new(-0.2f, 1.45f, -1.8f),
                new(0.2f, 1.86f, -1.45f), new(0.2f, 1.45f, -1.8f),
            ],
        },
    ];

    /// <summary>Acceleration at full throttle. Only for vehicles with a <see cref="Curve"/>.</summary>
    public float PullAt(float speed)
    {
        int i = 0;
        while (i < Curve.Length - 2 && speed > Curve[i + 1].Speed) i++;
        var (from, to) = (Curve[i], Curve[i + 1]);
        return Util.Lerp(from.Acceleration, to.Acceleration, Math.Clamp((speed - from.Speed) / (to.Speed - from.Speed), 0f, 1f));
    }

    /// <summary>How hard the tyres can push sideways at a speed, in m/s².</summary>
    public float GripAt(float speed) => Grip + Downforce * speed * speed;

    /// <summary>The highest speed at which a bend can still be followed, in m/s.</summary>
    /// <param name="curvature">See <see cref="Track.Curvature"/>.</param>
    /// <param name="better">See <see cref="Track.Grip"/>.</param>
    public float BendSpeed(float curvature, float better = 1f)
    {
        float rest = MathF.Abs(curvature) - Downforce * better;
        return rest > 0f ? MathF.Min(MathF.Sqrt(Grip * better / rest), TopSpeed) : TopSpeed;
    }

    public static BikeType Of(BikeKind kind) => All[(int)kind];

    /// <summary>The gear in which the automatic gearbox rides when it comes down to this speed.</summary>
    public int GearFor(float speed)
    {
        int gear = GearTop.Length - 1;
        while (gear > 0 && speed < GearTop[gear - 1] * Bike.DownshiftAt) gear--;
        return gear;
    }
}
