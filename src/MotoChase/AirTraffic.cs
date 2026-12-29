using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Something that flies, together with the place in the sky it moves around.</summary>
sealed class Aircraft : Vehicle
{
    public required AircraftType Kind;
    public float HomeX, HomeY, Phase;
    /// <summary>How far it leans to its side.</summary>
    public float Bank;
    /// <summary>A suitcase is already on its way there.</summary>
    public bool Expecting;

    /// <summary>Where the middle of one of its parts is, seen from the player's side.</summary>
    public Vector2 PlaceOf(in AirPart part) => new(X + part.Center.X * Direction, Y + part.Center.Y);
}

/// <summary>
/// Balloons, planes and worse, high above the road. The sky has no lanes: new aircraft appear in small groups at the
/// horizon, at any height and side, but some of them always right in the way of a player who does not move.
/// </summary>
sealed class AirTraffic(AircraftType[] types, Random rng)
{
    /// <summary>How far away new aircraft appear when one can see as far as on the ground. They are hardly visible there.</summary>
    const float SpawnAhead = 465f;
    /// <summary>They stay visible in the mirrors for a while.</summary>
    const float KeepBehind = 900f;
    /// <summary>Seconds between two groups at the start of a classic ride and after a long one, and the shortest distance in metres.</summary>
    const float StartSeconds = 1.9f, EndSeconds = 1.15f, ShortestGap = 300f;
    /// <summary>How much room the ones of the same group leave each other at least, so that a jet fits in between.</summary>
    const float Room = 22f;
    /// <summary>Every now and then somebody is exactly where the player is right now.</summary>
    const float AimedShare = 0.42f;

    readonly Mesh fist = VehicleModels.BuildFist(), sleeve = VehicleModels.BuildSleeve();
    readonly float shares = types.Sum(t => t.Share);
    double frontier;
    float clock;

    public readonly List<Aircraft> Aircraft = [];
    public TrafficDensity? Density { get; private set; }
    /// <summary>How much further than on the ground the player can see.</summary>
    public float Sight = 1f;

    float Horizon => SpawnAhead * Sight;

    /// <summary>Clears the sky and fills it again. The first seconds are free.</summary>
    /// <param name="density">Null in the classic mode, where it gets busier on the way.</param>
    public void Reset(Bike jet, Track track, TrafficDensity? density)
    {
        Aircraft.Clear();
        Density = density;
        // Time enough to try out the controls first.
        frontier = jet.S + 10.0 * jet.Speed;
        Fill(jet, track, 0f);
    }

    float Seconds(float difficulty) => Density switch
    {
        TrafficDensity.Light => 3.2f,
        TrafficDensity.Normal => 1.5f,
        TrafficDensity.Heavy => 1f,
        _ => Util.Lerp(StartSeconds, EndSeconds, difficulty),
    };

    /// <param name="difficulty">0 at the start of a classic ride, close to 1 after a long one.</param>
    public void Update(Bike jet, Track track, float difficulty, float dt)
    {
        clock += dt;
        foreach (Aircraft a in Aircraft)
        {
            a.AngryTime = MathF.Max(0f, a.AngryTime - dt);
            a.S += a.Speed * dt;
            if (a.Wrecked)
            {
                // Got a good shove, but nobody up there is ever hurt.
                a.Phase += dt;
                a.Bank = 0.45f * MathF.Sin(a.Phase * 5f) * MathF.Exp(MathF.Min(0f, a.AngryTime - 6f) * 0.5f);
                continue;
            }
            Move(a, a.Phase += dt * MathF.Tau / a.Kind.SwayTime);
        }
        Aircraft.RemoveAll(a => a.S < jet.S - KeepBehind);
        Fill(jet, track, difficulty);
    }

    static void Move(Aircraft a, float phase)
    {
        a.X = a.HomeX + MathF.Sin(phase) * a.Kind.Sway.X;
        a.Y = a.HomeY + MathF.Sin(phase * 0.73f + 1f) * a.Kind.Sway.Y;
        a.Bank = MathF.Cos(phase) * a.Kind.Sway.X * 0.016f;
    }

