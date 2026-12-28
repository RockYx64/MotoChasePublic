using Raylib_cs;

namespace MotoChase;

/// <summary>Everything about the next ride on one page: mode, road, time of day, traffic and vehicle.</summary>
sealed partial class Menu
{
    MenuCommand RidePage()
    {
        bool free = settings.FreeRoam, night = settings.Night;
        (bool, bool, TrackKind, TrafficDensity) before = (free, night, settings.Track, settings.Density);
        // What the height has to spare goes between the blocks.
        float spare = MathF.Min(24f, (ButtonY - 796) / 3), half = (PageWidth - 18f) / 2, second = Left + half + 18f;

        float y = Top - 6;
        Heading("MODE", Left, y);
        ModeCard("CLASSIC", "Points for close and fast passes, a high score, "
            + (garage.Bike.Flies ? "and a sky that gets more and more crowded." : "traffic that gets denser, and a furious granny."), isFree: false, Left);
        ModeCard("FREE ROAM", "No points, no granny, nothing to prove. Ride however you like, alone or in traffic.", isFree: true, second);

        y += 190 + spare;
        Track[] roads = Track.All;
        Heading("ROAD", Left, y);
        const float roadHeight = 222f;
        var (x, w) = BeginCards(y + 20, roadHeight, roads.Length, 320f, 620f, (int)settings.Track);
        for (int i = 0; i < roads.Length; i++) RoadCard(roads[i], x + i * (w + CardGap), y + 20, w);
        EndList();
        float line = y + 20 + roadHeight + (scrollRange > 0f ? 40 : 32);
        // Lanes and hairpins do not matter to somebody who flies above them.
        string text = garage.Bike.Flies ? free ? garage.Bike.FreeHint : garage.Bike.PointsHint
            : Track.Of(settings.Track).Describe(points: !free, empty: free && settings.Density == TrafficDensity.None);
        ui.Paragraph(text, Left, line, PageWidth, 20, Ui.Light);

        y += 336 + spare;
        const float optionHeight = 58f;
        Heading("TIME", Left, y);
        TimeCard("DAY", isNight: false, Left);
        TimeCard("NIGHT", isNight: true, Left + (half + 18f) / 2);
        if (free)
        {
            Heading("TRAFFIC", second, y);
            TrafficDensity[] options = Enum.GetValues<TrafficDensity>();
            float each = (half + CardGap) / options.Length - CardGap;
            for (int i = 0; i < options.Length; i++)
                if (Option(options[i].ToString().ToUpperInvariant(), second + i * (each + CardGap), y + 20, each, optionHeight, settings.Density == options[i], Group.Traffic))
                    settings.Density = options[i];
        }
        else
        {
            long best = Best(settings.Track, night);
            Heading(best > 0 ? "HIGH SCORE TO BEAT" : "HIGH SCORE", second, y);
            ui.Fast(best > 0 ? Hud.Number(best) : "NO RIDE YET", second + 4, y + 50, best > 0 ? 56 : 40, Ui.White);
        }
        unsaved |= before != (settings.FreeRoam, settings.Night, settings.Track, settings.Density);

        var command = MenuCommand.None;
        if (Button("START", RideKey, Left, 340, main: true)) command = MenuCommand.Ride;
        if (Button("BACK", "ESC", Left + 356, 158)) Back();
        else VehicleButton();
        return command;

        void ModeCard(string name, string about, bool isFree, float x)
        {
            const float h = 140f, picture = 212f;
            bool chosen = settings.FreeRoam == isFree;
            float top = y + 20;
            if (Choice(x, top, half, h, chosen, Group.Mode)) settings.FreeRoam = isFree;
            Color ink = chosen ? Ui.Black : Ui.Grey, paper = chosen ? Ui.White : Ui.Dark;
            if (isFree) MenuPictures.OpenRoad(ui, x + picture / 2 + 12, top + 14, ink, paper);
            else MenuPictures.Cup(ui, x + picture / 2 + 12, top + 14, ink, paper);
            ui.Fast(name, x + picture + 26, top + 32, 32, chosen ? Ui.Black : Ui.Light);
            ui.Paragraph(about, x + picture + 14, top + 66, half - picture - 40, 18, chosen ? Ui.Dark : Ui.Light);
        }

        void RoadCard(Track road, float x, float top, float w)
        {
            bool chosen = settings.Track == road.Kind;
            if (Choice(x, top, w, roadHeight, chosen, Group.Road)) settings.Track = road.Kind;
            Color ink = chosen ? Ui.Black : Ui.Grey, word = chosen ? Ui.Black : Ui.Light, small = chosen ? Ui.Dark : Ui.Grey;
            MenuPictures.Road(ui, road, x + w / 2 + 11, top + 20, 112, ink, chosen ? Ui.White : Ui.Dark);
            string name = road.Name.ToUpperInvariant();
            ui.Fast(name, x + w / 2 - 10, top + (free ? 177 : 162), ui.Fit(name, 31, w - 60), word, 0.5f);
            if (free) return;
            for (int i = 0; i < 2; i++)
            {
                // Below the name, on both sides of the middle: the word in small letters, then the score.
                string time = i == 1 ? "NIGHT" : "DAY", best = Best(road.Kind, i == 1) is > 0 and long value ? Hud.Number(value) : "-";
                float label = ui.Measure(time, 15, 1f) + 9, middle = x + w / 2 - 15 + (i - 0.5f) * MathF.Min(w * 0.44f, 200f);
                float left = middle - (label + ui.Measure(best, 22)) / 2, at = top + 197;
                ui.Text(time, left, at + 1, 15, small, spacing: 1);
                ui.Fast(best, left + label, at, 22, word);
            }
        }

        void TimeCard(string name, bool isNight, float x)
        {
            float w = (half + 18f) / 2 - 18f;
            bool chosen = night == isNight;
            if (Choice(x, y + 20, w, optionHeight, chosen, Group.Time)) settings.Night = isNight;
            Color ink = chosen ? Ui.Black : Ui.Grey, paper = chosen ? Ui.White : Ui.Dark;
            float icon = x + w / 2 - 58, middle = y + 20 + optionHeight / 2;
            ui.Disc(icon, middle, isNight ? 15 : 9, ink);
            if (isNight) ui.Disc(icon + 7, middle - 5, 13, paper);
            else
                for (int i = 0; i < 8; i++)
                {
                    (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 8);
                    ui.Line(new(icon + cos * 13, middle + sin * 13), new(icon + cos * 18, middle + sin * 18), 3, ink);
                }
            ui.Fast(name, x + w / 2 + 22, middle, 28, chosen ? Ui.Black : Ui.Light, 0.5f);
        }
    }
}
