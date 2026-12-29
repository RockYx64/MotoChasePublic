using System.Numerics;
using Raylib_cs;

namespace MotoChase;

class Vehicle
{
    public required VehicleType Type;
    public int Paint;
    /// <summary>Position of the vehicle's middle along the road in metres.</summary>
    public double S;
    /// <summary>Speed along the road, negative for oncoming vehicles. The desired speed has no direction.</summary>
    public float X, Speed, DesiredSpeed;
    /// <summary>Height of the wheels, or of the middle of whatever flies.</summary>
    public float Y;
    /// <summary>How many metres the wheels have rolled, as far as the eye can follow. See <see cref="RideDetails.Seen"/>.</summary>
    public float Rolled;
    /// <summary>+1 drives the player's way, -1 comes towards the player.</summary>
    public int Direction = 1;
    public int Lane, TargetLane;
    /// <summary>-1 or +1 while indicating or changing lanes, as seen by the driver.</summary>
    public int Blink;
    public float SignalTime, ChangeProgress, ThinkTime, HornTime;
    public bool Braking, Wrecked, StuckBehindPlayer;
    /// <summary>Where in the lane the driver likes to be, measured from its middle.</summary>
    public float Habit;
    /// <summary>Distance from that place, and what the driver wants it to be for the next seconds.</summary>
    public float Aside, AsideTarget, AsideTime;
    /// <summary>Changes lanes quickly because the player asked for it.</summary>
    public bool Hurry;
    /// <summary>Moved to the edge for the player, so passing is no feat.</summary>
    public bool MadeRoom;
    /// <summary>Seconds the driver keeps flashing the headlights.</summary>
    public float FlashTime;
    /// <summary>Seconds the driver keeps shaking a fist.</summary>
    public float AngryTime;
    public ChaseState Chase;
    /// <summary>How often this tailgater has already hit the player.</summary>
    public int Rams;

    // Tracks how closely the player passes.
    public bool Alongside, Touched, Overtaken;
    public float MinClearance = float.MaxValue;

    public float HalfWidth => Type.Width / 2;
    public float HalfLength => Type.Length / 2;
    public bool StepsAside => AsideTime > 0f || Aside != 0f;
}

/// <summary>What an angry tailgater is up to. Everyone else is at <see cref="None"/>.</summary>
enum ChaseState { None, Approach, Tailgate, Ram, Leave }

enum Contact { None, Scrape, Bump, Crash }

/// <summary>How much traffic there is in free roam. The names are also what settings.txt calls them.</summary>
enum TrafficDensity { None, Light, Normal, Heavy }

/// <summary>What the traffic has to look out for: the bike, or the rider sliding along the road after a crash.</summary>
readonly record struct Obstacle(double S, float X, float Speed, float HalfWidth = 0.36f, float HalfLength = 1f)
{
    public Obstacle(Bike bike) : this(bike.S, bike.X, bike.Speed, bike.HalfWidth, bike.HalfLength) { }

    /// <summary>Cars and tanks need a lane for themselves, while bikes fit in between.</summary>
    public bool FillsLane => HalfWidth > 0.6f;
}

sealed class Traffic
{
    const float SignalDuration = 1.4f, ChangeDuration = 2.4f, HurriedSignal = 0.3f, HurriedChange = 1.3f;
    const float SillyChance = 0.13f;
    /// <summary>How far away drivers notice the player's headlight flashing.</summary>
    const float FlashRange = 110f, OncomingFlashRange = 240f;
    /// <summary>
    /// For players who fill a lane: vehicles they reach within this many seconds must not block all lanes, and nobody
    /// pulls out in front of them if they arrive earlier than the second time.
    /// </summary>
    const float WideWall = 0.85f, WidePatience = 3f;
    /// <summary>How much longer the gaps are for them, because only a bike slips through between two lanes.</summary>
    const float WideSpace = 1.7f;

    static readonly Color HeadLight = new(255, 240, 200, 255), TailLight = new(255, 34, 24, 255);

    readonly VehicleType[] cars, vans, heavies, silly;
    readonly Mesh fist, sleeve;
    readonly Random rng;
    float[] nextGap = [];
    float blinkClock;

    public readonly List<Vehicle> Vehicles = [];

