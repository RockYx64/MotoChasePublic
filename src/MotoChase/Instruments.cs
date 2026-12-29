using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The pen for everything that moves on the instruments: bars, lamps, needles, numbers and words. All of it glows and is
/// measured from the middle of the instruments, which look towards +Z.
/// </summary>
sealed class Instruments : IDisposable
{
    readonly Dictionary<char, Mesh> letters = [];
    readonly Dictionary<int, Mesh> shapes = [];
    readonly Dictionary<string, Mesh> words = [];
    /// <summary>Points up, is one high and one wide at its foot, and gets thinner towards its tip.</summary>
    readonly Mesh needle = BuildNeedle();
    Renderer? renderer;
    Matrix4x4 frame;

    /// <summary>What there is to show, besides the <see cref="BikeState"/>.</summary>
    public RideDetails Live { get; private set; } = RideDetails.Parked;

    /// <summary>Has to be called before drawing.</summary>
    /// <param name="dial">See <see cref="BikeShape.DialFrame"/>, already in the world.</param>
    public void Begin(Renderer r, Matrix4x4 dial, RideDetails? live = null) => (renderer, frame, Live) = (r, dial, live ?? RideDetails.Parked);

    /// <summary>From here on, everything is measured from another place, such as a second screen. Lasts until the next <see cref="Begin"/>.</summary>
    /// <param name="place">Measured like the instruments themselves.</param>
    public void MoveTo(Matrix4x4 place) => frame = place * frame;

    static Mesh BuildNeedle()
    {
        var b = new MeshBuilder { Glow = true };
        b.Frustum(Vector3.Zero, Vector2.One, new(0.3f, 1f), 1f, Palette.White);
        return b.Build();
    }

    public void Lamp(Vector3 position, Vector3 size, Color color) =>
        renderer!.Draw(renderer.GlowCube, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position) * frame, color);

    /// <summary>A bar that grows from the left to the right.</summary>
    /// <param name="left">The middle of its left end.</param>
    /// <param name="share">How much of the size it fills, from 0 to 1.</param>
    public void Bar(Vector3 left, Vector3 size, float share, Color color)
    {
        float width = size.X * Math.Clamp(share, 0f, 1f);
        if (width > 0f) Lamp(left with { X = left.X + width / 2 }, size with { X = width }, color);
    }

    /// <param name="angle">0 points upwards, positive goes to the left.</param>
    /// <param name="from">How far from the pivot it starts; below zero it sticks out on the other side.</param>
    public void Needle(Vector3 pivot, float angle, float from, float to, float width, Color color) =>
        renderer!.Draw(needle, Matrix4x4.CreateScale(width, to - from, 0.003f) * Matrix4x4.CreateTranslation(0, from, 0)
            * Matrix4x4.CreateRotationZ(angle) * Matrix4x4.CreateTranslation(pivot) * frame, color);

    /// <summary>The needle of a round scale. It rises from zero when the ride starts.</summary>
    public void Point(Gauge gauge, float value, Color color, float width = 0.007f, float to = 0.84f) =>
        Needle(gauge.At(gauge.From, 0f, 0.006f), gauge.Angle(value * Util.SmoothStep(Live.Awake)), -0.16f * gauge.Radius, to * gauge.Radius, width, color);

    /// <param name="last">The middle of the last digit. The others are to the left of it.</param>
    /// <param name="pixel">Every digit is three pixels wide and five high.</param>
    /// <param name="step">From one digit to the next.</param>
    public void Number(int number, Vector3 last, float pixel, float step, Color color)
    {
        for (int place = 0; place == 0 || number > 0; place++, number /= 10) Letter((char)('0' + number % 10), last with { X = last.X - place * step }, pixel, color);
    }

    /// <summary>One digit, or one of the letters in <see cref="VehicleModels.PixelText"/>.</summary>
    public void Letter(char letter, Vector3 middle, float pixel, Color color)
    {
        if (!letters.TryGetValue(letter, out Mesh mesh))
        {
            var b = new MeshBuilder { Glow = true };
            VehicleModels.PixelText(b, letter.ToString(), Vector3.Zero, 1f, Palette.White, 0.1f);
            letters[letter] = mesh = b.Build();
        }
        renderer!.Draw(mesh, Matrix4x4.CreateScale(pixel, pixel, 0.02f) * Matrix4x4.CreateTranslation(middle) * frame, color);
    }

    /// <summary>Anything else that glows, for example a curved bar. It only has to be put together the first time.</summary>
    /// <param name="number">Tells the shapes of one vehicle apart, for example how many parts of the bar are lit.</param>
    public void Shape(int number, Action<MeshBuilder, int> build)
    {
        if (!shapes.TryGetValue(number, out Mesh mesh))
        {
            var b = new MeshBuilder { Glow = true };
            build(b, number);
            shapes[number] = mesh = b.Build();
        }
        renderer!.Draw(mesh, frame);
    }

    /// <summary>A number with a point before its last digit.</summary>
    /// <param name="tenths">Ten times the number.</param>
    public void Decimal(int tenths, Vector3 last, float pixel, float step, Color color)
    {
        Letter((char)('0' + tenths % 10), last, pixel, color);
        Letter('.', last with { X = last.X - step * 0.62f }, pixel, color);
        Number(tenths / 10, last with { X = last.X - step * 1.24f }, pixel, step, color);
    }

    /// <summary>The time of the day outside of the game, so nobody rides until three in the morning without knowing it.</summary>
    /// <param name="middle">Where the colon is.</param>
    public void Clock(Vector3 middle, float pixel, float step, Color color)
    {
        DateTime now = DateTime.Now;
        Letter(':', middle, pixel, color);
        Pair(now.Hour, -1.8f);
        Pair(now.Minute, 0.8f);

        void Pair(int number, float at)
        {
            Letter((char)('0' + number / 10), middle with { X = middle.X + at * step }, pixel, color);
            Letter((char)('0' + number % 10), middle with { X = middle.X + (at + 1f) * step }, pixel, color);
        }
    }

    /// <summary>A whole word in one piece. Only for those that are written in the code, because it stays in memory.</summary>
    public void Word(string text, Vector3 middle, float pixel, Color color)
    {
        if (!words.TryGetValue(text, out Mesh mesh))
        {
            var b = new MeshBuilder { Glow = true };
            VehicleModels.PixelText(b, text, Vector3.Zero, 1f, Palette.White, 0.1f);
            words[text] = mesh = b.Build();
        }
        renderer!.Draw(mesh, Matrix4x4.CreateScale(pixel, pixel, 0.02f) * Matrix4x4.CreateTranslation(middle) * frame, color);
    }

    /// <summary>A colour screen: revs as a bar on top, the speed in the middle and the gear on the right.</summary>
    public void Screen(in BikeState state)
    {
        const float width = 0.196f;
        Bar(new(-width / 2, 0.041f, 0.003f), new(width, 0.013f, 0.004f), MathF.Max(state.Rpm, 0.02f), state.Rpm > 0.93f ? Palette.Red : new(120, 200, 255, 255));
        Number(Hud.Kmh(state.Speed), new(0.012f, -0.008f, 0.004f), 0.0108f, 0.044f, Palette.White);
        Number(state.Gear + 1, new(0.077f, 0.002f, 0.004f), 0.0072f, 0.03f, Palette.Orange);
    }

    public void Dispose()
    {
        foreach (Mesh mesh in (Mesh[])[.. letters.Values, .. words.Values, .. shapes.Values, needle]) Raylib.UnloadMesh(mesh);
        letters.Clear();
        words.Clear();
        shapes.Clear();
    }
}
