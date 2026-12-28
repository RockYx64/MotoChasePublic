using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The view from outside while riding. The camera follows on an invisible stick that the mouse turns around the vehicle.
/// Everything is measured from the vehicle like the rest of the picture (x across the road, z backwards), so nothing
/// trembles at any speed. Only for the eye: the ride does not notice who is watching it.
/// </summary>
/// <param name="ride">Swings the stick round when the vehicle turns.</param>
sealed class ChaseCamera(RideView ride)
{
    /// <summary>How a kind of vehicle is filmed.</summary>
    /// <param name="Distance">Length of the stick.</param>
    /// <param name="Height">Where on the vehicle the stick is fixed.</param>
    /// <param name="Elevation">How steeply it goes up, in radians.</param>
    /// <param name="Room">What the camera leaves free around the vehicle, measured from its middle.</param>
    readonly record struct Rig(float Distance, float Height, float Elevation, Vector3 Room);

    /// <summary>How far the mouse can raise and lower the camera.</summary>
    const float Lowest = -0.1f, Highest = 1.2f;
    /// <summary>Never below the first height or above the second one: bridges and signs hang just over it.</summary>
    const float Ground = 0.45f, Ceiling = 5.2f;
    /// <summary>
    /// How far the camera stays away from the guard rails. Behind them are posts, bushes and trees, and some of those lean
    /// over the road.
    /// </summary>
    const float RailSpace = 0.35f;
    /// <summary>How far it stays away from other vehicles, beside and above them.</summary>
    const float Space = 0.35f;
    /// <summary>Seconds the mouse has to rest before the camera goes back behind the vehicle.</summary>
    const float Patience = 1.8f;

    /// <summary>On which side the camera passes the vehicles around it: -1, 1, or 0 if there is no way past.</summary>
    readonly Dictionary<Vehicle, int> sides = [];

    Rig rig;
    /// <summary>How far the camera has to be away from where the mouse wants it, and how much of the way there is still missing.</summary>
    Vector3 detour, lag;
    Vector3 position, pivot, lastPlace, lastWanted;
    float x, lastX, y, lastY, pace, lastSpeed, stretch, arrival, yaw, pitch, idle;
    /// <summary>How far the camera looks to another side than the mouse wants, because it had to make way for something.</summary>
    float aside;

    /// <summary>Where the stick points: the mouse turns it, and so does the vehicle.</summary>
    float Stick => yaw - ride.Course;

    /// <summary>How far away the camera is from what it looks at.</summary>
    public float Reach => Vector3.Distance(position, pivot);

    static Rig RigOf(BikeType type) => type.Class switch
    {
        BikeClass.Car => new(7.2f, 1.15f, 0.25f, new(1.9f, 1.7f, 3.3f)),
        BikeClass.Tank => new(9.4f, 1.9f, 0.25f, new(2.2f, 2.2f, 3.9f)),
        BikeClass.Jet => new(16.5f, 1.2f, 0.23f, Vector3.Zero),
        _ => new(4.7f, 1.25f, 0.27f, new(1.3f, 1.7f, 2f)),
    };

    /// <summary>Starts a little closer to the vehicle and glides to its place.</summary>
    public void Reset(Bike bike, Traffic traffic)
    {
        rig = RigOf(bike.Type);
        x = lastX = bike.X;
        y = lastY = bike.Y;
        pace = lastSpeed = bike.Speed;
        stretch = yaw = pitch = idle = 0f;
        arrival = 0.65f;
        detour = Vector3.Zero;
        sides.Clear();
        Place(bike, traffic, 0f);
        lag = Vector3.Zero;
        position = lastPlace;
        aside = Aside();
    }

    /// <param name="mouse">How far the mouse has moved, in radians.</param>
    public void Update(Bike bike, Traffic traffic, Vector2 mouse, float dt)
    {
        Turn(mouse, dt);
        x = Follow(x, lastX, bike.X, 9f, dt);
        lastX = bike.X;
        y = Follow(y, lastY, bike.Y, 10f, dt);
        lastY = bike.Y;
        // Falls back a little when the vehicle pulls away and comes closer when it brakes.
        pace = Follow(pace, lastSpeed, bike.Speed, 2.5f, dt);
        lastSpeed = bike.Speed;
        stretch = Util.Damp(stretch, Math.Clamp((bike.Speed - pace) * 0.05f, -0.4f, 0.6f), 5f, dt);
        arrival = Util.Damp(arrival, 1f, 6f, dt);
        Place(bike, traffic, dt);
        // Pushed over to the other side of the vehicle, the camera turns round instead of cutting.
        float turn = MathF.IEEERemainder(Aside() - aside, MathF.Tau), most = 9f * dt;
        aside += Math.Clamp(turn, -most, most);
    }