    /// <summary>The road the vehicles are on. Changed by <see cref="Reset"/>.</summary>
    public Track Track { get; private set; } = Track.Highway;

    /// <summary>What the player has chosen for free roam. Null is a classic ride, where the traffic gets denser on the way.</summary>
    public TrafficDensity? Density { get; private set; }

    /// <summary>How much further than usual the player can see. New vehicles appear at the end of it.</summary>
    public float Sight = 1f;

    /// <summary>Not further than <see cref="RoadPath"/> knows the road.</summary>
    float Horizon => MathF.Min(Track.SpawnAhead * Sight, 1350f);

    /// <summary>Raised when a driver honks at the player.</summary>
    public Action<Vehicle>? Honk;

    public Traffic(VehicleType[] types, Random rng)
    {
        VehicleType[] Of(VehicleClass kind) => types.Where(t => t.Class == kind).ToArray();
        (cars, vans, heavies, silly) = (Of(VehicleClass.Car), Of(VehicleClass.Van), Of(VehicleClass.Heavy), Of(VehicleClass.Silly));
        (fist, sleeve) = (VehicleModels.BuildFist(), VehicleModels.BuildSleeve());
        this.rng = rng;
    }

    /// <summary>Clears the road and fills it again, leaving room in front of the player.</summary>
    /// <param name="density">See <see cref="Density"/>.</param>
    public void Reset(Track track, Obstacle player, TrafficDensity? density = null)
    {
        Track = track;
        Density = density;
        nextGap = new float[track.LaneCount];
        Vehicles.Clear();
        if (density == TrafficDensity.None) return;
        for (int lane = 0; lane < track.LaneCount; lane++)
        {
            // Oncoming traffic arrives twice as fast, so it starts further away.
            double s = player.S + (track.Direction(lane) > 0 ? 90 : 190) + rng.Range(0, 60);
            while (s < player.S + Horizon)
            {
                Vehicle v = Spawn(lane, s);
                s = v.S + v.HalfLength + Gap(lane, Progress(0f), player);
            }
            nextGap[lane] = Gap(lane, Progress(0f), player);
        }
    }

    /// <summary>
    /// How far the traffic has got on its way from thin to dense. In free roam it stays where the player wants it: normal
    /// is the average of a long classic ride, and heavy goes a bit beyond the end of one.
    /// </summary>
    float Progress(float difficulty) => Density switch
    {
        TrafficDensity.Light => 0f,
        TrafficDensity.Normal => 0.6f,
        TrafficDensity.Heavy => 1f,
        _ => difficulty,
    };

    /// <summary>How long the gaps are compared with a classic ride.</summary>
    float Spacing => Density switch { TrafficDensity.Light => 2.4f, TrafficDensity.Heavy => 0.8f, _ => 1f };

    /// <summary>
    /// <see cref="WideWall"/> gets shorter together with the gaps. Otherwise none of them would be long enough for oncoming
    /// traffic, and the other lane of the country road would stay empty just when the player wants a lot of it.
    /// </summary>
    float Wall => WideWall * MathF.Min(1f, Spacing);

    float Gap(int lane, float difficulty) => Util.Lerp(Track.Gaps[lane].Start, Track.Gaps[lane].End, difficulty) * rng.Range(0.5f, 1.6f) * Spacing;

    /// <summary>
    /// The distance to the next vehicle. For a bike that is all there is to it. Whoever fills a lane also needs the time to
    /// change it, so for them the gaps get longer with the speed.
    /// </summary>
    float Gap(int lane, float difficulty, Obstacle player) => player.FillsLane
        ? MathF.Max(Gap(lane, difficulty) * WideSpace, (player.Speed - Track.LaneSpeed[lane]) * Track.WideSeconds * rng.Range(0.6f, 1.4f) * Spacing) : Gap(lane, difficulty);

