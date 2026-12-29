using System.Globalization;
using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>An aircraft ahead as the pilot sees it.</summary>
/// <param name="Place">On the screen, in pixels.</param>
/// <param name="Half">Half of its size there.</param>
/// <param name="Distance">In metres.</param>
/// <param name="Danger">It is right in the way.</param>
/// <param name="Shown">From 0 to 1, so it does not appear all of a sudden.</param>
readonly record struct AirMark(Vector2 Place, float Half, float Distance, bool Danger, float Shown);

/// <summary>What only the pilot of the jet needs to know.</summary>
sealed partial class Hud
{
    /// <param name="hint">How visible the key hints are.</param>
    public void DrawFlight(Score score, long best, Bike jet, bool light, float hint)
    {
        SpeedLines(jet);
        if (score.Counts)
        {
            DrawScore(score, best);
            DrawCombo(score);
        }
        else DrawFreeRoam(score);
        DrawMach(jet);
        DrawHeight(jet);
        DrawLight(light);
        DrawSigns();
        if (hint > 0f) DrawHint(jet.Type, hint);
    }

    /// <summary>Four digits, and Mach numbers instead of gears.</summary>
    void DrawMach(Bike jet)
    {
        float right = ui.Width, bottom = ui.Height, mach = Flight.Mach(jet.Speed);
        bool fast = mach >= 1f;
        ui.Slab(right - 316, bottom - 146, 400, 116, Plate);
        ui.Fast(Kmh(jet.Speed).ToString(CultureInfo.InvariantCulture), right - 112, bottom - 88, 90, Ui.White, 1f);
        ui.Text("MACH", right - 90, bottom - 129, 15, fast ? Ui.White : Ui.Grey, spacing: 1);
        ui.Fast(mach.ToString("0.00", CultureInfo.InvariantCulture), right - 92, bottom - 103, 38, fast ? Ui.White : Ui.Light);
        ui.Text("KM/H", right - 98, bottom - 60, 26, Ui.Light, spacing: 1);

        // The bar is the way to the top speed. A gap shows where the sound is.
        const int ticks = 20;
        float top = Flight.Mach(jet.Type.TopSpeed);
        for (int i = 0; i < ticks; i++)
        {
            bool sound = (int)(ticks / top) == i;
            ui.Slab(right - 304 + i * 15.6f, bottom - (sound ? 178 : 170), 10, sound ? 24 : 16, i < mach / top * ticks ? Ui.White : Util.Fade(Ui.Black, 0.45f));
        }
    }

    /// <summary>How high the jet is, between the lowest and the highest place it can reach.</summary>
    void DrawHeight(Bike jet)
    {
        const float w = 148f, h = 40f;
        float x = ui.Width - 460 - w - 12, y = ui.Height - 70, middle = y + h / 2;
        ui.Slab(x, y, w, h, Plate);
        for (int i = 0; i < 6; i++)
            ui.Slab(x + 16 + 0.1f * i, y + h - 9 - i * 5f, 20, 3f, (jet.Y - Flight.Bottom) / (Flight.Top - Flight.Bottom) * 6f > i ? Ui.White : Util.Fade(Ui.Grey, 0.45f));
        ui.Fast(Number(jet.Y) + " M", x + 92, middle, 26, Ui.White, 0.5f);
    }

