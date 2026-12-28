using System.Globalization;
using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the player does in a menu this frame. The mouse position is in pixels.</summary>
/// <param name="Wheel">Turns of the mouse wheel, positive away from the player.</param>
readonly record struct MenuInput(
    Vector2 Mouse, bool MouseMoved, bool Clicked, bool Held, int MoveX, int MoveY, bool Confirm, bool Back, KeyboardKey Typed, float Wheel = 0f);

enum MenuCommand { None, Ride, Continue, MainMenu, ChangeRoad, Quit }

/// <summary>The pages of the shop.</summary>
enum ShopSection { Vehicles, Suits, Helmets }

/// <summary>
/// Title with shop and rider, choice of mode and road, pause and results screen in black, white and grey. Drawing and
/// handling happen together: every button is drawn and answers right away whether it was used. Works with the mouse as
/// well as with arrow keys and Enter.
/// </summary>
sealed class Menu(Ui ui, Settings settings, Garage garage)
{
    enum Tab { Overview, Shop, Rider, Settings }

    const float Left = 72f, ContentWidth = 540f;
    static readonly string Version = typeof(Menu).Assembly.GetName().Version?.ToString(3) ?? "";

    readonly List<Rectangle> widgets = [];
    readonly Random rng = new();
    MenuInput input;
    Vector2 mouse;
    Tab tab;
    int focus, mainButton;
    bool focusMainButton, unsaved, volumeChanged;
    /// <summary>The slider that is held with the mouse, or -1.</summary>
    int dragged = -1;
    const int DraggedScrollBar = -2;
    /// <summary>The settings are longer than the screen: how far they are scrolled down and how far they can be.</summary>
    float scroll, scrollRange;
    /// <summary>Where the scrolled list is visible, and which widgets belong to it.</summary>
    (float Top, float Bottom) view;
    int listStart, listEnd;
    /// <summary>A key was pressed for something that is scrolled out of sight.</summary>
    bool showFocus;
    bool inList;
    (GameAction Action, int Slot)? changing;
    string note = "";
    /// <summary>What the shop describes at the moment.</summary>
    ShopItem picked = BikeType.All[0];
    /// <summary>Things from the shop the player only tries on.</summary>
    BikeType? triedBike;
    SuitType? triedSuit;
    HelmetType? triedHelmet;

    /// <summary>True while the menu waits for the new key of an action, so that key must not do anything else.</summary>
    public bool WaitingForKey => changing != null;

    public bool ShowsSettings => tab == Tab.Settings;
    public bool ShowsShop => tab == Tab.Shop;
    public bool ShowsRider => tab == Tab.Rider;

    /// <summary>What the bike and the rider behind the menu look like. Leaving the shop puts back what is not paid for.</summary>
    public BikeType ShownBike => triedBike ?? garage.Bike;
    public SuitType ShownSuit => triedSuit ?? garage.Suit;
    public HelmetType ShownHelmet => triedHelmet ?? garage.Helmet;

    /// <summary>What the shop shows at the moment.</summary>
    public ShopSection Section { get; private set; }

    /// <summary>True while the player picks classic or free roam, the first step on the way to a ride.</summary>
    public bool ChoosingMode { get; private set; }

    /// <summary>True while the player picks the road, the time of day and, in free roam, the traffic.</summary>
    public bool ChoosingRoad { get; private set; }

    /// <summary>Called when a volume slider is let go, to play an example.</summary>
    public Action? VolumeChanged { get; init; }

    /// <summary>Called when something was bought.</summary>
    public Action? Bought { get; init; }

    /// <summary>Call this whenever a menu appears.</summary>
    public void Open()
    {
        Show(Tab.Overview);
        ChoosingMode = ChoosingRoad = false;
        focusMainButton = true;
        focus = -1;
        dragged = -1;
        changing = null;
    }

    public void ChooseMode()
    {
        Open();
        ChoosingMode = true;
    }

    /// <summary>The last step before a ride.</summary>
    public void ChooseRoad()
    {
        Open();
        ChoosingRoad = true;
    }

    /// <summary>One step back. Returns false if there was nothing to go back to.</summary>
    public bool Back()
    {
        if (ChoosingRoad)
        {
            ChooseMode();
            return true;
        }
        if (ChoosingMode)
        {
            Open();
            return true;
        }
        if (tab == Tab.Overview) return false;
        Show(Tab.Overview);
        return true;
    }

    void Show(Tab next)
    {
        tab = next;
        note = "";
        triedBike = null;
        triedSuit = null;
        triedHelmet = null;
        scroll = scrollRange = listStart = listEnd = 0;
        Show(ShopSection.Vehicles);
    }

    void Show(ShopSection section)
    {
        Section = section;
        picked = section switch { ShopSection.Suits => ShownSuit, ShopSection.Helmets => ShownHelmet, _ => ShownBike };
    }

    void Begin(in MenuInput frame)
    {
        input = frame;
        mouse = ui.FromPixels(frame.Mouse);
        widgets.Clear();
        if (changing is not var (action, slot)) return;

        // Everything else has to wait until the key is chosen.
        if (input.Back || input.Clicked) changing = null;
        else if (input.Typed != KeyboardKey.Null)
        {
            changing = null;
            unsaved = true;
            note = settings.Assign(action, slot, input.Typed) is GameAction other
                ? $"{Settings.KeyName(input.Typed)} is the only key for \"{Settings.Label(other)}\"." : "";
        }
        input = default;
    }

    void End()
    {
        if (showFocus) ScrollToFocus();
        showFocus = false;
        if (input.MoveX != 0 || input.MoveY != 0) MoveFocus(new Vector2(input.MoveX, input.MoveY));
        if (!unsaved || input.Held) return;
        settings.Save();
        unsaved = false;
        if (volumeChanged) VolumeChanged?.Invoke();
        volumeChanged = false;
    }

