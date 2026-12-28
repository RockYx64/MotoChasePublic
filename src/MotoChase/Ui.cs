using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// Everything flat on the screen: text and slanted shapes in black, white and grey. All sizes are given for a
/// 900 pixel high window and scale with it.
/// </summary>
sealed class Ui
{
    /// <summary>How far slanted things lean to the right, per unit of height.</summary>
    public const float Slant = 0.24f;

    public static readonly Color White = new(255, 255, 255, 255);
    public static readonly Color Light = new(196, 198, 202, 255);
    public static readonly Color Grey = new(134, 137, 143, 255);
    public static readonly Color Dark = new(46, 47, 51, 255);
    public static readonly Color Black = new(10, 10, 12, 255);

    /// <summary>Fonts that are part of Windows, best one first.</summary>
    static readonly string[] FontFiles = ["bahnschrift.ttf", "seguisb.ttf", "arialbd.ttf"];
    /// <summary>English plus the special letters found on western keyboards.</summary>
    static readonly int[] Characters = [.. Enumerable.Range(32, 95), .. Enumerable.Range(160, 96)];

    readonly string? fontFile;
    readonly Dictionary<int, Font> fonts = [];
    float scale = 1f;

    /// <summary>Size of the window in our own units.</summary>
    public float Width { get; private set; }
    public float Height { get; private set; }

    public Ui()
    {
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        fontFile = FontFiles.Select(f => Path.Combine(folder, f)).FirstOrDefault(File.Exists);
    }

    public void Begin(int width, int height)
    {
        float s = MathF.Min(height / 900f, width / 1200f);
        if (s != scale)
        {
            // Letters are only really sharp if they were made for exactly this size.
            foreach (Font font in fonts.Values) Raylib.UnloadFont(font);
            fonts.Clear();
            scale = s;
        }
        (Width, Height) = (width / s, height / s);
    }

    public Vector2 FromPixels(Vector2 p) => p / scale;

    public Vector2 ToPixels(Vector2 p) => p * scale;

    Font FontOf(float size)
    {
        int pixels = Math.Max(6, (int)MathF.Round(size * scale));
        if (fonts.TryGetValue(pixels, out Font font)) return font;
        if (fontFile == null) return Raylib.GetFontDefault();
        font = Raylib.LoadFontEx(fontFile, pixels, Characters, Characters.Length);
        Raylib.SetTextureFilter(font.Texture, TextureFilter.Bilinear);
        return fonts[pixels] = font;
    }

    public float Measure(string text, float size, float spacing = 0f) =>
        Raylib.MeasureTextEx(FontOf(size), text, MathF.Round(size * scale), spacing * scale).X / scale;

    /// <summary>The size in which a text fits into the width, but never more than the size that is wanted.</summary>
    public float Fit(string text, float size, float width, float spacing = 0f)
    {
        float needed = Measure(text, size, spacing);
        // Whole steps, because every size needs its own letters.
        return needed <= width ? size : MathF.Max(10f, MathF.Floor(size * width / needed));
    }

    /// <param name="y">Middle of the capital letters.</param>
    /// <param name="anchor">0 = x is the left edge, 0.5 = the centre, 1 = the right edge.</param>
    public void Text(string text, float x, float y, float size, Color color, float anchor = 0f, float spacing = 0f) =>
        Write(text, x, y, size, color, anchor, spacing, 0f, 0f);

    /// <summary>Bold and leaning forward, for everything that should look fast.</summary>
    public void Fast(string text, float x, float y, float size, Color color, float anchor = 0f, float spacing = 0f) =>
        Write(text, x, y, size, color, anchor, spacing, Slant, 0.022f);

    void Write(string text, float x, float y, float size, Color color, float anchor, float spacing, float slant, float bold)
    {
        const float capitalMiddle = 0.43f;
        Font font = FontOf(size);
        float pixels = MathF.Round(size * scale);
        float left = x * scale - Raylib.MeasureTextEx(font, text, pixels, spacing * scale).X * anchor, middle = y * scale;
        var at = new Vector2(MathF.Round(left), MathF.Round(middle - pixels * capitalMiddle));
        if (slant == 0f)
        {
            Raylib.DrawTextEx(font, text, at, pixels, spacing * scale, color);
            return;
        }
        Lean(slant, middle);
        for (int i = -1; i <= 1; i++) Raylib.DrawTextEx(font, text, at + new Vector2(i * bold * pixels, 0), pixels, spacing * scale, color);
        Rlgl.PopMatrix();
    }

    /// <summary>Until the matrix is popped, everything leans to the right around this height.</summary>
    static unsafe void Lean(float slant, float middle)
    {
        Rlgl.PushMatrix();
        float* shear = stackalloc float[16] { 1, 0, 0, 0, -slant, 1, 0, 0, 0, 0, 1, 0, slant * middle, 0, 0, 1 };
        Rlgl.MultMatrixf(shear);
    }

    /// <summary>What a render texture shows, the wrong way round like in a mirror, in the shape of a <see cref="Slab"/>.</summary>
    public void Reflection(Texture2D picture, float x, float y, float w, float h)
    {
        Lean(Slant, (y + h / 2) * scale);
        Raylib.DrawTexturePro(picture, new Rectangle(0, 0, -picture.Width, -picture.Height), new Rectangle(x * scale, y * scale, w * scale, h * scale),
            Vector2.Zero, 0f, White);
        Rlgl.PopMatrix();
    }

