using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The pass that never ends. Unlike the other roads the mountain is not made of straight pieces that get bent: all its
/// pieces are built where they really are on the map of one lap, so a road can lie above and below another one. Laps are
/// put on top of each other like the steps of a staircase.
/// </summary>
sealed class MountainScenery : Scenery
{
    /// <summary>Something that has been built at its place on the map, and a ball around it.</summary>
    readonly record struct Piece(Mesh Mesh, Vector3 Middle, float Radius);

    readonly Mesh peaks = MountainModels.Peaks();
    readonly Mesh[] shiningArrows = [MountainModels.ShiningArrows(-1), MountainModels.ShiningArrows(1)];
    /// <summary>It takes a second to pile up a whole mountain, which nobody should notice who only wants to ride on the highway.</summary>
    readonly Task<Mountain> work = Task.Run(() => new Mountain());
    /// <summary>Only filled when somebody wants to see it, because meshes have to be uploaded by the main thread.</summary>
    Piece[]? pieces;
    Mesh windows;

    protected override (float X, float Spacing) Posts => (Track.Mountain.RailX + 0.6f, ChunkLength / 3);

    public override Mesh? Horizon => peaks;

    /// <summary>Everything that has to be thought out first.</summary>
    sealed class Mountain
    {
        public readonly List<MeshBuilder> Builders = [];
        public readonly MountainProps Props;
        public readonly MountainCableCar CableCar;
        public readonly List<(Matrix4x4 Place, int Way)> Arrows;

        public Mountain()
        {
            var terrain = new MountainTerrain();
            Props = new(terrain);
            CableCar = new(terrain);
            var ground = new MountainGround(terrain, Props, Builders.Add);
            var roadside = new MountainRoadside(terrain, ground, Builders.Add);
            Props.Build(Builders.Add);
            CableCar.Build(Builders.Add);
            ground.Build();
            roadside.Build();
            Arrows = roadside.Arrows;
        }
    }

    Piece[] Upload(Mountain mountain)
    {
        var all = new List<Piece>();
        foreach (MeshBuilder b in mountain.Builders)
        {
            if (b.IsEmpty) continue;
            (Vector3 low, Vector3 high) = b.Bounds;
            all.Add(new(b.Build(), (low + high) / 2f, Vector3.Distance(low, high) / 2f));
        }
        mountain.Builders.Clear();
        windows = mountain.Props.Windows.Build();
        return [.. all];
    }

    public override void Draw(Renderer r, double origin, int behind, int ahead, float time, bool night, float? lampZ)
    {
        Mountain mountain = work.GetAwaiter().GetResult();
        pieces ??= Upload(mountain);
        // Turns the map so that the place of the picture is at zero and looks along -Z.
        RoadPoint here = MountainRoad.At(origin, out int _);
        Vector3 back = -here.Forward, right = here.Right, up = Vector3.Cross(back, right), place = here.Place;
        var map = new Matrix4x4(right.X, up.X, back.X, 0f, right.Y, up.Y, back.Y, 0f, right.Z, up.Z, back.Z, 0f,
            -Vector3.Dot(place, right), -Vector3.Dot(place, up), -Vector3.Dot(place, back), 1f);

        for (int lap = -1; lap <= 1; lap++)
        {
            Matrix4x4 there = Matrix4x4.CreateTranslation(MountainRoad.LapShift * lap) * map;
            r.BeginRigid(there);
            foreach (Piece piece in pieces)
                if (r.Sees(Vector3.Transform(piece.Middle, there), piece.Radius)) r.Draw(piece.Mesh, Matrix4x4.Identity);
            mountain.Props.Draw(r, there, time);
            mountain.CableCar.Draw(r, there, time, night);
            if (night) r.Draw(windows, Matrix4x4.Identity);
            if (lampZ != null)
                foreach (var (arrows, way) in mountain.Arrows)
                    if (InHeadlight(Vector3.Transform(arrows.Translation, there))) r.Draw(shiningArrows[(way + 1) / 2], arrows);
            r.EndRigid();
        }

        if (lampZ is not float lamp) return;
        int current = (int)Math.Floor(origin / ChunkLength);
        for (int k = current; k < current + 7; k++) DrawReflectors(r, Matrix4x4.CreateTranslation(0, 0, -(float)(k * (double)ChunkLength - origin)), lamp);
    }

    /// <summary>True for what is close enough to shine, and on the same part of the road as the headlight.</summary>
    static bool InHeadlight(Vector3 p) => p.Z < 3f && p.Length() < 95f && MathF.Abs(p.Y) < 9f;

    public override void DrawChunk(Renderer r, int k, Matrix4x4 chunk, float time, bool night) { }
}
