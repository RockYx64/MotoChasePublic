using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What can be seen from outside.</summary>
sealed partial class SportsCoupe
{
    /// <summary>The glass of the lamps reaches around the corners: how high it is on the front and on the sides.</summary>
    static readonly Vector2[] LampOnNose = [P(0.4f, 0.606f), P(0.58f, 0.606f), P(CornerX, 0.632f), P(CornerX, 0.688f), P(0.58f, 0.668f), P(0.42f, 0.64f)];
    static readonly Vector2[] LampOnSide = [P(FrontCorner, 0.632f), P(-2.03f, 0.665f), P(-1.94f, 0.71f), P(-1.97f, 0.732f), P(FrontCorner, 0.688f)];

    /// <summary>The mouth goes up at both ends. That is what makes it a grin.</summary>
    static readonly Opening Grin = new(0f, 0.6f, x => 0.385f + 0.42f * x * x, x => 0.548f + 0.06f * x * x);
    /// <summary>For the brakes, and below the number plate for whatever is still hungry.</summary>
    static readonly Opening Cheek = new(0.63f, 0.735f, x => 0.27f, x => 0.45f + 0.5f * (x - 0.63f)), Chin = new(0f, 0.52f, _ => 0.232f, x => 0.282f - 0.03f * x);
    static readonly Opening Diffuser = new(0f, 0.62f, _ => Sill, x => 0.395f - 0.1f * x * x);

    static readonly float[] NoseColumns = [.. Columns([0f, 0.075f, 0.15f, BonnetX(DomeTop, 0f), BonnetX(DomeFoot, 0f), 0.32f, 0.4f, 0.46f, 0.52f, 0.56f, 0.6f, 0.63f, 0.68f, 0.735f, CornerX])];
    static readonly float[] BackColumns = [0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.56f, 0.62f, 0.68f, 0.74f, CornerX];
    static readonly float[] SideColumns = [.. Columns([.. Steps(FrontCorner, FrontAxle - HoleRadius, 5), .. AroundWheel(FrontAxle), Cowl, .. Steps(-0.8f, 0.8f, 8), .. AroundWheel(RearAxle), Boot, .. Steps(1.84f, RearCorner, 5)])];

    static IEnumerable<float> Columns(IEnumerable<float> places) => places.Distinct().Order();

    static float[] AroundWheel(float axle) => [.. Enumerable.Range(0, 13).Select(i => axle - HoleRadius * MathF.Cos(MathF.PI * i / 12))];

    static Opening ArchOf(float axle) =>
        new(axle - HoleRadius, axle + HoleRadius, _ => Sill, z => WheelRadius + MathF.Sqrt(MathF.Max(0f, HoleRadius * HoleRadius - (z - axle) * (z - axle))));

    /// <summary>Everything that has the colour of the body: sides, front, bonnet, rear and boot. And the floor.</summary>
    void Skins(MeshBuilder b)
    {
        float[] noseFolds = [0.3f, 0.48f, 0.6f], sideFolds = [0.28f, 0.42f, 0.58f, 0.735f, 0.83f], backFolds = [0.36f, 0.55f, 0.66f, 0.74f, 0.78f, 0.82f, 0.9f];
        // Bonnet and boot bend in the same places as the sides and the front, so there are no gaps between them.
        float[] bonnetColumns = [.. NoseColumns.Select(x => ShareOfBonnet(x))], bonnetRows = [.. SideColumns.Where(z => z > FrontCorner && z < Cowl).Select(z => (z - FrontCorner) / (Cowl - FrontCorner))];
        float[] deckColumns = [.. BackColumns.Select(x => x / CornerX)], deckRows = [.. SideColumns.Where(z => z > Boot && z < RearCorner).Select(z => (z - Boot) / (RearCorner - Boot))];
        foreach (int side in Util.Sides)
        {
            Side.Skin(b, side, SideColumns, _ => Sill, Belt, sideFolds, [ArchOf(FrontAxle), ArchOf(RearAxle)], Paint);
            Nose.Skin(b, side, NoseColumns, _ => Sill, NoseTop, noseFolds, [Grin, Cheek, Chin], Paint);
            Back.Skin(b, side, BackColumns, _ => Sill, TailTop, backFolds, [Diffuser], Paint);
            Bonnet.Skin(b, side, bonnetColumns, _ => 0f, _ => 1f, bonnetRows, [], Paint);
            Deck.Skin(b, side, deckColumns, _ => 0f, _ => 1f, deckRows, [], Paint);
            // The corners bend at other heights than what is next to them. Nobody should be able to look through there.
            foreach (float z in (float[])[FrontCorner, RearCorner]) b.Cylinder(M(V(CornerX, Sill, z)), M(V(CornerX, Belt(z), z)), 0.003f, 0.003f, 4, Paint, caps: false);
            // Below the windows, the metal is as wide as a door.
            for (int i = 0; i + 1 < SideColumns.Length; i++)
            {
                float z0 = SideColumns[i], z1 = SideColumns[i + 1];
                if (z0 >= Cowl && z1 <= Boot)
                {
                    Vector3 a = V(SideX(z0, Belt(z0)), Belt(z0), z0), c = V(SideX(z1, Belt(z1)), Belt(z1), z1), below = V(0, 0.5f, z0), rim = V(0.045f, 0, 0), door = V(DoorWidth, 0, 0);
                    b.QuadOut(M(a), M(c), M(c - rim), M(a - rim), below, Paint);
                    b.QuadOut(M(a - rim), M(c - rim), M(c - door), M(a - door), below, Trim);
                }
                // The floor stays away from the wheels.
                bool wheel = MathF.Abs((z0 + z1) / 2 - FrontAxle) < HoleRadius || MathF.Abs((z0 + z1) / 2 - RearAxle) < HoleRadius;
                float x0 = wheel ? WellX : SideX(z0, Sill), x1 = wheel ? WellX : SideX(z1, Sill);
                b.QuadOut(V(0, Sill, z0), M(V(x0, Sill, z0)), M(V(x1, Sill, z1)), V(0, Sill, z1), V(0, 1f, z0), Dark);
            }
            for (int i = 0; i + 1 < NoseColumns.Length; i++) Bottom(NoseColumns[i], NoseColumns[i + 1], FrontZ, FrontCorner);
            for (int i = 0; i + 1 < BackColumns.Length; i++) Bottom(BackColumns[i], BackColumns[i + 1], RearZ, RearCorner);

            void Bottom(float x0, float x1, Func<float, float, float> edge, float corner) =>
                b.QuadOut(V(side * x0, Sill, edge(x0, Sill)), V(side * x1, Sill, edge(x1, Sill)), V(side * x1, Sill, corner), V(side * x0, Sill, corner), V(0, 1f, 0), Dark);
            Vector3 M(Vector3 p) => MeshBuilder.Mirror(p, side);
        }
        // Only for those who have seen it from below.
        b.Transform = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, Sill - 0.004f, -0.05f);
        VehicleModels.PixelText(b, "THIS SIDE", V(0, 0.17f, 0), 0.034f, Palette.White, 0.006f);
        VehicleModels.PixelText(b, "DOWN", V(0, -0.17f, 0), 0.05f, Palette.White, 0.006f);
        b.Transform = Matrix4x4.Identity;

