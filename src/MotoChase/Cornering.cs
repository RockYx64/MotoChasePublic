namespace MotoChase;

/// <summary>
/// What a bend does to a vehicle on wheels or tracks. Whoever does not steer goes straight on in the real world, while the
/// road turns away from below the wheels: seen from the road, the vehicle drifts to the outside, faster and faster. Whoever
/// steers into the bend follows it, as long as the tyres can hold that. Some roads have mercy with whoever is a little late
/// or a little too fast, see <see cref="Track.Mercy"/>. They still do not turn the vehicle by themselves.
/// </summary>
sealed class Cornering
{
    /// <summary>Sideways speed to the right because the road has turned away. Only steering makes that good again.</summary>
    public float Drift;
    /// <summary>How much of the bend the rider follows at the moment, from 0 to 1.</summary>
    public float Follow { get; private set; }
    /// <summary>What the rider and the tyres hold against the bend, in m/s², positive in a right-hand bend.</summary>
    public float Force { get; private set; }
    /// <summary>How much of the grip the bend needs. Above 1 it cannot be followed at this speed.</summary>
    public float Load { get; private set; }
    /// <summary>How much of the grip is taken by the bend and not left for the gas, from 0 to 1. Only counts where the road has mercy.</summary>
    public float Busy { get; private set; }
    /// <summary>How badly the tyres slide because the rider asks too much of them, from 0 to 1.</summary>
    public float Slide { get; private set; }

    int side;
    /// <summary>For how many seconds the rider has been steering into the bend.</summary>
    float pushed;
    /// <summary>From 0 on a straight to 1 where a bend can clearly be felt.</summary>
    float felt;
    /// <summary>How calmly the vehicle answers to the steering, from 0 to 1: in bends with mercy, and for a moment after them.</summary>
    float calm;

    /// <param name="steer">-1 to 1, positive to the right.</param>
    /// <param name="curvature">One divided by the radius in metres, positive in a right-hand bend.</param>
    /// <param name="grip">How hard the tyres can push sideways at this speed, in m/s².</param>
    /// <param name="mercy">See <see cref="Track.Mercy"/>.</param>
    public void Update(float steer, float speed, float curvature, float grip, float dt, float mercy = 0f)
    {
        float pull = curvature * speed * speed, need = MathF.Abs(pull);
        if (need > 0f && MathF.Sign(pull) != side)
        {
            // Nobody leans into the next bend by themselves.
            side = MathF.Sign(pull);
            Follow = 0f;
        }
        float inwards = steer * side;
        pushed = inwards > 0f ? pushed + dt : 0f;
        felt = Util.SmoothStep(need / 3f);
        calm = MathF.Max(mercy * felt, Util.Damp(calm, 0f, 1.5f, dt));
        // The rider leans into the bend quickly and stands up again slowly.
        Follow = Util.Damp(Follow, MathF.Max(inwards, 0f), inwards > 0f ? 7f + 3f * mercy : inwards < 0f ? 6f - 3f * mercy : 1.1f, dt);
        Load = need / grip;
        // With mercy it hardly matters if the key is let go for a moment.
        float wanted = need * Follow * (1f + mercy * (1f - Follow)), held = MathF.Min(wanted, grip);
        // The rider needs a moment to lean over, however quickly the tyres bite.
        Force = mercy > 0f ? Util.Damp(Force, held * side, 5f, dt) : held * side;
        Busy = mercy * Util.SmoothStep((held / grip - 0.5f) / 0.45f);
        Slide = Util.Damp(Slide, Math.Clamp((wanted - grip) / grip * 2.5f, 0f, 1f), 9f, dt);

        // From here on positive is outwards. Mercy is for what the rider has missed, not for what the tyres cannot hold.
        float push = need - held, missed = push - MathF.Max(wanted - grip, 0f);
        float drift = -Drift * side + (push - 0.7f * mercy * missed) * dt;
        // On a straight the rider brings the vehicle back into line. In a bend it takes steering, and what the tyres have left.
        float straighten = Util.Lerp(4.5f, 0.4f, Util.SmoothStep(need / 1.2f));
        if (inwards > 0f && drift > 0f)
        {
            straighten = MathF.Max(straighten, MathF.Max(2.5f * Follow * (1f - Math.Clamp(Load, 0f, 1f)), 4f * mercy * Follow));
            drift = MathF.Max(0f, drift - (grip - held) * Follow * dt);
        }
        Drift = -Util.Damp(drift, 0f, straighten, dt) * side;
    }

    /// <summary>
    /// How much of the usual sideways movement is left for whoever steers this way. A bend needs its share of the grip, and
    /// steering into it first of all means going along with it. Who keeps doing that really gets to the inside. With mercy
    /// that ends in front of the guard rail there, because nobody wants to let go in the middle of a hairpin.
    /// </summary>
    /// <param name="left">Metres to the guard rail on the side the rider steers to.</param>
    public float Room(float steer, float left) => (1f - 0.4f * calm) * (steer * side > 0f
        ? (1f - 0.4f * Math.Clamp(Load, 0f, 1f)) * Util.Lerp(1f, Util.Lerp(0.75f, 1f, Util.SmoothStep((pushed - 0.25f) / 0.5f)), felt)
            * (1f - calm * (1f - Util.SmoothStep((left - 0.3f) / 2f))) : 1f);
}
