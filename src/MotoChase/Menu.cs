using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the player does in a menu this frame. The mouse position is in pixels.</summary>
/// <param name="Wheel">Turns of the mouse wheel, positive away from the player.</param>
readonly record struct MenuInput(
    Vector2 Mouse, bool MouseMoved, bool Clicked, bool Held, int MoveX, int MoveY, bool Confirm, bool Back, KeyboardKey Typed, float Wheel = 0f);

enum MenuCommand { None, Ride, Continue, MainMenu, ChangeRide, Quit }

/// <summary>The pages of the garage.</summary>
enum GarageSection { Vehicles, Suits, Helmets }

/// <summary>
/// Title with garage, rider and settings, the choice of the ride, pause and results in black, white and grey. The title
/// fills the whole window, with the showroom next to it. Drawing and handling happen together: every button is drawn and
/// answers right away whether it was used. Works with the mouse as well as with arrow keys and Enter.
/// </summary>
sealed partial class Menu(Ui ui, Settings settings, Garage garage)
{
    enum Tab { Home, Garage, Rider, Settings }

    /// <summary>How wide the pages get at most, so nobody has to turn their head in front of a very wide screen.</summary>
    const float MaxWidth = 1760f;
    /// <summary>The line below the logo and the tabs, and where the pages begin.</summary>
    const float HeaderLine = 108f, Top = 146f;
    static readonly string Version = typeof(Menu).Assembly.GetName().Version?.ToString(3) ?? "";

    Tab tab;
    /// <summary>The tab the player has just chosen. It opens after everything else has been drawn.</summary>
    Tab? next;
    bool unsaved, volumeChanged;
    /// <summary>The garage was opened from the choice of the ride, so the way back leads there.</summary>
    bool backToRide;
    (GameAction Action, int Slot)? changing;
    string note = "";

    /// <summary>The high score of a road by day or at night, 0 for none.</summary>
    public required Func<TrackKind, bool, long> Best { get; init; }

    /// <summary>Called when a volume slider is let go, to play an example.</summary>
    public Action? VolumeChanged { get; init; }

    /// <summary>Called when something was bought.</summary>
    public Action? Bought { get; init; }

    /// <summary>True while the menu waits for the new key of an action, so that key must not do anything else.</summary>
    public bool WaitingForKey => changing != null;

    public bool ShowsSettings => tab == Tab.Settings;

    /// <summary>True while the player picks mode, road, time of day and traffic, the only step on the way to a ride.</summary>
    public bool ChoosingRide { get; private set; }

    /// <summary>How far the player has just turned the exhibit with the mouse, or null if nobody holds it.</summary>
    public float? Turned { get; private set; }

    /// <summary>What stands in the showroom on this page of the title.</summary>
    public Exhibit Exhibit => ChoosingRide ? Exhibit.None : tab switch
    {
        Tab.Home => Exhibit.Ride,
        Tab.Garage => Section switch { GarageSection.Suits => Exhibit.Rider, GarageSection.Helmets => Exhibit.Helmet, _ => Exhibit.Vehicle },
        Tab.Rider => Exhibit.Rider,
        _ => Exhibit.None,
    };

    /// <summary>Which part of the window is free for it.</summary>
    public Rectangle Room
    {
        get
        {
            float left = Edge + 70f, bottom = tab switch { Tab.Home => HomeKeysY - 40f, Tab.Garage when !painting => CardsY - 30f, _ => ButtonY - 10f };
            return new(left, HeaderLine + 24, Right - left + 20f, bottom - HeaderLine - 24);
        }
    }

    float Left => MathF.Max(72f, (ui.Width - MaxWidth) / 2);
    float Right => ui.Width - Left;
    float PageWidth => Right - Left;
    /// <summary>The part on the left with everything to read and to choose. The rest belongs to the showroom.</summary>
    float Column => painting ? Math.Clamp(PageWidth * 0.42f, 560f, 640f)
        : tab == Tab.Garage ? Math.Clamp(PageWidth * 0.32f, 400f, 500f) : Math.Clamp(PageWidth * 0.4f, 540f, 620f);
    /// <summary>The middle of the white line between the two.</summary>
    float Edge => Left + Column + (tab == Tab.Garage && !painting ? 66f : 74f);
    /// <summary>At the bottom, but never far away from the rest in very tall windows.</summary>
    float ButtonY => MathF.Min(ui.Height - 104, 1000);

