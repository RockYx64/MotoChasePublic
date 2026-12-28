using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// A suit with gloves and boots, in metres. Every part starts at one joint of the rider and runs along +Y to the next one.
/// The right side is towards +X; +Z is the back of the torso, the front of the legs and the top of the arms.
/// </summary>
sealed class SuitModel
{
    /// <summary>How long the parts are. The bikes differ a little, so they are stretched to fit.</summary>
    public const float TorsoLength = 0.506f, UpperArmLength = 0.515f, ForearmLength = 0.335f, ThighLength = 0.53f, ShinLength = 0.49f;

    public required Mesh Torso { get; init; }
    /// <summary>First the left one, then the right one, as in <see cref="Util.Sides"/>.</summary>
    public required Mesh[] UpperArms { get; init; }
    /// <summary>With the gloves.</summary>
    public required Mesh[] Forearms { get; init; }
    public required Mesh[] Thighs { get; init; }
    /// <summary>With the boots.</summary>
    public required Mesh[] Shins { get; init; }
    /// <summary>The arms as the rider sees them, measured from the middle of the handlebar.</summary>
    public required Mesh[] HandlebarArms { get; init; }
}

/// <summary>The suits from the shop. All of them are invented.</summary>
static class SuitModels
{
    static readonly Color Black = new(40, 41, 48, 255), Rib = new(66, 68, 78, 255), Plastic = new(28, 29, 34, 255);
    static readonly Color White = new(240, 242, 246, 255), Sole = new(24, 24, 28, 255);

    static readonly Ring[] TorsoRings =
    [
        new(-0.08f, 0.1f, 0.115f, 0.14f), new(-0.01f, 0.125f, 0.15f, 0.176f), new(0.08f, 0.128f, 0.142f, 0.17f), new(0.17f, 0.128f, 0.124f, 0.166f),
        new(0.29f, 0.142f, 0.13f, 0.198f), new(0.39f, 0.138f, 0.136f, 0.226f), new(0.455f, 0.116f, 0.132f, 0.212f), new(0.5f, 0.088f, 0.106f, 0.15f),
        new(0.53f, 0.078f, 0.088f, 0.092f), new(0.56f, 0.08f, 0.088f, 0.088f),
    ];

    static readonly Ring[] UpperArmRings =
        [Round(0f, 0.062f), Round(0.1f, 0.078f), Round(0.2f, 0.092f), Round(0.28f, 0.088f), Round(0.4f, 0.071f), Round(0.5f, 0.067f), Round(0.55f, 0.05f)];

    static readonly Ring[] ThighRings =
        [Round(0f, 0.095f), Round(0.1f, 0.112f), Round(0.24f, 0.112f), Round(0.4f, 0.096f), Round(0.51f, 0.084f), Round(0.57f, 0.066f)];

    static readonly Ring[] ShinRings =
        [Round(-0.05f, 0.06f), Round(0f, 0.082f), new(0.08f, 0.088f, 0.084f, 0.082f), new(0.17f, 0.094f, 0.074f, 0.08f), new(0.32f, 0.07f, 0.058f, 0.062f), Round(0.45f, 0.05f)];

    static Ring Round(float y, float radius) => new(y, radius, radius, radius);

    /// <param name="start">In first person the sleeve goes on behind the elbow, so its end can't be seen when looking down.</param>
    static Ring[] ForearmRings(float length, Ring start) =>
    [
        start, Round(0f, 0.069f), Round(0.07f, 0.071f), Round(length * 0.55f, 0.062f), Round(length - 0.12f, 0.05f), Round(length - 0.04f, 0.042f),
    ];

    /// <summary>Paints and equips one part. The side is -1 for the left and 1 for the right; angles have to be multiplied by it.</summary>
    delegate void Part(MeshBuilder b, RoundBody body, int side);

