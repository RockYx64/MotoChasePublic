using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the rider wears. Only the player's own suit and helmet have the colours of the look.</summary>
readonly record struct Outfit(RiderLook Look, SuitKind Suit, HelmetKind Helmet);

/// <summary>
/// The rider, seen from outside and as the arms on the handlebar. The parts of the player's own clothes are white and
/// tinted with the look, everything from the shop has its own models.
/// </summary>
sealed class RiderModel
{
    readonly Mesh shell, visorFrame, visor, crest, torso, stripe, limb, ball;
    readonly Mesh[] handlebarGloves, handlebarCuffs, handlebarSleeves;
    readonly Dictionary<SuitKind, SuitModel> suits = SuitType.All.Where(t => t.Kind != SuitKind.Own).ToDictionary(t => t.Kind, t => SuitModels.Build(t.Kind));
    readonly Dictionary<HelmetKind, Mesh> helmets = HelmetType.All.Where(t => t.Kind != HelmetKind.Own).ToDictionary(t => t.Kind, t => HelmetModels.Build(t.Kind));

    public RiderModel()
    {
        shell = Make(b => b.Ellipsoid(Vector3.Zero, new(0.185f, 0.2f, 0.205f), 10, 18, Palette.White));
        visorFrame = Make(b => b.Ellipsoid(new(0, 0.015f, -0.07f), new(0.168f, 0.075f, 0.158f), 10, 26, Palette.Black));
        visor = Make(b => b.Ellipsoid(new(0, 0.03f, -0.075f), new(0.166f, 0.03f, 0.158f), 6, 26, Palette.White));
        crest = Make(b => b.Box(new(0, 0.1f, 0.03f), new(0.07f, 0.21f, 0.36f), Palette.White));
        torso = Make(b => b.Frustum(new(0, -0.12f, 0), new(0.34f, 0.26f), new(0.46f, 0.25f), 1.14f, Palette.White));
        stripe = Make(b => b.Box(new(0, 0.55f, 0), new(0.44f, 0.16f, 0.275f), Palette.White));
        limb = Make(b => b.Cylinder(Vector3.Zero, Vector3.UnitY, 1f, 0.85f, 8, Palette.White));
        ball = Make(b => b.Ellipsoid(Vector3.Zero, Vector3.One, 6, 10, Palette.White));

        // The rider's own arms as seen in first person, measured from the middle of the handlebar.
        handlebarGloves = Both((b, side) =>
        {
            b.Ellipsoid(new(side * 0.345f, 0.04f, 0.065f), new(0.062f, 0.045f, 0.055f), 6, 10, Palette.White);
            b.Ellipsoid(new(side * 0.285f, 0.025f, 0.075f), new(0.022f, 0.022f, 0.04f), 5, 8, Palette.White);
            for (int i = 0; i < 4; i++)
                b.Ellipsoid(new(side * (0.305f + i * 0.027f), 0.045f, 0.02f), new(0.015f, 0.026f, 0.026f), 4, 7, Palette.White);
        });
        handlebarCuffs = Both((b, side) =>
            b.Cylinder(new(side * 0.35f, 0.035f, 0.1f), new(side * 0.36f, 0.02f, 0.16f), 0.05f, 0.056f, 10, Palette.White));
        // Long enough that nobody sees the end when looking down in a wheelie.
        handlebarSleeves = Both((b, side) =>
            b.Cylinder(new(side * 0.36f, 0.02f, 0.16f), new(side * 0.475f, -0.266f, 1f), 0.048f, 0.09f, 10, Palette.White));

        static Mesh[] Both(Action<MeshBuilder, int> build) => [.. Util.Sides.Select(side => Make(b => build(b, side)))];

        static Mesh Make(Action<MeshBuilder> build)
        {
            var b = new MeshBuilder();
            build(b);
            return b.Build();
        }
    }