    /// <summary>
    /// True if a new vehicle at the horizon would close the last way through for somebody who fills a lane. That depends on
    /// when they get there at their present speed. Bikes fit in between, and slow players can brake.
    /// </summary>
    bool WouldBlockTheRoad(int lane, Obstacle player)
    {
        float closing = player.Speed - Track.LaneSpeed[lane];
        if (!player.FillsLane || player.Speed < 40f) return false;
        float arrival = Horizon / closing;
        for (int other = 0; other < Track.LaneCount; other++)
        {
            if (other == lane) continue;
            bool blocked = false;
            foreach (Vehicle v in Vehicles)
            {
                if (!Uses(v, other) || v.S < player.S) continue;
                float speed = MathF.Max(1f, player.Speed - v.Speed);
                if (MathF.Abs((float)(v.S - player.S) / speed - arrival) < Wall + v.HalfLength / speed) blocked = true;
            }
            if (!blocked) return false;
        }
        return true;
    }

    /// <summary>Tailgaters ignore lanes and drive wherever they like, and wrecks lie wherever they stopped.</summary>
    bool Uses(Vehicle v, int lane) => v.Chase == ChaseState.None && !v.Wrecked
        ? v.Lane == lane || v.TargetLane == lane
        : MathF.Abs(v.X - Track.LaneX(lane)) < v.HalfWidth + 1.2f;

    Vehicle Spawn(int lane, double s)
    {
        float roll = rng.NextSingle();
        bool forHeavies = lane >= Track.FirstHeavyLane;
        VehicleType[] choice = forHeavies && roll < Track.HeavyShare ? heavies : roll > 0.87f ? vans : cars;
        VehicleType type = choice[rng.Next(choice.Length)];
        while (type.Length > Track.LongestVehicle) type = choice[rng.Next(choice.Length)];
        if (rng.NextSingle() < SillyChance)
        {
            VehicleType candidate = silly[rng.Next(silly.Length)];
            if (!candidate.Heavy || forHeavies) type = candidate;
        }

        int direction = Track.Direction(lane);
        float speed = MathF.Abs(Track.LaneSpeed[lane]) * rng.Range(0.92f, 1.08f);
        if (type.Heavy) speed = MathF.Min(speed, Track.HeavySpeed);
        var v = new Vehicle
        {
            Type = type,
            Paint = rng.Next(type.Paints.Length),
            S = s + type.Length / 2,
            X = Track.LaneX(lane),
            Speed = speed * direction,
            DesiredSpeed = speed,
            Direction = direction,
            Lane = lane,
            TargetLane = lane,
            ThinkTime = rng.Range(0.5f, 6f),
        };
        if (Track.CutsCorners)
        {
            // Some hug the centre line, so nobody can simply ride along on it. Two of them still fit past each other,
            // and there is always enough room on the other side for granny.
            float towardsMiddle = rng.NextSingle() < 0.22f ? rng.Range(0.45f, 0.8f) : rng.Range(-0.25f, 0.35f);
            v.Habit = -direction * Math.Clamp(towardsMiddle, v.HalfWidth - 1.15f, Track.LaneWidth / 2 - v.HalfWidth - 0.05f);
            v.X += v.Habit;
        }
        Vehicles.Add(v);
        return v;
    }

    /// <param name="difficulty">0 at the start of a classic ride, close to 1 after a long one. Free roam does not care.</param>
    public void Update(Obstacle player, float difficulty, float dt)
    {
        if (Density == TrafficDensity.None) return;
        difficulty = Progress(difficulty);
        blinkClock += dt;
        foreach (Vehicle v in Vehicles)
        {
            v.AngryTime = MathF.Max(0f, v.AngryTime - dt);
            v.FlashTime = MathF.Max(0f, v.FlashTime - dt);
            v.Rolled += RideDetails.Seen(MathF.Abs(v.Speed)) * dt;
            if (v.Chase != ChaseState.None) continue;
            Drive(v, player, dt);
            if (v.Wrecked) continue;
            if (v.StepsAside) MoveAside(v, player, dt);
            else ChangeLanes(v, player, difficulty, dt);
        }
        Vehicles.RemoveAll(v => v.S > player.S + Horizon + 90 || v.S < player.S - Track.SpawnBehind - 40);
        Refill(player, difficulty);
    }