    /// <summary>Goes to the closest button in the direction of the arrow key.</summary>
    void MoveFocus(Vector2 direction)
    {
        if (focus < 0 || focus >= widgets.Count) return;
        Rectangle from = widgets[focus];
        int next = focus;
        float best = float.MaxValue;
        for (int i = 0; i < widgets.Count; i++)
        {
            Rectangle to = widgets[i];
            Vector2 way = Center(to) - Center(from);
            float ahead = Vector2.Dot(way, direction);
            float aside = direction.X != 0f
                ? MathF.Max(0f, MathF.Abs(way.Y) - (from.Height + to.Height) / 2) : MathF.Max(0f, MathF.Abs(way.X) - (from.Width + to.Width) / 2);
            if (ahead < 1f || aside > ahead) continue;
            // Left and right rather stay in the same line.
            float cost = ahead + aside * (direction.X != 0f ? 30f : 3f) + way.Length() * 0.01f;
            if (cost < best) (best, next) = (cost, i);
        }
        // The way down always leads to the main button first, so Enter goes on and not back.
        if (next != focus && direction.Y > 0f && widgets[next].Y == widgets[mainButton].Y) next = mainButton;
        focus = next;
        ScrollToFocus();

        static Vector2 Center(Rectangle r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    }

    /// <summary>Scrolls as far as necessary to show the choice with a bit of space around it.</summary>
    void ScrollToFocus()
    {
        if (focus < listStart || focus >= listEnd) return;
        const float space = 40f;
        Rectangle chosen = widgets[focus];
        scroll = Math.Clamp(scroll, chosen.Y + chosen.Height + space - view.Bottom, chosen.Y - space - view.Top);
    }

    /// <summary>Registers something that can be used. Returns whether it is selected and whether it was used just now.</summary>
    (bool Selected, bool Used) Widget(float x, float y, float w, float h, bool isMain = false)
    {
        int id = widgets.Count;
        // The arrow keys need to know where things are when nothing is scrolled.
        widgets.Add(new Rectangle(x, inList ? y + scroll : id >= listEnd ? y + scrollRange : y, w, h));
        bool inside = mouse.X >= x && mouse.X < x + w && mouse.Y >= y && mouse.Y < y + h && (!inList || (mouse.Y >= view.Top && mouse.Y < view.Bottom));
        if (isMain) mainButton = id;
        if (isMain && focusMainButton) (focus, focusMainButton) = (id, false);
        if (inside && (input.MouseMoved || input.Clicked || input.Wheel != 0f)) focus = id;
        // Nobody should change something they can't see: the first key only brings it back into view.
        if (inList && focus == id && !inside && (y < view.Top || y + h > view.Bottom) && (input.Confirm || input.MoveX != 0))
        {
            input = input with { Confirm = false, MoveX = 0 };
            showFocus = true;
        }
        return (focus == id, (focus == id && input.Confirm) || (inside && input.Clicked));
    }

    /// <param name="main">The button that is selected when the menu opens. It is bigger.</param>
    /// <param name="bright">White instead of dark; by default that is the main button.</param>
    bool Button(string text, string key, float x, float y, float w, bool main, bool? bright = null, float h = 66f)
    {
        var (selected, used) = Widget(x, y, w, h, main);
        bool white = bright ?? main;
        Color word = white ? Ui.Black : selected ? Ui.White : Ui.Light;
        if (white) ui.Slab(x, y, selected ? w + 8 : w, h, selected ? Ui.White : Ui.Light);
        else
        {
            ui.Slab(x, y, w, h, Ui.Dark);
            if (selected) ui.Frame(x, y, w, h, 2.5f, Ui.White);
        }
        float size = main ? MathF.Min(34f, w * 0.1f) : 24f;
        if (key == "") ui.Fast(text, x + w / 2, y + h / 2, size, word, 0.5f);
        else
        {
            ui.Fast(text, x + 26, y + h / 2, size, word);
            ui.Text(key, x + w - 22, y + h / 2 + 1, 16, white ? Ui.Dark : Ui.Grey, 1f, 1);
        }
        return used;
    }

    /// <summary>The black area on the left that carries every menu.</summary>
    void Panel(float shift = 0f)
    {
        float lean = Ui.Slant * ui.Height / 2, edge = 712f + shift;
        ui.Convex([new(-10, 0), new(edge + lean, 0), new(edge - lean, ui.Height), new(-10, ui.Height)], Util.Fade(Ui.Black, 0.96f));
        ui.Slab(edge + 10, 0, 7, ui.Height, Ui.White);
        ui.Slab(edge + 26, 0, 2.5f, ui.Height, Util.Fade(Ui.White, 0.45f));
    }

    void Heading(string text, float y) => ui.Text(text, Left, y, 17, Ui.Grey, spacing: 3);

    /// <summary>At the bottom, but never far away from the rest in very tall windows.</summary>
    float ButtonY => MathF.Min(ui.Height - 104, 930);

    string RideKey => Settings.KeyName(settings.Key(GameAction.Ride, 0) is not KeyboardKey.Null and var key ? key : settings.Key(GameAction.Ride, 1));

    /// <summary>Title and pause menu.</summary>
    /// <param name="ride">The ride that is paused, or null on the title.</param>
    public MenuCommand Draw(Score? ride, long best, in MenuInput frame)
    {
        bool paused = ride != null;
        Begin(frame);
        Panel();
        Logo.Draw(ui, Left + 8, 74, 60);
        if (ChoosingMode) return ModePage();
        if (ChoosingRoad) return RoadPage(best);

        const float tabY = 206f, tabGap = 26f;
        ui.Box(Left, tabY + 24, ContentWidth, 1.5f, Ui.Dark);
        float x = Left;
        // Nobody can change the bike in the middle of a ride.
        foreach (Tab t in paused ? (Tab[])[Tab.Overview, Tab.Settings] : Enum.GetValues<Tab>())
        {
            string name = t.ToString().ToUpperInvariant();
            float w = ui.Measure(name, 28, 1f) + 10;
            var (selected, used) = Widget(x - tabGap / 2, tabY - 26, w + tabGap, 52);
            if (used && tab != t) Show(t);
            ui.Fast(name, x + 4, tabY, 28, tab == t ? Ui.White : selected ? Ui.Light : Ui.Grey, spacing: 1f);
            if (tab == t) ui.Slab(x, tabY + 22, w, 5, Ui.White);
            else if (selected) ui.Slab(x, tabY + 24, w, 2, Ui.Light);
            x += w + tabGap;
        }

        bool sale = false;
        switch (tab)
        {
            case Tab.Shop: sale = ShopTab(); break;
            case Tab.Rider: RiderTab(); break;
            case Tab.Settings: SettingsTab(); break;
            default:
                if (ride is { Counts: false }) FreeRoamOverview(ride);
                else Overview(best);
                break;
        }

        var command = MenuCommand.None;
        float y = ButtonY;
        ui.Text("v" + Version + (settings.DeveloperMode ? "   DEVELOPER MODE" : ""), Left - 10, y + 84, 15, Ui.Grey, spacing: 1);
        if (paused)
        {
            if (Button("CONTINUE", "ESC", Left, y, 256, true)) command = MenuCommand.Continue;
            if (Button("MENU", "", Left + 272, y, 122, false)) command = MenuCommand.MainMenu;
            if (Button("QUIT", "", Left + 410, y, 112, false)) command = MenuCommand.Quit;
            ui.Fast("PAUSED", ui.Width - 56, ui.Height - 76, 84, Ui.White, 1f);
        }
        else
        {
            if (Button("RIDE", RideKey, Left, y, 340, true, bright: !sale)) ChooseMode();
            if (Button("QUIT", "", Left + 356, y, 130, false)) command = MenuCommand.Quit;
        }
        End();
        return command;
    }

    string RoadName => Track.Of(settings.Track).Name.ToUpperInvariant() + (settings.Night ? " AT NIGHT" : " BY DAY");

    /// <summary>Two cards next to each other share the width of the page.</summary>
    const float Half = (ContentWidth - 18f) / 2, Right = Left + Half + 18f, CardY = 250f, CardHeight = 196f;

    /// <summary>With points or just for fun. The last choice is the one the main button goes on with.</summary>
    MenuCommand ModePage()
    {
        ui.Fast("CHOOSE YOUR MODE", Left + 4, 206, 34, Ui.White, spacing: 1f);
        bool free = settings.FreeRoam;
        if (ModeCard("CLASSIC", free: false, Left)) settings.FreeRoam = false;
        if (ModeCard("FREE ROAM", free: true, Right)) settings.FreeRoam = true;
        unsaved |= settings.FreeRoam != free;
        ui.Paragraph(free
            ? "Just you and the road. Ride wherever and however you like, alone or with as much traffic as you want."
            : "Weave through the traffic for points. The closer and faster you pass the others, the more you get.",
            Left, 480, ContentWidth, 20, Ui.Light);
        Rows(Left, 572, 50, 22, 26, free
            ? [("Points and high scores", "NONE"), ("Traffic", "YOUR CHOICE"), ("Furious granny", "STAYS AT HOME"), ("Your goal", "ENJOY THE RIDE")]
            : [("Points and high scores", "YES"), ("Traffic", "GETS DENSER"), ("Furious granny", "BELOW 80 KM/H"), ("Your goal", "A NEW HIGH SCORE")]);

        if (Button("NEXT", RideKey, Left, ButtonY, 340, true)) ChooseRoad();
        if (Button("BACK", "ESC", Left + 356, ButtonY, 158, false)) Back();
        End();
        return MenuCommand.None;

        bool ModeCard(string name, bool free, float x)
        {
            bool chosen = settings.FreeRoam == free, used = Choice(x, CardY, Half, CardHeight, chosen);
            Color ink = chosen ? Ui.Black : Ui.Grey, paper = chosen ? Ui.White : Ui.Dark;
            if (free) OpenRoadPicture(x + Half / 2 + 14, CardY + 18, ink, paper);
            else CupPicture(x + Half / 2 + 14, CardY + 18, ink, paper);
            ui.Fast(name, x + Half / 2 - 14, CardY + CardHeight - 32, 29, chosen ? Ui.Black : Ui.Light, 0.5f);
            return used;
        }
    }

    /// <summary>A cup for the winner, 112 high.</summary>
    void CupPicture(float x, float y, Color ink, Color paper)
    {
        foreach (int side in Util.Sides)
        {
            ui.Disc(x + side * 33, y + 25, 21, ink);
            ui.Disc(x + side * 33, y + 25, 13, paper);
        }
        ui.Convex([new(x - 37, y), new(x + 37, y), new(x + 31, y + 36), new(x + 11, y + 64), new(x - 11, y + 64), new(x - 31, y + 36)], ink);
        ui.Box(x - 7, y + 60, 14, 24, ink);
        ui.Convex([new(x - 22, y + 82), new(x + 22, y + 82), new(x + 28, y + 94), new(x - 28, y + 94)], ink);
        ui.Box(x - 38, y + 98, 76, 14, ink);
        ui.Fast("1", x + 1, y + 29, 44, paper, 0.5f);
    }

    /// <summary>An empty road towards the evening sun, 112 high.</summary>
    void OpenRoadPicture(float x, float y, Color ink, Color paper)
    {
        const float horizon = 56f;
        for (int i = 1; i < 8; i++)
        {
            (float sin, float cos) = MathF.SinCos(MathF.PI * i / 8);
            ui.Line(new(x + cos * 37, y + horizon - sin * 37), new(x + cos * 53, y + horizon - sin * 53), 4, ink);
        }
        ui.Disc(x, y + horizon, 29, ink);
        // Whatever is below the horizon belongs to the ground.
        ui.Box(x - 60, y + horizon, 120, 30, paper);
        ui.Box(x - 100, y + horizon, 200, 3.5f, ink);
        ui.Convex([new(x - 5, y + horizon), new(x + 5, y + horizon), new(x + 62, y + 112), new(x - 62, y + 112)], ink);
        foreach (var (from, to) in new[] { (0.16f, 0.3f), (0.42f, 0.62f), (0.78f, 1f) })
        {
            float top = y + horizon + from * 56, bottom = y + horizon + to * 56, thin = Util.Lerp(0.6f, 4f, from), wide = Util.Lerp(0.6f, 4f, to);
            ui.Convex([new(x - thin, top), new(x + thin, top), new(x + wide, bottom), new(x - wide, bottom)], paper);
        }
    }

    /// <summary>Lines with a name on the left and a value on the right.</summary>
    void Rows(float x, float y, float pitch, float labelSize, float valueSize, ReadOnlySpan<(string Label, string Value)> rows)
    {
        foreach (var (label, value) in rows)
        {
            ui.Text(label, x, y, labelSize, Ui.Light);
            ui.Fast(value, x + ContentWidth, y, valueSize, Ui.White, 1f);
            ui.Box(x, y + pitch / 2 - 1, ContentWidth, 1.5f, Ui.Dark);
            y += pitch;
        }
    }

    /// <summary>
    /// Highway or country road, day or night, and in free roam how much traffic. The world behind the menu shows the choice
    /// right away.
    /// </summary>
    MenuCommand RoadPage(long best)
    {
        ui.Fast("CHOOSE YOUR ROAD", Left + 4, 206, 34, Ui.White, spacing: 1f);

        TrackKind track = settings.Track;
        bool night = settings.Night;
        TrafficDensity density = settings.Density;
        bool free = settings.FreeRoam, alone = free && density == TrafficDensity.None;
        if (RoadCard(Track.Highway, Left)) settings.Track = TrackKind.Highway;
        if (RoadCard(Track.CountryRoad, Right)) settings.Track = TrackKind.CountryRoad;
        ui.Paragraph(track == TrackKind.Highway
            ? "Four wide lanes. " + (alone ? "All of them are yours." : "Everybody drives your way.")
            : "Two narrow lanes through the forest, and " + (alone ? "both of them are yours."
                : "one of them belongs to the oncoming traffic." + (free ? "" : " Passing that closely counts double.")),
            Left, 480, ContentWidth, 20, Ui.Light);

        const float timeY = 572f, timeHeight = 58f;
        if (TimeButton("DAY", false, Left)) settings.Night = false;
        if (TimeButton("NIGHT", true, Right)) settings.Night = true;
        if (free) TrafficButtons();
        else
        {
            Heading("HIGH SCORE ON THIS ROAD", 676);
            ui.Fast(best > 0 ? Hud.Number(best) : "NO RIDE YET", Left + 4, 720, best > 0 ? 54 : 38, Ui.White);
        }
        unsaved |= settings.Track != track || settings.Night != night || settings.Density != density;

        var command = MenuCommand.None;
        if (Button("START", RideKey, Left, ButtonY, 340, true)) command = MenuCommand.Ride;
        if (Button("BACK", "ESC", Left + 356, ButtonY, 158, false)) Back();
        End();
        return command;

        bool RoadCard(Track road, float x)
        {
            bool chosen = track == road.Kind, used = Choice(x, CardY, Half, CardHeight, chosen);
            Color ink = chosen ? Ui.Black : Ui.Grey;
            RoadPicture(road, x + Half / 2 + 14, CardY + 18, 112, ink, chosen ? Ui.White : Ui.Dark);
            ui.Fast(road.Name.ToUpperInvariant(), x + Half / 2 - 14, CardY + CardHeight - 32, 29, chosen ? Ui.Black : Ui.Light, 0.5f);
            return used;
        }

        void TrafficButtons()
        {
            Heading("TRAFFIC", 666);
            TrafficDensity[] options = Enum.GetValues<TrafficDensity>();
            const float gap = 14f, y = 688f, h = 58f;
            float w = (ContentWidth - gap * (options.Length - 1)) / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                float x = Left + i * (w + gap);
                bool chosen = density == options[i];
                if (Choice(x, y, w, h, chosen)) settings.Density = options[i];
                ui.Fast(options[i].ToString().ToUpperInvariant(), x + w / 2, y + h / 2, 25, chosen ? Ui.Black : Ui.Light, 0.5f);
            }
        }

        bool TimeButton(string name, bool isNight, float x)
        {
            bool chosen = night == isNight, used = Choice(x, timeY, Half, timeHeight, chosen);
            Color ink = chosen ? Ui.Black : Ui.Grey, paper = chosen ? Ui.White : Ui.Dark;
            float iconX = x + 62, middle = timeY + timeHeight / 2;
            ui.Disc(iconX, middle, isNight ? 15 : 9, ink);
            if (isNight) ui.Disc(iconX + 7, middle - 5, 13, paper);
            else
                for (int i = 0; i < 8; i++)
                {
                    (float sin, float cos) = MathF.SinCos(MathF.Tau * i / 8);
                    ui.Line(new(iconX + cos * 13, middle + sin * 13), new(iconX + cos * 18, middle + sin * 18), 3, ink);
                }
            ui.Fast(name, x + Half / 2 + 20, middle, 28, chosen ? Ui.Black : Ui.Light, 0.5f);
            return used;
        }
    }