    string RideKey => Settings.KeyName(settings.Key(GameAction.Ride, 0) is not KeyboardKey.Null and var key ? key : settings.Key(GameAction.Ride, 1));

    string RoadName => Track.Of(settings.Track).Name.ToUpperInvariant() + (settings.Night ? " AT NIGHT" : " BY DAY");

    /// <summary>Call this whenever a menu appears.</summary>
    public void Open()
    {
        Show(Tab.Home);
        wish = Group.Buttons;
        focus = -1;
        dragged = -1;
        changing = null;
    }

    /// <summary>The last step before a ride.</summary>
    public void ChooseRide()
    {
        Open();
        ChoosingRide = reveal = true;
    }

    /// <summary>One step back. Returns false if there was nothing to go back to.</summary>
    public bool Back()
    {
        if (painting)
        {
            StopPainting();
            return true;
        }
        if (backToRide)
        {
            ChooseRide();
            return true;
        }
        if (!ChoosingRide && tab == Tab.Home) return false;
        Open();
        return true;
    }

    void Show(Tab wanted)
    {
        tab = wanted;
        ChoosingRide = backToRide = false;
        note = "";
        scroll = scrollRange = listStart = listEnd = 0;
        sideways = false;
        TakeOff();
        Show(GarageSection.Vehicles);
    }

    /// <summary>Title and pause menu.</summary>
    /// <param name="ride">The ride that is paused, or null on the title.</param>
    public MenuCommand Draw(Score? ride, in MenuInput frame)
    {
        Begin(frame);
        bool paused = ride != null;
        if (ChoosingRide || tab == Tab.Settings) Backdrop(paused);
        else Panel(Edge, tab == Tab.Garage && !painting ? CardsY - 24f : ui.Height, paused);
        Header(paused);
        var command = ChoosingRide ? RidePage() : tab switch
        {
            Tab.Garage => painting ? PaintPage() : GaragePage(),
            Tab.Rider => RiderPage(),
            Tab.Settings => SettingsPage(paused),
            _ => paused ? PausePage(ride!) : HomePage(),
        };
        ui.Text("v" + Version + (settings.DeveloperMode ? "   DEVELOPER MODE" : ""), Left - 10, ButtonY + 84, 15, Ui.Grey, spacing: 1);
        End();
        if (next == tab) StopPainting();
        else if (next is Tab chosen) Show(chosen);
        next = null;
        return command;
    }

    /// <summary>Pages that need the whole window: black, with big slanted shapes that can hardly be seen and a few white lines.</summary>
    /// <param name="paused">The ride is still there, but nobody can read anything in front of it.</param>
    void Backdrop(bool paused)
    {
        ui.Box(0, 0, ui.Width, ui.Height, Util.Fade(Ui.Black, paused ? 0.94f : 1f));
        float h = ui.Height - HeaderLine, x = ui.Width - 330;
        Color shape = Util.Fade(Ui.Dark, 0.26f);
        ui.Slab(x - 560, HeaderLine, 330, h, shape);
        ui.Slab(x - 190, HeaderLine, 120, h, shape);
        // Only in the margin, where nothing else is.
        float edge = Right + 24 + Ui.Slant * h / 2;
        ui.Slab(edge, HeaderLine, 7, h, Ui.White);
        ui.Slab(edge + 16, HeaderLine, 2.5f, h, Util.Fade(Ui.White, 0.45f));
    }

    /// <summary>The black area on the left with a slanted white edge. On the right it leaves the view open.</summary>
    /// <param name="edge">Where the edge is in the middle of its height.</param>
    /// <param name="bottom">Where the edge ends. Below that everything is black.</param>
    void Panel(float edge, float bottom, bool paused = false)
    {
        Color black = Util.Fade(Ui.Black, paused ? 0.96f : 1f);
        float h = bottom - HeaderLine, lean = Ui.Slant * h / 2;
        ui.Box(0, 0, ui.Width, HeaderLine, black);
        ui.Convex([new(-10, HeaderLine), new(edge + lean, HeaderLine), new(edge - lean, bottom), new(-10, bottom)], black);
        if (bottom < ui.Height) ui.Box(0, bottom, ui.Width, ui.Height - bottom, black);
        ui.Slab(edge + 10, HeaderLine, 7, h, Ui.White);
        ui.Slab(edge + 26, HeaderLine, 2.5f, h, Util.Fade(Ui.White, 0.45f));
    }