        static float ShareOfBonnet(float x)
        {
            float top = BonnetX(DomeTop, 0f), foot = BonnetX(DomeFoot, 0f);
            return x <= top ? DomeTop * x / top : x <= foot ? Util.Lerp(DomeTop, DomeFoot, (x - top) / (foot - top)) : Util.Lerp(DomeFoot, 1f, (x - foot) / (CornerX - foot));
        }
    }

    /// <summary>How far the walls between the wheels are from the middle, and how thick a door is.</summary>
    const float WellX = 0.56f, DoorWidth = 0.1f;

    /// <summary>Where the window behind the door ends. It points up like a fin.</summary>
    static float WindowEnd(float t) => 0.95f + 0.27f * t;

    /// <summary>The frame around the windows, the roof and all the glass.</summary>
    void Windows(BikeShape shape)
    {
        MeshBuilder b = shape.Body, glass = shape.Glass;
        float[] roofRows = Steps(RoofFront, RoofRear, 14), rail = [.. Columns([.. Steps(Cowl, RoofFront, 5), .. roofRows, .. Steps(RoofRear, Boot, 6)])];
        Color carbon = paint[PaintPart.Roof], weave = paint.Shade(PaintPart.Roof, new(52, 53, 62, 255));
        foreach (int side in Util.Sides)
        {
            Vector3 M(Vector3 p) => MeshBuilder.Mirror(p, side);
            Vector3 inwards = V(0.04f, 0.004f, 0);
            for (int i = 0; i + 1 < rail.Length; i++)
            {
                (Vector3 a, Vector3 c) = (Arch(rail[i]), Arch(rail[i + 1]));
                (Vector3 low, Vector3 lowNext) = (Flank.On(rail[i], RailFoot(rail[i])), Flank.On(rail[i + 1], RailFoot(rail[i + 1])));
                Vector3 middle = M((a + c + low + lowNext) / 4 - inwards / 2);
                b.QuadOut(M(a), M(c), M(lowNext), M(low), middle, Paint);
                b.QuadOut(M(a), M(c), M(c - inwards), M(a - inwards), middle, Paint);
                b.QuadOut(M(low), M(lowNext), M(lowNext - inwards), M(low - inwards), middle, Trim);
                b.QuadOut(M(a - inwards), M(c - inwards), M(lowNext - inwards), M(low - inwards), middle, Lining);
                // The seal between frame and glass.
                b.Cylinder(M(low + V(0.002f, 0, 0)), M(lowNext + V(0.002f, 0, 0)), 0.006f, 0.006f, 5, Trim, caps: false);
            }
            // Behind the last window the metal goes on.
            const int along = 6, up = 3;
            for (int i = 0; i < along; i++)
                for (int k = 0; k < up; k++)
                {
                    Vector2 Corner(int di, int dk)
                    {
                        float t = (float)(k + dk) / up, z = Util.Lerp(WindowEnd(t), Boot, (float)(i + di) / along);
                        return P(z, t * RailFoot(z));
                    }
                    Vector2[] corners = [Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1)];
                    b.Polygon([.. corners.Select(p => M(Flank.On(p.X, p.Y)))], V(0, 1f, 0.8f), Paint);
                    b.Polygon([.. corners.Select(p => M(Flank.On(p.X, p.Y) - inwards))], V(side * 3f, 1f, 1.4f), Lining);
                }
            for (int k = 0; k < up; k++)
            {
                Vector3 a = Edge(k), c = Edge(k + 1);
                b.QuadOut(M(a), M(c), M(c - inwards), M(a - inwards), M((a + c) / 2 + V(0, 0, 0.3f)), Trim);
                Vector3 Edge(int step) => Flank.On(WindowEnd((float)step / up), (float)step / up * RailFoot(WindowEnd((float)step / up)));
            }
            // The pillar behind the door hides behind the glass.
            for (int face = 0; face < 2; face++)
            {
                Vector3 back = face * inwards + V(0.014f, 0, 0);
                b.QuadOut(M(Flank.On(0.44f, 0f) - back), M(Flank.On(0.52f, 0f) - back), M(Flank.On(0.52f, RailFoot(0.52f)) - back), M(Flank.On(0.44f, RailFoot(0.44f)) - back),
                    V(face == 0 ? 0f : side * 3f, 1f, 0.48f), Trim);
            }
            Flank.Bar(b, side, 0.009f, 0.002f, Trim, [.. Steps(Cowl + 0.03f, WindowEnd(0f), 9).Select(z => P(z, 0.005f))]);

            for (int i = 0; i + 1 < 14; i++)
                for (int k = 0; k < 2; k++)
                {
                    Vector2 Corner(int di, int dk)
                    {
                        float t = (k + dk) / 2f, z = Util.Lerp(Cowl, WindowEnd(t), (i + di) / 13f);
                        return P(z, t * RailFoot(z));
                    }
                    glass.Polygon([.. new[] { Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1) }.Select(p => M(Flank.On(p.X, p.Y, -0.01f)))], V(0, 1f, 0.1f), Window);
                }
            Pane(Steps(Cowl, RoofFront, 3), 0.05f, 0.045f);
            Pane(Steps(RoofRear, Boot, 3), 0.045f, 0.02f);

            void Pane(float[] rows, float from, float to)
            {
                float[] across = Steps(0f, 1f, 4);
                for (int i = 0; i + 1 < rows.Length; i++)
                    for (int k = 0; k + 1 < across.Length; k++)
                        glass.QuadOut(Place(k, i), Place(k + 1, i), Place(k + 1, i + 1), Place(k, i + 1), V(0, 0.8f, 0.3f), Window);
                Vector3 Place(int k, int i) => M(Vaulted(across[k], rows[i], Util.Lerp(from, to, (float)i / (rows.Length - 1))));
            }

            // The roof, in the pattern of carbon, and what is below it.
            float[] roofColumns = Steps(0f, 1f, 8);
            for (int i = 0; i + 1 < roofRows.Length; i++)
                for (int k = 0; k + 1 < roofColumns.Length; k++)
                {
                    float u0 = roofColumns[k], u1 = roofColumns[k + 1], z0 = roofRows[i], z1 = roofRows[i + 1];
                    b.QuadOut(M(Top.On(u0, z0)), M(Top.On(u1, z0)), M(Top.On(u1, z1)), M(Top.On(u0, z1)), V(0, 0.8f, 0.3f), (i + k) % 2 == 0 ? carbon : weave);
                    if (k % 2 != 0 || i % 2 != 0) continue;
                    (u1, z1) = (roofColumns[k + 2], roofRows[i + 2]);
                    b.QuadOut(Below(u0, z0), Below(u1, z0), Below(u1, z1), Below(u0, z1), V(0, 4f, 0.3f), Lining);
                }
            foreach (var (z, inside) in new[] { (RoofFront, 0.3f), (RoofRear, 0.7f) })
                for (int k = 0; k < 8; k++)
                {
                    float u0 = roofColumns[k], u1 = roofColumns[k + 1];
                    b.QuadOut(M(Vaulted(u0, z, 0.045f)), M(Vaulted(u1, z, 0.045f)), Below(u1, z), Below(u0, z), V(0, 1.3f, inside), Trim);
                }

            Vector3 Below(float u, float z) => M(Vaulted(u, z, 0.045f) - V(0, 0.036f, 0));
        }
        // The fin on the roof. It has seen a film once.
        b.Plate([P(0.74f, 1.37f), P(0.78f, 1.405f), P(0.86f, 1.452f), P(0.895f, 1.458f), P(0.9f, 1.43f), P(0.93f, 1.355f)], -0.013f, 0.013f, Paint);
    }

    /// <summary>The share of the height up to which there is glass. Above it is the frame, equally wide all the way.</summary>
    static float RailFoot(float z)
    {
        const float wide = 0.042f, step = 0.05f;
        Vector3 along = Arch(MathF.Min(z + step, Boot)) - Arch(MathF.Max(z - step, Cowl));
        float high = Arch(z).Y - Belt(z);
        return Math.Clamp(1f - wide * along.Length() / along.Z / high, 0f, 1f);
    }

    /// <summary>The front: a grin with teeth, narrow eyes, a splitter and a bonnet that needs fresh air.</summary>
    void Face(MeshBuilder b)
    {
        Color tooth = new(232, 234, 238, 255);
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            foreach (Opening hole in (Opening[])[Grin, Cheek, Chin]) Nose.Recess(b, side, NoseColumns, hole, V(0, 0, 0.11f), Trim, Dark);
            // Lips, and behind them two rows of teeth that fit into each other.
            float[] lip = Steps(0f, Grin.To, 10);
            Nose.Bar(b, side, 0.011f, 0.002f, Trim, [.. lip.Select(x => P(x, Grin.High(x)))]);
            Nose.Bar(b, side, 0.011f, 0.002f, Trim, [.. lip.Select(x => P(x, Grin.Low(x)))]);
            const float wide = 0.082f;
            for (int i = 0; i < 7; i++)
            {
                Tooth(wide * i, up: false);
                Tooth(wide * (i + 0.5f), up: true);
            }
            void Tooth(float x, bool up)
            {
                if (x + wide / 2 > Grin.To) return;
                float x0 = MathF.Max(x - wide / 2, 0f), x1 = x + wide / 2, open = Grin.High(x) - Grin.Low(x);
                float Root(float at) => up ? Grin.Low(at) - 0.004f : Grin.High(at) + 0.004f;
                Vector3 a = Behind(x0, Root(x0)), c = Behind(x1, Root(x1)), tip = Behind(x, up ? Grin.Low(x) + 0.52f * open : Grin.High(x) - 0.62f * open), front = V(0, 0, -0.018f);
                Vector3 middle = (a + c + tip) / 3 + V(0, 0, 0.03f), ridge = (a + c) / 2 + front;
                b.QuadOut(a, ridge, tip, tip, middle, tooth);
                b.QuadOut(ridge, c, tip, tip, middle, tooth);
            }
            Vector3 Behind(float x, float y) => M(x, y, FrontZ(x, y) + 0.024f);

            // Air for the brakes goes through the cheeks.
            for (int i = 0; i < 2; i++) b.Box(M(0.665f + 0.035f * i, 0.36f, FrontZ(0.68f, 0.36f) + 0.05f), V(0.009f, 0.19f, 0.07f), Trim);
            Nose.Bar(b, side, 0.008f, 0.002f, Aero, P(Cheek.From, 0.262f), P(Cheek.From, Cheek.High(Cheek.From)), P(Cheek.To, Cheek.High(Cheek.To)));
            for (int i = 1; i < 6; i++) b.Box(M(0.085f * i, 0.255f, FrontZ(0.085f * i, 0.255f) + 0.04f), V(0.01f, 0.06f, 0.05f), Trim);

            // The splitter, with a little wing at its end.
            float[] edge = [.. Steps(0f, CornerX, 9)];
            for (int i = 0; i + 1 < edge.Length; i++)
            {
                Vector3 A(float x, float out_, float y) => M(x + out_ * 0.4f * x, y, FrontZ(x, Sill) - out_);
                (float x0, float x1) = (edge[i], edge[i + 1]);
                b.QuadOut(A(x0, 0.055f, 0.196f), A(x1, 0.055f, 0.196f), A(x1, -0.06f, 0.222f), A(x0, -0.06f, 0.222f), V(0, 0f, -2f), Aero);
                b.QuadOut(A(x0, 0.055f, 0.196f), A(x1, 0.055f, 0.196f), A(x1, 0.05f, 0.172f), A(x0, 0.05f, 0.172f), V(0, 0.18f, -1.8f), Aero);
                b.QuadOut(A(x0, 0.05f, 0.172f), A(x1, 0.05f, 0.172f), A(x1, -0.06f, 0.172f), A(x0, -0.06f, 0.172f), V(0, 1f, -2f), Aero);
            }
            Side.Patch(b, side, 0.034f, 0.05f, Aero, P(-2.27f, 0.172f), P(-1.9f, 0.172f), P(-1.9f, 0.235f), P(-2.16f, 0.235f));
            b.Blade(M(0.805f, 0.2f, -2.24f), M(0.83f, 0.2f, -2.1f), M(0.845f, 0.31f, -2.07f), M(0.815f, 0.29f, -2.17f), 0.012f, Aero);

            // Dark glass over the lamps. What shines in it is in Lights.
            Nose.Patch(b, side, 0.007f, 0.02f, Trim, LampOnNose[0], LampOnNose[1], LampOnNose[4], LampOnNose[5]);
            Nose.Patch(b, side, 0.007f, 0.02f, Trim, LampOnNose[1], LampOnNose[2], LampOnNose[3], LampOnNose[4]);
            Side.Patch(b, side, 0.007f, 0.02f, Trim, LampOnSide);
            // The gap around the bonnet, its nostrils and the nozzles for the windscreen.
            Bonnet.Seam(b, side, 0.012f, 0.0015f, Gap, P(0.002f, 0.05f), P(0.9f, 0.05f), P(0.93f, 0.1f), P(0.93f, 0.99f));
            for (int i = 0; i < 3; i++)
                Bonnet.Patch(b, side, 0.003f, 0f, Dark, P(0.56f, 0.56f + 0.055f * i), P(0.72f, 0.5f + 0.055f * i), P(0.735f, 0.525f + 0.055f * i), P(0.57f, 0.59f + 0.055f * i));
            Bonnet.Seam(b, side, 0.012f, 0.004f, DarkPaint, P(0.545f, 0.53f), P(0.735f, 0.46f), P(0.755f, 0.66f), P(0.56f, 0.735f), P(0.545f, 0.53f));
            b.Ellipsoid(Mirrored(Bonnet.On(0.3f, 0.95f), side), V(0.014f, 0.007f, 0.014f), 4, 7, Trim);
            // Parking sensors. Nobody has ever listened to them.
            foreach (var (x, y) in new[] { (0.25f, 0.335f), (0.57f, 0.33f) }) b.Cylinder(Mirrored(Nose.On(x, y, -0.01f), side), Mirrored(Nose.On(x, y, 0.004f), side), 0.012f, 0.012f, 8, Trim);
            // Behind the bonnet: a step down to the windscreen, with slots for fresh air and the wipers in it.
            float[] shares = [0f, 0.1f, 0.2f, 0.3f, DomeTop, DomeFoot, 0.6f, 0.7f, 0.8f, 0.9f, 1f];
            for (int i = 0; i + 1 < shares.Length; i++)
            {
                (Vector3 p, Vector3 q) = (Bonnet.On(shares[i], 1f), Bonnet.On(shares[i + 1], 1f));
                Vector3 Step(Vector3 at) => V(at.X * 0.95f, 0.92f, Cowl + 0.05f);
                b.QuadOut(Mirrored(p, side), Mirrored(q, side), Mirrored(Step(q), side), Mirrored(Step(p), side), V(0, 0.8f, -1.2f), Trim);
                Vector3 x0 = Vector3.Lerp(p, q, 0.12f), x1 = Vector3.Lerp(p, q, 0.88f), up = V(0, 0.002f, 0.003f);
                b.QuadOut(Mirrored(Vector3.Lerp(x0, Step(x0), 0.3f) + up, side), Mirrored(Vector3.Lerp(x1, Step(x1), 0.3f) + up, side), Mirrored(Vector3.Lerp(x1, Step(x1), 0.7f) + up, side),
                    Mirrored(Vector3.Lerp(x0, Step(x0), 0.7f) + up, side), V(0, 0.8f, -1.2f), Dark);
            }
            b.Cylinder(V(side * 0.33f - 0.29f, 0.972f, Cowl + 0.03f), V(side * 0.33f + 0.3f, side < 0 ? 0.985f : 0.955f, Cowl + 0.035f), 0.008f, 0.006f, 5, Trim);
        }
        b.Box(V(0, 0.336f, FrontZ(0f, 0.336f) - 0.004f), V(0.4f, 0.088f, 0.022f), Trim);
        b.Box(V(0, 0.336f, FrontZ(0f, 0.336f) - 0.012f), V(0.385f, 0.074f, 0.016f), Palette.White);
        // Turned around, so it can be read from the front.
        b.Transform = Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, 0.336f, FrontZ(0f, 0.336f) - 0.021f);
        VehicleModels.PixelText(b, "MOVE PLS", Vector3.Zero, 0.0108f, Dark, 0.006f);
        b.Transform = Matrix4x4.Identity;
    }

    static Vector3 Mirrored(Vector3 p, int side) => MeshBuilder.Mirror(p, side);

    /// <summary>Two hooks of light in every lamp, one of them around the corner.</summary>
    static void Lights(MeshBuilder b, Color color)
    {
        Ambience(b);
        foreach (int side in Util.Sides)
        {
            Nose.Seam(b, side, 0.013f, 0.011f, color, P(0.455f, 0.618f), P(0.475f, 0.64f), P(0.575f, 0.654f));
            Nose.Seam(b, side, 0.013f, 0.011f, color, P(0.61f, 0.622f), P(0.63f, 0.658f), P(CornerX - 0.004f, 0.674f));
            Side.Seam(b, side, 0.013f, 0.011f, color, P(FrontCorner + 0.004f, 0.674f), P(-2.0f, 0.713f));
            // The two lenses below them do the work.
            foreach (float x in (float[])[0.53f, 0.7f]) Nose.Patch(b, side, 0.012f, 0f, color, P(x - 0.022f, 0.62f), P(x + 0.022f, 0.622f + 0.004f), P(x + 0.022f, 0.643f), P(x - 0.022f, 0.638f));
        }
    }

    /// <summary>Doors, gills, sills and everything else on the sides.</summary>
    void Flanks(MeshBuilder b)
    {
        foreach (int side in Util.Sides)
        {
            // The gaps around the door, and a handle that is flush with it.
            Side.Seam(b, side, 0.011f, 0.005f, Gap, P(-0.8f, 0.905f), P(-0.8f, 0.42f), P(-0.74f, 0.285f), P(0.44f, 0.285f), P(0.52f, 0.4f), P(0.5f, 0.93f));
            Side.Patch(b, side, 0.003f, 0f, Gap, P(0.2f, 0.775f), P(0.42f, 0.785f), P(0.42f, 0.822f), P(0.2f, 0.812f));
            Side.Patch(b, side, 0.012f, 0.012f, Paint, P(0.21f, 0.782f), P(0.41f, 0.792f), P(0.41f, 0.812f), P(0.21f, 0.803f));
            // Three gills. It has to breathe somehow.
            for (int i = 0; i < 3; i++)
            {
                // They end where the arch begins, and a strip in front of each one makes it look deeper.
                float z = -0.988f + 0.052f * i, low = 0.6f - 0.02f * i, high = 0.79f - 0.02f * i;
                Side.Seam(b, side, 0.026f, 0.005f, Dark, P(z, low), P(z + 0.018f, 0.68f), P(z + 0.036f, high));
                Side.Seam(b, side, 0.01f, 0.011f, Paint, P(z - 0.016f, low), P(z + 0.002f, 0.68f), P(z + 0.02f, high));
            }
            // The sill: a blade that ends in a small wing before the rear wheel.
            float[] way = Steps(FrontAxle + ArchRadius + 0.03f, RearAxle - ArchRadius - 0.03f, 8);
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector3 A(float z, float out_, float y) => Mirrored(V(SideX(z, 0.24f) + out_, y, z), side);
                (float z0, float z1) = (way[i], way[i + 1]);
                b.QuadOut(A(z0, -0.01f, 0.268f), A(z1, -0.01f, 0.268f), A(z1, 0.045f, 0.206f), A(z0, 0.045f, 0.206f), V(0, 0f, z0), Aero);
                b.QuadOut(A(z0, 0.045f, 0.206f), A(z1, 0.045f, 0.206f), A(z1, 0.04f, 0.176f), A(z0, 0.04f, 0.176f), V(0, 0.19f, z0), Aero);
                b.QuadOut(A(z0, 0.04f, 0.176f), A(z1, 0.04f, 0.176f), A(z1, -0.07f, 0.176f), A(z0, -0.07f, 0.176f), V(0, 1f, z0), Aero);
            }
            Vector3 S(float z, float out_, float y) => Mirrored(V(SideX(z, 0.24f) + out_, y, z), side);
            b.Blade(S(0.7f, 0.035f, 0.19f), S(0.94f, 0.045f, 0.19f), S(0.95f, 0.045f, 0.32f), S(0.88f, 0.03f, 0.31f), 0.014f, Aero);
            // A second arm for the mirror, and its indicator. The lamp in it is as good as new.
            b.Cylinder(Mirrored(V(0.835f, 0.905f, -0.9f), side), Mirrored(V(0.94f, 0.94f, -0.87f), side), 0.008f, 0.008f, 6, Trim);
            b.Box(Mirrored(V(1.03f, 0.985f, -0.955f), side), V(0.1f, 0.012f, 0.012f), Palette.Orange);
        }
        // The cap for petrol, on the right behind the window.
        Vector3 cap = Flank.On(1.3f, 0.42f), outwards = Vector3.Normalize(Flank.On(1.3f, 0.42f, 0.1f) - cap);
        b.Cylinder(cap - outwards * 0.01f, cap + outwards * 0.006f, 0.056f, 0.054f, 14, Trim);
        b.Cylinder(cap, cap + outwards * 0.012f, 0.044f, 0.04f, 14, Steel);
        b.Cylinder(cap, cap + outwards * 0.018f, 0.016f, 0.014f, 8, Dark);
    }

    /// <summary>The rear: claws of light, a lip on the boot, a diffuser and four pipes.</summary>
    void Tail(BikeShape shape)
    {
        MeshBuilder b = shape.Body;
        Color red = new(204, 22, 34, 255), bright = new(255, 74, 60, 255);
        foreach (int side in Util.Sides)
        {
            Vector3 M(float x, float y, float z) => V(side * x, y, z);
            // Dark glass from one side to the other, and two claws in it.
            for (int i = 0; i + 1 < BackColumns.Length; i++)
                foreach (var (from, to) in new[] { (0f, 0.5f), (0.5f, 1f) })
                    Back.Patch(b, side, 0.007f, 0.02f, Trim, OnGlass(i, from), OnGlass(i + 1, from), OnGlass(i + 1, to), OnGlass(i, to));
            Side.Patch(b, side, 0.007f, 0.02f, Trim, P(RearCorner, Low(CornerX)), P(RearCorner, 0.83f), P(2.046f, 0.83f));
            Side.Patch(b, side, 0.007f, 0.02f, Trim, P(RearCorner, 0.83f), P(RearCorner, High(CornerX)), P(2.0f, 0.892f), P(1.93f, 0.868f), P(2.046f, 0.83f));
            b.Glow = true;
            Claw(b, 0.013f, 0.009f, red);
            b.Glow = false;
            Claw(shape.BrakeLights, 0.021f, 0.012f, bright);
            foreach (MeshBuilder m in (MeshBuilder[])[b, shape.BrakeLights])
            {
                bool brake = m != b;
                m.Glow = true;
                // The third brake light is below the edge of the roof.
                m.Box(M(0.07f, 1.283f, RoofRear + (brake ? 0.022f : 0.018f)), V(0.14f, 0.016f, 0.012f), brake ? bright : new(96, 16, 24, 255));
                m.Glow = false;
            }

            void Claw(MeshBuilder m, float wide, float lift, Color color)
            {
                m.Glow = true;
                Back.Seam(m, side, wide, lift, color, P(0.34f, 0.797f), P(0.44f, 0.842f), P(0.6f, 0.846f));
                Back.Seam(m, side, wide, lift, color, P(0.56f, 0.797f), P(0.66f, 0.842f), P(CornerX - 0.004f, 0.864f));
                Side.Seam(m, side, wide, lift, color, P(RearCorner - 0.004f, 0.864f), P(2.01f, 0.876f));
                m.Glow = false;
            }

            // The lip on the boot.
            for (int i = 0; i + 1 < BackColumns.Length; i++)
            {
                (float x0, float x1) = (BackColumns[i], BackColumns[i + 1]);
                Vector3 A(float x, float back, float up) => M(x, TailTop(x) + up, RearZ(x, TailTop(x)) + back);
                float Rise(float x) => 0.05f - 0.025f * x * x;
                b.QuadOut(A(x0, -0.13f, 0f), A(x1, -0.13f, 0f), A(x1, 0.035f, Rise(x1)), A(x0, 0.035f, Rise(x0)), V(0, 0f, 2f), Aero);
                b.QuadOut(A(x0, 0.035f, Rise(x0)), A(x1, 0.035f, Rise(x1)), A(x1, 0.028f, Rise(x1) - 0.02f), A(x0, 0.028f, Rise(x0) - 0.02f), V(0, 0.9f, 0f), Aero);
                b.QuadOut(A(x0, 0.028f, Rise(x0) - 0.02f), A(x1, 0.028f, Rise(x1) - 0.02f), A(x1, -0.02f, -0.012f), A(x0, -0.02f, -0.012f), V(0, 1.4f, 2f), Aero);
            }
            b.Polygon([M(CornerX, Belt(RearCorner), RearCorner - 0.13f), M(CornerX, Belt(RearCorner) + 0.034f, RearCorner + 0.035f), M(CornerX, Belt(RearCorner) + 0.014f, RearCorner + 0.028f),
                M(CornerX, Belt(RearCorner) - 0.012f, RearCorner - 0.02f)], V(0, 0.95f, 2f), Aero);
            // The gap around the boot, and slots for the air from the wheels.
            Back.Seam(b, side, 0.011f, 0.002f, Gap, P(0.002f, 0.6f), P(0.5f, 0.6f), P(0.55f, 0.64f), P(0.58f, 0.78f));
            Deck.Seam(b, side, 0.02f, 0.002f, Gap, P(0.9f, 0.02f), P(0.88f, 0.75f));
            for (int i = 0; i < 2; i++)
                Back.Patch(b, side, 0.003f, 0f, Dark, P(0.68f + 0.035f * i, 0.36f), P(0.695f + 0.035f * i, 0.36f), P(0.715f + 0.03f * i, 0.53f), P(0.7f + 0.03f * i, 0.53f));
            Back.Seam(b, side, 0.028f, 0.004f, red, P(0.655f, 0.3f), P(0.735f, 0.303f));

            // The diffuser: a dark hole, fins, and one pair of pipes on each side.
            Back.Recess(b, side, BackColumns, Diffuser, V(0, 0, -0.2f), Aero, Dark);
            Back.Bar(b, side, 0.01f, 0.002f, Aero, [.. Steps(0f, Diffuser.To, 8).Select(x => P(x, Diffuser.High(x))), P(Diffuser.To, Sill)]);
            for (int i = 0; i < 3; i++)
            {
                float x = 0.055f + 0.105f * i;
                b.Plate([P(2.12f, 0.35f), P(2.12f, 0.16f), P(2.37f, 0.165f), P(2.35f, 0.3f)], side * x - 0.007f, side * x + 0.007f, Aero);
            }
            foreach (float x in Pipes)
            {
                float end = PipeEnd(x);
                b.Cylinder(M(x, PipeY, end - 0.2f), M(x, PipeY, end), 0.05f, 0.053f, 16, Steel, caps: false);
                // The pipe is hollow: a ring at its end, and the inside.
                for (int i = 0; i < 16; i++)
                {
                    Vector3 R(int step, float r, float z)
                    {
                        (float sin, float cos) = MathF.SinCos(MathF.Tau * step / 16);
                        return M(x + cos * r, PipeY + sin * r, z);
                    }
                    b.QuadOut(R(i, 0.053f, end), R(i + 1, 0.053f, end), R(i + 1, 0.042f, end + 0.004f), R(i, 0.042f, end + 0.004f), V(0, PipeY, 0), Steel);
                    b.QuadOut(R(i, 0.042f, end + 0.004f), R(i + 1, 0.042f, end + 0.004f), R(i + 1, 0.036f, end - 0.12f), R(i, 0.036f, end - 0.12f), R(i, 0.2f, end - 0.05f), Soot);
                }
                b.Cylinder(M(x, PipeY, end - 0.15f), M(x, PipeY, end - 0.11f), 0.038f, 0.038f, 12, Dark);
            }
            foreach (float x in (float[])[0.3f, 0.6f]) b.Cylinder(Mirrored(Back.On(x, 0.47f, -0.01f), side), Mirrored(Back.On(x, 0.47f, 0.004f), side), 0.012f, 0.012f, 8, Trim);
        }
        float plate = RearZ(0.1f, 0.69f);
        b.Box(V(0, 0.695f, plate + 0.002f), V(0.44f, 0.12f, 0.03f), Trim);
        b.Box(V(0, 0.695f, plate + 0.012f), V(0.4f, 0.084f, 0.02f), Palette.White);
        VehicleModels.PixelText(b, "BYE BYE", V(0, 0.695f, plate + 0.022f), 0.0128f, Dark, 0.006f);
        VehicleModels.PixelText(b, "FOUR", V(0.4f, 0.73f, RearZ(0.4f, 0.73f) + 0.012f), 0.0095f, Steel, 0.012f);
        // The camera, and the fog lamp in the middle of the diffuser.
        b.Ellipsoid(V(0, 0.773f, RearZ(0f, 0.773f) + 0.01f), V(0.016f, 0.012f, 0.012f), 5, 8, Steel);
        b.Box(V(0, 0.27f, 2.33f), V(0.05f, 0.075f, 0.05f), red);

        static Vector2 OnGlass(int column, float t) => P(BackColumns[column], Util.Lerp(Low(BackColumns[column]), High(BackColumns[column]), t));
        static float Low(float x) => 0.778f + 0.01f * x;
        static float High(float x) => 0.858f + 0.04f * x * x;
    }

    /// <summary>The pipes on the right side, and where they end.</summary>
    static readonly float[] Pipes = [0.4f, 0.52f];
    const float PipeY = 0.285f;
    static float PipeEnd(float x) => RearZ(x, 0.29f) + 0.035f;

    static readonly Color Soot = new(58, 56, 64, 255);

    /// <summary>The wide arch above a wheel, and the dark hole behind it.</summary>
    void Fender(MeshBuilder b, int side, float axle)
    {
        const int parts = 18;
        const float outside = 0.958f, from = -0.36f;
        Vector3 hub = V(side * 0.7f, WheelRadius, axle);
        for (int i = 0; i < parts; i++)
        {
            // Four lines around the wheel: inside, the lip, its edge and where the arch ends in the body.
            Vector3[] a = Lines(i), c = Lines(i + 1);
            b.QuadOut(a[0], c[0], c[1], a[1], 2 * (a[1] + c[1]) / 2 - hub with { X = a[0].X }, Trim);
            b.QuadOut(a[1], c[1], c[2], a[2], V(0, WheelRadius, axle), DarkPaint);
            b.QuadOut(a[2], c[2], c[3], a[3], V(0, WheelRadius, axle), Paint);
            // Behind it, a dark half pipe that ends at a wall.
            b.QuadOut(a[0], c[0], c[0] with { X = side * WellX }, a[0] with { X = side * WellX }, 2 * a[0] - hub, Dark);
            b.QuadOut(a[0] with { X = side * WellX }, c[0] with { X = side * WellX }, hub with { X = side * WellX }, hub with { X = side * WellX }, V(0, WheelRadius, axle), Dark);
            if (axle > 0f)
            {
                // The same from inside: behind the doors, the wheels need a bit of the room for the passengers.
                Vector3 In(Vector3 p) => p + Vector3.Normalize(p with { X = 0 } - hub with { X = 0 }) * 0.01f;
                Vector3 p = In(a[0]), q = In(c[0]), near = V(side * (WellX - 0.01f), 0, 0);
                b.QuadOut(p, q, q with { X = near.X }, p with { X = near.X }, hub, DashLow);
                b.QuadOut(p with { X = near.X }, q with { X = near.X }, hub with { X = near.X }, hub with { X = near.X }, V(side * 3f, WheelRadius, axle), DashLow);
            }
            if (i == 0) Close(a, -1);
            if (i == parts - 1) Close(c, 1);
        }
        b.QuadOut(V(side * WellX, Sill, axle - HoleRadius), V(side * WellX, Sill, axle + HoleRadius), V(side * WellX, WheelRadius, axle + HoleRadius), V(side * WellX, WheelRadius, axle - HoleRadius), V(0, 0.3f, axle), Dark);

        // The lower end of the arch, and the rest of the floor next to it.
        void Close(Vector3[] line, int way)
        {
            b.Polygon([line[1], line[2], line[3], line[3] with { X = side * 0.8f }, line[1] with { X = side * 0.8f }], line[2] + V(0, 1f, 0), Aero);
            Vector3 end = V(side * WellX, Sill, axle + way * HoleRadius);
            b.QuadOut(line[0] with { X = side * WellX }, line[1], line[1] with { Y = Sill, Z = end.Z }, end, V(0, 1f, axle), Dark);
        }

        Vector3[] Lines(int i)
        {
            float angle = Util.Lerp(from, MathF.PI - from, (float)i / parts);
            (float sin, float cos) = MathF.SinCos(angle);
            Vector2 At(float r) => P(axle - cos * r, MathF.Max(WheelRadius + sin * r, Sill + 0.004f));
            Vector2 lip = At(ArchRadius), edge = At(ArchRadius + 0.026f), end = At(ArchRadius + 0.13f);
            end.Y = MathF.Min(end.Y, Belt(end.X) - 0.012f);
            return [V(side * 0.8f, lip.Y, lip.X), V(side * (outside - 0.006f), lip.Y, lip.X), V(side * outside, edge.Y, edge.X), V(side * (SideX(end.X, end.Y) - 0.003f), end.Y, end.X)];
        }
    }

    /// <summary>Thin spokes in pairs, a big brake disc behind them, and a caliper that does not turn.</summary>
    void Wheel(BikeShape shape, int side, float z)
    {
        const float width = 0.262f, rim = 0.272f;
        const int pairs = 7, segments = 28;
        Color alloy = paint[PaintPart.Rims], shadow = paint.Shade(PaintPart.Rims, new(74, 56, 42, 255)), tread = new(30, 30, 35, 255);
        Vector3 middle = V(side * WheelX, WheelRadius, z);
        // In front the caliper follows the steering, so it cannot be a part of the body. A wheel without end never rolls.
        // It comes before the real wheel, whose blur would hide it.
        MeshBuilder still = z < 0f ? shape.Roll(middle, float.PositiveInfinity, steers: true) : shape.Body;
        MeshBuilder b = shape.Roll(middle, WheelRadius, steers: z < 0f);
        Roller wheel = shape.Rollers[^1];
        float X(float x) => side * x;
        const float face = width / 2;
        Ring(-face, WheelRadius - 0.02f, -face + 0.03f, WheelRadius, Palette.Tyre);
        Ring(-face + 0.03f, WheelRadius, face - 0.035f, WheelRadius, tread);
        Ring(face - 0.035f, WheelRadius, face - 0.004f, WheelRadius - 0.022f, Palette.Tyre);
        Ring(face - 0.004f, WheelRadius - 0.022f, face, rim + 0.01f, Palette.Tyre);
        Ring(face, rim + 0.01f, face + 0.002f, rim, alloy);
        Ring(face + 0.002f, rim, face - 0.02f, rim - 0.016f, shadow);
        // The barrel of the rim can be seen from outside, between the spokes.
        for (int i = 0; i < segments; i++)
            b.QuadOut(R(i, face - 0.02f, rim - 0.016f), R(i + 1, face - 0.02f, rim - 0.016f), R(i + 1, -0.07f, rim - 0.03f), R(i, -0.07f, rim - 0.03f), 2 * R(i, 0f, rim), VehiclePaint.BehindRim(alloy));
        b.Cylinder(V(X(-face), 0, 0), V(X(-0.07f), 0, 0), rim, rim, segments, VehiclePaint.BehindRim(alloy));
        // The disc, with holes in it and a hub in the colour of the calipers.
        b.Cylinder(V(X(0.012f), 0, 0), V(X(0.034f), 0, 0), 0.212f, 0.212f, segments, Steel);
        b.Cylinder(V(X(0.03f), 0, 0), V(X(0.05f), 0, 0), 0.11f, 0.1f, 16, Palette.DarkMetal);
        for (int i = 0; i < 24; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 24);
            float r = i % 2 == 0 ? 0.185f : 0.145f;
            b.Cylinder(V(X(0.03f), sin * r, cos * r), V(X(0.0355f), sin * r, cos * r), 0.008f, 0.008f, 5, Dark);
        }
        b.Cylinder(V(X(0.04f), 0, 0), V(X(face - 0.016f), 0, 0), 0.06f, 0.05f, 14, shadow);
        b.Cylinder(V(X(face - 0.016f), 0, 0), V(X(face - 0.004f), 0, 0), 0.034f, 0.03f, 12, Thread);
        for (int i = 0; i < pairs; i++)
        {
            float bolt = MathF.Tau * (i + 0.5f) / pairs;
            b.Cylinder(V(X(face - 0.02f), MathF.Sin(bolt) * 0.045f, MathF.Cos(bolt) * 0.045f), V(X(face - 0.012f), MathF.Sin(bolt) * 0.045f, MathF.Cos(bolt) * 0.045f), 0.006f, 0.006f, 6, Steel);
            b.Transform = Matrix4x4.CreateRotationX(MathF.Tau * i / pairs);
            foreach (int half in Util.Sides)
            {
                // Dark at the sides and bright in front, where the machine has cut it.
                Vector3 foot = V(X(face - 0.036f), 0.03f, half * 0.02f), end = V(X(face - 0.02f), rim - 0.008f, half * 0.046f);
                Spoke(foot, end, 0.02f, 0.016f, 0.04f, shadow);
                Spoke(foot + V(X(0.021f), 0, 0), end + V(X(0.021f), 0, 0), 0.013f, 0.0095f, 0.003f, alloy);
            }
        }
        b.Transform = Matrix4x4.Identity;

        wheel.Hot.Glow = true;
        wheel.Hot.Ring(V(X(0.0365f), 0, 0), V(side, 0, 0), 0.118f, 0.21f, segments, new(255, 92, 22, 255));
        BikeParts.Blur(wheel.Blur, V(X(face + 0.004f), 0, 0), V(side, 0, 0), 0.036f, rim, Util.Mix(VehiclePaint.BehindRim(alloy), alloy, 0.5f));

        Vector3 origin = z < 0f ? default : middle;
        float back = z < 0f ? 1f : -1f;
        Color caliper = paint[PaintPart.Calipers];
        for (int i = 0; i < 4; i++)
        {
            float a0 = -0.62f + 0.31f * i, a1 = a0 + 0.31f;
            Vector3 C(float angle, float r, float x) => origin + V(X(x), MathF.Sin(angle) * r, back * MathF.Cos(angle) * r);
            Vector3 centre = C((a0 + a1) / 2, 0.185f, 0.04f);
            Vector3[] near = [C(a0, 0.14f, 0.068f), C(a1, 0.14f, 0.068f), C(a1, 0.232f, 0.068f), C(a0, 0.232f, 0.068f)], far = [C(a0, 0.14f, 0.002f), C(a1, 0.14f, 0.002f), C(a1, 0.232f, 0.002f), C(a0, 0.232f, 0.002f)];
            still.QuadOut(near[0], near[1], near[2], near[3], centre, caliper);
            for (int k = 0; k < 4; k++)
                if (k is 0 or 2 || (k == 1 && i == 3) || (k == 3 && i == 0)) still.QuadOut(near[k], near[(k + 1) % 4], far[(k + 1) % 4], far[k], centre, caliper);
        }

        for (int i = 0; i < 3; i++)
        {
            float angle = -0.4f + 0.4f * i;
            Vector3 piston = origin + V(X(0.06f), MathF.Sin(angle) * 0.186f, back * MathF.Cos(angle) * 0.186f);
            still.Cylinder(piston, piston + V(X(0.013f), 0, 0), 0.024f, 0.021f, 10, paint.Shade(PaintPart.Calipers, new(22, 150, 130, 255)));
        }

        void Spoke(Vector3 foot, Vector3 end, float wideFoot, float wideEnd, float deep, Color color)
        {
            Vector3 w0 = V(0, 0, wideFoot / 2), w1 = V(0, 0, wideEnd / 2), d = V(X(deep) / 2, 0, 0), centre = (foot + end) / 2;
            b.QuadOut(foot - w0 + d, foot + w0 + d, end + w1 + d, end - w1 + d, centre, color);
            b.QuadOut(foot - w0 - d, foot - w0 + d, end - w1 + d, end - w1 - d, centre, color);
            b.QuadOut(foot + w0 - d, foot + w0 + d, end + w1 + d, end + w1 - d, centre, color);
        }

        Vector3 R(int step, float x, float r)
        {
            (float sin, float cos) = MathF.SinCos(MathF.Tau * step / segments);
            return V(X(x), sin * r, cos * r);
        }

        void Ring(float x0, float r0, float x1, float r1, Color color)
        {
            for (int i = 0; i < segments; i++) b.QuadOut(R(i, x0, r0), R(i + 1, x0, r0), R(i + 1, x1, r1), R(i, x1, r1), V(X(MathF.Min(x0, x1) - 0.03f), 0, 0), color);
        }
    }
}
