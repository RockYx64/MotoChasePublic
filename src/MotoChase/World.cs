using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Sky, hills and the road with its surroundings. Everything is derived from the distance, so it never ends.</summary>
sealed class World
{
    const int ViewDistance = 15;

    readonly Mesh daySky, nightSky, stars, hills, clouds;
    /// <summary>One for every road, in the order of <see cref="TrackKind"/>.</summary>
    readonly Scenery[] sceneries = [new HighwayScenery(), new ForestScenery(), new MountainScenery()];
    /// <summary>The same places as the jet sees them.</summary>
    static readonly Func<Landscape>[] fromAbove = [() => new FarmlandFromAbove(), () => new ForestFromAbove(), () => new MountainsFromAbove()];
    /// <summary>Built when somebody flies there for the first time, because most players never do.</summary>
    readonly Landscape?[] landscapes = new Landscape?[fromAbove.Length];
    /// <summary>How much further away the sky is for the jet, so that it stays behind everything the jet can see.</summary>
    const float SkyFromAbove = 3.5f;
    float skyYaw, cloudDrift, time;

    public World()
    {
        daySky = BuildSky(Palette.Horizon, Palette.SkyMid, Palette.SkyTop, Sun);
        nightSky = BuildSky(Palette.NightHorizon, Palette.NightSkyMid, Palette.NightSkyTop, Moon);
        stars = BuildStars();
        hills = BuildHills();
        clouds = BuildClouds();
    }

    static void Sun(MeshBuilder b)
    {
        Vector3 dir = Lighting.Day.SunDirection;
        b.Cylinder(dir * 1380, dir * 1340, 120, 120, 24, new(255, 244, 196, 255));
    }

    static void Moon(MeshBuilder b)
    {
        // Seen from the middle of the world: x to the right, y up, -z towards the moon.
        b.Transform = Matrix4x4.CreateWorld(Vector3.Zero, Lighting.Night.SunDirection, Vector3.UnitY);
        const int segments = 28;
        (float Radius, float Alpha)[] glow = [(62f, 0.4f), (110f, 0.16f), (230f, 0f)];
        for (int ring = 0; ring + 1 < glow.Length; ring++)
            for (int i = 0; i < segments; i++)
                b.Quad(Point(glow[ring].Radius, i + 1), Point(glow[ring].Radius, i), Point(glow[ring + 1].Radius, i), Point(glow[ring + 1].Radius, i + 1),
                    Util.Fade(new(170, 190, 240, 255), glow[ring].Alpha), Util.Fade(new(170, 190, 240, 255), glow[ring + 1].Alpha));
        b.Cylinder(new(0, 0, -1380), new(0, 0, -1340), 64, 64, segments, new(240, 242, 232, 255));
        foreach (var (x, y, radius) in new[] { (-20f, 18f, 15f), (22f, 26f, 8f), (12f, -20f, 19f), (-30f, -20f, 9f), (36f, 0f, 7f) })
            b.Cylinder(new(x, y, -1339), new(x, y, -1337), radius, radius, 14, new(212, 216, 212, 255));
        b.Transform = Matrix4x4.Identity;

        static Vector3 Point(float radius, int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
            return new Vector3(cos * radius, sin * radius, -1360);
        }
    }

    static Mesh BuildStars()
    {
        var b = new MeshBuilder { Glow = true, Sky = true };
        for (int i = 0; i < 420; i++)
        {
            float lat = MathF.Asin(Util.Lerp(0.06f, 1f, Util.Hash01(i, 60))), lon = MathF.Tau * Util.Hash01(i, 61);
            b.Transform = Matrix4x4.CreateRotationZ(MathF.Tau * Util.Hash01(i, 62)) * Matrix4x4.CreateWorld(Vector3.Zero,
                new(MathF.Cos(lat) * MathF.Cos(lon), MathF.Sin(lat), MathF.Cos(lat) * MathF.Sin(lon)), Vector3.UnitY);
            float size = Util.Lerp(1.6f, 4.4f, MathF.Pow(Util.Hash01(i, 63), 3f));
            Color c = Util.Mix(new(150, 172, 226, 255), new(255, 246, 224, 255), Util.Hash01(i, 64));
            b.Quad(new(-size, -size, -1440), new(size, -size, -1440), new(size, size, -1440), new(-size, size, -1440), c);
        }
        return b.Build();
    }

