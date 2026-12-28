using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The end of a ride high above the ground: the pilot leaves the jet together with the seat cushion, a parachute opens,
/// and the jet goes down on its own next to the road.
/// </summary>
sealed partial class CrashScene
{
    /// <summary>Seconds until the parachute is there, and how long it takes to open.</summary>
    const float ChuteAt = 1f, ChuteOpens = 0.7f;
    const float ChuteHeight = 7.5f;
    static Mesh? chute;

    float airTime;
    Vector3 glide;

    /// <summary>True once, in the moment in which the jet reaches the ground.</summary>
    public bool WreckHits { get; private set; }

    void BailOut(Bike jet, Random rng)
    {
        Vector3 middle = joints[Rider.Pelvis];
        // Out of the seat, away from whatever was in the way.
        var velocity = new Vector3(jet.SideSpeed * 0.3f + rng.Range(-3f, 3f), 21f, -Math.Clamp(jet.Speed * 0.3f, 45f, 90f));
        var spin = new Vector3(rng.Range(-5f, -3f), rng.Range(-2f, 2f), rng.Range(-1.5f, 1.5f));
        for (int i = 0; i < joints.Length; i++) previous[i] = joints[i] - (velocity + Vector3.Cross(spin, joints[i] - middle)) * Step;

        // The jet lands beside the road, where nobody is.
        float fall = MathF.Sqrt(2f * MathF.Max(5f, wreck.Y) / Gravity), side = wreck.X < 0f ? -1f : 1f, beside = side * MathF.Max(30f, MathF.Abs(wreck.X));
        wreckVelocity = new Vector3((beside - wreck.X) / fall, 0f, velocity.Z * 1.35f);
        wreckSpin = new Vector3(-0.5f, rng.Range(-0.4f, 0.4f), lieSide * 3.2f);
    }

    void StepInTheAir()
    {
        airTime += Step;
        Vector3 neck = joints[Rider.Neck];
        bool hangs = airTime > ChuteAt && neck.Y > 1.7f;
        if (!hangs) glide = (neck - previous[Rider.Neck]) / Step;
        StepRider();
        if (hangs)
        {
            // Hangs on the shoulders and drifts towards the road, so somebody can pick the pilot up.
            var wanted = new Vector3(Math.Clamp(-neck.X * 0.2f, -8f, 8f) + 1.6f * MathF.Sin(airTime * 1.3f), -6.5f, -9f);
            glide = Vector3.Lerp(glide, wanted, 3f * Util.SmoothStep((airTime - ChuteAt) / ChuteOpens) * Step);
            joints[Rider.Neck] = neck + glide * Step;
            // The air calms arms and legs down.
            for (int i = 0; i < joints.Length; i++) previous[i] += (joints[i] - previous[i] - glide * Step) * (1.5f * Step);
        }

        bool wasUp = !wreckLanded;
        StepWreck();
        WreckHits |= wasUp && wreckLanded;
        // Burning wrecks do not bounce around for long.
        if (wreckLanded) Slow(ref wreckVelocity, 22f);
    }

    /// <summary>The parachute above the pilot. It collapses once the pilot is on the ground.</summary>
    public void DrawChute(Renderer r, double origin)
    {
        if (!type.Flies || airTime < ChuteAt) return;
        float open = Util.SmoothStep((airTime - ChuteAt) / ChuteOpens);
        Vector3 neck = joints[Rider.Neck];
        float swing = 0.16f * MathF.Sin(airTime * 1.3f + 0.5f), wide = Util.Lerp(0.12f, 1f, open), down = Util.SmoothStep((2.2f - neck.Y) / 1.4f);
        r.Draw(chute ??= BuildChute(), Matrix4x4.CreateScale(wide * (1f + 0.25f * down), Util.Lerp(1f, 0.12f, down), wide * (1f + 0.25f * down))
            * Matrix4x4.CreateRotationZ(swing * (1f - down)) * Matrix4x4.CreateRotationX(-0.1f)
            * Matrix4x4.CreateTranslation(neck + new Vector3(0, 0, OffsetTo(origin))));
    }

    /// <summary>Stripes like a beach umbrella, seen from the shoulders of the pilot.</summary>
    static Mesh BuildChute()
    {
        var b = new MeshBuilder();
        const int segments = 16, rings = 5;
        const float radius = 4.4f;
        Color yellow = new(255, 206, 64, 255), purple = new(134, 98, 218, 255);
        for (int ring = 0; ring < rings; ring++)
            for (int i = 0; i < segments; i++)
            {
                Color color = i / 2 % 2 == 0 ? yellow : purple;
                Vector3 p0 = At(ring, i), p1 = At(ring, i + 1), p2 = At(ring + 1, i + 1), p3 = At(ring + 1, i), inside = new(0, ChuteHeight - 1f, 0);
                b.QuadOut(p0, p1, p2, p3, inside, color);
                // Also seen from below, where it is a little darker.
                b.QuadOut(p0, p1, p2, p3, inside + new Vector3(0, 60f, 0), Util.Mix(color, Palette.Black, 0.1f));
            }
        for (int i = 0; i < segments; i += 2) b.Cylinder(new(i < segments / 2 ? 0.2f : -0.2f, 0, 0), At(0, i), 0.02f, 0.02f, 3, Palette.White, caps: false);
        return b.Build();

        static Vector3 At(int ring, int i)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / segments);
            float up = MathF.PI / 2f * ring / rings, r = radius * MathF.Cos(up) * (i % 2 == 0 ? 1f : 0.94f);
            return new(sin * r, ChuteHeight + 2.6f * MathF.Sin(up) - (i % 2 == 0 ? 0f : 0.16f * MathF.Cos(up)), cos * r);
        }
    }
}
