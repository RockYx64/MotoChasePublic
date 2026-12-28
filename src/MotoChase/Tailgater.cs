namespace MotoChase;

/// <summary>
/// The furious granny. She shows up when the player crawls along, overtakes the queue on the shoulder or on the
/// wrong side of the road, tailgates, gives one warning shove and then knocks the rider off. Riding fast gets rid of her.
/// </summary>
sealed class Tailgater(Traffic traffic, VehicleType type, Random rng)
{
    /// <summary>Below the first speed her patience runs out, above the second one she cannot keep up.</summary>
    float SlowSpeed => traffic.Track.SlowSpeed;
    float EscapeSpeed => traffic.Track.EscapeSpeed;

    const float SpawnDistance = 95f;

    static readonly string[] Shouts =
    [
        "MOVE IT, SONNY!", "I AM LATE FOR BINGO!", "MY SOUP IS GETTING COLD!", "GET OFF THE ROAD!",
        "I HAVE BUNIONS FASTER THAN YOU!", "USE THE RIGHT PEDAL!", "I SURVIVED DISCO FOR THIS?!",
    ];

    Vehicle? car;
    float anger, stateTime, hornTime, shoutTime, fastTime, contactPause;
    int nextShout;
    bool warned;

    public Action<Vehicle, string>? Shout;
    public Action<Vehicle>? Honk;
    public Action<string, string>? Announce;

    public Vehicle? Car => car;

    /// <summary>Where she drives along the edge of the road.</summary>
    float Shoulder => traffic.Track.EdgeX(type.Width / 2);

    public void Reset()
    {
        car = null;
        anger = fastTime = contactPause = 0f;
        warned = false;
        nextShout = rng.Next(Shouts.Length);
    }

    /// <summary>Hands the car over to normal traffic rules, e.g. after a crash.</summary>
    public void Release()
    {
        if (car == null) return;
        car.Lane = car.TargetLane = traffic.Track.OwnLaneAt(car.X);
        car.Chase = ChaseState.None;
        car = null;
    }

    /// <summary>Forgets the car if it was blown up. It takes a while until she has organised a new one.</summary>
    /// <returns>True if it really was hers.</returns>
    public bool Lose(Vehicle v)
    {
        if (v != car) return false;
        Reset();
        return true;
    }

    public void Update(Bike bike, float dt)
    {
        if (car != null && !traffic.Vehicles.Contains(car)) car = null;
        if (car == null) Wait(bike, dt);
        else Chase(car, bike, dt);
    }

    void Wait(Bike bike, float dt)
    {
        // Ten seconds just below that speed, four when standing still.
        float slow = 1f - bike.Speed / SlowSpeed;
        anger = Math.Clamp(anger + dt * (slow > 0f ? 0.10f + 0.15f * slow : -0.2f), 0f, 1f);
        if (anger < 0.05f) warned = false;
        if (anger > 0.5f && !warned)
        {
            warned = true;
            Announce?.Invoke("TOO SLOW!", "Somebody is getting angry");
        }
        if (anger < 1f) return;

        anger = 0f;
        car = new Vehicle
        {
            Type = type,
            S = bike.S - SpawnDistance,
            X = bike.X < 0f && traffic.Track.Direction(0) > 0 ? -Shoulder : Shoulder,
            Speed = bike.Speed + 12f,
            DesiredSpeed = SlowSpeed,
            Chase = ChaseState.Approach,
            Overtaken = true,
        };
        traffic.Vehicles.Add(car);
        hornTime = 0.3f;
        shoutTime = 1.5f;
        fastTime = 0f;
        Announce?.Invoke("GRANNY ALERT!", "Check your mirrors");
    }

    void Enter(Vehicle v, ChaseState state)
    {
        v.Chase = state;
        stateTime = 0f;
    }