    static Mesh BuildSky(Color horizon, Color mid, Color top, Action<MeshBuilder> light)
    {
        var b = new MeshBuilder { Glow = true, Sky = true };
        const int segments = 32, rings = 10;
        const float radius = 1450;
        for (int ring = -2; ring < rings; ring++)
            for (int i = 0; i < segments; i++)
                b.Quad(Point(ring, i), Point(ring, i + 1), Point(ring + 1, i + 1), Point(ring + 1, i), Shade(ring), Shade(ring + 1));

        light(b);
        return b.Build();

        static Vector3 Point(int ring, int i)
        {
            float lat = MathF.PI / 2 * ring / rings, lon = MathF.Tau * i / segments;
            return radius * new Vector3(MathF.Cos(lat) * MathF.Cos(lon), MathF.Sin(lat), MathF.Cos(lat) * MathF.Sin(lon));
        }

        Color Shade(int ring)
        {
            float t = Math.Clamp(ring / (float)rings, 0, 1);
            return t < 0.3f ? Util.Mix(horizon, mid, t / 0.3f) : Util.Mix(mid, top, (t - 0.3f) / 0.7f);
        }
    }

    static Mesh BuildHills()
    {
        var b = new MeshBuilder { Sky = true };
        for (int layer = 0; layer < 2; layer++)
        {
            float distance = layer == 0 ? 1150 : 930;
            for (int i = 0; i < 22; i++)
            {
                float angle = MathF.Tau * (i + Util.Hash01(i, layer) * 0.8f) / 22;
                float height = Util.Lerp(55, 130, Util.Hash01(i, layer, 1)) * (layer == 0 ? 1.35f : 0.8f);
                Color c = Util.Mix(new(104, 176, 104, 255), Palette.Horizon, layer == 0 ? 0.68f : 0.42f);
                b.Ellipsoid(new(MathF.Cos(angle) * distance, -40, MathF.Sin(angle) * distance),
                    new(Util.Lerp(150, 260, Util.Hash01(i, layer, 2)), height + 40, 130), 8, 14, c);
            }
        }
        return b.Build();
    }

    static Mesh BuildClouds()
    {
        var b = new MeshBuilder { Sky = true, SoftGlow = 0.72f };
        for (int i = 0; i < 15; i++)
        {
            float angle = MathF.Tau * (i + Util.Hash01(i, 40) * 0.7f) / 15, height = Util.Lerp(210, 560, Util.Hash01(i, 41));
            var center = new Vector3(MathF.Cos(angle) * 1050, height, MathF.Sin(angle) * 1050);
            var along = new Vector3(-MathF.Sin(angle), 0, MathF.Cos(angle));
            float size = Util.Lerp(34, 62, Util.Hash01(i, 42));
            for (int p = -2; p <= 2; p++)
            {
                float r = size * (1f - MathF.Abs(p) * 0.24f) * Util.Lerp(0.85f, 1.15f, Util.Hash01(i, 43, p));
                b.Ellipsoid(center + along * (p * size * 0.85f) + new Vector3(0, r * 0.25f, 0), new(r, r * 0.72f, r), 6, 10, Palette.White);
            }
        }
        return b.Build();
    }

    /// <param name="travelled">Metres moved since the last call; curves turn the sky accordingly.</param>
    public void Update(Track track, double s, float travelled, float dt)
    {
        skyYaw += track.Curvature(s) * travelled;
        cloudDrift += dt * 0.004f;
        time += dt;
    }

    /// <param name="viewZ">Forward direction of the camera along z: -1 looks ahead, +1 looks back.</param>
    /// <param name="lampZ">From where the headlight makes the reflectors along the road shine, or null if it does not.</param>
    /// <param name="sight">How much further than usual one can see ahead.</param>
    public void Draw(Renderer r, Track track, Lighting light, double origin, Vector3 cameraPosition, float viewZ, float? lampZ, float sight = 1f)
    {
        // Uphill the picture is tilted together with the road, but the sky is not.
        Matrix4x4 at = Matrix4x4.CreateScale(track.FromAbove ? SkyFromAbove : 1f) * r.Path.Tilt * Matrix4x4.CreateTranslation(cameraPosition);
        Matrix4x4 turned = Matrix4x4.CreateRotationY(track.Heading?.Invoke(origin) ?? skyYaw) * at;
        r.Draw(light.IsNight ? nightSky : daySky, track.Heading == null ? at : turned);
        if (light.IsNight) r.Draw(stars, turned);
        r.Draw(clouds, Matrix4x4.CreateRotationY(cloudDrift) * turned, light.CloudTint);
        if (track.FromAbove)
        {
            r.Draw(hills, turned, light.HillTint);
            int kind = (int)track.Kind;
            (landscapes[kind] ??= fromAbove[kind]()).Draw(r, origin, viewZ, time, light, sight);
            return;
        }

        Scenery scenery = sceneries[(int)track.Kind];
        r.Draw(scenery.Horizon ?? hills, turned, light.HillTint);

        int ahead = viewZ < 0.75f ? (int)MathF.Ceiling(ViewDistance * sight) : 3, behind = viewZ > -0.75f ? ViewDistance : 4;
        scenery.Draw(r, origin, behind, ahead, time, light.IsNight, lampZ);
    }
}