    void Refill(Obstacle player, float difficulty)
    {
        for (int lane = 0; lane < Track.LaneCount; lane++)
        {
            double front = double.MinValue, back = double.MaxValue;
            foreach (Vehicle v in Vehicles)
            {
                if (!Uses(v, lane)) continue;
                front = Math.Max(front, v.S + v.HalfLength);
                back = Math.Min(back, v.S - v.HalfLength);
            }

            if (front < player.S + Horizon - nextGap[lane])
            {
                if (WouldBlockTheRoad(lane, player)) continue;
                Spawn(lane, player.S + Horizon);
                nextGap[lane] = Gap(lane, difficulty, player);
            }
            // Slow players get overtaken by traffic that arrives from behind.
            else if (Track.LaneSpeed[lane] > player.Speed + 2f && back > player.S - Track.SpawnBehind + nextGap[lane] + 20f)
            {
                // Already behind the player, so it does not count as overtaken.
                Spawn(lane, player.S - Track.SpawnBehind).Overtaken = true;
                nextGap[lane] = Gap(lane, difficulty);
            }
        }
    }

    void Drive(Vehicle v, Obstacle player, float dt)
    {
        // Everything in here is seen from the driver's seat: distances and speeds count in the direction of travel.
        int way = v.Direction;
        float speed = v.Speed * way;
        if (v.Wrecked)
        {
            v.Speed = MathF.Max(0f, speed - 7f * dt) * way;
            v.Braking = true;
            v.S += v.Speed * dt;
            return;
        }

        float gap = float.MaxValue, leaderSpeed = 0f;
        foreach (Vehicle o in Vehicles)
        {
            if (o == v || (o.S - v.S) * way <= 0 || !(Uses(o, v.Lane) || Uses(o, v.TargetLane))) continue;
            float g = (float)((o.S - v.S) * way) - o.HalfLength - v.HalfLength;
            if (o.Direction != way && !o.Wrecked)
            {
                // Granny on the wrong side of the road. Better give her all the room there is.
                if (g < 110f && v.Chase == ChaseState.None) StepAside(v, player, 3f);
                continue;
            }
            if (g < gap) (gap, leaderSpeed) = (g, o.Speed * way);
        }

        bool playerInTheWay = (player.S - v.S) * way > 0 && MathF.Abs(player.X - v.X) < v.HalfWidth + player.HalfWidth + 0.2f;
        v.StuckBehindPlayer = false;
        if (playerInTheWay)
        {
            // Keeps a respectful distance; there has to be room for somebody less patient.
            float g = (float)((player.S - v.S) * way) - player.HalfLength - v.HalfLength;
            if (g - 9f < gap) (gap, leaderSpeed) = (g - 9f, player.Speed * way);
            v.StuckBehindPlayer = way > 0 && g < 60f && player.Speed < v.DesiredSpeed - 4f;
            v.HornTime -= dt;
            if (g < 24f && v.StuckBehindPlayer && v.HornTime <= 0f)
            {
                v.HornTime = rng.Range(2f, 4.5f);
                Honk?.Invoke(v);
            }
            if (way < 0) FaceWrongWayRider(v, player, g / MathF.Max(1f, speed + player.Speed));
            // Nose to nose, and nobody has a reverse gear: the other driver has to make room. A bike simply rides around.
            if (way < 0 && player.FillsLane && speed < 1f && player.Speed < 8f && g < 20f && v.AsideTime <= 0f) StepAside(v, player, 4f);
        }

        // Whoever comes the other way has to be noticed much earlier.
        float wanted = 4f + speed * 0.9f + MathF.Max(0f, -leaderSpeed);
        float bend = Track.BendSpeed(v.S, way), desired = MathF.Min(bend, v.MadeRoom && v.StepsAside ? v.DesiredSpeed * 0.85f : v.DesiredSpeed);
        float acceleration;
        if (gap < wanted)
        {
            float closing = MathF.Max(0f, speed - leaderSpeed);
            acceleration = -MathF.Min(11f, (wanted - gap) / wanted * 7f + closing * closing / (2f * MathF.Max(gap, 1f)) * 1.2f);
            if (closing <= 0f && gap > wanted * 0.5f) acceleration = 0f;
        }
        else acceleration = 2.2f * (1f - speed / desired);
        if (speed > bend) acceleration = MathF.Min(acceleration, MathF.Max(-6f, 2f * (bend - speed)));

        v.Braking = acceleration < -2.5f;
        speed = MathF.Max(0f, speed + acceleration * dt);
        if (gap < 0.8f) speed = MathF.Max(0f, MathF.Min(speed, leaderSpeed));
        v.Speed = speed * way;
        v.S += v.Speed * dt;
    }