    /// <param name="forearm">Gets the length of the arm last, because it is longer in first person.</param>
    static SuitModel Assemble(Color cloth, Action<MeshBuilder, RoundBody> torso, Part upperArm, Action<MeshBuilder, RoundBody, int, float> forearm,
        Action<MeshBuilder, int> glove, Part thigh, Part shin)
    {
        return new SuitModel
        {
            Torso = Make(b => torso(b, Cloth(b, TorsoRings, 20))),
            UpperArms = Both((b, side) => upperArm(b, Cloth(b, UpperArmRings, 12), side)),
            Forearms = Both((b, side) => Arm(b, side, SuitModel.ForearmLength, Round(-0.045f, 0.052f))),
            Thighs = Both((b, side) => thigh(b, Cloth(b, ThighRings, 14), side)),
            Shins = Both((b, side) => shin(b, Cloth(b, ShinRings, 14), side)),
            HandlebarArms = Both((b, side) =>
            {
                Vector3 elbow = new(side * 0.425f, -0.13f, 0.6f), hand = new(side * 0.35f, 0.036f, 0.062f);
                b.Transform = RiderModel.Orient(elbow, hand - elbow, Vector3.UnitX);
                Arm(b, side, Vector3.Distance(elbow, hand), Round(-0.55f, 0.1f));
            }),
        };

        void Arm(MeshBuilder b, int side, float length, Ring start)
        {
            Matrix4x4 arm = b.Transform;
            forearm(b, Cloth(b, ForearmRings(length, start), 14), side, length);
            // In the hand x still points to the right, but y points up and z back to the elbow.
            b.Transform = new Matrix4x4(1, 0, 0, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, length, 0, 1) * arm;
            glove(b, side);
            b.Transform = arm;
        }

        RoundBody Cloth(MeshBuilder b, Ring[] rings, int columns)
        {
            var body = new RoundBody(b, rings);
            body.Skin(2, columns, (_, _) => cloth);
            return body;
        }

        static Mesh Make(Action<MeshBuilder> build)
        {
            var b = new MeshBuilder();
            build(b);
            return b.Build();
        }

        static Mesh[] Both(Action<MeshBuilder, int> build) => [.. Util.Sides.Select(side => Make(b => build(b, side)))];
    }

    public static SuitModel Build(SuitKind kind) => kind switch
    {
        SuitKind.Bratwurst => Bratwurst(),
        SuitKind.Alpacastars => Alpacastars(),
        SuitKind.Bolognese => Bolognese(),
        _ => AllBlack(),
    };

    /// <summary>The cheap one, in black, neon green and white: straight panels, a small hump and simple boots over the suit.</summary>
    static SuitModel Bratwurst()
    {
        Color green = new(150, 226, 32, 255);
        return Assemble(Black,
            (b, body) =>
            {
                body.Band([(0, 0.35f, 0.5f), (70, 0.33f, 0.5f), (120, 0.36f, 0.49f), (180, 0.36f, 0.49f)], green);
                body.Band([(0, 0.315f, 0.34f), (70, 0.295f, 0.32f), (120, 0.325f, 0.35f), (180, 0.325f, 0.35f)], White);
                body.Band([(62, 0.02f, 0.26f), (112, 0.02f, 0.28f)], green);
                Hump(b, green, 0.075f, 0.075f, 0.3f, 0.52f).Band([(158, 0.32f, 0.5f), (202, 0.32f, 0.5f)], Black, side: 1);
                Ribs(body, 0.09f, 0.2f, 4, 132, 228, 1, Black, Rib);
            },
            (b, arm, side) =>
            {
                arm.Band([(60, 0.12f, 0.42f), (170, 0.12f, 0.42f)], green, side: side);
                arm.Band([(40, 0.435f, 0.465f), (200, 0.435f, 0.465f)], White, side: side);
                Cup(arm, side * 128f, 0.25f, 0.05f, 0.062f, 0.022f, Plastic);
            },
            (b, arm, side, length) =>
            {
                arm.Band([(70, 0.05f, length - 0.17f), (190, 0.05f, length - 0.17f)], green, side: side);
                arm.Band([(40, length - 0.165f, length - 0.145f), (250, length - 0.165f, length - 0.145f)], White, side: side);
                Gauntlet(b, length, 0.14f, Black, green);
            },
            (b, side) => Glove(b, side, Black, green, White),
            (b, leg, side) =>
            {
                leg.Band([(55, 0.06f, 0.4f), (125, 0.06f, 0.46f)], green, side: side);
                leg.Band([(125, 0.06f, 0.46f), (137, 0.06f, 0.46f)], White, side: side);
                Ribs(leg, 0.4f, 0.5f, 4, 140, 235, side, Black, Rib);
            },
            (b, leg, side) =>
            {
                leg.Band([(120, 0.02f, 0.2f), (200, 0.02f, 0.2f)], green, side: side);
                KneeSlider(leg, side, White, green);
                Boot(b, side, Plastic, Rib, green, overSuit: true);
            });
    }

