using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>A road with everything next to it, built from pieces of equal length.</summary>
abstract class Scenery
{
    public const float ChunkLength = 36f;

    /// <param name="k">Number of the piece. It alone decides what stands there, so a place always looks the same.</param>
    public abstract void DrawChunk(Renderer r, int k, Matrix4x4 chunk, float time, bool night);

    /// <summary>Distance from the middle of the road to the reflector posts, and how far apart those are.</summary>
    protected abstract (float X, float Spacing) Posts { get; }

    /// <summary>Reflectors light up in the beam of the headlight and show where the road goes.</summary>
    /// <param name="lampZ">Only the ones in front of the lamp get any light.</param>
    public void DrawReflectors(Renderer r, Matrix4x4 chunk, float lampZ)
    {
        for (float z = 0f; z < ChunkLength; z += Posts.Spacing)
        {
            float distance = lampZ - (chunk.Translation.Z - z);
            if (distance is < 2f or > 230f) continue;
            float bright = 1f - Util.SmoothStep((distance - 70f) / 160f);
            foreach (int side in Util.Sides)
                r.Draw(r.GlowCube, Matrix4x4.CreateScale(0.1f, 0.2f, 0.05f) * Matrix4x4.CreateTranslation(side * Posts.X, 0.86f, 0.09f - z) * chunk,
                    Util.Mix(new(70, 74, 84, 255), new(255, 250, 235, 255), bright));
        }
    }

    protected void AddPosts(MeshBuilder b)
    {
        for (float z = 0f; z < ChunkLength; z += Posts.Spacing)
            foreach (int side in Util.Sides)
            {
                b.Box(new(side * Posts.X, 0.55f, -z), new(0.14f, 1.1f, 0.14f), Palette.White);
                b.Box(new(side * Posts.X, 0.9f, -z), new(0.15f, 0.22f, 0.15f), Palette.Black);
            }
    }

    protected static Mesh Make(Action<MeshBuilder> build)
    {
        var b = new MeshBuilder();
        build(b);
        return b.Build();
    }

    /// <summary>The ground beside the road in white, to be tinted when it is drawn.</summary>
    protected static Mesh BuildField(int side)
    {
        var b = new MeshBuilder();
        float[] xs = [13f, 34f, 80f, 200f, 480f];
        const float step = 6f;
        for (int i = 0; i < ChunkLength / step; i++)
            for (int k = 0; k + 1 < xs.Length; k++)
            {
                float z0 = -i * step, z1 = z0 - step;
                float x0 = side > 0 ? xs[k] : -xs[k + 1], x1 = side > 0 ? xs[k + 1] : -xs[k];
                Color c = i % 2 == 0 ? Palette.White : new Color(238, 238, 232, 255);
                b.Quad(new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1), new(x0, 0, z1), c);
            }
        return b.Build();
    }

    protected static void RoundTree(MeshBuilder b)
    {
        b.Cylinder(new(0, 0, 0), new(0, 2.2f, 0), 0.28f, 0.2f, 7, new(132, 92, 62, 255));
        b.Ellipsoid(new(0, 3.6f, 0), new(1.9f, 1.8f, 1.9f), 6, 9, new(84, 164, 72, 255));
        b.Ellipsoid(new(0.8f, 4.6f, 0.3f), new(1.2f, 1.1f, 1.2f), 5, 8, new(104, 184, 80, 255));
    }

    /// <param name="shade">0 keeps the bright colours, 1 gives a dark forest fir.</param>
    protected static void TallTree(MeshBuilder b, float shade = 0f)
    {
        b.Cylinder(new(0, 0, 0), new(0, 1.2f, 0), 0.25f, 0.22f, 7, new(120, 82, 58, 255));
        Color low = Util.Mix(new(44, 122, 84, 255), new(24, 84, 58, 255), shade), high = Util.Mix(new(88, 168, 100, 255), new(56, 126, 74, 255), shade);
        for (int i = 0; i < 3; i++)
            b.Cylinder(new(0, 1f + i * 1.7f, 0), new(0, 3.6f + i * 1.7f, 0), 1.7f - i * 0.4f, 0.05f, 8, Util.Mix(low, high, i / 2f));
    }

    protected static int Mod(int a, int n) => ((a % n) + n) % n;
}