    /// <summary>An oncoming driver sees the player on the wrong side: honks, flashes and flinches a little.</summary>
    void FaceWrongWayRider(Vehicle v, Obstacle player, float secondsLeft)
    {
        if (secondsLeft > 2.4f || player.Speed < 3f) return;
        if (v.HornTime <= 0f)
        {
            v.HornTime = 3f;
            v.FlashTime = 1.4f;
            Honk?.Invoke(v);
        }
        bool collision = MathF.Abs(player.X - v.X) < v.HalfWidth + player.HalfWidth;
        if (secondsLeft > 1.5f || !collision || v.StepsAside || player.X < v.X - 0.4f) return;
        v.AsideTarget = -0.5f;
        v.AsideTime = 2.5f;
    }

    /// <summary>
    /// The player's headlight comes on: the closest driver ahead makes room, on both sides of the road. Drivers who are
    /// already moving out of the way are skipped, so the next flash reaches the one in front of them.
    /// </summary>
    public void Flash(Obstacle player, List<Vehicle> reacting)
    {
        reacting.Clear();
        foreach (int way in Util.Sides)
        {
            // Fast bikes are noticed from further away, otherwise nobody would have the time to react.
            float range = way > 0 ? MathF.Max(FlashRange, player.Speed * 1.55f) : MathF.Max(OncomingFlashRange, player.Speed * 3f);
            float reach = way > 0 ? 0.9f : 1.6f;
            Vehicle? closest = null;
            foreach (Vehicle v in Vehicles)
            {
                float ahead = (float)(v.S - player.S) - v.HalfLength;
                if (v.Direction != way || ahead < 0f || ahead > range || MathF.Abs(v.X - player.X) > v.HalfWidth + reach) continue;
                if (v.Wrecked || v.Chase != ChaseState.None || v.MadeRoom || v.Hurry || v.TargetLane != v.Lane) continue;
                if (closest == null || v.S < closest.S) closest = v;
            }
            if (closest != null && MakeRoom(closest, player)) reacting.Add(closest);
        }
    }

    /// <summary>To the next lane if it is free, otherwise as far to the side as possible.</summary>
    /// <returns>False if the driver had better stay where they are.</returns>
    bool MakeRoom(Vehicle v, Obstacle player)
    {
        foreach (int side in (int[])[1, -1])
        {
            if (v.StepsAside || !MayUse(v, v.Lane + side) || !LaneIsFree(v, v.Lane + side, player)) continue;
            (v.Blink, v.SignalTime, v.Hurry) = (side, HurriedSignal, true);
            return true;
        }
        // Do not pull over into the path of a player who comes along the edge.
        if (Track.IsOuterLane(v.Lane) && (player.X - v.X) * v.Direction > 0.5f) return false;
        v.MadeRoom = true;
        StepAside(v, player, 7f);
        return true;
    }

    void StepAside(Vehicle v, Obstacle player, float seconds)
    {
        if (Track.IsOuterLane(v.Lane))
        {
            v.AsideTarget = Track.EdgeX(v.HalfWidth) * v.Direction - Track.LaneX(v.Lane) - v.Habit;
            v.Blink = 1;
        }
        else
        {
            v.AsideTarget = player.X < v.X ? 0.55f : -0.55f;
            v.Blink = 0;
        }
        v.AsideTime = seconds;
    }

    void MoveAside(Vehicle v, Obstacle player, float dt)
    {
        float behind = (float)(player.S - v.S), space = v.HalfLength + player.HalfLength;
        v.AsideTime -= dt;
        if (v.AsideTime <= 0f || behind > space + 7f)
        {
            v.AsideTime = 0f;
            // Never swings back into a player who is right beside.
            if (MathF.Abs(behind) < space + 4f) return;
            v.AsideTarget = 0f;
            v.Blink = 0;
        }

        float way = v.AsideTarget - v.Aside, step = MathF.Min(3f, 0.4f + MathF.Abs(way) * 3f) * dt;
        v.Aside = MathF.Abs(way) <= step ? v.AsideTarget : v.Aside + MathF.CopySign(step, way);
        v.X = Track.LaneX(v.Lane) + v.Habit + v.Aside;
        if (!v.StepsAside) v.MadeRoom = false;
    }