    /// <summary>The one in the middle, in black and bright red: big ribbed stretch panels, a hump with cooling ribs and white boots.</summary>
    static SuitModel Alpacastars()
    {
        Color red = new(255, 58, 36, 255);
        return Assemble(Black,
            (b, body) =>
            {
                // Red flanks that get wider towards the chest and the shoulders.
                body.Band([(26, 0.4f, 0.49f), (60, 0.2f, 0.48f), (100, 0.04f, 0.45f), (128, 0.1f, 0.3f)], red);
                body.Band([(0, 0.27f, 0.3f), (26, 0.32f, 0.37f), (60, 0.14f, 0.18f), (100, -0.02f, 0.02f)], White);
                Ribs(body, 0.06f, 0.24f, 7, 134, 226, 1, Black, Rib);
                RoundBody hump = Hump(b, Plastic, 0.09f, 0.11f, 0.24f, 0.56f);
                foreach (float y in (float[])[0.32f, 0.37f, 0.42f]) hump.Band([(120, y - 0.03f, y - 0.008f), (160, y, y + 0.022f), (180, y + 0.01f, y + 0.032f)], red);
                hump.Band([(110, 0.49f, 0.525f), (180, 0.49f, 0.53f)], White);
            },
            (b, arm, side) =>
            {
                arm.Band([(20, 0.3f, 0.33f), (90, 0.2f, 0.42f), (150, 0.12f, 0.36f), (230, 0.16f, 0.2f)], red, side: side);
                Ribs(arm, 0.42f, 0.5f, 4, 0, 360, side, Black, Rib);
                Cup(arm, side * 128f, 0.25f, 0.056f, 0.072f, 0.03f, Plastic);
                Cup(arm, side * 128f, 0.25f, 0.034f, 0.046f, 0.042f, White);
            },
            (b, arm, side, length) =>
            {
                arm.Band([(60, 0.08f, length - 0.2f), (130, 0.12f, length - 0.16f), (215, length - 0.2f, length - 0.17f)], red, side: side);
                arm.Band([(130, 0.07f, 0.1f), (215, length - 0.24f, length - 0.21f)], White, side: side);
                Ribs(arm, 0.02f, 0.1f, 4, 185, 330, side, Black, Rib);
                Cup(arm, side * 60f, 0.02f, 0.04f, 0.06f, 0.026f, White);
                Gauntlet(b, length, 0.15f, White, red);
            },
            (b, side) => Glove(b, side, Black, White, red),
            (b, leg, side) =>
            {
                leg.Band([(60, 0.04f, 0.2f), (100, 0.04f, 0.34f), (140, 0.1f, 0.42f), (185, 0.3f, 0.36f)], red, side: side);
                leg.Band([(100, 0.36f, 0.385f), (140, 0.44f, 0.465f), (185, 0.38f, 0.405f)], White, side: side);
                Ribs(leg, 0.42f, 0.53f, 5, 150, 250, side, Black, Rib);
            },
            (b, leg, side) =>
            {
                leg.Band([(150, 0.02f, 0.22f), (215, 0.02f, 0.22f)], red, side: side);
                KneeSlider(leg, side, red, White);
                Boot(b, side, White, Plastic, red, overSuit: true);
            });
    }

