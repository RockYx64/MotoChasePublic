using System.Globalization;
using System.Numerics;
using Raylib_cs;

namespace MotoChase;

enum SignStyle { Normal, Strong, Warning }

/// <summary>What is on the screen while riding: score, combo, speed, signs and speech bubbles.</summary>
sealed partial class Hud(Ui ui, Settings settings)
{
    sealed class Sign
    {
        public required string Text, Detail;
        public required SignStyle Style;
        public float Age;
    }

    const float SignLife = 1.2f;
    static readonly Color Plate = Util.Fade(Ui.Black, 0.8f);

    readonly List<Sign> signs = [];
    /// <summary>Shows for which bend the player is too fast.</summary>
    public readonly BendSign Bend = new(ui);
    int lastMultiplier = 1;
    float comboFlash, time, wheelieTime;

    public static string Number(double value) => Math.Floor(value).ToString("#,0", CultureInfo.InvariantCulture);

    public static string Kilometres(double metres) => (metres / 1000).ToString("0.00", CultureInfo.InvariantCulture) + " KM";

    public static string Clock(double seconds) => TimeSpan.FromSeconds(Math.Floor(seconds)).ToString(seconds < 3600 ? @"m\:ss" : @"h\:mm\:ss", CultureInfo.InvariantCulture);

    public static int Kmh(float speed) => (int)MathF.Round(speed * 3.6f);

    public void AddSign(string text, string detail, SignStyle style)
    {
        if (signs.Count > 2) signs.RemoveAt(0);
        signs.Add(new Sign { Text = text.ToUpperInvariant(), Detail = detail.ToUpperInvariant(), Style = style });
    }

    public void ClearSigns() => signs.Clear();

    public void Update(float dt)
    {
        time += dt;
        wheelieTime += dt;
        foreach (Sign s in signs) s.Age += dt;
        signs.RemoveAll(s => s.Age > SignLife);
        comboFlash = MathF.Max(0f, comboFlash - dt * 5f);
    }

    /// <summary>Width that does not change while the digits are counting.</summary>
    float NumberWidth(string number, float size) => ui.Measure(new string([.. number.Select(c => char.IsDigit(c) ? '0' : c)]), size);

    /// <param name="loaded">The cannon of the tank: 1 when it can fire.</param>
    /// <param name="hint">How visible the key hints are.</param>
    public void DrawRide(Score score, long best, Bike bike, bool light, float loaded, float hint)
    {
        SpeedLines(bike);
        if (score.Counts)
        {
            DrawScore(score, best);
            DrawCombo(score);
            DrawWheelie(bike);
        }
        else DrawFreeRoam(score);
        DrawSpeed(bike);
        if (bike.Manual) DrawShift(bike);
        DrawLight(light);
        if (bike.Type.HasCannon) DrawCannon(loaded);
        Bend.Draw();
        DrawSigns();
        if (hint > 0f) DrawHint(bike.Type, hint);
    }

    void DrawScore(Score score, long best)
    {
        string points = Number(score.Points);
        float w = MathF.Max(200f, NumberWidth(points, 60) + 52f);
        ui.Slab(-60, 26, w + 60, 94, Plate);
        ui.Slab(w + 6, 26, 5, 94, Ui.White);
        ui.Text("SCORE", 28, 46, 16, Ui.Grey, spacing: 3);
        ui.Fast(points, 28, 86, 60, Ui.White);
        ui.Slab(-60, 126, 60 + 142, 32, Plate);
        ui.Text(Kilometres(score.Distance), 28, 142, 20, Ui.Light);

        if (best <= 0) return;
        bool beaten = score.Points > best;
        string text = Number(beaten ? score.Points : best);
        float bw = MathF.Max(150f, NumberWidth(text, 34) + 50f);
        ui.Slab(ui.Width - bw, 26, bw + 60, 66, beaten ? Ui.White : Plate);
        ui.Text(beaten ? "NEW BEST" : "BEST", ui.Width - 26, 43, 15, Ui.Grey, 1f, 3);
        ui.Fast(text, ui.Width - 26, 71, 34, beaten ? Ui.Black : Ui.White, 1f);
    }

    /// <summary>Free roam has no points: the distance takes their place.</summary>
    void DrawFreeRoam(Score score)
    {
        string distance = Kilometres(score.Distance);
        float w = MathF.Max(240f, NumberWidth(distance, 60) + 52f);
        ui.Slab(-60, 26, w + 60, 94, Plate);
        ui.Slab(w + 6, 26, 5, 94, Ui.White);
        ui.Text("FREE ROAM", 28, 46, 16, Ui.Grey, spacing: 3);
        ui.Fast(distance, 28, 86, 60, Ui.White);
        ui.Slab(-60, 126, 60 + 176, 32, Plate);
        ui.Text("Top " + Number(Kmh(score.TopSpeed)) + " km/h", 28, 142, 20, Ui.Light);
    }