    /// <summary>Brackets around the others in the sky. Whoever is right in the way gets thick ones and a white sign.</summary>
    public void DrawMarks(List<AirMark> marks)
    {
        foreach (AirMark mark in marks)
        {
            Vector2 p = ui.FromPixels(mark.Place);
            // The closer they are, the less they need it.
            float half = MathF.Max(16f, ui.FromPixels(new(mark.Half * 1.15f, 0)).X) + 26f * (1f - mark.Shown),
                alpha = mark.Shown * Math.Clamp((420f - half) / 200f, 0f, 1f);
            if (alpha <= 0.02f || p.X < -half || p.X > ui.Width + half || p.Y < -half || p.Y > ui.Height + half) continue;
            float arm = half * 0.42f, line = mark.Danger ? 4.5f : 1.8f;
            Color color = Util.Fade(Ui.White, alpha * (mark.Danger ? 1f : 0.5f));
            foreach (int x in Util.Sides)
                foreach (int y in Util.Sides)
                {
                    var corner = new Vector2(p.X + x * half, p.Y + y * half);
                    ui.Line(corner, corner - new Vector2(x * arm, 0), line, color);
                    ui.Line(corner, corner - new Vector2(0, y * arm), line, color);
                }
            if (!mark.Danger) continue;
            const float w = 82f;
            float below = p.Y + half + 17f;
            string text = mark.Distance >= 1000f ? (mark.Distance / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " KM" : MathF.Round(mark.Distance / 10f) * 10f + " M";
            ui.Slab(p.X - w / 2, below - 13, w, 26, Util.Fade(Ui.White, alpha));
            ui.Text(text, p.X, below, 18, Util.Fade(Ui.Black, alpha), 0.5f);
        }
    }

    /// <summary>Whoever is in this circle gets a frame. Pale, because it is always there.</summary>
    /// <param name="middle">In pixels, like the radius.</param>
    /// <param name="busy">Somebody is in it.</param>
    public void DrawCircle(Vector2 middle, float radius, bool busy)
    {
        Vector2 p = ui.FromPixels(middle);
        float r = ui.FromPixels(new(radius, 0)).X, alpha = busy ? 0.5f : 0.3f;
        const int parts = 7;
        for (int quarter = 0; quarter < 4; quarter++)
            for (int i = 0; i < parts; i++)
            {
                Vector2 a = At(quarter, i), b = At(quarter, i + 1);
                ui.Line(a, b, 4f, Util.Fade(Ui.Black, alpha * 0.4f));
                ui.Line(a, b, 2f, Util.Fade(Ui.White, alpha));
            }

        Vector2 At(int quarter, int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.PI / 2f * (quarter + 0.5f + (i / (float)parts - 0.5f) * 0.5f));
            return p + new Vector2(cos, sin) * r;
        }
    }

    /// <summary>
    /// The frame around the target. It closes and turns upright while it is being locked on. Black edges keep it readable in
    /// front of the clouds.
    /// </summary>
    /// <param name="half">Half of the size of the target, in pixels like its place.</param>
    /// <param name="waiting">The trigger has already been pulled.</param>
    /// <param name="teach">Tells what to do next.</param>
    public void DrawLock(Vector2 place, float half, float progress, bool waiting, bool teach)
    {
        bool locked = progress >= 1f;
        Vector2 p = ui.FromPixels(place);
        float open = 1f - Util.SmoothStep(progress), size = MathF.Max(24f, ui.FromPixels(new(half * 1.12f, 0)).X) + 62f * open, line = locked ? 5f : 3f;
        size = MathF.Min(size, 330f);
        (float sin, float cos) = MathF.SinCos(open * MathF.PI / 4f);
        float arm = size * (locked ? 0.55f : 0.4f);
        for (int pass = 0; pass < 2; pass++)
            foreach (int x in Util.Sides)
                foreach (int y in Util.Sides)
                {
                    float wide = pass == 0 ? line + 3.5f : line;
                    Color color = pass == 0 ? Util.Fade(Ui.Black, 0.6f) : Ui.White;
                    ui.Line(At(x * (size + wide / 2f), y * size), At(x * (size - arm), y * size), wide, color);
                    ui.Line(At(x * size, y * size), At(x * size, y * (size - arm)), wide, color);
                }

        // Below the frame, but never below the picture.
        float below = MathF.Min(p.Y + size + 24f, ui.Height - 200f), w = locked && teach ? 196f : 112f;
        const float h = 28f;
        if (locked)
        {
            ui.Slab(p.X - w / 2, below - h / 2, w, h, Ui.White);
            ui.Fast(teach ? "LOCKED: CLICK!" : "LOCKED", p.X, below, 21, Ui.Black, 0.5f);
            return;
        }
        ui.Slab(p.X - w / 2, below - h / 2, w, h, Plate);
        ui.Slab(p.X - w / 2, below - h / 2, w * progress, h, new Color(110, 116, 126, 255));
        ui.Fast(waiting ? "WAIT..." : "LOCKING", p.X, below, 18, waiting && time * 6f % 1f < 0.5f ? Ui.Light : Ui.White, 0.5f);

        Vector2 At(float x, float y) => p + new Vector2(x * cos - y * sin, x * sin + y * cos);
    }