    void ChangeLanes(Vehicle v, Obstacle player, float difficulty, float dt)
    {
        if (v.TargetLane != v.Lane)
        {
            v.ChangeProgress += dt / (v.Hurry ? HurriedChange : ChangeDuration);
            v.X = Util.Lerp(Track.LaneX(v.Lane), Track.LaneX(v.TargetLane), Util.SmoothStep(v.ChangeProgress));
            if (v.ChangeProgress < 1f) return;
            v.Lane = v.TargetLane;
            v.X = Track.LaneX(v.Lane);
            v.Blink = 0;
            v.Hurry = false;
            if (!v.Type.Heavy) v.DesiredSpeed = Track.LaneSpeed[v.Lane] * rng.Range(0.92f, 1.08f);
            return;
        }

        if (v.Blink != 0)
        {
            v.SignalTime -= dt;
            if (v.SignalTime > 0f) return;
            int target = v.Lane + v.Blink;
            if (LaneIsFree(v, target, player)) (v.TargetLane, v.ChangeProgress) = (target, 0f);
            else
            {
                v.Blink = 0;
                if (!v.Hurry) return;
                v.Hurry = false;
                MakeRoom(v, player);
            }
            return;
        }

        v.ThinkTime -= dt * (v.StuckBehindPlayer ? 4f : 0.5f + difficulty);
        if (v.ThinkTime > 0f) return;
        v.ThinkTime = rng.Range(2.5f, 9f);
        int direction = rng.Next(2) == 0 ? -1 : 1;
        // Whoever is stuck behind a slow player tries both sides.
        if (!TryIndicate(direction) && v.StuckBehindPlayer) TryIndicate(-direction);

        bool TryIndicate(int side)
        {
            int lane = v.Lane + side;
            if (!MayUse(v, lane) || !LaneIsFree(v, lane, player)) return false;
            v.Blink = side;
            v.SignalTime = SignalDuration;
            return true;
        }
    }

    /// <summary>Nobody changes into oncoming traffic, and trucks stay out of the fast lanes.</summary>
    bool MayUse(Vehicle v, int lane) =>
        lane >= (v.Type.Heavy ? Track.FirstHeavyLane : 0) && lane < Track.LaneCount && Track.Direction(lane) == v.Direction;

    bool LaneIsFree(Vehicle v, int lane, Obstacle player)
    {
        foreach (Vehicle o in Vehicles)
        {
            if (o == v || !Uses(o, lane)) continue;
            float gap = MathF.Abs((float)(o.S - v.S)) - o.HalfLength - v.HalfLength;
            if (gap < 9f + MathF.Abs(o.Speed - v.Speed) * 1.5f) return false;
        }

        // Never pull out right in front of or into the player: that would be impossible to avoid.
        if (MathF.Abs(player.X - Track.LaneX(lane)) > Track.LaneWidth) return true;
        float behind = (float)(v.S - player.S), space = v.HalfLength + player.HalfLength;
        float closing = MathF.Max(0f, player.Speed - v.Speed), reaction = closing * 0.45f + MathF.Max(0f, closing - 50f) * 0.6f;
        // While somebody changes lanes, nobody who fills a lane gets past on either side. So it has to be over by then.
        if (player.FillsLane) reaction = MathF.Max(reaction, closing * WidePatience);
        return behind < -(space + 9f) || behind > space + 11f + reaction;
    }