    const float MirrorWidth = 336f, MirrorHeight = 105f, MirrorTop = 112f;

    /// <summary>The middle of the lower edge of the mirror from <see cref="DrawMirror"/>, in pixels.</summary>
    public Vector2 MirrorFoot => ui.ToPixels(new(ui.Width - 34 - MirrorWidth / 2, MirrorTop + MirrorHeight));

    /// <summary>For those who watch from outside, where the real mirrors are too small: who is right behind the vehicle.</summary>
    /// <param name="shown">From 0 to 1. It slides in from the right.</param>
    public void DrawMirror(Texture2D picture, float shown)
    {
        const float frame = 4f;
        float x = ui.Width - (34 + MirrorWidth) * Util.SmoothStep(shown);
        ui.Slab(x - frame, MirrorTop - frame, MirrorWidth + 2 * frame, MirrorHeight + 2 * frame, Ui.Black);
        ui.Reflection(picture, x, MirrorTop, MirrorWidth, MirrorHeight);
        ui.Frame(x - frame, MirrorTop - frame, MirrorWidth + 2 * frame, MirrorHeight + 2 * frame, frame, Ui.White);
    }

    void DrawCombo(Score score)
    {
        if (score.Multiplier > lastMultiplier) comboFlash = 1f;
        lastMultiplier = score.Multiplier;
        if (score.Multiplier <= 1) return;

        const float w = 176f, h = 84f;
        float x = ui.Width / 2 - w / 2, left = Math.Clamp(score.ComboTime / Score.ComboDuration, 0f, 1f);
        // Black turns into white for a moment with every step, and stays white at the maximum.
        bool inverted = score.Multiplier == Score.MaxMultiplier || comboFlash > 0.35f;
        ui.Slab(x, 26, w, h, inverted ? Ui.White : Plate);
        ui.Fast("x" + score.Multiplier, ui.Width / 2, 67, 72, inverted ? Ui.Black : Ui.White, 0.5f);
        float bar = x - Ui.Slant * (h / 2 + 11);
        ui.Slab(bar, 116, w, 10, Plate);
        ui.Slab(bar, 116, w * left, 10, Ui.White);
    }

    /// <summary>Only there while the points really count double. Pops up a little too big.</summary>
    void DrawWheelie(Bike bike)
    {
        if (!bike.Wheelie)
        {
            wheelieTime = 0f;
            return;
        }
        float pop = 1f + 0.35f * MathF.Exp(-wheelieTime * 14f), w = 212f * pop, h = 40f * pop;
        ui.Slab(ui.Width / 2 - w / 2 - 14, 153 - h / 2, w, h, Ui.White);
        ui.Fast("WHEELIE x2", ui.Width / 2 - 14, 154, 30f * pop, Ui.Black, 0.5f);
    }

    /// <summary>Manual gearbox: a white sign flashes above the rev counter when it is time for the next gear.</summary>
    void DrawShift(Bike bike)
    {
        int advice = bike.ShiftPending ? 0 : bike.ShiftAdvice;
        if (advice == 0) return;
        const float w = 306f, h = 50f;
        float x = ui.Width - 302, middle = ui.Height - 204;
        bool up = advice > 0, white = up && time * 5f % 1f < 0.65f;
        Color ink = white ? Ui.Black : up ? Ui.White : Ui.Light;
        ui.Slab(x, middle - h / 2, w, h, white ? Ui.White : Plate);
        float tip = up ? -11f : 11f;
        ui.Convex([new(x + 24, middle - tip * 0.8f), new(x + 54, middle - tip * 0.8f), new(x + 39, middle + tip)], ink);
        ui.Fast(up ? "SHIFT UP" : "SHIFT DOWN", x + 72, middle, 32, ink);
    }

    void DrawSpeed(Bike bike)
    {
        float right = ui.Width, bottom = ui.Height;
        ui.Slab(right - 316, bottom - 146, 400, 116, Plate);
        ui.Fast(Kmh(bike.Speed).ToString(CultureInfo.InvariantCulture), right - 112, bottom - 88, 112, Ui.White, 1f);
        // A gear that has to wait until the bike is slow enough blinks.
        if (!bike.Manual || !bike.ShiftPending || time * 8f % 1f < 0.5f)
            ui.Fast((bike.Gear + 1).ToString(CultureInfo.InvariantCulture), right - 88, bottom - 112, 40, Ui.White);
        ui.Text("GEAR", right - 58, bottom - 106, 15, Ui.Grey, spacing: 1);
        ui.Text("KM/H", right - 94, bottom - 62, 26, Ui.Light, spacing: 1);

        const int ticks = 20;
        for (int i = 0; i < ticks; i++)
            ui.Slab(right - 304 + i * 15.6f, bottom - 170, 10, 16, i < bike.Rpm * ticks ? Ui.White : Util.Fade(Ui.Black, 0.45f));
    }

