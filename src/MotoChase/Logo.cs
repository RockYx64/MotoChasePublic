using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>The MOTOCHASE lettering, built from straight strokes.</summary>
static class Logo
{
    /// <summary>Stroke width compared to the height of the letters.</summary>
    const float Stroke = 0.235f;
    const float Gap = 0.13f;

    static float Width(char c) => c switch { 'M' => 1.12f, 'T' => 0.84f, 'E' => 0.80f, 'S' => 0.86f, _ => 0.90f };

    static float Measure(string text, float height) => (text.Sum(c => Width(c) + Gap) - Gap) * height;

    static void Word(Ui ui, string text, float x, float y, float height, Color color)
    {
        foreach (char c in text)
        {
            Letter(ui, c, new Vector2(x, y), height, color);
            x += (Width(c) + Gap) * height;
        }
    }

    /// <summary>MOTO in white and CHASE in black on a white slab.</summary>
    public static void Draw(Ui ui, float x, float y, float height)
    {
        const float pad = 0.2f;
        Word(ui, "MOTO", x, y, height, Ui.White);
        float slab = x + Measure("MOTO", height) + 0.2f * height, width = Measure("CHASE", height);
        ui.Slab(slab, y - pad * height, width + 0.52f * height, height * (1 + 2 * pad), Ui.White);
        Word(ui, "CHASE", slab + 0.26f * height, y, height, Ui.Black);
    }

    static void Letter(Ui ui, char c, Vector2 origin, float height, Color color)
    {
        float w = Width(c), s = Stroke, h = s / 2;
        const float cut = 0.17f;
        // Middle lines of the strokes, y pointing up.
        float l = h, r = w - h, b = h, t = 1 - h, m = 0.5f;
        switch (c)
        {
            case 'M':
                Fill(new(0, 0), new(s, 0), new(s, 1), new(0, 1));
                Fill(new(w - s, 0), new(w, 0), new(w, 1), new(w - s, 1));
                Fill(new(0, 1), new(s * 1.25f, 1), new(w / 2, 0.52f), new(w / 2, 0.12f));
                Fill(new(w, 1), new(w - s * 1.25f, 1), new(w / 2, 0.52f), new(w / 2, 0.12f));
                break;
            case 'O': Path(true, new(l + cut, b), new(r - cut, b), new(r, b + cut), new(r, t - cut), new(r - cut, t), new(l + cut, t), new(l, t - cut), new(l, b + cut)); break;
            case 'C': Path(false, new(w, t), new(l + cut, t), new(l, t - cut), new(l, b + cut), new(l + cut, b), new(w, b)); break;
            case 'S': Path(false, new(w, t), new(l + cut, t), new(l, t - cut), new(l + cut * 0.6f, m), new(r - cut * 0.6f, m), new(r, b + cut), new(r - cut, b), new(0, b)); break;
            case 'T':
                Path(false, new(0, t), new(w, t));
                Path(false, new(w / 2, 0), new(w / 2, t));
                break;
            case 'H':
                Path(false, new(l, 0), new(l, 1));
                Path(false, new(r, 0), new(r, 1));
                Path(false, new(l, m), new(r, m));
                break;
            case 'A':
                Path(false, new(l, 0), new(l, t - cut * 1.5f), new(l + cut * 1.2f, t), new(r - cut * 1.2f, t), new(r, t - cut * 1.5f), new(r, 0));
                Path(false, new(l, 0.36f), new(r, 0.36f));
                break;
            case 'E':
                foreach (float y in (float[])[b, m, t]) Path(false, new(0, y), new(w, y));
                break;
        }

        void Path(bool closed, params Vector2[] p)
        {
            // Neighbouring strokes share the corner where their edges meet.
            int n = p.Length;
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                Vector2 a = p[i], e = p[(i + 1) % n];
                Vector2 before = closed || i > 0 ? p[(i + n - 1) % n] : a, after = closed || i + 2 < n ? p[(i + 2) % n] : e;
                Vector2 ma = Miter(before, a, e), me = Miter(a, e, after);
                Fill(a + ma, e + me, e - me, a - ma);
            }
        }

        Vector2 Miter(Vector2 before, Vector2 corner, Vector2 after)
        {
            Vector2 n1 = Normal(before, corner), n2 = Normal(corner, after);
            if (before == corner) return n2 * h;
            if (after == corner) return n1 * h;
            Vector2 sum = n1 + n2;
            return sum * (2 * h / sum.LengthSquared());
        }

        static Vector2 Normal(Vector2 a, Vector2 b)
        {
            if (a == b) return default;
            Vector2 d = Vector2.Normalize(b - a);
            return new(-d.Y, d.X);
        }

        void Fill(params Vector2[] p)
        {
            for (int i = 0; i < p.Length; i++) p[i] = origin + new Vector2(p[i].X + (p[i].Y - 0.5f) * Ui.Slant, 1 - p[i].Y) * height;
            ui.Convex(p, color);
        }
    }
}