    /// <summary>Resolves the strongest contact between the player and the traffic and reports the vehicle involved.</summary>
    public Contact Collide(Bike bike, out Vehicle? other)
    {
        Contact result = Contact.None;
        other = null;
        foreach (Vehicle v in Vehicles)
        {
            float dx = bike.X - v.X, ahead = (float)(v.S - bike.S);
            float overlapX = v.HalfWidth + bike.HalfWidth - MathF.Abs(dx);
            float overlapZ = v.HalfLength + bike.HalfLength - MathF.Abs(ahead);
            bool wasAlongside = v.Alongside;
            v.Alongside = overlapZ > 0f;
            if (overlapZ <= 0f) continue;
            v.MinClearance = MathF.Min(v.MinClearance, -overlapX);
            if (overlapX <= 0f) continue;

            v.Touched = true;
            float side = dx < 0f ? -1f : 1f;
            Contact contact;
            if (wasAlongside || overlapX < 0.26f)
            {
                contact = Contact.Scrape;
                bike.X = v.X + side * (v.HalfWidth + bike.HalfWidth + 0.02f);
            }
            else
            {
                float impact = ahead > 0f ? bike.Speed - v.Speed : v.Speed - bike.Speed;
                contact = impact > 5.5f ? Contact.Crash : Contact.Bump;
                // The first hit of a tailgater is a rough shove, the next one is meant seriously.
                if (v.Chase != ChaseState.None && ahead < 0f)
                    contact = v.Rams > 0 && (v.Chase == ChaseState.Ram || impact > 5.5f) ? Contact.Crash : Contact.Bump;
                if (contact == Contact.Bump)
                {
                    float direction = ahead > 0f ? -1f : 1f;
                    bike.S = v.S + direction * (v.HalfLength + bike.HalfLength + 0.05f);
                    bike.Speed = MathF.Max(0f, v.Speed + direction * 2.5f);
                    v.Alongside = false;
                }
            }
            if (contact > result) (result, other) = (contact, v);
        }
        return result;
    }

    /// <summary>
    /// The first vehicle a shell reaches on its way from one place to another, or null. It is taken off the road right
    /// away, so nobody can crash into it or overtake it any more.
    /// </summary>
    /// <param name="aim">How far beside a vehicle the shell may fly and still hit it.</param>
    public Vehicle? Shoot(double from, double to, float x, float aim)
    {
        Vehicle? hit = null;
        foreach (Vehicle v in Vehicles)
        {
            if (v.S + v.HalfLength < from || v.S - v.HalfLength > to || MathF.Abs(v.X - x) > v.HalfWidth + aim) continue;
            if (hit == null || v.S - v.HalfLength < hit.S - hit.HalfLength) hit = v;
        }
        if (hit != null) Vehicles.Remove(hit);
        return hit;
    }

    /// <summary>Reports vehicles the player has just overtaken completely, together with the smallest gap in metres.</summary>
    public void CollectOvertakes(Bike bike, List<(Vehicle Vehicle, float Clearance)> result)
    {
        result.Clear();
        foreach (Vehicle v in Vehicles)
        {
            bool passed = bike.S - v.S > v.HalfLength + bike.HalfLength;
            if (passed && !v.Overtaken)
            {
                if (!v.Touched) result.Add((v, v.MinClearance));
                v.Overtaken = true;
            }
            else if (!passed && v.S - bike.S > v.HalfLength + bike.HalfLength)
            {
                // In front of the player (again): ready for the next pass.
                v.Overtaken = v.Touched = false;
                v.MinClearance = float.MaxValue;
            }
        }
    }

    /// <summary>How far a vehicle has turned while it moves sideways. Positive angles steer to the right as seen by the driver.</summary>
    public static float Yaw(Vehicle v) => v.TargetLane != v.Lane
        ? (v.TargetLane - v.Lane) * (v.Hurry ? 0.16f : 0.11f) * MathF.Sin(MathF.PI * Math.Clamp(v.ChangeProgress, 0f, 1f))
        : v.AsideTime > 0f ? Math.Clamp(v.AsideTarget - v.Aside, -1f, 1f) * 0.09f * v.Direction : 0f;

    Matrix4x4 Place(Vehicle v, double origin)
    {
        // In a bend the body leans to the outside, and most of all if it is a tall one.
        float yaw = Yaw(v), roll = Math.Clamp(Track.Curvature(v.S) * v.Speed * v.Speed * (v.Type.Heavy ? 0.016f : 0.011f), -0.07f, 0.07f);
        return Matrix4x4.CreateRotationY(v.Direction > 0 ? -yaw : MathF.PI - yaw) * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateTranslation(v.X, 0, -(float)(v.S - origin));
    }

    /// <summary>True while a driver who flashes the headlights has them on.</summary>
    bool HighBeam(Vehicle v) => v.FlashTime > 0f && blinkClock % 0.26f < 0.14f;