    /// <summary>
    /// If something is in the way, the camera is not where the mouse wants it. It still has to look at the vehicle, but
    /// right above it the direction would jump around, so there the mouse decides.
    /// </summary>
    float Aside()
    {
        Vector3 stick = position - pivot;
        var (sin, cos) = MathF.SinCos(Stick);
        return MathF.IEEERemainder(MathF.Atan2(stick.X + 2f * sin, stick.Z + 2f * cos) - Stick, MathF.Tau);
    }

    /// <summary>As in first person, moving the mouse to the right shows what is on the right.</summary>
    void Turn(Vector2 mouse, float dt)
    {
        yaw = MathF.IEEERemainder(yaw - mouse.X, MathF.Tau);
        pitch = Math.Clamp(pitch + mouse.Y, Lowest - rig.Elevation, Highest - rig.Elevation);
        idle = mouse.LengthSquared() > 0f ? 0f : idle + dt;
        if (idle < Patience) return;
        // Starts and ends gently. From the front it is half a turn, which must not become a whip.
        float rate = 3.5f * Util.SmoothStep((idle - Patience) / 0.5f), most = 3.2f * dt;
        yaw -= Math.Clamp(yaw * (1f - MathF.Exp(-rate * dt)), -most, most);
        pitch *= MathF.Exp(-rate * dt);
    }

    /// <summary>
    /// Smooth following that does not depend on the length of the time steps, as long as the target moves evenly within
    /// one of them.
    /// </summary>
    static float Follow(float current, float from, float to, float rate, float dt)
    {
        if (dt <= 0f) return current;
        float lag = (to - from) / (rate * dt);
        return to - lag + (current - from + lag) * MathF.Exp(-rate * dt);
    }

    void Place(Bike bike, Traffic traffic, float dt)
    {
        float elevation = rig.Elevation + pitch;
        // The wide picture at high speed would make the vehicle small.
        float length = (rig.Distance * (1f - 0.16f * Growth(bike)) + stretch) * arrival;
        var (sin, cos) = MathF.SinCos(Stick);
        float flat = length * MathF.Cos(elevation);
        pivot = new(x, y + rig.Height + 0.25f * bike.Lift, 0f);
        Vector3 wanted = pivot + new Vector3(sin * flat, length * MathF.Sin(elevation), cos * flat);
        if (bike.Type.Flies)
        {
            // Nothing but air around it. The jet pulls away much further when it speeds up.
            position = lastPlace = wanted + new Vector3(sin, 0f, cos) * (3f * stretch);
            return;
        }

        // Where the road is too narrow for the stick, the camera goes up instead of out.
        wanted.Y += 0.5f * MathF.Max(0f, MathF.Abs(wanted.X) - traffic.Track.RailX + RailSpace);
        wanted = Inside(traffic.Track, wanted);
        // What had to be avoided is forgotten slowly, so the camera glides back.
        Vector3 p = Inside(traffic.Track, wanted + detour * MathF.Exp(-4f * dt));
        Avoid(ref p, bike, traffic);
        // Beside a rail the camera looks down from above instead of standing inside the vehicle.
        Vector3 away = (p - new Vector3(bike.X, 0f, 0f)) / rig.Room;
        float above = Util.SmoothStep((1.6f - away.X * away.X - away.Z * away.Z) / 1f);
        p.Y = MathF.Max(p.Y, Util.Lerp(Ground, pivot.Y + rig.Room.Y, above));
        p = Inside(traffic.Track, p);
        detour = p - wanted;
        // Smooth movements are followed exactly. Where the place jumps, the camera glides there instead.
        Vector3 step = p - lastPlace;
        float most = (12f * dt + (wanted - lastWanted).Length() * 1.3f) / MathF.Max(step.Length(), 0.001f);
        lag = (lag - step * MathF.Max(0f, 1f - most)) * MathF.Exp(-14f * dt);
        (lastPlace, lastWanted) = (p, wanted);
        position = Inside(traffic.Track, p + lag);
        // Gliding must not lead through a vehicle that the place itself has already avoided.
        foreach (Vehicle v in traffic.Vehicles)
            if (Within(v, position, bike, 0.1f)) (position, lag) = (p, Vector3.Zero);
    }

    /// <summary>Between the guard rails, and between the road and the bridges.</summary>
    static Vector3 Inside(Track track, Vector3 p)
    {
        float side = track.RailX - RailSpace;
        return new(Math.Clamp(p.X, -side, side), Math.Clamp(p.Y, Ground, Ceiling), p.Z);
    }