    /// <summary>The logo on the left, the tabs on the right.</summary>
    void Header(bool paused)
    {
        const float size = 27f, gap = 34f, middle = 78f;
        Logo.Draw(ui, Left + 8, 34, 44);
        ui.Box(Left, HeaderLine, PageWidth, 1.5f, Ui.Dark);
        if (ChoosingRide)
        {
            ui.Fast("CHOOSE YOUR RIDE", Right - 8, middle, 32, Ui.White, 1f, 1f);
            return;
        }

        // Nobody can change the vehicle in the middle of a ride.
        Tab[] tabs = paused ? [Tab.Home, Tab.Settings] : Enum.GetValues<Tab>();
        float x = Right - 8 - tabs.Sum(t => Width(t) + gap) + gap;
        foreach (Tab t in tabs)
        {
            float w = Width(t);
            Touch touch = Widget(x - gap / 2, middle - 30, w + gap, 60, Group.Tabs, tab == t);
            // The tab of the garage also leads out of the paint shop.
            if (tab == t ? touch.Used && painting : touch.Used || touch.Arrived) next = t;
            ui.Fast(Name(t), x + 4, middle, size, tab == t ? Ui.White : touch.Selected ? Ui.Light : Ui.Grey, spacing: 1f);
            if (tab == t) ui.Slab(x, HeaderLine - 3, w, touch.Selected ? 9 : 5, Ui.White);
            else if (touch.Selected) ui.Slab(x, HeaderLine - 1, w, 2, Ui.Light);
            x += w + gap;
        }

        string Name(Tab t) => paused && t == Tab.Home ? "PAUSE" : t.ToString().ToUpperInvariant();
        float Width(Tab t) => ui.Measure(Name(t), size, 1f) + 10;
    }

    /// <summary>The way to the ride. It is at the same place on every page, so the player can click right through.</summary>
    /// <param name="sale">Another button is more important at the moment.</param>
    MenuCommand MainButtons(bool sale = false)
    {
        if (Button("RIDE", RideKey, Left, 340, main: true, bright: !sale, entry: !sale)) ChooseRide();
        return Button("QUIT", "", Left + 356, 130) ? MenuCommand.Quit : MenuCommand.None;
    }

    /// <summary>On the right end of the buttons: the vehicle for the next ride. Leads to the garage.</summary>
    void VehicleButton()
    {
        const float w = 372f, h = 66f;
        float x = Right - w - 8, y = ButtonY;
        BikeType bike = garage.Bike;
        Touch touch = Widget(x, y, w, h, Group.Buttons);
        ui.Slab(x, y, w, h, Ui.Dark);
        if (touch.Selected) ui.Frame(x, y, w, h, 2.5f, Ui.White);
        MenuPictures.Vehicle(ui, bike.Kind, x + 70, y + (bike.IsBike ? 54 : 50), bike.IsBike ? 74 : 98, Ui.Light, Ui.Dark);
        ui.Fast(bike.Name, x + 136, y + h / 2, ui.Fit(bike.Name, 26, 126), Ui.White);
        ui.Text("CHANGE", x + w - 22, y + h / 2 + 1, 16, touch.Selected ? Ui.White : Ui.Grey, 1f, 1);
        if (!touch.Used) return;
        bool choosing = ChoosingRide;
        Show(Tab.Garage);
        backToRide = choosing;
        // From here the arrow keys go through the vehicles right away.
        wish = Group.Items;
    }

    /// <summary>What the player can spend, in the corner of the showroom.</summary>
    void PointsToSpend()
    {
        Heading("POINTS TO SPEND", Right, Top, 1f);
        ui.Fast(Hud.Number(garage.Points), Right - 4, Top + 36, 44, Ui.White, 1f);
    }

