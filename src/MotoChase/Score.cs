using System.Globalization;

namespace MotoChase;

enum PassGrade { None, Close, Tight, Insane }

/// <summary>Points, the near-miss combo and the statistics of one run.</summary>
/// <param name="counts">False in free roam: then there are only statistics, and nothing ever earns a point.</param>
/// <param name="minPassSpeed">See <see cref="Track.MinPassSpeed"/>.</param>
sealed class Score(bool counts = true, float minPassSpeed = 25f)
{
    public const int MaxMultiplier = 10;
    /// <summary>Seconds until the multiplier starts to drop.</summary>
    public const float ComboDuration = 5f;
    /// <summary>
    /// For blowing something up. Never multiplied, and exactly what the cheapest close pass earns: whoever shoots a car
    /// has fun, whoever passes it closely gets more.
    /// </summary>
    public const int HitPoints = 50;

    public bool Counts => counts;
    public double Points { get; private set; }
    public double Distance { get; private set; }
    /// <summary>Seconds on the road.</summary>
    public double Time { get; private set; }
    public float TopSpeed { get; private set; }
    public int NearMisses { get; private set; }
    /// <summary>Vehicles that were blown up.</summary>
    public int Hits { get; private set; }
    public int Multiplier { get; private set; } = 1;
    public int BestMultiplier { get; private set; } = 1;
    public float ComboTime { get; private set; }

    /// <param name="wheelie">On the rear wheel everything counts double.</param>
    /// <param name="share">How much of speed and way earns points, see <see cref="BikeType.Worth"/>.</param>
    public void Ride(double metres, float speed, float dt, bool wheelie = false, float share = 1f)
    {
        Distance += metres;
        Time += dt;
        TopSpeed = MathF.Max(TopSpeed, speed);
        if (!counts) return;
        (metres, speed) = (metres * share, speed * share);
        // Below 50 km/h a metre is worth almost nothing, at 150 km/h about one point.
        float worth = 0.05f + MathF.Pow(MathF.Max(0f, speed - 14f) / 28f, 1.3f);
        Points += metres * worth * Multiplier * (wheelie ? 2 : 1);

        if (Multiplier == 1) return;
        ComboTime -= dt * (speed < minPassSpeed ? 3f : 1f);
        if (ComboTime > 0f) return;
        Multiplier--;
        ComboTime = Multiplier > 1 ? 1.5f : 0f;
    }

    public PassGrade Grade(float clearance, float speed) =>
        speed < minPassSpeed ? PassGrade.None
        : clearance < 0.28f ? PassGrade.Insane
        : clearance < 0.62f ? PassGrade.Tight
        : clearance < 1.15f ? PassGrade.Close
        : PassGrade.None;

    /// <summary>Raises the multiplier and returns the points earned.</summary>
    /// <param name="oncoming">Passing oncoming traffic closely counts double.</param>
    /// <param name="wheelie">On the rear wheel everything counts double.</param>
    public int NearMiss(PassGrade grade, float speed, bool oncoming = false, bool wheelie = false)
    {
        if (!counts) return 0;
        NearMisses++;
        Multiplier = Math.Min(MaxMultiplier, Multiplier + 1);
        BestMultiplier = Math.Max(BestMultiplier, Multiplier);
        ComboTime = ComboDuration;
        float worth = grade switch { PassGrade.Insane => 150f, PassGrade.Tight => 80f, _ => 40f };
        int points = (int)MathF.Round(worth * speed / 40f / 5f) * 5 * Multiplier * (oncoming ? 2 : 1) * (wheelie ? 2 : 1);
        Points += points;
        return points;
    }

    public void Hit()
    {
        Hits++;
        if (counts) Points += HitPoints;
    }

    public void LoseCombo()
    {
        Multiplier = 1;
        ComboTime = 0f;
    }
}

/// <summary>Keeps the best score in a small text file. Without a path it only lives in memory.</summary>
sealed class HighScore
{
    readonly string? path;

    public long Value { get; private set; }

    public HighScore(string? path)
    {
        this.path = path;
        try
        {
            if (path != null && File.Exists(path)
                && long.TryParse(File.ReadAllText(path).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long value))
                Value = value;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Returns true if this is a new record.</summary>
    public bool Submit(double points)
    {
        long value = (long)points;
        if (value <= Value) return false;
        Value = value;
        if (path == null) return true;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, value.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return true;
    }
}
