using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>A cable car from the alp up to the snow. It takes the short way, so its cabins float across the road again and again.</summary>
sealed class MountainCableCar
{
    /// <summary>Metres between two cabins, metres per second, and half the distance between those going up and those going down.</summary>
    const float Apart = 105f, Speed = 5.5f, Half = 2.4f;
    static readonly Vector2 bottom = new(84, -96), top = new(100, -1398);
    static readonly Color[] paints = [new(226, 62, 54, 255), new(250, 196, 52, 255), new(66, 150, 236, 255), Palette.White];

    readonly MountainTerrain terrain;
    /// <summary>Where the rope rests on the pylons and in the two stations.</summary>
    readonly List<Vector3> heads = [];
    readonly float length;
    Mesh[]? cabins;

    public MountainCableCar(MountainTerrain terrain)
    {
        this.terrain = terrain;
        const int spans = 11;
        for (int i = 0; i <= spans; i++) heads.Add(Head((float)i / spans, i is 0 or spans));
        // Nobody wants to hit a cabin, so every rope that hangs too low gets higher pylons.
        for (int again = 0; again < 12; again++)
            for (int i = 0; i < spans; i++)
                for (float t = 0.1f; t < 0.95f; t += 0.1f)
                {
                    Vector3 p = Rope(i, t);
                    if (p.Y > terrain.At(p.X, p.Z).Height + 15f) continue;
                    foreach (int k in (int[])[i, i + 1])
                        if (k is not (0 or spans)) heads[k] += new Vector3(0, 1.5f, 0);
                    break;
                }
        for (int i = 0; i < spans; i++) length += Vector3.Distance(heads[i], heads[i + 1]);
    }

    /// <summary>The best place for a pylon near some point of the line: away from the roads and as high as possible.</summary>
    Vector3 Head(float t, bool station)
    {
        Vector3 best = default;
        float most = float.MinValue;
        for (float shift = -44f; shift <= 44f; shift += 4f)
        {
            Vector2 p = Vector2.Lerp(bottom, top, t) + (station ? 0f : shift) * Vector2.Normalize(top - bottom);
            MountainTerrain.Ground g = terrain.At(p.X, p.Y);
            float value = g.Height - 0.37f * -p.Y - 200f * MathF.Max(0f, 14f - MathF.Min(g.Road, g.Bridge));
            if (value > most) (best, most) = (new(p.X, g.Height + (station ? 7f : 20f), p.Y), value);
        }
        return best;
    }

    /// <summary>The rope hangs down a little between two pylons.</summary>
    Vector3 Rope(int span, float t) =>
        Vector3.Lerp(heads[span], heads[span + 1], t) - new Vector3(0, 0.09f * Vector3.Distance(heads[span], heads[span + 1]) * t * (1f - t), 0);

    public void Build(Action<MeshBuilder> keep)
    {
        for (int i = 0; i + 1 < heads.Count; i++)
        {
            var b = new MeshBuilder();
            const int pieces = 7;
            foreach (int side in Util.Sides)
                for (int k = 0; k < pieces; k++)
                    b.Cylinder(Rope(i, (float)k / pieces) + new Vector3(side * Half, 0, 0),
                        Rope(i, (k + 1f) / pieces) + new Vector3(side * Half, 0, 0), 0.05f, 0.05f, 4, Palette.DarkMetal, caps: false);
            if (i > 0) Pylon(b, heads[i]);
            keep(b);
        }
        foreach (int end in (int[])[0, heads.Count - 1])
        {
            var b = new MeshBuilder { Transform = Matrix4x4.CreateRotationY(end == 0 ? MathF.PI : 0f) * Matrix4x4.CreateTranslation(heads[end]) };
            Station(b);
            keep(b);
        }
    }