    const float HomeKeysLeft = 6f;
    float HomeKeysWidth => Right - Edge - HomeKeysLeft;
    float HomeKeysY => ButtonY - 6 - KeyHints(Edge + HomeKeysLeft, 0, HomeKeysWidth, visible: false);

    MenuCommand HomePage()
    {
        const float value = 128f, line = 40f, gap = 30f;
        float x = Left, right = Left + Column, y = Top;
        Heading("HIGH SCORES", x, y);
        Heading("DAY", right - value, y, 1f);
        Heading("NIGHT", right, y, 1f);
        // The rules below need their place, the rest is for the roads, however many there are.
        float rules = HowToPlay(0f, visible: false), pitch = Math.Clamp((ButtonY - 30 - Top - line - gap - rules) / Track.All.Length, 27f, 48f);
        float size = MathF.Min(28f, pitch * 0.72f);
        y += line;
        foreach (Track road in Track.All)
        {
            ui.Text(road.Name, x, y, MathF.Min(22f, size), Ui.Light);
            Record(road.Kind, night: false, right - value);
            Record(road.Kind, night: true, right);
            ui.Box(x, y + pitch / 2 - 1, Column, 1.5f, Ui.Dark);
            y += pitch;
        }
        HowToPlay(y + gap, visible: true);

        PointsToSpend();
        KeyHints(Edge + HomeKeysLeft, HomeKeysY, HomeKeysWidth);
        var command = MainButtons();
        VehicleButton();
        return command;

        void Record(TrackKind road, bool night, float at)
        {
            long best = Best(road, night);
            ui.Fast(best > 0 ? Hud.Number(best) : "-", at, y, size, best > 0 ? Ui.White : Ui.Grey, 1f);
        }
    }

    /// <summary>The rules in a few words. Returns where they end.</summary>
    float HowToPlay(float y, bool visible)
    {
        const float indent = 172f;
        Color title = visible ? Ui.White : Util.Fade(Ui.White, 0f), ink = visible ? Ui.Light : title;
        if (visible) Heading("HOW TO PLAY", Left, y);
        y += 38;
        foreach (var (name, text) in garage.Bike.Flies ?
        [
            ("GET CLOSE", "Pass balloons and planes as closely as you can. The road is far below and cannot hurt you."),
            ("AIM AND FIRE", $"Keep somebody in the circle until the frame says LOCKED, then fire. The suitcase finds its way and earns {Score.HitPoints} points."),
            ("DON'T TOUCH", "Every close pass raises your combo, up to x10. A scrape costs the combo, a hard hit ends the run."),
            ("USE THE SKY", "Height is also a way out. At the edges of the sky the air gets rough and slows you down."),
        ] : ((string, string)[])
        [
            ("GET CLOSE", "Pass cars as closely and as fast as you can. Every fast and close pass raises your combo, up to x10."),
            ("STEER", "Steer with every bend. If you let go, you run wide, and tight bends also need the brakes."),
            ("DON'T TOUCH", "A scrape costs the combo, a hard hit ends the run."),
            ("YOUR " + garage.Bike.Noun, garage.Bike.PointsHint),
            ("KEEP MOVING", "Ride too slowly and a furious granny comes after you."),
            ("USE THE LIGHT", "Flash your headlight and the car in front makes room."),
        ])
        {
            // If there are too many roads, they are more important.
            if (visible && y > ButtonY - 50) break;
            ui.Fast(name, Left + 4, y, 21, title);
            y = ui.Paragraph(text, Left + indent, y, Column - indent, 20, ink) + 12;
        }
        return y;
    }