    /// <summary>
    /// The expensive one, in white, black and red: metal dinner plates on all corners, a long aerodynamic hump and slim
    /// boots that are worn inside the suit.
    /// </summary>
    static SuitModel Bolognese()
    {
        Color red = new(218, 28, 38, 255), titanium = new(174, 178, 188, 255);
        return Assemble(White,
            (b, body) =>
            {
                body.Band([(78, -0.06f, 0.3f), (108, -0.06f, 0.4f), (126, 0.0f, 0.3f)], Black);
                body.Band([(70, -0.06f, 0.29f), (78, -0.06f, 0.3f)], red);
                body.Band([(0, 0.3f, 0.36f), (40, 0.34f, 0.4f), (72, 0.42f, 0.47f)], Black);
                body.Band([(0, 0.275f, 0.29f), (40, 0.315f, 0.33f), (72, 0.395f, 0.41f)], red);
                Ribs(body, 0.04f, 0.2f, 6, 146, 214, 1, Black, Rib);
                body.Band([(0, 0.52f, 0.556f), (180, 0.52f, 0.556f)], Black);
                RoundBody hump = Hump(b, White, 0.1f, 0.145f, 0.17f, 0.6f);
                hump.Band([(161, 0.24f, 0.585f), (199, 0.24f, 0.585f)], Black, side: 1);
                hump.Band([(150, 0.24f, 0.57f), (159, 0.24f, 0.58f)], red);
                // Air inlets at the top of the hump.
                hump.Band([(104, 0.46f, 0.5f), (132, 0.47f, 0.53f)], Plastic);
            },
            (b, arm, side) =>
            {
                arm.Band([(10, 0.1f, 0.5f), (62, 0.1f, 0.5f)], Black, side: side);
                arm.Band([(62, 0.3f, 0.5f), (74, 0.33f, 0.5f)], red, side: side);
                arm.Band([(190, 0.4f, 0.44f), (74, 0.4f, 0.44f)], Black, side: side);
                DinnerPlate(arm, side * 126f, 0.25f, 0.066f, titanium, red);
            },
            (b, arm, side, length) =>
            {
                arm.Band([(140, 0.08f, length - 0.15f), (178, 0.11f, length - 0.15f)], Black, side: side);
                arm.Band([(178, 0.11f, length - 0.15f), (190, 0.12f, length - 0.15f)], red, side: side);
                Ribs(arm, 0.02f, 0.13f, 5, 215, 330, side, Black, Rib);
                DinnerPlate(arm, side * 60f, 0.02f, 0.05f, titanium, red);
                Gauntlet(b, length, 0.15f, Black, red);
            },
            (b, side) => Glove(b, side, White, titanium, Black),
            (b, leg, side) =>
            {
                leg.Band([(-60, 0.04f, 0.42f), (30, 0.04f, 0.42f)], Black, side: side);
                leg.Band([(70, 0.1f, 0.2f), (95, 0.06f, 0.36f), (125, 0.2f, 0.42f)], red, side: side);
                leg.Band([(95, 0.38f, 0.42f), (125, 0.44f, 0.48f)], Black, side: side);
                Ribs(leg, 0.43f, 0.53f, 5, 150, 250, side, Black, Rib);
            },
            (b, leg, side) =>
            {
                leg.Band([(-70, 0.04f, 0.4f), (40, 0.04f, 0.4f)], Black, side: side);
                leg.Band([(40, 0.14f, 0.4f), (54, 0.16f, 0.4f)], red, side: side);
                KneeSlider(leg, side, Plastic, red);
                DinnerPlate(leg, side * 176f, 0.03f, 0.054f, titanium, red);
                Boot(b, side, Plastic, titanium, red, overSuit: false);
            });
    }

    /// <summary>Not a single colour, only different kinds of black.</summary>
    static SuitModel AllBlack()
    {
        Color matt = new(32, 33, 38, 255), gloss = new(20, 20, 24, 255), rib = new(46, 48, 55, 255);
        return Assemble(matt,
            (b, body) =>
            {
                body.Band([(66, 0f, 0.3f), (112, 0f, 0.4f)], gloss);
                body.Band([(0, 0.34f, 0.35f), (66, 0.34f, 0.35f), (112, 0.42f, 0.43f), (180, 0.42f, 0.43f)], rib);
                Ribs(body, 0.05f, 0.22f, 6, 136, 224, 1, matt, rib);
                Hump(b, matt, 0.09f, 0.115f, 0.24f, 0.57f).Band([(160, 0.28f, 0.55f), (200, 0.28f, 0.55f)], gloss, side: 1);
            },
            (b, arm, side) =>
            {
                arm.Band([(20, 0.14f, 0.44f), (80, 0.14f, 0.44f)], gloss, side: side);
                Ribs(arm, 0.42f, 0.5f, 4, 0, 360, side, matt, rib);
                Cup(arm, side * 128f, 0.25f, 0.056f, 0.072f, 0.028f, gloss);
            },
            (b, arm, side, length) =>
            {
                arm.Band([(120, 0.1f, length - 0.16f), (175, 0.1f, length - 0.16f)], gloss, side: side);
                Ribs(arm, 0.02f, 0.12f, 5, 190, 330, side, matt, rib);
                Cup(arm, side * 60f, 0.02f, 0.04f, 0.06f, 0.024f, gloss);
                Gauntlet(b, length, 0.15f, matt, rib);
            },
            (b, side) => Glove(b, side, matt, gloss, rib),
            (b, leg, side) =>
            {
                leg.Band([(60, 0.05f, 0.4f), (115, 0.05f, 0.44f)], gloss, side: side);
                Ribs(leg, 0.42f, 0.53f, 5, 150, 250, side, matt, rib);
            },
            (b, leg, side) =>
            {
                KneeSlider(leg, side, gloss, rib);
                Boot(b, side, gloss, rib, matt, overSuit: true);
            });
    }

