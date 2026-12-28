using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>Small pictures of the suits and helmets for the shop, in two shades of grey like the rest of the menu.</summary>
static class ClothesPictures
{
    /// <summary>A helmet from the side, looking to the right. x and y are its middle.</summary>
    public static void Helmet(Ui ui, HelmetKind kind, float x, float y, Color ink, Color paper)
    {
        // The wings go behind the shell.
        switch (kind)
        {
            case HelmetKind.Own: Fill(ink, (-24, -10), (2, -31), (6, -30), (4, -18), (-14, -4)); break;
            case HelmetKind.Hatchooey:
                Fill(ink, (-12, -23), (-37, -9), (-36, -5), (-14, -12));
                Fill(ink, (-18, 10), (-34, 13), (-31, 20), (-14, 20));
                break;
            case HelmetKind.Anchovy:
                Fill(ink, (-20, -10), (-46, -24), (-43, -11), (-20, -5));
                Fill(ink, (-20, -8), (-46, 6), (-43, -7), (-20, -13));
                break;
            case HelmetKind.Black: Fill(ink, (-10, -22), (-35, -12), (-33, -7), (-16, -10)); break;
        }

        // Shell with the chin on the right. The more expensive, the more pointed.
        float chin = kind switch { HelmetKind.Anchovy => 35, HelmetKind.Black => 31, _ => 27 };
        ui.Disc(x, y - 2, 25, ink);
        Fill(ink, (-24, 2), (-17, 24), (14, 27), (chin - 5, 24), (chin, 13), (24, 2));
        // Visor.
        if (kind == HelmetKind.Own) Fill(paper, (3, -8), (27, -8), (28, 3), (5, 3));
        else Fill(paper, (1, -5), (6, -13), (22, -12), (27, 4), (24, 7), (4, 3));
        switch (kind)
        {
            case HelmetKind.HugeJuice:
                Fill(paper, (-22, 4), (-6, 14), (-6, 18), (-20, 10));
                Fill(paper, (-6, 14), (20, 14), (22, 17), (-6, 18));
                break;
            case HelmetKind.Hatchooey:
                Fill(paper, (-20, -9), (-9, -16), (-10, -13), (-19, -5));
                Fill(paper, (-24, 6), (2, 13), (24, 21), (18, 24), (-4, 20));
                break;
            case HelmetKind.Anchovy:
                Fill(paper, (-23, 3), (0, 10), (30, 17), (27, 21), (-4, 16));
                for (int i = 0; i < 2; i++) Fill(paper, (-10 + i * 8, -21 + i), (-5 + i * 8, -23 + i * 1.5f), (-4 + i * 8, -20 + i * 1.5f), (-9 + i * 8, -18 + i));
                break;
        }

        void Fill(Color color, params ReadOnlySpan<(float X, float Y)> corners) => Polygon(ui, x, y, 1f, color, corners);
    }

    /// <summary>A suit from the front, from the collar to the boots. y is its top.</summary>
    public static void Suit(Ui ui, SuitKind kind, float x, float y, Color ink, Color paper)
    {
        // The hump looks over the shoulders.
        float hump = kind switch { SuitKind.Own => 0f, SuitKind.Bratwurst => 2.5f, SuitKind.Bolognese => 6f, _ => 4f };
        if (hump > 0f) Fill(ink, (-5, 6), (-4, 6 - hump), (4, 6 - hump), (5, 6));
        Fill(ink, (-5, 4), (5, 4), (15, 9), (11, 31), (-11, 31), (-15, 9));
        foreach (int side in Util.Sides)
        {
            Fill(ink, (side * 12, 8), (side * 17, 11), (side * 26, 33), (side * 21, 35), (side * 11, 17));
            Fill(ink, (0, 30), (side * 11, 30), (side * 12, 46), (side * 10, 61), (side * 3.5f, 61), (side * 2, 38));
            if (kind == SuitKind.Own)
            {
                if (side > 0) Fill(paper, (-13, 17), (13, 17), (12.5f, 21), (-12.5f, 21));
                continue;
            }
            // Shoulder and knee protectors.
            if (kind == SuitKind.Bolognese)
            {
                Plate(side * 15f, 14.5f);
                Plate(side * 7.5f, 46f);
            }
            else
            {
                ui.Disc(x + side * 15.5f, y + 11.5f, kind == SuitKind.Bratwurst ? 4f : 5.5f, ink);
                ui.Disc(x + side * 12f, y + 45.5f, 3.5f, ink);
            }
            switch (kind)
            {
                case SuitKind.Bratwurst:
                    if (side > 0) Fill(paper, (-13, 15), (13, 15), (12.6f, 18.5f), (-12.6f, 18.5f));
                    Fill(paper, (side * 9, 32), (side * 11, 32), (side * 11.5f, 43), (side * 9, 43));
                    break;
                case SuitKind.Alpacastars:
                    Fill(paper, (side * 2, 13), (side * 11, 19), (side * 10, 27), (side * 7, 21));
                    Fill(paper, (side * 4, 34), (side * 10, 40), (side * 9, 43), (side * 4, 38));
                    Fill(paper, (side * 3.5f, 51), (side * 10.6f, 51), (side * 10.4f, 52.6f), (side * 3.5f, 52.6f));
                    break;
                case SuitKind.Bolognese:
                    Fill(paper, (side * 9, 20), (side * 11.4f, 20), (side * 10, 30), (side * 8, 30));
                    Fill(paper, (0, 14), (side * 8, 10), (side * 8, 12.5f), (0, 17));
                    break;
            }
        }

        void Plate(float atX, float atY)
        {
            ui.Disc(x + atX, y + atY, 3.6f, paper);
            ui.Disc(x + atX, y + atY, 1.6f, ink);
        }

        void Fill(Color color, params ReadOnlySpan<(float X, float Y)> corners) => Polygon(ui, x, y, 1f, color, corners);
    }

    static void Polygon(Ui ui, float x, float y, float size, Color color, ReadOnlySpan<(float X, float Y)> corners)
    {
        Span<Vector2> points = stackalloc Vector2[corners.Length];
        for (int i = 0; i < corners.Length; i++) points[i] = new(x + corners[i].X * size, y + corners[i].Y * size);
        ui.Convex(points, color);
    }
}
