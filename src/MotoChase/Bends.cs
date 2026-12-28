namespace MotoChase;

/// <summary>Clear bends with straights in between. The same place always has the same bend, and the road never ends.</summary>
static class Bends
{
    /// <summary>How tight the road is at a place: one divided by the radius in metres, positive to the right.</summary>
    /// <param name="section">Every section of this many metres has one bend, with a straight before and after it.</param>
    /// <param name="tightest">The tightest bends there are. None is much gentler than that.</param>
    /// <param name="ease">Metres until a bend is as tight as it gets.</param>
    /// <param name="seed">Another number makes another road.</param>
    public static float At(double s, double section, float tightest, float ease, int seed)
    {
        double number = Math.Floor(s / section);
        int k = (int)number;
        float length = (float)section, along = (float)(s - number * section);
        float bend = length * Util.Lerp(0.55f, 0.82f, Util.Hash01(k, seed, 1)), start = (length - bend) * Util.Hash01(k, seed, 2);
        float tight = tightest * Util.Lerp(0.6f, 1f, Util.Hash01(k, seed, 3));
        // Mostly to and fro, so the sun does not go round in circles all the time.
        int way = (k % 2 == 0 ? 1 : -1) * (Util.Hash01(k, seed, 4) < 0.25f ? -1 : 1);
        return way * tight * Util.SmoothStep((along - start) / ease) * Util.SmoothStep((start + bend - along) / ease);
    }
}
