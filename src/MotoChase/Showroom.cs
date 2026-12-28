using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the menu wants to see in the showroom.</summary>
enum Exhibit
{
    None,
    /// <summary>The vehicle with the rider on it.</summary>
    Ride,
    /// <summary>The vehicle alone.</summary>
    Vehicle,
    /// <summary>The rider on foot, from head to toe.</summary>
    Rider,
    /// <summary>The same rider, but only head and shoulders.</summary>
    Helmet,
}

/// <summary>
/// The dark studio behind the menu: a turntable in a pool of light on a polished floor. The camera keeps the distance
/// that suits the size of whatever stands there, so a helmet fills the picture just as well as a jet.
/// </summary>
sealed class Showroom
{
    /// <summary>A long lens makes everything look bigger and calmer than the wide one of the game.</summary>
    const float FieldOfView = 30f;
    /// <summary>How far the camera looks down, in radians.</summary>
    const float Tilt = 0.19f;
    /// <summary>Far before the start line every road is straight and level, and so is the floor of the studio.</summary>
    const double Origin = -5000;

    /// <summary>White light from the front left, a bit of grey from everywhere. No colours except those of the exhibits.</summary>
    static readonly Lighting Studio = Light(new(0.30f, 0.31f, 0.33f), new(0.56f, 0.57f, 0.60f), Vector3.Normalize(new(-0.5f, 0.72f, 0.62f)));
    /// <summary>The same light as the mirror image in the floor gets it: from below.</summary>
    static readonly Lighting Mirrored = Light(Studio.AmbientHigh, Studio.AmbientLow, Studio.SunDirection * new Vector3(1f, -1f, 1f));

    static Lighting Light(Vector3 low, Vector3 high, Vector3 direction) => new()
    {
        AmbientLow = low, AmbientHigh = high, Sun = new(0.60f, 0.59f, 0.57f), SunDirection = direction,
        Haze = Ui.Black, Horizon = Ui.Black, HillTint = Palette.White, CloudTint = Palette.White, SoftGlow = 1f, Headlight = Vector3.Zero,
    };

    /// <summary>Both have a radius of one metre and are stretched to the size of the exhibit.</summary>
    readonly Mesh floor = BuildFloor(), table = BuildTable(), shadow = BuildShadow();
    readonly Vector3[] joints = new Vector3[Rider.JointCount];

    (Exhibit Exhibit, BikeType? Bike) shown;
    float angle, frameTime;
    /// <summary>Where the camera is at the moment. It glides to the place that suits the exhibit.</summary>
    float distance, height, size;

    /// <param name="turned">How far the player has turned the exhibit, or null as long as it turns by itself.</param>
    public void Update(float? turned, float dt)
    {
        angle = (angle + (turned * 0.008f ?? dt * 0.35f)) % MathF.Tau;
        frameTime = dt;
    }

    /// <param name="room">The part of the window that is free for the exhibit.</param>
    public void Draw(Renderer renderer, Ui ui, Exhibit exhibit, Rectangle room, BikeType type, BikeModel model, RiderModel rider, Outfit outfit)
    {
        ui.Box(0, 0, ui.Width, ui.Height, Ui.Black);
        if (exhibit == Exhibit.None) return;

        bool vehicle = exhibit is Exhibit.Ride or Exhibit.Vehicle;
        // The exhibit turns, so what counts is the circle it needs.
        float radius = vehicle ? new Vector2(type.HalfWidth, type.HalfLength).Length() : exhibit == Exhibit.Rider ? 0.5f : 0.3f;
        float tall = exhibit switch
        {
            Exhibit.Ride => MathF.Max(type.Height, type.Pose[Rider.Head].Y + 0.25f),
            Exhibit.Vehicle => type.Height,
            Exhibit.Rider => Rider.Standing[Rider.Head].Y + 0.3f,
            _ => 0.72f,
        };
        float middle = exhibit == Exhibit.Helmet ? Rider.Standing[Rider.Head].Y - 0.12f : tall * 0.47f;

        var (sin, cos) = MathF.SinCos(Tilt);
        float lens = MathF.Tan(FieldOfView * MathF.PI / 360f);
        // How far away everything fits into the room. Half of the circle is closer to the camera than its middle.
        float wide = radius * 1.08f * ui.Height / (room.Width * lens), high = (tall * cos + 2f * radius * sin) / 2f * ui.Height / (room.Height * lens);
        float wanted = MathF.Max(wide, high) + radius * 0.6f;
        Glide((exhibit, vehicle ? type : null), wanted, middle, radius);

        Vector2 centre = new(room.X + room.Width / 2, room.Y + room.Height / 2);
        ui.Glow(centre.X, centre.Y - room.Height * 0.05f, MathF.Max(room.Width * 0.62f, room.Height * 0.8f), new(58, 60, 66, 255));
        // The wall behind it has stripes like the rest of the menu.
        foreach (var (from, width) in ((float, float)[])[(-0.36f, 0.24f), (0.02f, 0.09f)])
            ui.Slab(centre.X + from * room.Width, 0, width * room.Width, ui.Height, Util.Fade(Ui.White, 0.022f));

        var target = new Vector3(0f, height, 0f);
        var camera = new Camera3D
        {
            Position = target + new Vector3(0f, sin, cos) * distance, Target = target, Up = Vector3.UnitY, FovY = FieldOfView,
            Projection = CameraProjection.Perspective,
        };
        Matrix4x4 turn = Matrix4x4.CreateRotationY(angle), flipped = turn * Matrix4x4.CreateScale(1f, -1f, 1f);
        // First the mirror image below the floor. Everything is the other way round there, also what is front and back.
        Begin(Mirrored);
        Rlgl.SetCullFace(0);
        Things(flipped);
        Rlgl.SetCullFace(1);
        renderer.End();

        Begin(Studio);
        float edge = size * 1.1f + 0.12f;
        renderer.Draw(floor, Matrix4x4.CreateScale(edge));
        renderer.Draw(table, Matrix4x4.CreateScale(edge) * turn);
        renderer.Draw(shadow, Matrix4x4.CreateScale(vehicle ? new Vector3(type.HalfWidth * 1.5f, edge, type.HalfLength * 1.25f) : new(0.42f, edge, 0.36f)) * turn);
        Things(turn);
        if (vehicle) Halos(turn);
        renderer.End();
        // Below its room the floor disappears in the dark, together with everything it mirrors.
        const float soft = 70f;
        float end = room.Y + room.Height - 36f;
        ui.Fade(0, end, ui.Width, soft, Ui.Black);
        ui.Box(0, end + soft, ui.Width, ui.Height - end - soft, Ui.Black);

        void Begin(Lighting lighting)
        {
            renderer.Begin(camera, Track.Highway, Origin, lighting, headlight: null);
            // Moves the whole picture instead of the camera, so the exhibit looks the same wherever the room is.
            Matrix4x4 lensShift = Rlgl.GetMatrixProjection();
            lensShift.M13 -= 2f * centre.X / ui.Width - 1f;
            lensShift.M23 -= 1f - 2f * centre.Y / ui.Height;
            Rlgl.SetMatrixProjection(lensShift);
        }

        void Things(Matrix4x4 place)
        {
            if (vehicle) model.Draw(renderer, place, new BikeState(0f, 0f, 0f, 0, Light: true));
            if (exhibit == Exhibit.Ride) Rider.Pose(type, place, joints);
            else if (!vehicle) Rider.Stand(outfit, place, joints);
            if (exhibit != Exhibit.Vehicle) rider.Draw(renderer, joints, outfit);
            if (vehicle) model.DrawGlass(renderer, place);
        }

        void Halos(Matrix4x4 place)
        {
            Headlight lamp = Headlight.Of(place, type.Lamp with { X = 0f });
            float glare = Vector3.Dot(Vector3.Normalize(camera.Position - lamp.Position), lamp.Forward);
            if (glare <= 0f) return;
            renderer.BeginGlow();
            foreach (int side in type.Lamp.X == 0f ? (int[])[1] : Util.Sides)
                renderer.Halo(Vector3.Transform(MeshBuilder.Mirror(type.Lamp, side), place), (0.45f + 0.23f * radius) * glare, new(255, 246, 224, 255));
            renderer.EndGlow();
        }
    }