    /// <summary>
    /// Keeps the camera out of the other vehicles. It passes them on the side where it already is, or where the player has
    /// passed. Whoever comes up right behind the player pushes it forward, and if there is no other way, it looks over the
    /// roof.
    /// </summary>
    void Avoid(ref Vector3 p, Bike bike, Traffic traffic)
    {
        foreach (Vehicle v in sides.Keys)
            if (!traffic.Vehicles.Contains(v)) sides.Remove(v);

        foreach (Vehicle v in traffic.Vehicles)
        {
            float distance = (float)(bike.S - v.S), ahead = distance - p.Z, half = v.HalfWidth + Space, reach = v.HalfLength + Space;
            float gap = MathF.Abs(ahead) - reach;
            // The faster they get close to each other, the earlier the camera has to move.
            float closing = ahead > 0f ? v.Speed - bike.Speed : bike.Speed - v.Speed, notice = 0.6f + MathF.Max(0f, closing) * 0.4f;
            if (gap > notice)
            {
                sides.Remove(v);
                continue;
            }
            // Vehicles that change lanes stand at an angle.
            float middle = v.X + MathF.Tan(Traffic.Yaw(v)) * Math.Clamp(ahead, -v.HalfLength, v.HalfLength);
            if (!sides.TryGetValue(v, out int side)) sides[v] = side = SideOf(v, p.X - middle, half, bike);
            float top = v.Type.Height + Space;
            if (p.Y >= top) continue;

            float urgency = Util.SmoothStep(1f - gap / notice);
            if (side != 0)
            {
                float depth = half - side * (p.X - middle);
                if (depth > 0f) p.X += side * depth * urgency;
                continue;
            }
            if (MathF.Abs(p.X - middle) >= half) continue;
            // Straight behind or in front of the player: into the space between the two, as far as there is any.
            float nearest = rig.Room.Z * 1.1f, free = MathF.Abs(distance) - reach;
            if (distance > 0f == p.Z > 0f && MathF.Abs(p.Z) > free) p.Z = MathF.CopySign(MathF.Max(MathF.Min(nearest, MathF.Abs(p.Z)), free), p.Z);
            float over = Util.SmoothStep((nearest + 0.8f - free) / 0.8f);
            if (over > 0f) p.Y = MathF.Max(p.Y, Util.Lerp(p.Y, top, over * urgency));
        }

        // Two vehicles may leave no room between them, and neither may a vehicle and the guard rail.
        p = Inside(traffic.Track, p);
        foreach (Vehicle v in traffic.Vehicles)
            if (Within(v, p, bike, 0.15f)) p.Y = MathF.Max(p.Y, v.Type.Height + Space);
    }

    /// <summary>True if the place is inside a vehicle or closer to it than this.</summary>
    static bool Within(Vehicle v, Vector3 p, Bike bike, float space) =>
        MathF.Abs((float)(bike.S - v.S) - p.Z) < v.HalfLength + space && MathF.Abs(p.X - v.X) < v.HalfWidth + space && p.Y < v.Type.Height + space;

    /// <param name="offset">How far beside the middle of the vehicle the camera is.</param>
    static int SideOf(Vehicle v, float offset, float half, Bike bike)
    {
        if (MathF.Abs(offset) >= half) return MathF.Sign(offset);
        float player = bike.X - v.X;
        return MathF.Abs(player) > v.HalfWidth + bike.HalfWidth * 0.6f ? MathF.Sign(player) : 0;
    }

    /// <summary>How much wider the picture is than at walking pace: 1 at 250 km/h, and up to 1.5 beyond that.</summary>
    static float Growth(Bike bike)
    {
        float ratio = MathF.Min(bike.Speed / bike.Type.FastSpeed, 2f), usual = MathF.Min(ratio, 1f);
        return MathF.Pow(usual, 1.6f) + 0.5f * (ratio - usual);
    }

    public Camera3D View(Bike bike, float time)
    {
        float growth = Growth(bike), fov = 57f + 17f * growth;
        Vector3 stick = position - pivot;
        float towards = Stick + aside, flat = new Vector2(stick.X, stick.Z).Length();
        float ahead = MathF.Cos(towards);
        // The vehicle belongs into the lower half of the picture, most of all when looking ahead. In a tight bend the tilted
        // view would push it out of the corner.
        float down = MathF.Atan2(stick.Y, MathF.Max(flat, 1f)) - fov * (0.09f + 0.045f * ahead - 0.17f * MathF.Abs(ride.Gaze) * MathF.Max(ahead, 0f)) * (MathF.PI / 180f);
        // Looks into the bend, unless the mouse wants to see something else.
        float roll = (bike.Type.Flies ? 0.5f * bike.Roll : (bike.Type.IsBike ? 0.13f : 0.07f) * ride.Tilt) * ahead;
        Matrix4x4 rotation = Matrix4x4.CreateRotationZ(-roll) * Matrix4x4.CreateRotationX(-down)
            * Matrix4x4.CreateRotationY(towards - 0.55f * ride.Gaze * MathF.Max(ahead, 0f));

        float usual = MathF.Min(growth, 1f), shake = 0.001f + 0.006f * usual * usual + 0.006f * (growth - usual) + 0.012f * bike.Wobble;
        Vector3 eye = position + new Vector3(MathF.Sin(time * 31f), MathF.Sin(time * 41f + 1f), 0f) * shake;
        return new()
        {
            Position = eye, Target = eye + Vector3.Transform(-Vector3.UnitZ, rotation), Up = Vector3.Transform(Vector3.UnitY, rotation),
            FovY = fov, Projection = CameraProjection.Perspective,
        };
    }
}
