using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What happens when the pilot of the jet pulls the trigger. The weapon itself is the <see cref="SuitcaseLauncher"/>.</summary>
sealed partial class Game
{
    /// <summary>What the sign says after a hit.</summary>
    static readonly string[] Deliveries = ["DELIVERED", "SPECIAL DELIVERY", "NO RETURNS", "EXPRESS MAIL", "CHECKED IN", "HEAVY LUGGAGE"];
    /// <summary>Whoever has not fired for this many seconds only wants to fly, and is not bothered by the sounds of the lock.</summary>
    const float Peaceful = 20f;

    SuitcaseLauncher? luggage;
    /// <summary>Seconds until the hint disappears that nobody was locked on.</summary>
    float noLock;

    /// <summary>Built together with the traffic it is for.</summary>
    public SuitcaseLauncher Luggage => luggage ??= new SuitcaseLauncher(AirTraffic, rng)
    {
        Hit = Deliver,
        Tick = step => { if (luggage!.Idle < Peaceful) audio?.LockTick(step); },
        LockedOn = () => { if (luggage!.Idle < Peaceful) audio?.LockedOn(); },
        Reloaded = () => audio?.Reload(),
    };

    void UseWeapon(in Controls controls, float dt)
    {
        // Aiming happens in the picture, so it has to be known before it is drawn.
        renderer.Follow(Track, bike.S);
        Camera3D view = Outside ? renderer.Path.Place(chase.View(bike, time), chase.Reach) : PilotCamera();
        Luggage.Aim(view, renderer.Path, bike, dt);

        noLock -= dt;
        Matrix4x4 place = BikeTransform();
        Vector3 left = Vector3.Transform(MeshBuilder.Mirror(FighterJet.Rack, -1), place), right = Vector3.Transform(FighterJet.Rack, place);
        Shot shot = Luggage.Fire(controls.Wheelie || controls.Fire, bike, left, right, CircleAside(view), dt);
        if (shot is Shot.Homing or Shot.Blind) audio?.Launch();
        if (shot == Shot.TooEarly) audio?.Click(false);
        if (shot == Shot.Blind) noLock = 1.6f;
    }

    /// <summary>Where the aiming circle points, in metres sideways and up for every metre along the way.</summary>
    Vector2 CircleAside(Camera3D view)
    {
        const float far = 800f;
        Vector3 forward = Vector3.Normalize(view.Target - view.Position);
        // Whoever looks around too far fires where the jet flies to.
        if (forward.Z > -0.8f) return new Vector2(bike.SideSpeed, bike.ClimbSpeed) / bike.Speed;
        Vector3 up = Vector3.Cross(Vector3.Normalize(Vector3.Cross(forward, view.Up)), forward);
        Vector3 goal = view.Position + (forward + up * (SuitcaseLauncher.CircleUp * MathF.Tan(view.FovY * MathF.PI / 360f))) * far;
        // There, the way has already turned a little.
        Matrix4x4.Invert(renderer.Path.Frame(-far), out Matrix4x4 straight);
        Vector3 flat = Vector3.Transform(goal, straight);
        return new Vector2(flat.X - bike.X, flat.Y - bike.Y) / far;
    }

    /// <summary>A suitcase has arrived.</summary>
    void Deliver(Aircraft a)
    {
        float pan = Math.Clamp((a.X - bike.X) * 0.006f, -0.6f, 0.6f);
        audio?.Explosion(pan, Math.Clamp(1.1f - (float)(a.S - bike.S) / 2200f, 0.4f, 1f));
        if (Array.Exists(a.Kind.Rests, rest => rest.Fall == Fall.Deflate)) audio?.Deflate(pan);
        else if (a.Type.Class == VehicleClass.Silly) audio?.Horn(a.Type.Horn, pan, 0.5f, 1f);
        speeches.RemoveAll(s => s.Speaker == a);
        if (Mode != Mode.Riding) return;
        noLock = 0f;
        score.Hit();
        hud.AddSign(Deliveries[(score.Hits - 1) % Deliveries.Length], score.Counts ? "+" + Score.HitPoints : "", SignStyle.Strong);
        // Parachute first, complaints later.
        Say(a, a.Kind.Farewells[rng.Next(a.Kind.Farewells.Length)]);
        speeches[^1].Age = -0.7f;
    }

    /// <summary>The aiming circle, the frame around whoever is in it, and the next suitcase.</summary>
    void DrawAim(Camera3D camera, Vector3 view, double origin, int width, int height)
    {
        hud.DrawRack(Luggage.Loaded, Luggage.Locked);
        // Looking back, there is nothing to aim at.
        if (view.Z < -0.5f && Density != TrafficDensity.None)
            hud.DrawCircle(new(width * 0.5f, height * 0.5f * (1f - SuitcaseLauncher.CircleUp)), height * 0.5f * SuitcaseLauncher.CircleRadius,
                Luggage.Target != null);
        // Between the signs and the target.
        float hint = height * 0.5f * (1f - SuitcaseLauncher.CircleUp - 0.55f * SuitcaseLauncher.CircleRadius);
        if (noLock > 0f) hud.DrawNoLock(new(width * 0.5f, hint), Density == TrafficDensity.None, noLock);
        foreach (Aircraft a in AirTraffic.Aircraft)
            if (a.Expecting && FindMark(a, camera, view, origin, width, height) is (Vector2 there, float small)) hud.DrawExpecting(there, small);
        if (Luggage.Target is Aircraft target && FindMark(target, camera, view, origin, width, height) is (Vector2 p, float half))
            hud.DrawLock(p, half, Luggage.Progress, Luggage.Waiting, Luggage.Sent == 0);
    }

    /// <summary>Where an aircraft is on the screen and half of its size there, both in pixels, or null if it is not in front of the camera.</summary>
    (Vector2 Place, float Half)? FindMark(Aircraft a, Camera3D camera, Vector3 view, double origin, int width, int height)
    {
        Vector3 middle = renderer.Path.Place(new(a.X, a.Y, -(float)(a.S - origin)));
        if (Vector3.Dot(middle - camera.Position, view) < 10f) return null;
        float size = MathF.Max(a.HalfWidth, a.Kind.Reach) / Vector3.Distance(middle, camera.Position);
        return (Raylib.GetWorldToScreenEx(middle, camera, width, height), height / (2f * MathF.Tan(camera.FovY * MathF.PI / 360f)) * size);
    }
}
