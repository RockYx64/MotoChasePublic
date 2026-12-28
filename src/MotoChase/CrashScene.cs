using System.Numerics;

namespace MotoChase;

/// <summary>
/// The rider as a ragdoll and the tumbling bike, car or tank after a crash. Coordinates are relative to the place of
/// the crash, with forward along -Z.
/// </summary>
sealed partial class CrashScene
{
    const float Step = 1f / 240f;
    const float Gravity = 13f;

    static readonly (int A, int B)[] Bones =
    [
        (Rider.Head, Rider.Neck), (Rider.Neck, Rider.Pelvis),
        (Rider.Neck, Rider.ElbowL), (Rider.ElbowL, Rider.HandL), (Rider.Neck, Rider.ElbowR), (Rider.ElbowR, Rider.HandR),
        (Rider.Pelvis, Rider.KneeL), (Rider.KneeL, Rider.FootL), (Rider.Pelvis, Rider.KneeR), (Rider.KneeR, Rider.FootR),
    ];

    /// <summary>Pairs that must not come too close, so the rider does not fold up completely.</summary>
    static readonly (int A, int B, float Min)[] Spacers =
    [
        (Rider.Head, Rider.Pelvis, 0.5f), (Rider.KneeL, Rider.KneeR, 0.24f), (Rider.ElbowL, Rider.ElbowR, 0.45f),
        (Rider.Neck, Rider.KneeL, 0.4f), (Rider.Neck, Rider.KneeR, 0.4f),
        (Rider.Pelvis, Rider.FootL, 0.35f), (Rider.Pelvis, Rider.FootR, 0.35f),
    ];

    readonly double start;
    readonly Traffic traffic;
    readonly Vector3[] joints = new Vector3[Rider.JointCount], previous = new Vector3[Rider.JointCount];
    readonly float[] boneLength = new float[Bones.Length];
    readonly float lieSide;
    float leftover, thudPause;

    readonly BikeType type;
    /// <summary>The wreck turns around a point at this height.</summary>
    readonly float pivot;
    /// <summary>How the wreck comes to rest: bikes lie on their side, cars on the roof, and tanks always land on their tracks.</summary>
    readonly float restRoll;

    Vector3 wreck, wreckVelocity, wreckSpin;
    Quaternion wreckRotation;
    bool wreckLanded;

    /// <summary>Raised when the rider hits something, with the impact speed in m/s.</summary>
    public Action<float>? Thud;

    public ReadOnlySpan<Vector3> Joints => joints;
    public Vector3 RiderPosition => joints[Rider.Pelvis];
    public float RiderSpeed { get; private set; }
    public double RiderS => start - joints[Rider.Pelvis].Z;
    public Vector3 WreckPosition => wreck;
    public bool WreckSliding => wreckLanded && wreck.Y < pivot + 0.05f && new Vector2(wreckVelocity.X, wreckVelocity.Z).Length() > 4f;

    public Matrix4x4 WreckTransform =>
        Matrix4x4.CreateTranslation(0, -pivot, 0) * Matrix4x4.CreateFromQuaternion(wreckRotation) * Matrix4x4.CreateTranslation(wreck);

    public CrashScene(Bike bike, Matrix4x4 bikeTransform, Traffic traffic, Random rng)
    {
        start = bike.S;
        this.traffic = traffic;
        lieSide = rng.Next(2) == 0 ? -1f : 1f;
        type = bike.Type;
        pivot = type.IsBike ? 0.55f : type.Height * 0.45f;
        restRoll = type.Class switch { BikeClass.Car => MathF.PI, BikeClass.Tank or BikeClass.Jet => 0f, _ => 1.42f };

        Rider.Pose(bike.Type, bikeTransform, joints);
        float forward = Math.Clamp(bike.Speed * 0.8f, 9f, 46f);
        var velocity = new Vector3(bike.SideSpeed * 0.4f + rng.Range(-1.6f, 1.6f), 5.5f + MathF.Min(bike.Speed, 120f) * 0.06f, -forward);
        var spin = new Vector3(rng.Range(-7f, -4f), rng.Range(-2.5f, 2.5f), rng.Range(-2f, 2f));
        Vector3 middle = joints[Rider.Pelvis];
        for (int i = 0; i < joints.Length; i++)
            previous[i] = joints[i] - (velocity + Vector3.Cross(spin, joints[i] - middle)) * Step;
        for (int i = 0; i < Bones.Length; i++)
            boneLength[i] = Vector3.Distance(joints[Bones[i].A], joints[Bones[i].B]);

        wreck = Vector3.Transform(new Vector3(0, pivot, 0), bikeTransform);
        wreckRotation = Quaternion.CreateFromRotationMatrix(bikeTransform);
        wreckVelocity = new Vector3(bike.SideSpeed * 0.3f, 3.2f, -bike.Speed * 0.45f);
        wreckSpin = new Vector3(-5f, rng.Range(-3f, 3f), lieSide * -2f);
        if (type.IsBike) return;
        if (type.Flies)
        {
            BailOut(bike, rng);
            return;
        }

        // Four wheels do not go head over heels: the car rolls over sideways, the tank only bucks and turns around.
        bool car = type.Class == BikeClass.Car;
        wreckVelocity = wreckVelocity with { Y = car ? 6f : 2.4f, Z = MathF.Max(wreckVelocity.Z, -34f) };
        wreckSpin = car ? new(-0.7f, rng.Range(-1.6f, 1.6f), lieSide * 5.5f) : new(-1.6f, lieSide * 2.6f, 0f);
        // Out of the hatch like a cork out of a bottle.
        if (!car)
            for (int i = 0; i < joints.Length; i++) previous[i].Y -= 5f * Step;
    }