    /// <summary>White while the headlight is on, with three beams in front of the lamp.</summary>
    void DrawLight(bool on)
    {
        const float w = 120f, h = 40f;
        float x = ui.Width - 460, y = ui.Height - 70;
        Color shape = on ? Ui.Black : Ui.Grey;
        ui.Slab(x, y, w, h, on ? Ui.White : Plate);
        ui.LampSymbol(x + 30, y + h / 2, 20, shape, on);
        ui.Fast("LIGHT", x + 78, y + h / 2, 23, shape, 0.5f);
    }

    /// <summary>Fills up while the next shell is loaded and turns white when the cannon can fire.</summary>
    void DrawCannon(float loaded)
    {
        const float w = 148f, h = 40f;
        float x = ui.Width - 460 - w - 12, y = ui.Height - 70, middle = y + h / 2;
        bool ready = loaded >= 1f;
        Color shape = ready ? Ui.Black : Ui.Light;
        ui.Slab(x, y, w, h, ready ? Ui.White : Plate);
        if (!ready) ui.Slab(x, y, w * loaded, h, new Color(110, 116, 126, 255));
        // A shell.
        ui.Box(x + 22, middle - 6, 15, 12, shape);
        ui.Convex([new(x + 38, middle - 6), new(x + 48, middle), new(x + 38, middle + 6)], shape);
        ui.Fast(ready ? "FIRE" : "LOADING", x + 95, middle, ready ? 26 : 20, shape, 0.5f);
    }

    /// <summary>Signs shoot in from the left, dragging streaks behind them, and leave on the right.</summary>
    void DrawSigns()
    {
        const float size = 50f, h = 62f, pad = 26f;
        for (int i = 0; i < signs.Count; i++)
        {
            Sign s = signs[i];
            float arrive = MathF.Exp(-s.Age * 20f), leave = Math.Clamp((s.Age - SignLife + 0.2f) / 0.2f, 0f, 1f);
            float alpha = (1f - arrive) * (1f - leave) * (i == signs.Count - 1 ? 1f : 0.7f);
            float wordWidth = ui.Measure(s.Text, size) + 2 * pad, detailWidth = s.Detail == "" ? 0f : ui.Measure(s.Detail, size * 0.8f) + 2 * pad;
            float x = (ui.Width - wordWidth - detailWidth) / 2 - arrive * 620f + leave * leave * 520f + s.Age * 14f;
            float y = 212f + (signs.Count - 1 - i) * 74f;

            var (slab, word) = s.Style switch
            {
                SignStyle.Strong => (Ui.White, Ui.Black),
                SignStyle.Warning => (Ui.Dark, Ui.Light),
                _ => (Ui.Black, Ui.White),
            };
            var (detailSlab, detailWord) = s.Style == SignStyle.Normal ? (Ui.White, Ui.Black) : (Ui.Black, Ui.White);
            for (int k = 0; k < 5; k++)
            {
                float length = Util.Lerp(50f, 190f, Util.Hash01(k, (int)(s.Age * 24f), 5)) * (0.55f + 3f * arrive + 2f * leave);
                float line = k * h / 5f + 4f;
                float end = x - 14f + Ui.Slant * (h / 2 - line);
                ui.Slab(end - length, y - h / 2 + line, length, 3f + k % 2 * 2f, Util.Fade(Ui.White, alpha * 0.85f));
            }
            ui.Slab(x, y - h / 2, wordWidth, h, Util.Fade(slab, alpha * 0.92f));
            ui.Fast(s.Text, x + pad, y, size, Util.Fade(word, alpha));
            if (s.Detail == "") continue;
            ui.Slab(x + wordWidth, y - h / 2, detailWidth, h, Util.Fade(detailSlab, alpha * 0.92f));
            ui.Fast(s.Detail, x + wordWidth + pad, y, size * 0.8f, Util.Fade(detailWord, alpha));
        }
    }