    void Fill(Bike jet, Track track, float difficulty)
    {
        if (Density == TrafficDensity.None) return;
        while (frontier < jet.S + Horizon)
        {
            // The busier the sky, the more come at once.
            float busy = Density switch { TrafficDensity.Light => 0f, TrafficDensity.Normal => 0.5f, TrafficDensity.Heavy => 1f, _ => difficulty };
            float roll = rng.NextSingle();
            int count = roll < 0.18f + 0.3f * busy ? 3 : roll < 0.6f + 0.3f * busy ? 2 : 1;
            for (int i = 0; i < count; i++) Spawn(jet, track, frontier + rng.Range(-60f, 60f), aimed: i == 0 && rng.NextSingle() < AimedShare);
            frontier += MathF.Max(ShortestGap, jet.Speed * Seconds(difficulty)) * rng.Range(0.65f, 1.35f);
        }
    }

    void Spawn(Bike jet, Track track, double s, bool aimed)
    {
        AircraftType type = Choose();
        int direction = type.Oncoming && track.Direction(0) < 0 && rng.NextSingle() < 0.5f ? -1 : 1;
        float speed = rng.Range(type.Cruise.Min, type.Cruise.Max);
        for (int attempt = 0; attempt < 14; attempt++)
        {
            // The middle of the sky is where everybody is, so that is where most of them are.
            float x = aimed && attempt < 4 ? jet.X + rng.Range(-9f, 9f) : (rng.Range(-1f, 1f) + rng.Range(-0.35f, 0.35f)) * 0.78f * Flight.HalfWidth;
            float y = aimed && attempt < 4 ? jet.Y + rng.Range(-7f, 7f) : rng.Range(type.Band.Low, type.Band.High);
            x = Math.Clamp(x, -Flight.HalfWidth + 6f, Flight.HalfWidth - 6f);
            y = Math.Clamp(y, type.Band.Low, type.Band.High);
            var a = new Aircraft
            {
                Type = type, Kind = type, Paint = rng.Next(type.Paints.Length), S = s, HomeX = x, HomeY = y, Phase = rng.Range(0f, MathF.Tau),
                Speed = speed * direction, DesiredSpeed = speed, Direction = direction,
            };
            Move(a, a.Phase);
            if (Aircraft.Exists(other => InTheWay(a, other, jet))) continue;
            Aircraft.Add(a);
            return;
        }
    }

    AircraftType Choose()
    {
        float roll = rng.NextSingle() * shares;
        foreach (AircraftType type in types)
            if ((roll -= type.Share) < 0f) return type;
        return types[0];
    }

    /// <summary>
    /// True if two of them could touch each other, or leave a gap that looks like a way through but is none. Only the time
    /// matters until the player has passed them.
    /// </summary>
    static bool InTheWay(Aircraft a, Aircraft b, Bike jet)
    {
        float across = (a.Kind.Width + b.Kind.Width) / 2f + Room, up = a.Kind.Reach + b.Kind.Reach + Room;
        if (MathF.Abs(a.HomeX - b.HomeX) > across || MathF.Abs(a.HomeY - b.HomeY) > up) return false;
        float seconds = (float)Math.Max(1.0, (Math.Max(a.S, b.S) - jet.S) / MathF.Max(60f, jet.Speed));
        double apart = a.S - b.S, later = apart + (a.Speed - b.Speed) * seconds;
        return apart > 0 != later > 0 || Math.Min(Math.Abs(apart), Math.Abs(later)) < 150;
    }