    /// <summary>Where a joint-space position lies when the camera looks at <paramref name="origin"/>.</summary>
    public float OffsetTo(double origin) => (float)(origin - start);

    public void Update(float dt)
    {
        WreckHits = false;
        leftover += dt;
        while (leftover >= Step)
        {
            leftover -= Step;
            thudPause -= Step;
            if (type.Flies)
            {
                StepInTheAir();
                continue;
            }
            StepRider();
            StepWreck();
        }
        Vector3 v = (joints[Rider.Pelvis] - previous[Rider.Pelvis]) / Step;
        RiderSpeed = MathF.Max(0f, -v.Z);
    }

    /// <summary>Whoever is thrown off or slides goes straight on, even where the road does not. Seen from the road that pulls to the outside.</summary>
    float BendPull(Vector3 place, float speed) => type.Flies ? 0f : -traffic.Track.Curvature(start - place.Z) * speed * speed;

    void StepRider()
    {
        Vector3 middle = joints[Rider.Pelvis];
        float outwards = BendPull(middle, (middle.Z - previous[Rider.Pelvis].Z) / Step);
        for (int i = 0; i < joints.Length; i++)
        {
            Vector3 velocity = joints[i] - previous[i];
            previous[i] = joints[i];
            joints[i] += velocity * 0.9998f + new Vector3(outwards, -Gravity, 0) * (Step * Step);
        }

        for (int iteration = 0; iteration < 8; iteration++)
        {
            for (int i = 0; i < Bones.Length; i++) Hold(Bones[i].A, Bones[i].B, boneLength[i], onlyPush: false);
            foreach (var (a, b, min) in Spacers) Hold(a, b, min, onlyPush: true);
        }

        for (int i = 0; i < joints.Length; i++)
        {
            float radius = i switch { Rider.Head => 0.2f, Rider.Pelvis or Rider.Neck => 0.16f, _ => 0.1f };
            Vector3 p = joints[i], v = (p - previous[i]) / Step;
            HitVehicles(ref p, ref v, radius);

            if (MathF.Abs(p.X) > traffic.Track.RailX - radius && MathF.Abs(previous[i].X) <= traffic.Track.RailX && p.Y < 0.95f)
            {
                p.X = MathF.Sign(p.X) * (traffic.Track.RailX - radius);
                Impact(MathF.Abs(v.X));
                v.X *= -0.4f;
            }
            if (p.Y < radius)
            {
                p.Y = radius;
                if (v.Y < 0f)
                {
                    Impact(-v.Y);
                    v.Y = v.Y < -1.2f ? v.Y * -0.42f : 0f;
                }
                Slow(ref v, 9f);
            }
            joints[i] = p;
            previous[i] = p - v * Step;
        }
    }

    void Hold(int a, int b, float length, bool onlyPush)
    {
        Vector3 delta = joints[b] - joints[a];
        float distance = delta.Length();
        if (distance < 1e-5f || (onlyPush && distance >= length)) return;
        Vector3 correction = delta * (0.5f * (distance - length) / distance);
        joints[a] += correction;
        joints[b] -= correction;
    }

