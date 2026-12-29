using System.Globalization;
using Raylib_cs;

namespace MotoChase;

/// <summary>A bend ahead for which the player is too fast.</summary>
/// <param name="Way">+1 for a right-hand bend, -1 for a left-hand one.</param>
/// <param name="Speed">How fast one gets around it safely, in m/s.</param>
/// <param name="Hurry">How hard one has to brake for it: 1 is as hard as the vehicle can.</param>
readonly record struct BendAhead(int Way, float Speed, float Hurry)
{
    /// <summary>The bend that needs the hardest braking, or null as long as there is no need to brake for any.</summary>
    public static BendAhead? Find(Bike bike, Track track)
    {
        float speed = bike.Speed, brakes = bike.Type.Brakes, step = MathF.Max(2f, speed * 0.08f);
        // Where one hairpin follows the other, the sign comes a little earlier.
        float least = 0.35f - 0.08f * track.Mercy, reach = speed * 1.5f + speed * speed / (2f * least * brakes);
        BendAhead? worst = null;
        float place = 0f;
        for (float way = 0f; way < reach; way += step)
        {
            float curvature = track.Curvature(bike.S + way), safe = 0.94f * bike.Type.BendSpeed(curvature, track.Grip);
            // At its top speed nothing is faster than a bend that can be ridden at top speed.
            if (safe >= 0.93f * bike.Type.TopSpeed || speed <= safe) continue;
            float hurry = (speed * speed - safe * safe) / (2f * MathF.Max(way - 0.3f * speed, 2f)) / brakes;
            if (hurry > least && (worst == null || hurry > worst.Value.Hurry)) (worst, place) = (new(MathF.Sign(curvature), safe, hurry), way);
        }
        if (worst is not BendAhead bend || track.Mercy <= 0f) return worst;
        // A hairpin gets tighter and tighter at first. The sign shows the speed for all of it, not for its harmless beginning.
        float tightest = 0f;
        for (float way = place; way < place + 40f && track.Curvature(bike.S + way) * bend.Way is > 0f and float curvature; way += 2f)
            tightest = MathF.Max(tightest, curvature);
        return bend with { Speed = MathF.Min(bend.Speed, 0.94f * bike.Type.BendSpeed(tightest, track.Grip)) };
    }
}

/// <summary>The sign on the screen for <see cref="BendAhead"/>: arrows that point into the bend, and the speed for it.</summary>
sealed class BendSign(Ui ui)
{
    BendAhead shown;
    float visible, rest, time;

    public void Clear() => visible = rest = 0f;

    /// <param name="bend">What the player should know about, or null for nothing.</param>
    public void Update(BendAhead? bend, float dt)
    {
        time += dt;
        rest -= dt;
        if (bend is BendAhead b)
        {
            shown = b;
            // Stays for a moment, so it does not flicker while the player is braking.
            rest = 0.5f;
        }
        visible = Math.Clamp(visible + (rest > 0f ? 7f : -4f) * dt, 0f, 1f);
    }

    public void Draw()
    {
        if (visible <= 0f) return;
        const float w = 190f, h = 58f;
        // On the side to which the road turns, next to the combo.
        float middle = ui.Width / 2 + shown.Way * (250f + 40f * (1f - visible)), y = 40f;
        bool white = shown.Hurry > 0.75f && time * 6f % 1f < 0.6f;
        var (plate, ink) = white ? (Ui.White, Ui.Black) : (Ui.Black, Ui.White);
        ui.Slab(middle - w / 2, y, w, h, Util.Fade(plate, (white ? 1f : 0.8f) * visible));
        for (int i = 0; i < 2; i++) Arrow(middle + shown.Way * (38f + 24f * i), y + h / 2, shown.Way, Util.Fade(ink, visible));
        // In steps of ten, like on a road sign.
        int kmh = Math.Max(10, (int)MathF.Round(shown.Speed * 0.36f) * 10);
        ui.Fast(kmh.ToString(CultureInfo.InvariantCulture), middle - shown.Way * 30f, y + h / 2, 44f, Util.Fade(ink, visible), 0.5f);
    }

    void Arrow(float x, float y, int way, Color color)
    {
        const float half = 17f, wide = 13f, tip = 14f;
        ui.Convex([new(x, y - half), new(x + way * wide, y - half), new(x + way * (wide + tip), y), new(x + way * tip, y)], color);
        ui.Convex([new(x + way * tip, y), new(x + way * (wide + tip), y), new(x + way * wide, y + half), new(x, y + half)], color);
    }
}