    /// <param name="handlebars">For the left and the right arm: places the origin in the middle of the handlebar.</param>
    public void DrawArms(Renderer r, ReadOnlySpan<Matrix4x4> handlebars, Outfit outfit)
    {
        SuitModel? suit = suits.GetValueOrDefault(outfit.Suit);
        for (int arm = 0; arm < handlebars.Length; arm++)
        {
            Matrix4x4 handlebar = handlebars[arm];
            if (suit != null)
            {
                r.Draw(suit.HandlebarArms[arm], handlebar);
                continue;
            }
            r.Draw(handlebarGloves[arm], handlebar, outfit.Look.ColorOf(RiderPart.Gloves));
            r.Draw(handlebarCuffs[arm], handlebar, outfit.Look.ColorOf(RiderPart.Stripes));
            r.Draw(handlebarSleeves[arm], handlebar, outfit.Look.ColorOf(RiderPart.Jacket));
        }
    }

    public void Draw(Renderer r, ReadOnlySpan<Vector3> j, Outfit outfit)
    {
        Vector3 right = j[Rider.ElbowR] - j[Rider.ElbowL] + (j[Rider.KneeR] - j[Rider.KneeL]);
        float width = outfit.Look.Build switch { RiderBuild.Slim => 0.84f, RiderBuild.Strong => 1.2f, _ => 1f };

        Matrix4x4 head = Orient(j[Rider.Head], j[Rider.Head] - j[Rider.Neck], right);
        if (helmets.TryGetValue(outfit.Helmet, out Mesh helmet)) r.Draw(helmet, head);
        else DrawOwnHelmet(r, head, outfit.Look);

        if (suits.TryGetValue(outfit.Suit, out SuitModel? suit)) DrawSuit(r, j, suit, right, width);
        else DrawOwnSuit(r, j, outfit.Look, right, width);
    }

    void DrawOwnHelmet(Renderer r, Matrix4x4 head, RiderLook look)
    {
        r.Draw(shell, head, look.ColorOf(RiderPart.Helmet));
        r.Draw(visorFrame, head);
        r.Draw(visor, head, look.ColorOf(RiderPart.Visor));
        r.Draw(crest, head, look.ColorOf(RiderPart.Crest));
    }

    void DrawOwnSuit(Renderer r, ReadOnlySpan<Vector3> j, RiderLook look, Vector3 right, float width)
    {
        Color jacket = look.ColorOf(RiderPart.Jacket), trousers = look.ColorOf(RiderPart.Trousers);
        Matrix4x4 body = Stretch(j[Rider.Pelvis], j[Rider.Neck], width, right);
        r.Draw(torso, body, jacket);
        r.Draw(stripe, body, look.ColorOf(RiderPart.Stripes));

        Bone(jacket, Rider.Neck, Rider.ElbowL, 0.075f, j);
        Bone(jacket, Rider.Neck, Rider.ElbowR, 0.075f, j);
        Bone(jacket, Rider.ElbowL, Rider.HandL, 0.062f, j);
        Bone(jacket, Rider.ElbowR, Rider.HandR, 0.062f, j);
        Bone(trousers, Rider.Pelvis, Rider.KneeL, 0.1f, j);
        Bone(trousers, Rider.Pelvis, Rider.KneeR, 0.1f, j);
        Bone(trousers, Rider.KneeL, Rider.FootL, 0.08f, j);
        Bone(trousers, Rider.KneeR, Rider.FootR, 0.08f, j);
        Ball(RiderPart.Gloves, j[Rider.HandL], 0.075f);
        Ball(RiderPart.Gloves, j[Rider.HandR], 0.075f);
        Ball(RiderPart.Boots, j[Rider.FootL], 0.11f);
        Ball(RiderPart.Boots, j[Rider.FootR], 0.11f);

        void Bone(Color color, int a, int b, float radius, ReadOnlySpan<Vector3> joints) =>
            r.Draw(limb, Stretch(joints[a], joints[b], radius * width, Vector3.UnitX), color);

        void Ball(RiderPart part, Vector3 p, float radius) =>
            r.Draw(ball, Matrix4x4.CreateScale(radius) * Matrix4x4.CreateTranslation(p), look.ColorOf(part));
    }

