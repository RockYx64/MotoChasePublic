using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Everything that differs between day and night.</summary>
sealed class Lighting
{
    /// <summary>Light that comes from everywhere, for surfaces facing down and up.</summary>
    public required Vector3 AmbientLow { get; init; }
    public required Vector3 AmbientHigh { get; init; }
    /// <summary>The sun by day, the moon at night.</summary>
    public required Vector3 Sun { get; init; }
    public required Vector3 SunDirection { get; init; }
    /// <summary>Distant ground fades into this, matching the hills behind it.</summary>
    public required Color Haze { get; init; }
    public required Color Horizon { get; init; }
    public required Color HillTint { get; init; }
    public required Color CloudTint { get; init; }
    /// <summary>How much of their own light clouds and smoke keep.</summary>
    public required float SoftGlow { get; init; }
    /// <summary>How much brighter the motorcycle's headlight makes things.</summary>
    public required Vector3 Headlight { get; init; }
    public bool IsNight { get; init; }
    /// <summary>How much further than usual one can see before everything disappears in the haze.</summary>
    public float Clearness { get; init; } = 1f;

    public static readonly Lighting Day = new()
    {
        AmbientLow = new(0.42f, 0.44f, 0.50f),
        AmbientHigh = new(0.62f, 0.68f, 0.76f),
        Sun = new(0.52f, 0.47f, 0.38f),
        SunDirection = Vector3.Normalize(new(-0.45f, 0.75f, 0.50f)),
        Haze = Palette.Haze,
        Horizon = Palette.Horizon,
        HillTint = Palette.White,
        CloudTint = Palette.White,
        SoftGlow = 1f,
        Headlight = new(0.20f, 0.19f, 0.14f),
    };

    public static readonly Lighting Night = new()
    {
        AmbientLow = new(0.13f, 0.155f, 0.24f),
        AmbientHigh = new(0.18f, 0.22f, 0.34f),
        Sun = new(0.12f, 0.15f, 0.22f),
        SunDirection = Vector3.Normalize(new(0.34f, 0.36f, -0.87f)),
        Haze = new(24, 34, 60, 255),
        Horizon = Palette.NightHorizon,
        HillTint = new(120, 128, 176, 255),
        CloudTint = new(150, 160, 205, 255),
        SoftGlow = 0.12f,
        Headlight = new(1.75f, 1.62f, 1.28f),
        IsNight = true,
    };

    /// <summary>In the mountains the air is clear, and the haze over the valleys is blue.</summary>
    static readonly Lighting mountainDay = Day.Clear(new(190, 216, 234, 255)), mountainNight = Night.Clear(new(34, 48, 82, 255));

    public static Lighting Of(Track track, bool night) =>
        track.Kind == TrackKind.Mountain ? (night ? mountainNight : mountainDay) : night ? Night : Day;

    Lighting Clear(Color haze) => new()
    {
        AmbientLow = AmbientLow, AmbientHigh = AmbientHigh, Sun = Sun, SunDirection = SunDirection, Haze = haze, Horizon = Horizon, HillTint = HillTint,
        CloudTint = CloudTint, SoftGlow = SoftGlow, Headlight = Headlight, IsNight = IsNight, Clearness = 1.6f,
    };
}

/// <summary>Where the motorcycle's headlight is and where it points.</summary>
readonly record struct Headlight(Vector3 Position, Vector3 Forward, Vector3 Right, float Strength = 1f)
{
    /// <summary>The lamp of a bike that stands or lies somewhere.</summary>
    /// <param name="lamp">Its place on the bike.</param>
    public static Headlight Of(Matrix4x4 bike, Vector3 lamp) => new(
        Vector3.Transform(lamp, bike),
        Vector3.TransformNormal(Vector3.Normalize(new(0f, -0.05f, -1f)), bike),
        Vector3.TransformNormal(Vector3.UnitX, bike));

    /// <summary>A lamp on top of the camera, so nobody misses a crash in the dark.</summary>
    public static Headlight Of(Camera3D camera)
    {
        Vector3 forward = Vector3.Normalize(camera.Target - camera.Position);
        return new(camera.Position, forward, Vector3.Normalize(Vector3.Cross(forward, camera.Up)), 0.5f);
    }
}
