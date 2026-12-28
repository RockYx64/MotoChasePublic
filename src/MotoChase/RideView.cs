namespace MotoChase;

/// <summary>
/// How the view goes along with the ride, both from the rider's eyes and from outside: the vehicle turns first, the view
/// follows a moment later, looks into the bend ahead and tilts a little. All angles are positive to the right, in radians,
/// and measured from the direction of the road. Moves smoothly whatever the keys do, so nobody gets seasick.
/// </summary>
sealed class RideView
{
    /// <summary>Something that glides to its goal without a jerk at the start or at the end.</summary>
    struct Glide
    {
        public float Value;
        float speed;

        /// <summary>The exact way of a spring that never swings over, so it is the same at any frame rate.</summary>
        public void To(float goal, float rate, float dt)
        {
            float way = Value - goal, push = speed + rate * way, fade = MathF.Exp(-rate * dt);
            Value = goal + (way + push * dt) * fade;
            speed = (speed - rate * push * dt) * fade;
        }
    }

    /// <summary>How far the view looks into bends at most.</summary>
    const float MostGaze = 0.48f;

    Glide course, gaze, tilt;

    /// <summary>Where the vehicle goes, a moment later. The camera behind it swings round accordingly.</summary>
    public float Course => course.Value;
    /// <summary>How far the eyes look into the bend that comes next.</summary>
    public float Gaze => gaze.Value;
    /// <summary>How far the rider leans, without the quick little corrections.</summary>
    public float Tilt => tilt.Value;

    public void Reset() => (course, gaze, tilt) = (default, default, default);

    public void Update(Bike bike, Track track, float dt)
    {
        // Turning takes the camera a moment, so in a hairpin it hangs back like a camera car.
        float turning = track.Curvature(bike.S) * bike.Speed;
        course.To(0.6f * bike.Heading - Math.Clamp(0.2f * turning, -0.25f, 0.25f), 6f, dt);
        // The road turns by this much on the way to a place about a second ahead.
        float ahead = Math.Clamp(bike.Speed, 10f, 90f), bend = (track.Curvature(bike.S + 0.35f * ahead) + track.Curvature(bike.S + 0.8f * ahead)) / 2f * ahead;
        gaze.To(MostGaze * MathF.Tanh(0.85f * bend / MostGaze), 3.5f, dt);
        tilt.To(bike.Tilt, 7f, dt);
    }
}