    /// <summary>Text with line breaks where the width runs out. Returns the y of the line after it.</summary>
    public float Paragraph(string text, float x, float y, float width, float size, Color color)
    {
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Measure(longer, size) > width)
            {
                Text(line, x, y, size, color);
                y += size * 1.42f;
                longer = word;
            }
            line = longer;
        }
        Text(line, x, y, size, color);
        return y + size * 1.42f;
    }

    /// <summary>A small key with its name on it. Returns the width.</summary>
    public float KeyCap(string name, float x, float y, float alpha = 1f)
    {
        const float size = 18f, height = 30f;
        float w = MathF.Max(height, Measure(name, size) + 18f);
        Slab(x, y - height / 2, w, height, Util.Fade(Light, alpha));
        Slab(x + 1.5f, y - height / 2 + 1.5f, w - 3f, height - 3f, Util.Fade(Black, alpha));
        Text(name, x + w / 2, y, size, Util.Fade(White, alpha), 0.5f);
        return w;
    }

    /// <summary>Keys followed by what they do. Returns the x where the next one can start.</summary>
    public float KeyHint(string action, string[] keys, float x, float y, float alpha = 1f)
    {
        foreach (string key in keys) x += KeyCap(key, x, y, alpha) + 6f;
        Text(action, x + 6f, y, 20f, Util.Fade(Light, alpha));
        return x + 6f + Measure(action, 20f) + 30f;
    }

    /// <summary>A filled box whose left and right edges lean forward.</summary>
    public void Slab(float x, float y, float w, float h, Color color)
    {
        float s = Slant * h / 2;
        Convex([new(x + s, y), new(x + w + s, y), new(x + w - s, y + h), new(x - s, y + h)], color);
    }

    /// <summary>The outline of a <see cref="Slab"/>.</summary>
    public void Frame(float x, float y, float w, float h, float line, Color color)
    {
        Slab(x + Slant * (h - line) / 2, y, w, line, color);
        Slab(x - Slant * (h - line) / 2, y + h - line, w, line, color);
        Slab(x, y, line, h, color);
        Slab(x + w - line, y, line, h, color);
    }

    public void Box(float x, float y, float w, float h, Color color) => Convex([new(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h)], color);

    public void Disc(float x, float y, float radius, Color color) => Raylib.DrawCircleSector(new Vector2(x, y) * scale, radius * scale, 0f, 360f, 40, color);

    /// <summary>A soft light that fades away towards its edge.</summary>
    public void Glow(float x, float y, float radius, Color color) => Raylib.DrawCircleGradient(new Vector2(x, y) * scale, radius * scale, color, Util.Fade(color, 0f));

    /// <summary>A box that is invisible at the top and gets its full colour towards the bottom.</summary>
    public void Fade(float x, float y, float w, float h, Color color) =>
        Raylib.DrawRectangleGradientEx(new Rectangle(x * scale, y * scale, w * scale, h * scale), Util.Fade(color, 0f), color, color, Util.Fade(color, 0f));

    /// <summary>The headlight sign known from every dashboard: a lamp that shines to the left.</summary>
    public void LampSymbol(float x, float y, float size, Color color, bool beams)
    {
        float r = size * 0.45f;
        Raylib.DrawCircleSector(new Vector2(x, y) * scale, r * scale, -90f, 90f, 20, color);
        if (!beams) return;
        for (int i = -1; i <= 1; i++) Slab(x - r * 1.75f, y + i * r * 0.68f - size * 0.05f, r * 1.3f, size * 0.1f, color);
    }

    /// <summary>Until <see cref="EndClip"/>, nothing outside this box is drawn.</summary>
    public void BeginClip(float x, float y, float w, float h) =>
        Raylib.BeginScissorMode((int)(x * scale), (int)(y * scale), (int)(w * scale), (int)(h * scale));

    public void EndClip() => Raylib.EndScissorMode();

    public void RoundBox(float x, float y, float w, float h, float roundness, Color color) =>
        Raylib.DrawRectangleRounded(new Rectangle(x * scale, y * scale, w * scale, h * scale), roundness, 10, color);

    public void Line(Vector2 a, Vector2 b, float width, Color color) => Raylib.DrawLineEx(a * scale, b * scale, width * scale, color);

    /// <summary>Fills a shape without dents. The corners may go round either way.</summary>
    public void Convex(ReadOnlySpan<Vector2> corners, Color color)
    {
        float area = 0f;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 a = corners[i], b = corners[(i + 1) % corners.Length];
            area += a.X * b.Y - b.X * a.Y;
        }
        // raylib only shows triangles whose corners go counter-clockwise.
        for (int i = 1; i + 1 < corners.Length; i++)
        {
            var (b, c) = area > 0f ? (corners[i + 1], corners[i]) : (corners[i], corners[i + 1]);
            Raylib.DrawTriangle(corners[0] * scale, b * scale, c * scale, color);
        }
    }
}