    public void Draw(Renderer r, double origin, bool night)
    {
        bool blinkOn = blinkClock % 0.7f < 0.38f;
        foreach (Vehicle v in Vehicles)
        {
            Matrix4x4 m = Place(v, origin), stand = Stand(r, v, m);
            if (!r.Sees(Vector3.Transform(m.Translation, stand), v.Type.Length)) continue;
            r.BeginRigid(stand);
            r.Wheels(v.Rolled, 0.85f * RideDetails.Blur(MathF.Abs(v.Speed)));
            r.Draw(v.Type.Paints[v.Paint], m);

            if (v.AngryTime > 0f)
            {
                float shake = MathF.Sin(v.AngryTime * 19f), raise = Util.SmoothStep(v.AngryTime * 4f);
                Matrix4x4 arm = Matrix4x4.CreateScale(v.Type.Heavy ? 1.5f : 1.25f)
                    * Matrix4x4.CreateRotationX(shake * 0.5f)
                    * Matrix4x4.CreateRotationZ(Util.Lerp(2.4f, 0.55f, raise))
                    * Matrix4x4.CreateTranslation(v.Type.Fist);
                r.Draw(sleeve, arm * m, v.Type.Sleeve);
                r.Draw(fist, arm * m);
            }

            Vector3 lamp = v.Type.Lamp;
            if (v.Braking || night)
                foreach (int side in Util.Sides)
                    Lamp(new(side * lamp.X, lamp.Y, lamp.Z + 0.03f), v.Braking ? new(0.36f, 0.22f, 0.08f) : new(0.28f, 0.16f, 0.08f),
                        v.Braking ? new(255, 46, 40, 255) : new(214, 24, 20, 255));

            if (!blinkOn || (v.Blink == 0 && !v.Wrecked)) continue;
            foreach (int side in Util.Sides)
            {
                if (!v.Wrecked && side != v.Blink) continue;
                float x = side * (v.HalfWidth - 0.08f);
                float y = lamp.Y + (v.Type.Heavy ? 0.3f : 0.2f);
                float size = v.Type.Heavy ? 0.34f : 0.25f;
                Lamp(new(x, y, lamp.Z + 0.03f), new(size, size, 0.12f), Palette.Orange);
                Lamp(new(x, y, -lamp.Z), new(size, size, 0.12f), Palette.Orange);
            }

            void Lamp(Vector3 position, Vector3 size, Color color) =>
                r.Draw(r.GlowCube, Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position) * m, color);
        }
        r.EndRigid();
    }

    /// <summary>Where the vehicle really is. The wheels are on the road, also those of a long one in a hairpin.</summary>
    static Matrix4x4 Stand(Renderer r, Vehicle v, Matrix4x4 place) => r.Path.Stand(place.Translation, v.HalfLength * 0.6f);

    /// <summary>Light that shines out of the lamps. Belongs between <see cref="Renderer.BeginGlow"/> and EndGlow.</summary>
    public void DrawLights(Renderer r, double origin, bool night)
    {
        foreach (Vehicle v in Vehicles)
        {
            bool highBeam = HighBeam(v);
            if (!night && !highBeam) continue;
            Matrix4x4 m = Place(v, origin), stand = Stand(r, v, m), real = m * stand;
            if (!r.Sees(real.Translation, 30f)) continue;
            Vector3 lamp = v.Type.Lamp, towards = Vector3.Normalize(r.Eye - real.Translation);
            // Only the end of the vehicle that can be seen from here matters.
            float front = -Vector3.Dot(new(real.M31, real.M32, real.M33), towards);
            bool frontVisible = front > -0.2f, rearVisible = front < 0.2f;
            r.BeginRigid(stand);
            foreach (int side in Util.Sides)
            {
                if (frontVisible)
                    r.Halo(Vector3.Transform(new(side * lamp.X, lamp.Y, -lamp.Z - 0.05f), m), highBeam ? 1.9f : 1.0f, Util.Fade(HeadLight, highBeam ? 1f : 0.75f));
                if (night && rearVisible)
                    r.Halo(Vector3.Transform(new(side * lamp.X, lamp.Y, lamp.Z + 0.05f), m), v.Braking ? 1.2f : 0.75f, Util.Fade(TailLight, v.Braking ? 1f : 0.85f));
            }
            r.EndRigid();
            if (night) r.LightPool(Matrix4x4.CreateTranslation(0, 0.05f, -lamp.Z) * m, Util.Fade(HeadLight, highBeam ? 0.6f : 0.34f));
        }
    }
}