    /// <summary>
    /// The strongest contact with anything that flies. The jet is a flat box that turns when it banks, so it fits through
    /// narrow gaps on its side.
    /// </summary>
    /// <param name="away">Out of the way of the other one, across the sky.</param>
    public Contact Collide(Bike jet, out Aircraft? other, out Vector2 away)
    {
        const float flat = 0.75f;
        (float sin, float cos) = MathF.SinCos(jet.Lean);
        var half = new Vector2(MathF.Abs(cos) * jet.HalfWidth + MathF.Abs(sin) * flat, MathF.Abs(sin) * jet.HalfWidth + MathF.Abs(cos) * flat);
        Contact result = Contact.None;
        (other, away) = (null, Vector2.Zero);
        foreach (Aircraft a in Aircraft)
        {
            float ahead = (float)(a.S - jet.S), apart = MathF.Abs(ahead) - a.HalfLength - jet.HalfLength;
            if (apart > 0f || a.Wrecked) continue;
            foreach (AirPart part in a.Kind.Parts)
            {
                Vector2 gap = new Vector2(jet.X, jet.Y) - a.PlaceOf(part);
                var beyond = new Vector2(MathF.Abs(gap.X) - half.X - part.Half.X, MathF.Abs(gap.Y) - half.Y - part.Half.Y);
                float clearance = (beyond.X > 0f || beyond.Y > 0f ? Vector2.Max(beyond, Vector2.Zero).Length() : MathF.Max(beyond.X, beyond.Y)) - part.Radius;
                a.MinClearance = MathF.Min(a.MinClearance, MathF.Max(0f, clearance));
                // Seen from above the parts are not all in the same place: whoever is over the tail does not touch the wings.
                float along = MathF.Abs(ahead - part.Center.Z * a.Direction) - part.Half.Z - part.Radius - jet.HalfLength;
                if (clearance > 0f || along > 0f) continue;
                Contact contact = clearance > -1.1f ? Contact.Scrape : Contact.Crash;
                // A brush counts once. Everything after that belongs to it, unless it gets much worse.
                if (contact == Contact.Scrape && a.Touched) continue;
                a.Touched = true;
                if (contact <= result) continue;
                (result, other) = (contact, a);
                away = gap.LengthSquared() > 0.01f ? Vector2.Normalize(gap) : Vector2.UnitY;
            }
        }
        return result;
    }

    /// <summary>The first aircraft that is hit between two places on the way, or null.</summary>
    /// <param name="aim">How close is close enough, in metres.</param>
    public Aircraft? Shoot(double from, double to, Vector2 place, float aim)
    {
        Aircraft? hit = null;
        foreach (Aircraft a in Aircraft)
        {
            if (a.Wrecked || a.S + a.HalfLength < from || a.S - a.HalfLength > to || hit != null && a.S > hit.S) continue;
            foreach (AirPart part in a.Kind.Parts)
            {
                Vector2 beyond = Vector2.Abs(place - a.PlaceOf(part)) - new Vector2(part.Half.X, part.Half.Y);
                if (Vector2.Max(beyond, Vector2.Zero).Length() < part.Radius + aim) hit = a;
            }
        }
        return hit;
    }

    /// <summary>The same as for the road, see <see cref="Traffic.CollectOvertakes"/>.</summary>
    public void CollectOvertakes(Bike jet, List<(Vehicle Vehicle, float Clearance)> result)
    {
        result.Clear();
        foreach (Aircraft a in Aircraft)
        {
            if (a.Overtaken || jet.S - a.S <= a.HalfLength + jet.HalfLength) continue;
            a.Overtaken = true;
            if (!a.Touched) result.Add((a, a.MinClearance));
        }
    }

    /// <summary>Moves a camera out of whatever it is in.</summary>
    /// <param name="origin">The place along the way that is at zero for the camera.</param>
    public void PushOut(ref Vector3 place, double origin)
    {
        foreach (Aircraft a in Aircraft)
            foreach (AirPart part in a.Kind.Parts)
            {
                Vector3 way = place - new Vector3(a.PlaceOf(part), -(float)(a.S - origin) + part.Center.Z * a.Direction),
                    size = part.Half + new Vector3(part.Radius + 1.5f);
                if (MathF.Abs(way.X) >= size.X || MathF.Abs(way.Y) >= size.Y || MathF.Abs(way.Z) >= size.Z) continue;
                // Up or down is the shortest way out of most of them.
                place.Y += (way.Y < 0f ? -size.Y : size.Y) - way.Y;
            }
    }