    /// <summary>The bulge behind the neck that guides the wind from the helmet to the back. Returns it for more paint.</summary>
    static RoundBody Hump(MeshBuilder b, Color color, float width, float height, float from, float to)
    {
        // It grows out of the back, which is a little less than 0.14 away from the middle.
        float length = to - from;
        var hump = new RoundBody(b,
        [
            new(from, 0f, 0.1f, width * 0.6f), new(from + length * 0.3f, 0f, 0.13f + height * 0.42f, width * 0.95f),
            new(from + length * 0.62f, 0f, 0.13f + height * 0.85f, width * 1.05f), new(from + length * 0.85f, 0f, 0.13f + height, width * 0.95f),
            new(to, 0f, 0.1f + height * 0.85f, width * 0.62f),
        ]);
        hump.Skin(2, 20, (_, _) => color);
        return hump;
    }

    /// <summary>Stretch material with folds across.</summary>
    static void Ribs(RoundBody body, float from, float to, int count, float angle0, float angle1, int side, Color valley, Color ridge)
    {
        float step = (to - from) / count;
        body.Band([(angle0, from, to), (angle1, from, to)], valley, 0.004f, side);
        for (int i = 0; i < count; i++) body.Band([(angle0, from + step * (i + 0.25f), from + step * (i + 0.75f)), (angle1, from + step * (i + 0.25f), from + step * (i + 0.75f))], ridge, 0.009f, side);
    }

    /// <summary>A round protector made of plastic.</summary>
    static void Cup(RoundBody body, float angle, float y, float width, float height, float depth, Color color) =>
        body.Mount(angle, y, 0f, b => b.Ellipsoid(Vector3.Zero, new(width, height, depth), 8, 12, color));

    /// <summary>A protector in the shape of a dinner plate, with some sauce in the middle.</summary>
    static void DinnerPlate(RoundBody body, float angle, float y, float radius, Color metal, Color sauce) => body.Mount(angle, y, -0.004f, b =>
    {
        b.Cylinder(new(0, 0, -0.02f), new(0, 0, 0.02f), radius * 0.8f, radius * 1.1f, 18, metal);
        b.Cylinder(new(0, 0, 0.02f), new(0, 0, 0.022f), radius * 0.78f, radius * 0.74f, 18, Util.Mix(metal, Plastic, 0.35f));
        b.Ellipsoid(new(0, 0, 0.022f), new(radius * 0.5f, radius * 0.42f, 0.012f), 6, 10, sauce);
    });

    /// <summary>The puck on the outside of the knee that is meant to touch the road.</summary>
    static void KneeSlider(RoundBody shin, int side, Color color, Color middle) => shin.Mount(side * 112f, 0.045f, -0.004f, b =>
    {
        b.Transform = Matrix4x4.CreateScale(1f, 1.3f, 1f) * b.Transform;
        b.Cylinder(Vector3.Zero, new(0, 0, 0.026f), 0.055f, 0.046f, 10, color);
        b.Cylinder(new(0, 0, 0.02f), new(0, 0, 0.03f), 0.026f, 0.024f, 10, middle);
    });

    /// <summary>The wide end of a glove with its strap, worn over the sleeve.</summary>
    static void Gauntlet(MeshBuilder b, float length, float reach, Color color, Color strap)
    {
        var cuff = new RoundBody(b,
            [Round(length - reach, 0.063f), Round(length - reach * 0.7f, 0.061f), Round(length - 0.06f, 0.05f), Round(length - 0.025f, 0.044f)]);
        cuff.Skin(2, 14, (_, _) => color);
        cuff.Band([(0, length - reach + 0.03f, length - reach + 0.056f), (180, length - reach + 0.03f, length - reach + 0.056f)], strap, 0.005f);
    }