    void DrawHint(BikeType type, float alpha)
    {
        // From outside the vehicle is in the middle, so they move to the left.
        bool aside = settings.ThirdPerson;
        float top = aside ? ui.Height - 130f : ui.Height * 0.70f;
        Row(top, ("Gas", Keys(GameAction.Gas)), ("Brake", Keys(GameAction.Brake)),
            (type.Flies ? "Bank" : type.IsBike ? "Lean" : "Steer", [.. Keys(GameAction.LeanLeft), .. Keys(GameAction.LeanRight)]), ("Look around", ["MOUSE"]));
        List<(string, string[])> more = [];
        if (type.Flies)
        {
            more.Add(("Climb", Keys(GameAction.GearUp)));
            more.Add(("Dive", Keys(GameAction.GearDown)));
        }
        else if (settings.ManualGears) more.Add(("Shift", [.. Keys(GameAction.GearDown), .. Keys(GameAction.GearUp)]));
        if (type.IsBike) more.Add(("Wheelie", Keys(GameAction.Wheelie)));
        if (type.HasCannon) more.Add(("Fire", [.. Keys(GameAction.Wheelie), "CLICK"]));
        more.Add(("Light", Keys(GameAction.Light)));
        more.Add((settings.ThirdPerson ? "First person" : "Third person", Keys(GameAction.View)));
        Row(top + 66f, [.. more]);

        void Row(float y, params ReadOnlySpan<(string Action, string[] Keys)> hints)
        {
            // The first pass only measures.
            float x = 0f;
            foreach (var (action, keys) in hints) x = ui.KeyHint(action, keys, x, y, 0f);
            float width = x - 30f;
            x = aside ? 28f : (ui.Width - width) / 2;
            ui.Slab(aside ? -60 : x - 30, y - 30, width + (aside ? 118 : 60), 60, Util.Fade(Plate, alpha));
            foreach (var (action, keys) in hints) x = ui.KeyHint(action, keys, x, y, alpha);
        }

        string[] Keys(GameAction action)
        {
            KeyboardKey key = settings.Key(action, 0);
            return [Settings.KeyName(key != KeyboardKey.Null ? key : settings.Key(action, 1))];
        }
    }

    /// <summary>A speech bubble whose tail points at <paramref name="speakerPixel"/>.</summary>
    public void DrawSpeech(string text, Vector2 speakerPixel, Vector2 centerPixel, float age, float life)
    {
        float pop = Math.Clamp(1f - MathF.Exp(-age * 45f), 0f, 1f) * Math.Clamp((life - age) / 0.12f, 0f, 1f);
        if (pop < 0.05f) return;
        const float size = 27f;
        Vector2 speaker = ui.FromPixels(speakerPixel), center = ui.FromPixels(centerPixel);
        Vector2 half = new Vector2(ui.Measure(text, size) / 2 + 24, 25) * pop;
        center.X = Math.Clamp(center.X, half.X + 14, ui.Width - half.X - 14);
        center.Y = Math.Clamp(center.Y, half.Y + 14, ui.Height - half.Y - 14);

        Vector2 toSpeaker = speaker - center;
        float reach = toSpeaker.Length();
        Vector2 direction = reach > 1f ? toSpeaker / reach : Vector2.UnitY, side = new Vector2(-direction.Y, direction.X) * 13 * pop;
        Vector2 tip = center + direction * MathF.Min(reach, half.X + 60) * pop;
        Shape(2.5f, Ui.Black);
        Shape(0f, Ui.White);
        if (pop > 0.95f) ui.Text(text, center.X, center.Y, size, Ui.Black, 0.5f);

        void Shape(float grow, Color color)
        {
            Vector2 wide = side + Vector2.Normalize(side) * grow * 1.6f;
            ui.Convex([center + wide, center - wide, tip + direction * grow * 2.5f], color);
            ui.RoundBox(center.X - half.X - grow, center.Y - half.Y - grow, (half.X + grow) * 2, (half.Y + grow) * 2, 0.35f, color);
        }
    }

    void SpeedLines(Bike bike)
    {
        // The jet needs a bit more to look fast.
        float share = Game.FastSpeed / bike.Type.FastSpeed, speed = bike.Speed * share, strength = Math.Clamp((speed - 45f) / 25f, 0f, 1f);
        if (strength <= 0f) return;
        int frame = (int)(bike.S * share / 6);
        var center = new Vector2(ui.Width / 2, ui.Height * 0.44f);
        float reach = new Vector2(ui.Width, ui.Height).Length() / 2;
        int count = 26 + (int)(16f * Math.Clamp((speed - 70f) / 35f, 0f, 1f));
        for (int i = 0; i < count; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * Util.Hash01(i, frame, 1));
            var dir = new Vector2(cos, sin);
            float from = Util.Lerp(0.72f, 0.95f, Util.Hash01(i, frame, 2)) * reach;
            ui.Line(center + dir * from, center + dir * (from + reach * 0.3f), Util.Lerp(1f, 3f, Util.Hash01(i, frame, 3)),
                Util.Fade(Ui.White, 0.32f * strength));
        }
    }
}