    /// <summary>True for a camera that flies through something. Better not to show it for that moment.</summary>
    static bool Surrounds(Aircraft a, Vector3 camera, double origin)
    {
        // After a crash the camera flies right through whatever was hit.
        float z = -(float)(a.S - origin), near = a.Wrecked ? 9f : 0.6f;
        if (MathF.Abs(z - camera.Z) > a.HalfLength + near + 1.4f) return false;
        foreach (AirPart part in a.Kind.Parts)
        {
            Vector3 way = Vector3.Abs(camera - new Vector3(a.PlaceOf(part), z + part.Center.Z * a.Direction)) - part.Half;
            if (Vector3.Max(way, Vector3.Zero).Length() < part.Radius + near) return true;
        }
        return false;
    }

    static Matrix4x4 Place(Aircraft a, double origin) =>
        Matrix4x4.CreateRotationZ(-a.Bank) * Matrix4x4.CreateRotationY(a.Direction > 0 ? 0f : MathF.PI)
        * Matrix4x4.CreateTranslation(a.X, a.Y, -(float)(a.S - origin));

    /// <param name="camera">Where the picture is made, as if the way was straight.</param>
    /// <param name="viewZ">Forward direction of the camera along z: -1 looks ahead, +1 looks back.</param>
    public void Draw(Renderer r, double origin, bool night, Vector3 camera, float viewZ)
    {
        // Beyond this nobody can see whether something turns.
        const float detail = 1500f;
        foreach (Aircraft a in Aircraft)
        {
            AircraftType type = a.Kind;
            // Behind the camera, or around it.
            if (((float)(a.S - origin) + camera.Z) * viewZ > a.HalfLength + 30f && MathF.Abs(viewZ) > 0.75f || Surrounds(a, camera, origin)) continue;
            Matrix4x4 m = Place(a, origin);
            r.Draw((night ? type.Night : type.Paints)[a.Paint], m);
            if (Math.Abs(a.S - origin) > detail) continue;

            if (type.Moving is Mesh moving)
                foreach (Vector3 place in type.MovingPlaces)
                {
                    Matrix4x4 at = Matrix4x4.CreateTranslation(place) * m;
                    if (type.Moves == Movement.Propeller) r.Draw(moving, Matrix4x4.CreateRotationZ(clock * 34f + a.Phase) * at);
                    else if (type.Moves == Movement.Ring) r.Draw(moving, Matrix4x4.CreateRotationY(clock * 2.6f) * at);
                    else
                        foreach (int side in Util.Sides)
                            r.Draw(moving, Matrix4x4.CreateRotationZ(0.2f + 0.75f * MathF.Sin(clock * 17f + a.Phase)) * Matrix4x4.CreateRotationY(side > 0 ? 0f : MathF.PI)
                                * Matrix4x4.CreateTranslation(place.X * side, place.Y, place.Z) * m);
                }

            if (a.AngryTime <= 0f) continue;
            float shake = MathF.Sin(a.AngryTime * 19f), raise = Util.SmoothStep(a.AngryTime * 4f);
            Matrix4x4 arm = Matrix4x4.CreateScale(type.FistScale) * Matrix4x4.CreateRotationX(shake * 0.5f)
                * Matrix4x4.CreateRotationZ(Util.Lerp(2.4f, 0.55f, raise)) * Matrix4x4.CreateTranslation(type.Fist);
            r.Draw(sleeve, arm * m, type.Sleeve);
            r.Draw(fist, arm * m);
        }
    }

    /// <summary>What shines or can be seen through. Belongs between <see cref="Renderer.BeginGlow"/> and EndGlow.</summary>
    public void DrawLights(Renderer r, double origin, bool night)
    {
        foreach (Aircraft a in Aircraft)
        {
            Matrix4x4 m = Place(a, origin);
            if (a.Kind.Beam is Mesh beam) r.Draw(beam, m, night ? Palette.White : new(255, 255, 255, 150));
            if (!night) continue;
            foreach (AirLamp lamp in a.Kind.Lamps)
                if (!lamp.Blinks || (clock + a.Phase) % 1.1f < 0.16f) r.Halo(Vector3.Transform(lamp.Place, m), lamp.Size, lamp.Color);
        }
    }
}