    /// <summary>One of several options: white if it is the chosen one, with a frame around it if it is selected.</summary>
    bool Choice(float x, float y, float w, float h, bool chosen)
    {
        var (selected, used) = Widget(x, y, w, h);
        ui.Slab(x, y, w, h, chosen ? Ui.White : Ui.Dark);
        if (!selected) return used;
        if (chosen) ui.Frame(x - 7, y - 7, w + 14, h + 14, 2.5f, Ui.White);
        else ui.Frame(x, y, w, h, 2.5f, Ui.White);
        return used;
    }

    /// <summary>
    /// Points, vehicles, suits and helmets. Whatever the player picks shows up on the road behind the menu: things they own
    /// are put to use at once, everything else is only tried on.
    /// </summary>
    /// <returns>True while something can be bought.</returns>
    bool ShopTab()
    {
        Heading("POINTS TO SPEND", 256);
        ui.Fast(Hud.Number(garage.Points), Left + 4, 292, 48, Ui.White);

        const float gap = 14f, cardWidth = (ContentWidth - 2 * gap) / 3, cardsY = 390f;
        float x = Left;
        foreach (ShopSection section in Enum.GetValues<ShopSection>())
        {
            bool chosen = Section == section;
            if (Choice(x, 332, cardWidth, 40, chosen) && !chosen) Show(section);
            ui.Fast(section.ToString().ToUpperInvariant(), x + cardWidth / 2, 352, 24, chosen ? Ui.Black : Ui.Light, 0.5f);
            x += cardWidth + gap;
        }

        ShopItem[] items = Section switch { ShopSection.Suits => SuitType.All, ShopSection.Helmets => HelmetType.All, _ => BikeType.All };
        for (int i = 0; i < items.Length; i++)
        {
            const float h = 116f;
            ShopItem item = items[i];
            bool shown = item == ShownBike || item == ShownSuit || item == ShownHelmet;
            float cardX = Left + (cardWidth + gap) * (i % 3), y = cardsY + (h + gap) * (i / 3), middle = cardX + cardWidth / 2;
            Color ink = shown ? Ui.Black : Ui.Grey, paper = shown ? Ui.White : Ui.Dark;
            if (Choice(cardX, y, cardWidth, h, shown)) Pick(item);
            if (item is SuitType suit) ClothesPictures.Suit(ui, suit.Kind, middle + 8, y + 7, ink, paper);
            else if (item is HelmetType helmet) ClothesPictures.Helmet(ui, helmet.Kind, middle + 6, y + 40, ink, paper);
            else if (item is BikeType bike) BikePicture(bike.Kind, middle + 8, y + 62, bike.IsBike ? 86 : 112, ink, paper);
            ui.Fast(item.Name, middle - 5, y + 79, item.Name.Length > 9 ? 21 : 24, shown ? Ui.Black : Ui.Light, 0.5f);
            State(item, middle - 10, y + 101, shown);
        }

        ui.Fast(picked.Title, Left + 4, 664, 28, Ui.White);
        if (picked is BikeType fast) ui.Fast(Hud.Kmh(fast.TopSpeed) + " KM/H", Left + ContentWidth - 8, 664, 28, Ui.Light, 1f);
        ui.Paragraph(picked.Text, Left, 692, ContentWidth, 18, Ui.Light);

        const float buyY = 736f, buyHeight = 48f;
        long price = garage.PriceOf(picked);
        if (garage.CanBuy(picked))
        {
            if (Button($"BUY FOR {Hud.Number(price)} POINTS", "", Left, buyY, ContentWidth - 12, false, true, buyHeight) && garage.Buy(picked))
            {
                if (picked is BikeType) triedBike = null;
                else if (picked is SuitType) triedSuit = null;
                else triedHelmet = null;
                Bought?.Invoke();
            }
            return true;
        }

        // Nothing to press here: the bar shows how much is still missing.
        bool owned = garage.Owns(picked);
        float share = owned ? 0f : (float)Math.Clamp((double)garage.Points / price, 0, 1);
        ui.Frame(Left, buyY, ContentWidth - 12, buyHeight, 2f, Ui.Dark);
        ui.Slab(Left, buyY, (ContentWidth - 12) * share, buyHeight, Ui.Dark);
        ui.Fast(owned ? picked is BikeType mine ? "THIS IS YOUR " + mine.Noun : "YOU'RE WEARING THIS" : $"{Hud.Number(price - garage.Points)} POINTS TO GO",
            Left + ContentWidth / 2 - 6, buyY + buyHeight / 2, 24, owned ? Ui.Grey : Ui.Light, 0.5f);
        return false;

        void State(ShopItem item, float middle, float sy, bool shown)
        {
            bool uses = garage.Uses(item);
            ui.Text(uses ? "IN USE" : garage.Owns(item) ? "OWNED" : Hud.Number(garage.PriceOf(item)), middle, sy, 17, shown ? Ui.Dark : uses ? Ui.White : Ui.Grey, 0.5f, 1);
        }
    }