    /// <summary>A hand around the grip. The origin is the middle of the grip, x points to the right, y up and z back.</summary>
    static void Glove(MeshBuilder b, int side, Color leather, Color armour, Color accent)
    {
        b.Ellipsoid(new(side * -0.004f, 0.008f, 0.012f), new(0.06f, 0.044f, 0.05f), 7, 12, leather);
        // Thumb below the grip.
        b.Ellipsoid(new(side * -0.062f, -0.01f, 0.014f), new(0.02f, 0.021f, 0.038f), 5, 8, leather);
        for (int i = 0; i < 4; i++)
        {
            float x = side * (-0.042f + i * 0.027f), reach = i is 1 or 2 ? 0.004f : 0f;
            b.Ellipsoid(new(x, 0.012f, -0.036f - reach), new(0.0142f, 0.024f, 0.027f), 5, 8, leather);
            b.Ellipsoid(new(x, -0.014f, -0.044f - reach), new(0.013f, 0.02f, 0.016f), 4, 7, leather);
            b.Ellipsoid(new(x, 0.031f, -0.03f - reach), new(0.0105f, 0.0075f, 0.017f), 4, 7, accent);
        }
        // Hard shell over the knuckles and a small one on the side of the hand.
        b.Ellipsoid(new(side * -0.001f, 0.043f, -0.004f), new(0.05f, 0.015f, 0.017f), 6, 12, armour);
        b.Ellipsoid(new(side * -0.004f, 0.046f, 0.03f), new(0.03f, 0.008f, 0.013f), 5, 10, accent);
        b.Ellipsoid(new(side * 0.054f, 0.004f, 0.012f), new(0.012f, 0.02f, 0.028f), 5, 8, armour);
    }

    /// <summary>The boot at the end of the shin.</summary>
    /// <param name="overSuit">With a shaft around the suit instead of below it.</param>
    static void Boot(MeshBuilder b, int side, Color color, Color guard, Color accent, bool overSuit)
    {
        const float ankle = SuitModel.ShinLength - 0.045f;
        if (overSuit)
        {
            var shaft = new RoundBody(b,
            [
                new(ankle - 0.215f, 0.094f, 0.077f, 0.083f), new(ankle - 0.19f, 0.093f, 0.076f, 0.082f), new(ankle - 0.09f, 0.078f, 0.066f, 0.069f), new(ankle, 0.066f, 0.06f, 0.057f), Round(ankle + 0.03f, 0.045f),
            ]);
            shaft.Skin(2, 14, (_, _) => color);
            shaft.Band([(118, ankle - 0.19f, ankle - 0.02f), (242, ankle - 0.19f, ankle - 0.02f)], guard, 0.007f, 1);
            shaft.Band([(0, ankle - 0.212f, ankle - 0.196f), (180, ankle - 0.212f, ankle - 0.196f)], accent, 0.005f);
            shaft.Band([(30, ankle - 0.13f, ankle - 0.03f), (75, ankle - 0.15f, ankle - 0.01f)], accent, 0.006f, side);
        }
        else
        {
            new RoundBody(b, [Round(ankle - 0.07f, 0.055f), Round(ankle - 0.05f, 0.06f), Round(ankle, 0.055f), Round(ankle + 0.03f, 0.045f)]).Skin(1, 14, (_, _) => color);
        }
        // The hinge at the ankle.
        foreach (int s in Util.Sides) b.Cylinder(new(0, ankle, 0), new(s * 0.064f, ankle, 0), 0.034f, 0.028f, 10, guard);

        // The foot points a little upwards from the shin: y runs from the heel to the toes, z up.
        (float sin, float cos) = MathF.SinCos(0.42f);
        Matrix4x4 outer = b.Transform;
        b.Transform = new Matrix4x4(1, 0, 0, 0, 0, -sin, cos, 0, 0, -cos, -sin, 0, 0, ankle + 0.035f, 0.012f, 1) * outer;
        var foot = new RoundBody(b,
        [
            new(-0.095f, 0.025f, 0.04f, 0.025f), new(-0.07f, 0.034f, 0.075f, 0.044f), new(0f, 0.034f, 0.082f, 0.05f), new(0.07f, 0.034f, 0.058f, 0.052f), new(0.14f, 0.032f, 0.036f, 0.046f), new(0.178f, 0.018f, 0.014f, 0.022f),
        ]);
        foot.Skin(2, 14, (angle, _) => angle < 50f ? Sole : color);
        b.Box(new(0, 0.035f, -0.036f), new(0.086f, 0.25f, 0.014f), Sole);
        b.Box(new(0, -0.062f, -0.046f), new(0.074f, 0.055f, 0.022f), Sole);
        foot.Band([(74, 0.09f, 0.16f), (108, 0.08f, 0.16f)], guard, 0.006f, side);
        foot.Band([(140, 0.02f, 0.05f), (220, 0.02f, 0.05f)], accent, 0.005f, 1);
        b.Transform = outer;
    }
}
