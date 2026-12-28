using System.Numerics;
using Raylib_cs;

namespace MotoChase;

static class Util
{
    /// <summary>Left and right.</summary>
    public static readonly int[] Sides = [-1, 1];

    /// <summary>Frame-rate independent smoothing towards a target.</summary>
    public static float Damp(float current, float target, float rate, float dt) =>
        target + (current - target) * MathF.Exp(-rate * dt);

    public static Vector3 Damp(Vector3 current, Vector3 target, float rate, float dt) =>
        target + (current - target) * MathF.Exp(-rate * dt);

    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    public static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    public static float Range(this Random rng, float min, float max) => min + (max - min) * rng.NextSingle();

    /// <summary>Deterministic pseudo-random value in [0, 1) so scenery is the same whenever a place is drawn.</summary>
    public static float Hash01(int a, int b, int c = 0)
    {
        unchecked
        {
            uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2147483647u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    public static Color Mix(Color a, Color b, float t) => new(
        (byte)Lerp(a.R, b.R, t), (byte)Lerp(a.G, b.G, t), (byte)Lerp(a.B, b.B, t), (byte)255);

    public static Color Fade(Color c, float alpha) => new(c.R, c.G, c.B, (byte)(c.A * Math.Clamp(alpha, 0f, 1f)));
}

static class Palette
{
    public static readonly Color White = new(255, 255, 255, 255);
    public static readonly Color Black = new(20, 20, 28, 255);
    public static readonly Color Tyre = new(38, 38, 44, 255);
    public static readonly Color Metal = new(168, 174, 184, 255);
    public static readonly Color DarkMetal = new(78, 82, 94, 255);
    public static readonly Color Glass = new(70, 108, 140, 255);
    public static readonly Color Shadow = new(52, 54, 62, 255);

    public static readonly Color Horizon = new(214, 236, 246, 255);
    /// <summary>Distant ground fades into this, matching the hills behind it.</summary>
    public static readonly Color Haze = new(178, 216, 194, 255);
    public static readonly Color SkyMid = new(128, 200, 244, 255);
    public static readonly Color SkyTop = new(52, 138, 224, 255);

    public static readonly Color NightHorizon = new(44, 60, 100, 255);
    public static readonly Color NightSkyMid = new(20, 30, 62, 255);
    public static readonly Color NightSkyTop = new(7, 11, 30, 255);

    public static readonly Color BikePaint = new(236, 64, 48, 255);
    public static readonly Color Jacket = new(48, 84, 190, 255);
    public static readonly Color Glove = new(255, 170, 40, 255);
    public static readonly Color Helmet = new(255, 208, 40, 255);

    public static readonly Color Yellow = new(255, 214, 48, 255);
    public static readonly Color Orange = new(255, 150, 36, 255);
    public static readonly Color Red = new(240, 60, 52, 255);
    public static readonly Color Green = new(120, 226, 90, 255);
}