    void Pick(ShopItem item)
    {
        picked = item;
        bool owned = garage.Owns(item);
        switch (item)
        {
            case BikeType bike: triedBike = owned ? null : bike; break;
            case SuitType suit: triedSuit = owned ? null : suit; break;
            case HelmetType helmet: triedHelmet = owned ? null : helmet; break;
        }
        if (owned && !garage.Uses(item)) garage.Use(item);
    }

    /// <param name="x">Middle of the picture.</param>
    /// <param name="ground">Where the wheels stand.</param>
    void BikePicture(BikeKind kind, float x, float ground, float w, Color ink, Color paper)
    {
        if (kind == BikeKind.Nussat)
        {
            Fill(ink, (-0.49f, 0.08f), (0.47f, 0.08f), (0.49f, 0.16f), (0.44f, 0.19f), (0.2f, 0.235f), (-0.48f, 0.235f));
            Fill(ink, (-0.47f, 0.23f), (0.23f, 0.23f), (0.08f, 0.345f), (-0.37f, 0.345f));
            Fill(paper, (-0.41f, 0.235f), (-0.23f, 0.235f), (-0.23f, 0.325f), (-0.36f, 0.325f));
            Fill(paper, (-0.21f, 0.235f), (-0.05f, 0.235f), (-0.05f, 0.325f), (-0.21f, 0.325f));
            Fill(paper, (-0.03f, 0.235f), (0.17f, 0.235f), (0.07f, 0.325f), (-0.03f, 0.325f));
            Fill(ink, (-0.34f, 0.36f), (0.02f, 0.36f), (0.02f, 0.372f), (-0.34f, 0.372f));
            foreach (float wheel in (float[])[-0.31f, 0.3f])
            {
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.105f * w, paper);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.082f * w, ink);
                ui.Disc(x + wheel * w, ground - 0.078f * w, 0.04f * w, paper);
            }
            return;
        }
        if (kind == BikeKind.Tank)
        {
            Fill(ink, (-0.42f, 0f), (0.32f, 0f), (0.42f, 0.09f), (0.36f, 0.17f), (-0.44f, 0.17f), (-0.49f, 0.09f));
            Fill(ink, (-0.46f, 0.185f), (0.36f, 0.185f), (0.24f, 0.25f), (-0.44f, 0.25f));
            Fill(ink, (-0.3f, 0.26f), (0.14f, 0.26f), (0.15f, 0.33f), (0.08f, 0.4f), (-0.24f, 0.4f), (-0.31f, 0.33f));
            Fill(ink, (0.12f, 0.29f), (0.49f, 0.335f), (0.485f, 0.375f), (0.1f, 0.34f));
            Fill(ink, (-0.27f, 0.41f), (-0.09f, 0.41f), (-0.09f, 0.43f), (-0.27f, 0.43f));
            for (int i = 0; i < 5; i++) ui.Disc(x + (-0.35f + i * 0.155f) * w, ground - 0.075f * w, 0.05f * w, paper);
            ui.Disc(x + 0.07f * w, ground - 0.345f * w, 0.034f * w, paper);
            return;
        }

        // Drawn from the side with the front to the right, in shares of the width.
        foreach (float wheel in (float[])[-0.335f, 0.335f])
        {
            ui.Disc(x + wheel * w, ground - 0.15f * w, 0.15f * w, ink);
            ui.Disc(x + wheel * w, ground - 0.15f * w, 0.085f * w, paper);
        }
        Fill(ink, (0.335f, 0.13f), (0.365f, 0.15f), (0.25f, 0.5f), (0.2f, 0.5f));
        Fill(ink, (-0.35f, 0.13f), (-0.33f, 0.17f), (0f, 0.26f), (0f, 0.17f));
        if (kind == BikeKind.Cc200)
        {
            Fill(ink, (-0.1f, 0.13f), (0.12f, 0.13f), (0.14f, 0.33f), (-0.1f, 0.33f));
            Fill(ink, (-0.08f, 0.31f), (0.2f, 0.33f), (0.17f, 0.46f), (-0.02f, 0.45f));
            Fill(ink, (-0.4f, 0.37f), (-0.05f, 0.32f), (-0.05f, 0.4f), (-0.38f, 0.42f));
            Fill(ink, (0.15f, 0.51f), (0.25f, 0.49f), (0.25f, 0.53f), (0.15f, 0.55f));
            ui.Disc(x + 0.29f * w, ground - 0.42f * w, 0.05f * w, ink);
            return;
        }
        Fill(ink, (-0.1f, 0.33f), (0.2f, 0.33f), (0.14f, 0.5f), (0.02f, 0.49f));
        Fill(ink, (-0.47f, 0.48f), (-0.45f, 0.43f), (-0.08f, 0.33f), (-0.06f, 0.42f), (-0.2f, 0.42f));
        Fill(ink, (0.12f, 0.36f), (0.36f, 0.36f), (0.43f, 0.43f), (0.3f, 0.5f), (0.14f, 0.51f));
        Fill(ink, (0.17f, 0.5f), (0.33f, 0.48f), (0.2f, 0.585f));
        if (kind == BikeKind.Cc600)
        {
            Fill(ink, (-0.08f, 0.12f), (0.12f, 0.12f), (0.17f, 0.35f), (-0.08f, 0.35f));
            Fill(ink, (-0.4f, 0.34f), (-0.38f, 0.29f), (-0.06f, 0.16f), (-0.05f, 0.21f));
            Fill(paper, (0.28f, 0.42f), (0.38f, 0.41f), (0.31f, 0.46f));
            return;
        }
        Fill(ink, (-0.13f, 0.09f), (0.12f, 0.1f), (0.22f, 0.22f), (0.24f, 0.38f), (-0.02f, 0.38f), (-0.12f, 0.2f));
        Fill(paper, (-0.055f, 0.17f), (0.01f, 0.17f), (0.08f, 0.32f), (0.015f, 0.32f));
        Fill(paper, (0.27f, 0.425f), (0.39f, 0.415f), (0.29f, 0.45f));

        void Fill(Color color, params ReadOnlySpan<(float X, float Y)> corners)
        {
            Span<Vector2> points = stackalloc Vector2[corners.Length];
            for (int i = 0; i < corners.Length; i++) points[i] = new(x + corners[i].X * w, ground - corners[i].Y * w);
            ui.Convex(points, color);
        }
    }

    /// <summary>The look of the rider, free of charge. The rider behind the menu changes right away.</summary>
    void RiderTab()
    {
        const float rowHeight = 45f, optionsX = Left + 150f, optionsWidth = ContentWidth - 150f;
        Heading("CHANGE YOUR RIDER FOR FREE", 262);
        float y = 300f;

        ui.Text("Build", Left, y, 21, Ui.Light);
        RiderBuild[] builds = Enum.GetValues<RiderBuild>();
        const float buildGap = 10f;
        float buildWidth = (optionsWidth - buildGap * (builds.Length - 1)) / builds.Length;
        for (int i = 0; i < builds.Length; i++)
        {
            float x = optionsX + i * (buildWidth + buildGap);
            bool chosen = garage.Look.Build == builds[i];
            var (selected, used) = Widget(x, y - 16, buildWidth, 32);
            ui.Slab(x, y - 16, buildWidth, 32, chosen ? Ui.White : Ui.Dark);
            if (selected && !chosen) ui.Frame(x, y - 16, buildWidth, 32, 2f, Ui.White);
            else if (selected) ui.Frame(x - 5, y - 21, buildWidth + 10, 42, 2f, Ui.White);
            ui.Fast(builds[i].ToString().ToUpperInvariant(), x + buildWidth / 2, y, 20, chosen ? Ui.Black : Ui.Light, 0.5f);
            if (used) garage.ChangeBuild(builds[i]);
        }

        bool ownSuit = garage.Suit.Kind == SuitKind.Own, ownHelmet = garage.Helmet.Kind == HelmetKind.Own;
        float pitch = (optionsWidth + 6f) / RiderLook.ShadeCount;
        foreach (RiderPart part in Enum.GetValues<RiderPart>())
        {
            y += rowHeight;
            bool own = RiderLook.OnHelmet(part) ? ownHelmet : ownSuit;
            ui.Text(PartName(part), Left, y, 21, Ui.Light);
            for (int shade = 0; shade < RiderLook.ShadeCount; shade++)
            {
                float x = optionsX + shade * pitch, w = pitch - 8f;
                var (selected, used) = Widget(x - 4, y - 20, pitch, 40);
                bool chosen = own && garage.Look[part] == shade;
                Color color = RiderLook.ColorOf(part, shade);
                ui.Slab(x, y - 13, w, 26, own ? color : Util.Fade(color, 0.45f));
                if (chosen) ui.Frame(x - 5, y - 18, w + 10, 36, 2.5f, Ui.White);
                else if (selected) ui.Frame(x - 4, y - 17, w + 8, 34, 1.5f, Ui.Light);
                if (used) garage.ChangeColor(part, shade);
            }
        }

        y += 52f;
        if (Link("RANDOM", Left, 96f)) garage.ChangeLook(look => look.Shuffle(rng));
        if (Link("RESET", Left + 116f, 78f)) garage.ChangeLook(look => look.Reset());
        string bought = (ownHelmet, ownSuit) switch
        {
            (true, true) => "",
            (false, true) => "The helmet is from the shop. Pick a colour for helmet, crest or visor to put your own one back on.",
            (true, false) => "The suit is from the shop. Pick a colour from the jacket down to put your own one back on.",
            _ => "Suit and helmet are from the shop. Pick a colour to put your own suit or your own helmet back on.",
        };
        ui.Paragraph(bought, Left + 218, y - 4, ContentWidth - 218, 17, Ui.White);

        bool Link(string text, float x, float w)
        {
            var (selected, used) = Widget(x - 8, y - 18, w, 36);
            ui.Text(text, x, y, 18, selected ? Ui.White : Ui.Grey, spacing: 1);
            if (selected) ui.Box(x, y + 13, w - 16, 1.5f, Ui.White);
            return used;
        }

        static string PartName(RiderPart part) => part switch
        {
            RiderPart.Crest => "Helmet crest",
            RiderPart.Stripes => "Jacket stripes",
            _ => part.ToString(),
        };
    }

    /// <summary>A small drawing of the road: arrows show who drives where.</summary>
    void RoadPicture(Track track, float x, float y, float h, Color ink, Color paper)
    {
        float far = track.LaneCount * 3f, near = track.LaneCount == 2 ? 62f : 96f;
        if (track.Kind == TrackKind.CountryRoad)
            foreach (int side in Util.Sides)
                foreach (float t in (float[])[0.12f, 0.42f, 0.82f])
                {
                    float bottom = y + h * (0.12f + 0.86f * t), size = Util.Lerp(20f, 66f, t), tree = x + side * (Util.Lerp(far, near, t) + size * 0.42f + 5f);
                    ui.Box(tree - size * 0.05f, bottom - size * 0.2f, size * 0.1f, size * 0.2f, ink);
                    for (int i = 0; i < 2; i++)
                    {
                        float foot = bottom - size * (0.16f + i * 0.34f), wide = size * (0.34f - i * 0.08f);
                        ui.Convex([new(tree - wide, foot), new(tree + wide, foot), new(tree, foot - size * 0.56f)], ink);
                    }
                }
        ui.Convex([new(x - far, y), new(x + far, y), new(x + near, y + h), new(x - near, y + h)], ink);

        for (int lane = 1; lane < track.LaneCount; lane++)
            foreach (var (from, to) in new[] { (0.04f, 0.13f), (0.24f, 0.4f), (0.58f, 0.86f) })
            {
                float side = lane * 2f / track.LaneCount - 1f;
                Vector2 a = At(side, from), b = At(side, to);
                float wa = Util.Lerp(0.5f, 3f, from), wb = Util.Lerp(0.5f, 3f, to);
                ui.Convex([a - new Vector2(wa, 0), a + new Vector2(wa, 0), b + new Vector2(wb, 0), b - new Vector2(wb, 0)], paper);
            }
        for (int lane = 0; lane < track.LaneCount; lane++)
        {
            float side = (lane + 0.5f) * 2f / track.LaneCount - 1f;
            bool away = track.Direction(lane) > 0;
            Vector2 tip = At(side, away ? 0.54f : 0.92f), neck = At(side, away ? 0.71f : 0.75f), tail = At(side, away ? 0.92f : 0.54f);
            float wide = track.LaneCount == 2 ? 13f : 10f;
            ui.Convex([neck - new Vector2(wide, 0), neck + new Vector2(wide, 0), tip], paper);
            ui.Convex([neck - new Vector2(wide * 0.36f, 0), neck + new Vector2(wide * 0.36f, 0), tail + new Vector2(wide * 0.36f, 0), tail - new Vector2(wide * 0.36f, 0)], paper);
        }

        Vector2 At(float side, float t) => new(x + side * Util.Lerp(far, near, t), y + h * t);
    }

    void Overview(long best)
    {
        Heading("HIGH SCORE, " + RoadName, 262);
        ui.Fast(best > 0 ? Hud.Number(best) : "NO RIDE YET", Left + 4, 314, best > 0 ? 80 : 56, Ui.White);

        Heading("HOW TO PLAY", 382);
        float y = 414;
        foreach (string text in (string[])
        [
            "Weave through the traffic and pass cars as closely and as fast as you can. Every close pass above 90 km/h raises your combo, up to x10.",
            "Touching a car costs the combo, a hard hit ends the run.",
            garage.Bike.Class switch
            {
                BikeClass.Car => "A car needs a whole lane, and patience for the top speed.",
                BikeClass.Tank => $"Shoot whoever is in the way. Every hit is worth {Score.HitPoints} points.",
                _ => "Points count double as long as you hold a wheelie.",
            },
            "Below 80 km/h a furious granny comes after you.",
            "Flash your headlight and the car in front makes room.",
        ])
            y = ui.Paragraph(text, Left, y, ContentWidth, 21, Ui.Light) + 8;

        KeyHints(y + 10);
    }

    /// <summary>What the pause menu shows in free roam instead of the high score.</summary>
    void FreeRoamOverview(Score ride)
    {
        Heading("FREE ROAM, " + RoadName, 262);
        ui.Fast(Hud.Kilometres(ride.Distance), Left + 4, 314, 80, Ui.White);
        Heading("HOW TO PLAY", 382);
        float y = 414;
        foreach (string text in (string[])
        [
            "Ride wherever and however you like. Nobody counts points here, and the granny stays at home.",
            .. settings.Density == TrafficDensity.None ? (string[])["There is nobody else on this road. Go back to the menu and choose some traffic if you miss it."]
                : ["Touching a car shakes you up, a hard hit ends the ride.", "Flash your headlight and the car in front makes room."],
            garage.Bike.Class switch
            {
                BikeClass.Car => "A car needs a whole lane, and patience for the top speed.",
                BikeClass.Tank => "The cannon works here, too. Just for fun.",
                _ => "Hold a wheelie for as long as you like. Nobody will stop you.",
            },
        ])
            y = ui.Paragraph(text, Left, y, ContentWidth, 21, Ui.Light) + 8;
        KeyHints(y + 10);
    }

    void KeyHints(float y)
    {
        float x = Left + 4;
        Hint("Gas", Keys(GameAction.Gas));
        Hint("Brake", Keys(GameAction.Brake));
        Hint(garage.Bike.IsBike ? "Lean" : "Steer", First(GameAction.LeanLeft), First(GameAction.LeanRight));
        Hint("Look around", "MOUSE");
        if (settings.ManualGears) Hint("Shift", First(GameAction.GearDown), First(GameAction.GearUp));
        Hint("Headlight", Keys(GameAction.Light));
        Hint("View", Keys(GameAction.View));
        if (garage.Bike.IsBike) Hint("Wheelie", Keys(GameAction.Wheelie));
        if (garage.Bike.HasCannon) Hint("Fire", First(GameAction.Wheelie), "CLICK");

        // Fills the line and goes on in the next one, as long as there is room above the buttons.
        void Hint(string text, params string[] keys)
        {
            float width = ui.KeyHint(text, keys, 0f, y, 0f) - 30f;
            if (x + width > Left + ContentWidth) (x, y) = (Left + 4, y + 42);
            if (y < ButtonY - 24) x = ui.KeyHint(text, keys, x, y);
        }

        string[] Keys(GameAction action) =>
            [.. Enumerable.Range(0, Settings.Slots).Select(s => Settings.KeyName(settings.Key(action, s))).Where(k => k != "")];
        string First(GameAction action) => Keys(action)[0];
    }

    /// <summary>A list that is longer than the screen. Only the line below it stays where it is.</summary>
    void SettingsTab()
    {
        GameAction[] actions = Enum.GetValues<GameAction>();
        const float rowHeight = 29f, keysHeight = 249f, developerHeight = 44f, endHeight = 80f;
        BeginList(242, ButtonY - 44, 262 + keysHeight + rowHeight * actions.Length + developerHeight + endHeight);
        float y = 262 - scroll;

        Heading(settings.Muted ? "SOUND (MUTED)" : "SOUND", y);
        float master = settings.MasterVolume, engine = settings.EngineVolume, effects = settings.EffectsVolume;
        settings.MasterVolume = Slider("Master volume", y + 32, master, 0f, 1f, 0.05f, Percent(master));
        settings.EngineVolume = Slider("Engine and wind", y + 65, engine, 0f, 1f, 0.05f, Percent(engine));
        settings.EffectsVolume = Slider("Horns and effects", y + 98, effects, 0f, 1f, 0.05f, Percent(effects));
        if (settings.MasterVolume != master || settings.EngineVolume != engine || settings.EffectsVolume != effects)
        {
            settings.Muted = false;
            unsaved = volumeChanged = true;
        }

        Heading("CONTROLS", y + 146);
        settings.ManualGears = Switch("Gearbox", y + 178, settings.ManualGears, "AUTOMATIC", "MANUAL");
        float sensitivity = settings.MouseSensitivity;
        settings.MouseSensitivity = Slider("Mouse sensitivity", y + 212, sensitivity, Settings.MinSensitivity, Settings.MaxSensitivity, 0.1f,
            sensitivity.ToString("0.0", CultureInfo.InvariantCulture));
        unsaved |= settings.MouseSensitivity != sensitivity;

        y += keysHeight;
        foreach (GameAction action in actions)
        {
            bool unused = action is GameAction.GearUp or GameAction.GearDown && !settings.ManualGears;
            ui.Text(Settings.Label(action), Left, y, 21, unused ? Ui.Grey : Ui.Light);
            for (int slot = 0; slot < Settings.Slots; slot++) KeySlot(action, slot, SlotX(slot), y - 12.5f, SlotWidth);
            y += rowHeight;
        }

        const float resetWidth = 180f;
        var (selected, used) = Widget(Left + ContentWidth - resetWidth, y - 8, resetWidth, 32);
        ui.Text("RESET TO DEFAULTS", Left + ContentWidth, y + 8, 17, selected ? Ui.White : Ui.Grey, 1f, 1);
        if (selected) ui.Box(Left + ContentWidth - resetWidth, y + 22, resetWidth, 1.5f, Ui.White);
        if (used)
        {
            settings.Reset();
            unsaved = true;
            note = "";
        }

        y += developerHeight;
        Heading("FOR DEVELOPERS", y);
        settings.DeveloperMode = garage.DeveloperMode = Switch("Developer mode", y + 32, settings.DeveloperMode, "OFF", "ON");
        ui.Text("While this is on, everything in the shop is free to use.", Left, y + 64, 18, Ui.Grey);
        EndList();

        ui.Text(WaitingForKey ? "Press the new key. Esc cancels." : note != "" ? note : "Select a key to change it.",
            Left, ButtonY - 24, 18, WaitingForKey || note != "" ? Ui.White : Ui.Grey);

        static string Percent(float volume) => MathF.Round(volume * 100f).ToString(CultureInfo.InvariantCulture) + "%";
    }

    const float SlotWidth = 152f;

    /// <summary>Settings with two boxes next to each other have them all in the same place.</summary>
    static float SlotX(int slot) => Left + ContentWidth - (Settings.Slots - slot) * (SlotWidth + 10) + 10;

    /// <summary>Everything until <see cref="EndList"/> is part of a list that can be scrolled with the mouse wheel and the bar on the right.</summary>
    /// <param name="end">Where the list would end if nothing was scrolled.</param>
    void BeginList(float top, float bottom, float end)
    {
        const float x = Left + ContentWidth + 14, width = 5f;
        view = (top, bottom);
        scrollRange = MathF.Max(0f, end - bottom);
        scroll = Math.Clamp(scroll - input.Wheel * 60f, 0f, scrollRange);
        if (scrollRange > 0f)
        {
            float height = bottom - top, thumb = height * height / (height + scrollRange);
            bool over = mouse.X >= x - 8 && mouse.X < x + width + 8 && mouse.Y >= top && mouse.Y < bottom;
            if (over && input.Clicked) dragged = DraggedScrollBar;
            if (!input.Held && dragged == DraggedScrollBar) dragged = -1;
            if (dragged == DraggedScrollBar) scroll = scrollRange * Math.Clamp((mouse.Y - top - thumb / 2) / (height - thumb), 0f, 1f);
            ui.Box(x, top, width, height, Ui.Dark);
            ui.Box(x, top + (height - thumb) * scroll / scrollRange, width, thumb, over || dragged == DraggedScrollBar ? Ui.White : Ui.Light);
        }
        inList = true;
        listStart = widgets.Count;
        ui.BeginClip(0, top, x - 2, bottom - top);
    }

    void EndList()
    {
        ui.EndClip();
        inList = false;
        listEnd = widgets.Count;
    }

    /// <summary>One line with two options. Returns the one the player wants.</summary>
    bool Switch(string label, float y, bool value, string off, string on)
    {
        ui.Text(label, Left, y, 21, Ui.Light);
        bool wanted = value;
        for (int slot = 0; slot < 2; slot++)
        {
            const float h = 26f;
            float x = SlotX(slot);
            bool option = slot == 1, chosen = value == option;
            var (selected, used) = Widget(x, y - h / 2, SlotWidth, h);
            ui.Slab(x, y - h / 2, SlotWidth, h, chosen ? Ui.White : Ui.Dark);
            if (selected) ui.Frame(chosen ? x - 5 : x, y - h / 2 - (chosen ? 4 : 0), SlotWidth + (chosen ? 10 : 0), h + (chosen ? 8 : 0), 2f, Ui.White);
            ui.Fast(option ? on : off, x + SlotWidth / 2, y, 18, chosen ? Ui.Black : Ui.Light, 0.5f);
            if (used) wanted = option;
        }
        unsaved |= wanted != value;
        return wanted;
    }

    /// <summary>One line with a slider for the mouse and the arrow keys. Returns the value the player wants.</summary>
    float Slider(string label, float y, float value, float min, float max, float step, string shown)
    {
        const float x = Left + 226, width = 244;
        int id = widgets.Count;
        var (selected, used) = Widget(x - 12, y - 16, width + 24, 32);
        if (used && input.Clicked) dragged = id;
        if (!input.Held && dragged == id) dragged = -1;
        float wanted = value;
        if (dragged == id) wanted = min + (max - min) * Math.Clamp((mouse.X - x) / width, 0f, 1f);
        else if (selected && input.MoveX != 0)
        {
            wanted = value + step * input.MoveX;
            input = input with { MoveX = 0 };
        }

        Color color = selected ? Ui.White : Ui.Light;
        float at = width * (value - min) / (max - min);
        ui.Text(label, Left, y, 21, color);
        ui.Slab(x, y - 3.5f, width, 7, Ui.Dark);
        ui.Slab(x, y - 3.5f, at, 7, color);
        ui.Slab(x + at - 5, y - 11, 10, 22, color);
        ui.Fast(shown, Left + ContentWidth, y, 24, Ui.White, 1f);
        return wanted;
    }

    void KeySlot(GameAction action, int slot, float x, float y, float w)
    {
        const float h = 25f;
        var (selected, used) = Widget(x, y, w, h);
        bool waiting = changing == (action, slot);
        if (used)
        {
            changing = (action, slot);
            note = "";
        }
        ui.Slab(x, y, w, h, waiting ? Ui.White : Ui.Dark);
        if (selected && !waiting) ui.Frame(x, y, w, h, 2f, Ui.White);
        string name = waiting ? "PRESS A KEY" : Settings.KeyName(settings.Key(action, slot));
        ui.Text(name == "" ? "-" : name, x + w / 2, y + h / 2, 18, waiting ? Ui.Black : name == "" ? Ui.Grey : Ui.White, 0.5f);
    }

    /// <param name="appear">0 to 1 while the panel slides in.</param>
    public MenuCommand Results(Score score, long best, bool record, string quip, float appear, in MenuInput frame)
    {
        Begin(appear >= 1f ? frame : default);
        float hidden = 1f - Util.SmoothStep(appear), shift = -hidden * 860f, x = Left + shift;
        Panel(shift);

        ui.Text((score.Counts ? "RUN OVER, " : "FREE ROAM, ") + RoadName, x, 92, 17, Ui.Grey, spacing: 3);
        ui.Paragraph(quip, x, 128, 640, 28, Ui.Light);
        if (!score.Counts) return FreeRoamResults(score, x);
        ui.Text("SCORE", x, 216, 17, Ui.Grey, spacing: 3);
        ui.Fast(Hud.Number(score.Points), x + 6, 288, 128, Ui.White);
        if (record)
        {
            ui.Slab(x + 6, 358, 270, 44, Ui.White);
            ui.Fast("NEW HIGH SCORE", x + 141, 380, 27, Ui.Black, 0.5f);
        }
        else ui.Text("High score " + Hud.Number(best), x, 380, 26, Ui.Light);

        (string Label, string Value)[] rows =
        [
            ("Distance", Hud.Kilometres(score.Distance)), ("Top speed", Hud.Kmh(score.TopSpeed) + " KM/H"),
            score.Hits > 0 ? ("Near misses / blown up", $"{Hud.Number(score.NearMisses)} / {Hud.Number(score.Hits)}") : ("Near misses", Hud.Number(score.NearMisses)),
            ("Best combo", "x" + score.BestMultiplier),
            ("Points to spend in the shop", Hud.Number(garage.Points)),
        ];
        Rows(x, 462, 56, 24, 30, rows);

        var command = MenuCommand.None;
        if (Button("RIDE AGAIN", RideKey, x, ButtonY, 284, true)) command = MenuCommand.Ride;
        if (Button("ROAD", "", x + 298, ButtonY, 112, false)) command = MenuCommand.ChangeRoad;
        if (Button("MENU", "", x + 424, ButtonY, 112, false)) command = MenuCommand.MainMenu;
        End();
        return command;
    }

    /// <summary>The rest of the results in free roam, where nobody mentions points.</summary>
    MenuCommand FreeRoamResults(Score ride, float x)
    {
        ui.Text("DISTANCE", x, 216, 17, Ui.Grey, spacing: 3);
        ui.Fast(Hud.Kilometres(ride.Distance), x + 6, 288, 112, Ui.White);
        ui.Text("No points here, just for fun.", x, 380, 26, Ui.Light);
        Rows(x, 462, 56, 24, 30,
        [
            ("Top speed", Hud.Kmh(ride.TopSpeed) + " KM/H"), ("Time on the road", Hud.Clock(ride.Time)),
            ("Traffic", settings.Density.ToString().ToUpperInvariant()),
            .. ride.Hits > 0 ? (ReadOnlySpan<(string, string)>)[("Blown up", Hud.Number(ride.Hits))] : [],
        ]);

        var command = MenuCommand.None;
        if (Button("RIDE AGAIN", RideKey, x, ButtonY, 262, true)) command = MenuCommand.Ride;
        if (Button("CHANGE RIDE", "", x + 276, ButtonY, 148, false)) command = MenuCommand.ChangeRoad;
        if (Button("MENU", "", x + 438, ButtonY, 98, false)) command = MenuCommand.MainMenu;
        End();
        return command;
    }
}