    /// <summary>How the ride is going, and all keys. The paused ride stays visible on the right.</summary>
    MenuCommand PausePage(Score ride)
    {
        float x = Left, y = Top;
        Heading((ride.Counts ? "CLASSIC, " : "FREE ROAM, ") + RoadName, x, y);
        ui.Fast(ride.Counts ? Hud.Number(ride.Points) : Hud.Kilometres(ride.Distance), x + 4, y + 58, 84, Ui.White);
        y = Rows(x, y + 138, Column, 46, 22, 26,
        [
            .. ride.Counts ? (ReadOnlySpan<(string, string)>)[("High score", Best(settings.Track, settings.Night) is > 0 and long best ? Hud.Number(best) : "NONE YET"),
                ("Best combo", "x" + ride.BestMultiplier), ("Distance", Hud.Kilometres(ride.Distance))]
                : [("Time on the road", Hud.Clock(ride.Time)), ("Traffic", settings.Density.ToString().ToUpperInvariant())],
            ("Top speed", Hud.Kmh(ride.TopSpeed) + " KM/H"),
        ]);
        y = ui.Paragraph(ride.Counts ? garage.Bike.PointsHint : garage.Bike.FreeHint, x, y + 14, Column, 20, Ui.Light);
        KeyHints(x + 4, y + 34, Column);

        var command = MenuCommand.None;
        if (Button("CONTINUE", "ESC", x, 256, main: true)) command = MenuCommand.Continue;
        if (Button("MENU", "", x + 272, 122)) command = MenuCommand.MainMenu;
        if (Button("QUIT", "", x + 410, 112)) command = MenuCommand.Quit;
        ui.Fast("PAUSED", ui.Width - 56, ui.Height - 76, 84, Ui.White, 1f);
        return command;
    }

    /// <summary>
    /// After a crash. The panel only covers the left, so everybody can watch what is left of the ride.
    /// </summary>
    /// <param name="appear">0 to 1 while the panel slides in.</param>
    public MenuCommand Results(Score score, bool record, string quip, float appear, in MenuInput frame)
    {
        const float width = 540f, margin = 72f;
        Begin(appear >= 1f ? frame : default);
        float shift = -(1f - Util.SmoothStep(appear)) * 860f, x = margin + shift, edge = 712f + shift, lean = Ui.Slant * ui.Height / 2;
        ui.Convex([new(-10, 0), new(edge + lean, 0), new(edge - lean, ui.Height), new(-10, ui.Height)], Util.Fade(Ui.Black, 0.96f));
        ui.Slab(edge + 10, 0, 7, ui.Height, Ui.White);
        ui.Slab(edge + 26, 0, 2.5f, ui.Height, Util.Fade(Ui.White, 0.45f));

        Heading((score.Counts ? "RUN OVER, " : "FREE ROAM, ") + RoadName, x, 92);
        ui.Paragraph(quip, x, 128, 640, 28, Ui.Light);
        Heading(score.Counts ? "SCORE" : "DISTANCE", x, 216);
        ui.Fast(score.Counts ? Hud.Number(score.Points) : Hud.Kilometres(score.Distance), x + 6, 288, score.Counts ? 128 : 112, Ui.White);
        if (!score.Counts) ui.Text("No points here, just for fun.", x, 380, 26, Ui.Light);
        else if (!record) ui.Text("High score " + Hud.Number(Best(settings.Track, settings.Night)), x, 380, 26, Ui.Light);
        else
        {
            ui.Slab(x + 6, 358, 270, 44, Ui.White);
            ui.Fast("NEW HIGH SCORE", x + 141, 380, 27, Ui.Black, 0.5f);
        }

        Rows(x, 462, width, 56, 24, 30, score.Counts ?
        [
            ("Distance", Hud.Kilometres(score.Distance)), ("Top speed", Hud.Kmh(score.TopSpeed) + " KM/H"),
            score.Hits > 0 ? ("Near misses / blown up", $"{Hud.Number(score.NearMisses)} / {Hud.Number(score.Hits)}") : ("Near misses", Hud.Number(score.NearMisses)),
            ("Best combo", "x" + score.BestMultiplier),
            ("Points to spend in the garage", Hud.Number(garage.Points)),
        ]
        : [
            ("Top speed", Hud.Kmh(score.TopSpeed) + " KM/H"), ("Time on the road", Hud.Clock(score.Time)),
            ("Traffic", settings.Density.ToString().ToUpperInvariant()),
            .. score.Hits > 0 ? (ReadOnlySpan<(string, string)>)[("Blown up", Hud.Number(score.Hits))] : [],
        ]);

        var command = MenuCommand.None;
        if (Button("RIDE AGAIN", RideKey, x, 262, main: true)) command = MenuCommand.Ride;
        if (Button("CHANGE RIDE", "", x + 276, 148)) command = MenuCommand.ChangeRide;
        if (Button("MENU", "", x + 438, 98)) command = MenuCommand.MainMenu;
        End();
        return command;
    }
}