    /// <summary>Something new is there at once, but the camera still comes a bit closer and the turntable shows its best side first.</summary>
    void Glide((Exhibit, BikeType?) wanted, float far, float middle, float radius)
    {
        if (wanted != shown)
        {
            shown = wanted;
            (distance, height, size) = (far * 1.16f, middle, radius);
            angle = 2.45f;
        }
        distance = Util.Damp(distance, far, 7f, frameTime);
        height = Util.Damp(height, middle, 7f, frameTime);
        size = radius;
    }

    /// <summary>Lit from above in the middle, invisible at the edge, and always a bit see-through because it is polished.</summary>
    static Mesh BuildFloor()
    {
        (float Radius, Color Color)[] rings =
        [
            (0f, new(52, 53, 58, 206)), (0.6f, new(44, 45, 50, 208)), (1f, new(34, 35, 39, 214)), (1.4f, new(24, 25, 28, 214)), (2.1f, new(15, 15, 18, 160)),
            (3.2f, new(10, 10, 12, 0)),
        ];
        return Disc(rings, 0f);
    }

    /// <summary>What turns: a white rim and two stripes across, like those in the menu.</summary>
    static Mesh BuildTable()
    {
        var b = new MeshBuilder { Glow = true };
        Ring(b, [(0.984f, Ui.Light), (1f, Ui.Light)], 0.002f, 96);
        Color stripe = new(74, 76, 82, 255);
        Stripe(0.30f, 0.07f);
        Stripe(0.43f, 0.025f);
        return b.Build();

        // From rim to rim.
        void Stripe(float x, float width)
        {
            float a = MathF.Sqrt(0.93f - x * x), c = MathF.Sqrt(0.93f - (x + width) * (x + width));
            b.Quad(new(x, 0.002f, a), new(x + width, 0.002f, c), new(x + width, 0.002f, -c), new(x, 0.002f, -a), stripe);
        }
    }

    static Mesh BuildShadow() => Disc([(0f, new(0, 0, 0, 190)), (0.55f, new(0, 0, 0, 150)), (1f, new(0, 0, 0, 0))], 0.004f);

    static Mesh Disc((float, Color)[] rings, float y)
    {
        var b = new MeshBuilder { Glow = true };
        Ring(b, rings, y, 48);
        return b.Build();
    }

    static void Ring(MeshBuilder b, (float Radius, Color Color)[] rings, float y, int segments)
    {
        for (int ring = 0; ring + 1 < rings.Length; ring++)
            for (int i = 0; i < segments; i++)
                b.Quad(Point(ring, i), Point(ring + 1, i), Point(ring + 1, i + 1), Point(ring, i + 1),
                    rings[ring].Color, rings[ring + 1].Color, rings[ring + 1].Color, rings[ring].Color);

        Vector3 Point(int ring, int i)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / segments);
            return new(sin * rings[ring].Radius, y, cos * rings[ring].Radius);
        }
    }
}