    void Chase(Vehicle v, Bike bike, float dt)
    {
        stateTime += dt;
        contactPause -= dt;
        float gap = (float)(bike.S - v.S) - v.HalfLength - bike.HalfLength;
        bool inLine = MathF.Abs(v.X - bike.X) < 0.44f + bike.HalfWidth;

        fastTime = bike.Speed > EscapeSpeed ? fastTime + dt : 0f;
        if (v.Chase != ChaseState.Leave && fastTime > 1.2f)
        {
            Enter(v, ChaseState.Leave);
            v.Rams = 0;
            v.AngryTime = 4f;
            Announce?.Invoke("ESCAPED!", "Granny gives up");
            Shout?.Invoke(v, "AND DON'T COME BACK!");
        }
        else if (v.Chase != ChaseState.Leave && gap < -v.Type.Length - 3f) Enter(v, ChaseState.Leave);

        float wantedSpeed, wantedX = ChooseX(v, bike);
        switch (v.Chase)
        {
            case ChaseState.Approach:
                wantedSpeed = bike.Speed + Math.Clamp((gap - 4f) * 0.7f, -6f, 15f);
                if (gap < 7f && inLine) Enter(v, ChaseState.Tailgate);
                break;

            case ChaseState.Tailgate:
                float distance = 2f + MathF.Sin(stateTime * 2.6f) * 0.9f;
                wantedSpeed = bike.Speed + Math.Clamp((gap - distance) * 1.6f, -7f, 9f);
                if (gap > 16f) Enter(v, ChaseState.Approach);
                else if (stateTime > (v.Rams == 0 ? 4.5f : 3.5f) && inLine) Enter(v, ChaseState.Ram);
                break;

            case ChaseState.Ram:
                // Drops back for a run-up, then full throttle.
                wantedSpeed = stateTime < 0.8f ? bike.Speed - 5f : bike.Speed + 9f;
                if (stateTime > 4f) Enter(v, ChaseState.Tailgate);
                break;

            default:
                bool ahead = gap < 0f;
                wantedSpeed = (ahead ? 1.5f : 0.73f) * SlowSpeed;
                wantedX = v.X < 0f && traffic.Track.Direction(0) > 0 ? -Shoulder : Shoulder;
                if (!ahead && stateTime > 3f && bike.Speed < SlowSpeed) Enter(v, ChaseState.Approach);
                break;
        }

        wantedSpeed = MathF.Min(wantedSpeed, SpeedLimitAhead(v));
        float change = Math.Clamp(wantedSpeed - v.Speed, -13f * dt, 10f * dt);
        v.Braking = change < -4f * dt;
        v.Speed = MathF.Max(0f, v.Speed + change);
        v.S += v.Speed * dt;
        float sideways = 5f * Math.Clamp(v.Speed / 5f, 0.3f, 1f) * dt;
        v.X += Math.Clamp(wantedX - v.X, -sideways, sideways);

        if (v.Chase is ChaseState.Leave) return;
        if (gap < 45f) v.AngryTime = MathF.Max(v.AngryTime, 0.5f);
        hornTime -= dt;
        shoutTime -= dt;
        if (hornTime <= 0f && gap < 70f)
        {
            hornTime = rng.Range(2.2f, 3.4f);
            Honk?.Invoke(v);
        }
        if (shoutTime <= 0f && gap < 30f)
        {
            shoutTime = 2.7f;
            Shout?.Invoke(v, Shouts[nextShout++ % Shouts.Length]);
        }
    }

    /// <summary>Called when her bumper has touched the player without ending the run.</summary>
    public void OnContact(Vehicle v)
    {
        if (v != car || contactPause > 0f) return;
        contactPause = 1f;
        v.Rams++;
        v.Speed *= 0.6f;
        Enter(v, ChaseState.Tailgate);
        Shout?.Invoke(v, "THAT WAS A WARNING!");
    }

    /// <summary>Finds the best way past the queue: behind the player, a free lane or the hard shoulder.</summary>
    float ChooseX(Vehicle v, Bike bike)
    {
        float best = float.MaxValue, bestX = v.X;
        Consider(bike.X);
        Consider(-Shoulder);
        Consider(Shoulder);
        for (int lane = 0; lane < traffic.Track.LaneCount; lane++) Consider(traffic.Track.LaneX(lane));
        return bestX;

        void Consider(float x)
        {
            x = Math.Clamp(x, -Shoulder, Shoulder);
            float cost = MathF.Abs(x - v.X) * 0.6f + MathF.Abs(x - bike.X);
            foreach (Vehicle o in traffic.Vehicles)
            {
                if (o == v) continue;
                float ahead = (float)(o.S - v.S), reach = o.HalfLength + v.HalfLength + 1f;
                bool oncoming = o.Direction < 0;
                if (ahead < -reach || (oncoming ? ahead > 130f : o.S - o.HalfLength > bike.S)) continue;
                bool alongside = ahead < reach;
                if (MathF.Abs(o.X - x) < o.HalfWidth + v.HalfWidth + 0.25f)
                    cost += alongside ? 200f : oncoming ? 90f : 8f + 60f * Math.Clamp(1f - (ahead - reach) / 70f, 0f, 1f);
                if (alongside && (o.X - v.X) * (o.X - x) < 0f) cost += 200f;
            }
            if (cost < best) (best, bestX) = (cost, x);
        }
    }

    /// <summary>She is angry, not stupid: does not drive into other cars.</summary>
    float SpeedLimitAhead(Vehicle v)
    {
        float limit = float.MaxValue;
        foreach (Vehicle o in traffic.Vehicles)
        {
            if (o == v || o.S <= v.S || MathF.Abs(o.X - v.X) > o.HalfWidth + v.HalfWidth + 0.1f) continue;
            float gap = (float)(o.S - v.S) - o.HalfLength - v.HalfLength;
            if (gap < 25f) limit = MathF.Min(limit, MathF.Max(0f, o.Speed) + MathF.Max(0f, gap - 1f));
        }
        return limit;
    }
}
