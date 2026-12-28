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
}