    static void DrawSuit(Renderer r, ReadOnlySpan<Vector3> j, SuitModel suit, Vector3 right, float width)
    {
        Part(suit.Torso, SuitModel.TorsoLength, j[Rider.Pelvis], j[Rider.Neck]);
        Part(suit.UpperArms[0], SuitModel.UpperArmLength, j[Rider.Neck], j[Rider.ElbowL]);
        Part(suit.UpperArms[1], SuitModel.UpperArmLength, j[Rider.Neck], j[Rider.ElbowR]);
        Part(suit.Forearms[0], SuitModel.ForearmLength, j[Rider.ElbowL], j[Rider.HandL]);
        Part(suit.Forearms[1], SuitModel.ForearmLength, j[Rider.ElbowR], j[Rider.HandR]);
        Part(suit.Thighs[0], SuitModel.ThighLength, j[Rider.Pelvis], j[Rider.KneeL]);
        Part(suit.Thighs[1], SuitModel.ThighLength, j[Rider.Pelvis], j[Rider.KneeR]);
        Part(suit.Shins[0], SuitModel.ShinLength, j[Rider.KneeL], j[Rider.FootL]);
        Part(suit.Shins[1], SuitModel.ShinLength, j[Rider.KneeR], j[Rider.FootR]);

        void Part(Mesh mesh, float length, Vector3 a, Vector3 b) =>
            r.Draw(mesh, Matrix4x4.CreateScale(width, Vector3.Distance(a, b) / length, width) * Orient(a, b - a, right));
    }

    /// <summary>Maps the unit y axis onto the line from a to b.</summary>
    static Matrix4x4 Stretch(Vector3 a, Vector3 b, float radius, Vector3 right)
    {
        Matrix4x4 m = Orient(a, b - a, right);
        return Matrix4x4.CreateScale(radius, Vector3.Distance(a, b), radius) * m;
    }

    /// <summary>Puts the y axis along <paramref name="up"/> and the x axis as close to <paramref name="right"/> as possible.</summary>
    public static Matrix4x4 Orient(Vector3 position, Vector3 up, Vector3 right)
    {
        Vector3 y = up.LengthSquared() > 1e-8f ? Vector3.Normalize(up) : Vector3.UnitY;
        Vector3 z = Vector3.Cross(right, y);
        if (z.LengthSquared() < 1e-6f) z = Vector3.Cross(MathF.Abs(y.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX, y);
        z = Vector3.Normalize(z);
        Vector3 x = Vector3.Cross(y, z);
        return new Matrix4x4(
            x.X, x.Y, x.Z, 0,
            y.X, y.Y, y.Z, 0,
            z.X, z.Y, z.Z, 0,
            position.X, position.Y, position.Z, 1);
    }
}

/// <summary>Joint indices of the rider.</summary>
static class Rider
{
    public const int Head = 0, Neck = 1, Pelvis = 2, ElbowL = 3, HandL = 4, ElbowR = 5, HandR = 6,
        KneeL = 7, FootL = 8, KneeR = 9, FootR = 10, JointCount = 11;

    /// <summary>On foot in the showroom, with the knees a little bent.</summary>
    public static readonly Vector3[] Standing =
    [
        new(0, 1.70f, -0.06f), new(0, 1.47f, 0f), new(0, 0.98f, 0.03f),
        new(-0.36f, 1.17f, 0.08f), new(-0.33f, 0.88f, -0.1f),
        new(0.36f, 1.17f, 0.08f), new(0.33f, 0.88f, -0.1f),
        new(-0.17f, 0.53f, -0.1f), new(-0.2f, 0.05f, 0.08f),
        new(0.17f, 0.53f, -0.1f), new(0.2f, 0.05f, 0.08f),
    ];

    /// <summary>Puts the rider onto a bike.</summary>
    public static void Pose(BikeType type, Matrix4x4 bike, Span<Vector3> joints)
    {
        for (int i = 0; i < JointCount; i++) joints[i] = Vector3.Transform(type.Pose[i], bike);
    }

    /// <summary>Puts the rider onto the floor.</summary>
    public static void Stand(Outfit outfit, Matrix4x4 place, Span<Vector3> joints)
    {
        // The player's own boots are thicker than those from the shop.
        var soles = new Vector3(0, outfit.Suit == SuitKind.Own ? 0.05f : 0f, 0);
        for (int i = 0; i < JointCount; i++) joints[i] = Vector3.Transform(Standing[i] + soles, place);
    }
}