    /// <summary>A small diamond for somebody who will get a suitcase in a moment.</summary>
    public void DrawExpecting(Vector2 place, float half)
    {
        Vector2 p = ui.FromPixels(place);
        float size = MathF.Max(15f, ui.FromPixels(new(half, 0)).X) + 3f * MathF.Sin(time * 22f);
        if (size > 300f) return;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < 4; i++) ui.Line(Corner(i), Corner(i + 1), pass == 0 ? 5f : 2.2f, pass == 0 ? Util.Fade(Ui.Black, 0.5f) : Ui.White);

        Vector2 Corner(int i) => p + (i % 4) switch { 0 => new(size, 0), 1 => new(0, size), 2 => new(-size, 0), _ => new Vector2(0, -size) };
    }

    /// <summary>For those who fire without a target.</summary>
    /// <param name="middle">In the upper half of the circle, in pixels.</param>
    /// <param name="left">Seconds until it disappears.</param>
    public void DrawNoLock(Vector2 middle, bool nobody, float left)
    {
        Vector2 p = ui.FromPixels(middle);
        float alpha = Math.Clamp(left * 4f, 0f, 1f);
        string text = nobody ? "NOBODY THERE" : "NO LOCK", hint = nobody ? "The sky is empty." : "Keep somebody in the circle for a second.";
        float w = MathF.Max(ui.Measure(hint, 20), ui.Measure(text, 28)) + 52f;
        ui.Slab(p.X - w / 2, p.Y - 34, w, 68, Util.Fade(Plate, alpha));
        ui.Fast(text, p.X, p.Y - 14, 28, Util.Fade(Ui.White, alpha), 0.5f);
        ui.Text(hint, p.X, p.Y + 15, 20, Util.Fade(Ui.Light, alpha), 0.5f);
    }

    /// <summary>The next suitcase: fills up while it is loaded, and turns white when somebody is locked on.</summary>
    public void DrawRack(float loaded, bool locked)
    {
        const float w = 148f, h = 40f;
        float x = ui.Width - 460 - w - 12, y = ui.Height - 122, middle = y + h / 2;
        bool ready = loaded >= 1f, fire = ready && locked;
        Color shape = fire ? Ui.Black : ready ? Ui.White : Ui.Light;
        ui.Slab(x, y, w, h, fire ? Ui.White : Plate);
        if (!ready) ui.Slab(x, y, w * loaded, h, new Color(110, 116, 126, 255));
        // A suitcase with its handle and two straps.
        Color paper = fire ? Ui.White : ready ? Ui.Black : Ui.Dark;
        ui.Box(x + 28, middle - 13, 13, 6, shape);
        ui.Box(x + 31, middle - 10, 7, 4, paper);
        ui.Box(x + 21, middle - 8, 27, 19, shape);
        foreach (int side in Util.Sides) ui.Box(x + 34.5f + side * 7f - 1f, middle - 8, 2, 19, paper);
        ui.Fast(fire ? "FIRE" : ready ? "AIM" : "LOADING", x + 96, middle, ready ? 26 : 20, shape, 0.5f);
    }
}