    void Pylon(MeshBuilder b, Vector3 head)
    {
        Color steel = new(120, 132, 146, 255);
        float foot = terrain.At(head.X, head.Z).Height - 3f;
        b.Frustum(new(head.X, foot, head.Z), new(2.2f, 2.2f), new(0.9f, 0.9f), head.Y - foot + 0.6f, steel);
        b.Box(head + new Vector3(0, 0.3f, 0), new(2f * Half + 1f, 0.5f, 0.7f), steel);
        foreach (int side in Util.Sides) b.Box(head + new Vector3(side * Half, 0.1f, 0), new(0.3f, 0.35f, 3.4f), Palette.DarkMetal);
    }

    /// <summary>The cabins come in and go out at the open front, which is at +Z here.</summary>
    static void Station(MeshBuilder b)
    {
        Color wall = new(244, 238, 224, 255), wood = new(156, 104, 64, 255);
        b.Box(new(0, -9f, -4f), new(10f, 11f, 12f), new(184, 178, 168, 255));
        b.Box(new(0, -0.9f, -7.5f), new(10f, 5.4f, 5f), wall);
        foreach (int side in Util.Sides) b.Box(new(side * 4.8f, -0.9f, -1.5f), new(0.4f, 5.4f, 7f), wood);
        b.Gable(new(0, 1.6f, -3.6f), new(10.6f, 13.4f), 0.4f, 2.6f, wood, new(150, 84, 66, 255));
    }

    static Mesh Cabin(Color paint, bool cow)
    {
        var b = new MeshBuilder();
        b.Box(new(0, -0.9f, 0), new(0.12f, 1.9f, 0.12f), Palette.DarkMetal);
        b.Box(new(0, -0.05f, 0), new(0.3f, 0.3f, 1f), Palette.DarkMetal);
        b.Frustum(new(0, -4.3f, 0), new(1.7f, 2.2f), new(2.1f, 2.7f), 1f, paint);
        b.Frustum(new(0, -1.95f, 0), new(2.1f, 2.7f), new(1.5f, 2f), 0.3f, paint);
        b.Box(new(0, -2.65f, 0), new(1.9f, 1.35f, 2.5f), cow ? Palette.Black : Palette.Glass);
        foreach (int side in Util.Sides)
            foreach (int end in Util.Sides) b.Box(new(side * 0.98f, -2.65f, end * 1.28f), new(0.14f, 1.4f, 0.14f), paint);
        if (cow) VehicleModels.Cow(b, new(-0.3f, -3.95f, 0), MathF.PI / 2);
        return b.Build();
    }

    /// <summary>Everything that moves. Belongs into the rigid world of the map, see <see cref="Renderer.BeginRigid"/>.</summary>
    /// <param name="map">Puts the map of this lap to where it is in the picture.</param>
    public void Draw(Renderer r, Matrix4x4 map, float time, bool night)
    {
        cabins ??= [.. paints.Select((paint, i) => Cabin(paint, cow: i == 1))];
        int count = (int)(length / Apart);
        for (int i = 0; i < 2 * count; i++)
        {
            int side = i < count ? 1 : -1;
            float way = (i % count * length / count + time * Speed) % length;
            if (side < 0) way = length - way;
            int span = 0;
            float whole;
            while (way > (whole = Vector3.Distance(heads[span], heads[span + 1])) && span + 2 < heads.Count) (way, span) = (way - whole, span + 1);
            Vector3 p = Rope(span, MathF.Min(1f, way / whole)) + new Vector3(side * Half, 0, 0);
            if (!r.Sees(Vector3.Transform(p, map), 5f)) continue;
            // They swing a little.
            Matrix4x4 place = Matrix4x4.CreateRotationX(0.04f * MathF.Sin(time * 1.3f + i)) * Matrix4x4.CreateTranslation(p);
            r.Draw(cabins[i * 5 % cabins.Length], place);
            if (night) r.Draw(r.GlowCube, Matrix4x4.CreateScale(1.93f, 1.2f, 2.53f) * Matrix4x4.CreateTranslation(0, -2.65f, 0) * place,
                new(255, 218, 140, 255));
        }
    }
}