    /// <summary>Treats vehicles as boxes: the rider slides over roofs and bounces off everything else.</summary>
    void HitVehicles(ref Vector3 p, ref Vector3 v, float radius)
    {
        foreach (Vehicle car in traffic.Vehicles)
        {
            float cz = -(float)(car.S - start);
            float dz = p.Z - cz, hz = car.HalfLength + radius;
            if (MathF.Abs(dz) >= hz) continue;
            float dx = p.X - car.X, hx = car.HalfWidth + radius, top = car.Type.Height + radius;
            if (MathF.Abs(dx) >= hx || p.Y >= top) continue;

            float outX = hx - MathF.Abs(dx), outZ = hz - MathF.Abs(dz), outY = top - p.Y;
            if (outY <= outX && outY <= outZ)
            {
                p.Y = top;
                Impact(-v.Y);
                v.Y = MathF.Abs(v.Y) * 0.35f;
                v.Z += (-car.Speed - v.Z) * 2.5f * Step;
            }
            else if (outX < outZ)
            {
                float side = dx < 0f ? -1f : 1f;
                p.X = car.X + side * hx;
                v.X = side * MathF.Max(0.6f, MathF.Abs(v.X) * 0.4f);
            }
            else
            {
                float side = dz < 0f ? -1f : 1f;
                p.Z = cz + side * hz;
                Impact(MathF.Abs(v.Z + car.Speed));
                v.Z = -car.Speed + side * 1.2f;
            }
        }
    }

    void Impact(float speed)
    {
        if (speed < 2.2f || thudPause > 0f) return;
        thudPause = 0.16f;
        Thud?.Invoke(speed);
    }

    static void Slow(ref Vector3 v, float deceleration)
    {
        float speed = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
        if (speed < 1e-4f) return;
        float keep = MathF.Max(0f, speed - deceleration * Step) / speed;
        v.X *= keep;
        v.Z *= keep;
    }

    void StepWreck()
    {
        wreckVelocity.Y -= Gravity * Step;
        wreckVelocity.X += BendPull(wreck, wreckVelocity.Z) * Step;
        wreck += wreckVelocity * Step;
        wreckRotation = Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(0, 0, 0)
            * new Quaternion(wreckSpin * (Step / 2), 1f) * wreckRotation);

        var (reachX, reachZ, ground) = type.IsBike ? (0.3f, 0.8f, 0.32f) : (Reach(Vector3.UnitX), Reach(Vector3.UnitZ), Reach(-Vector3.UnitY));
        foreach (Vehicle car in traffic.Vehicles)
        {
            float cz = -(float)(car.S - start), dz = wreck.Z - cz, hz = car.HalfLength + reachZ;
            if (MathF.Abs(dz) >= hz || MathF.Abs(wreck.X - car.X) >= car.HalfWidth + reachX || wreck.Y > car.Type.Height + (type.IsBike ? 0.3f : ground)) continue;
            float side = dz < 0f ? -1f : 1f;
            wreck.Z = cz + side * hz;
            wreckVelocity.Z = -car.Speed + side * 3f;
        }

        float rail = traffic.Track.RailX - (type.IsBike ? 0.5f : reachX);
        if (MathF.Abs(wreck.X) > rail && !type.Flies)
        {
            wreck.X = MathF.Sign(wreck.X) * rail;
            wreckVelocity.X *= -0.4f;
        }

        if (wreck.Y > ground) return;
        wreck.Y = ground;
        wreckLanded = true;
        wreckVelocity.Y = wreckVelocity.Y < -1.5f ? wreckVelocity.Y * -0.38f : 0f;
        Slow(ref wreckVelocity, 9f);
        // Ends up lying there, still spinning a little while it slides.
        wreckSpin = new Vector3(wreckSpin.X * 0.985f, wreckSpin.Y * 0.997f, wreckSpin.Z * 0.985f);
        Vector3 nose = Vector3.Transform(-Vector3.UnitZ, wreckRotation);
        float yaw = MathF.Atan2(-nose.X, -nose.Z);
        Quaternion lying = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, lieSide * restRoll);
        wreckRotation = Quaternion.Slerp(wreckRotation, lying, 6f * Step);
    }

    /// <summary>How far a wreck shaped like a box reaches from its pivot in one direction.</summary>
    float Reach(Vector3 direction)
    {
        Vector3 local = Vector3.Transform(direction, Quaternion.Conjugate(wreckRotation));
        return MathF.Abs(local.X) * type.HalfWidth + MathF.Abs(local.Z) * type.HalfLength + (local.Y > 0f ? local.Y * (type.Height - pivot) : -local.Y * pivot);
    }
}
