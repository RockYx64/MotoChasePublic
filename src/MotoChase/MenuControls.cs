using System.Globalization;
using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the pages of the menu are made of, and how mouse and arrow keys find their way through it.</summary>
sealed partial class Menu
{
    /// <summary>
    /// Things that belong together. The arrow keys enter a group at the option that is chosen at the moment, or at the most
    /// important button. Within a group they choose right away, except where that would cost something.
    /// </summary>
    enum Group { None, Tabs, Buttons, Section, Items, Mode, Road, Time, Traffic, Build, Paint, Gearbox, Developer }

    /// <summary>Something that can be selected.</summary>
    readonly record struct Spot(Rectangle Area, Group Group, bool Entry);

    /// <summary>What the player does with a widget in this frame.</summary>
    /// <param name="Arrived">The arrow keys have just moved here from another widget of the same group.</param>
    readonly record struct Touch(bool Selected, bool Used, bool Arrived);

    readonly List<Spot> spots = [];
    MenuInput input;
    Vector2 mouse;
    int focus, arrived = -1;
    /// <summary>The next frame selects the entry of this group.</summary>
    Group wish;

    /// <summary>The slider that is held with the mouse, or -1.</summary>
    int dragged = -1;
    const int DraggedScrollBar = -2, DraggedExhibit = -3;
    float dragX;

    /// <summary>Not every list fits onto its page: where it is, how far it is scrolled and how far it can be. A page has only one.</summary>
    Rectangle list;
    bool sideways, inList;
    float scroll, scrollRange;
    /// <summary>Which widgets belong to it.</summary>
    int listStart, listEnd;
    /// <summary>A key was pressed for something that is scrolled out of sight.</summary>
    bool showFocus;
    /// <summary>The page is new, so its list has to show what is chosen.</summary>
    bool reveal;

    void Begin(in MenuInput frame)
    {
        input = frame;
        mouse = ui.FromPixels(frame.Mouse);
        spots.Clear();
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
        arrived = -1;
        if (showFocus) ScrollToFocus();
        showFocus = false;
        if (input.MoveY != 0) MoveFocus(0, input.MoveY);
        else if (input.MoveX != 0) MoveFocus(input.MoveX, 0);
        TurnExhibit();
        if (!unsaved || input.Held) return;
        settings.Save();
        unsaved = false;
        if (volumeChanged) VolumeChanged?.Invoke();
        volumeChanged = false;
    }

    /// <summary>The mouse can take hold of whatever stands in the showroom and turn it.</summary>
    void TurnExhibit()
    {
        if (input.Clicked && Exhibit != Exhibit.None && !spots.Exists(s => Over(s.Area)) && Over(Room)) (dragged, dragX) = (DraggedExhibit, mouse.X);
        if (!input.Held && dragged == DraggedExhibit) dragged = -1;
        Turned = dragged == DraggedExhibit ? mouse.X - dragX : null;
        dragX = mouse.X;
    }

    /// <summary>Selects the next widget in the direction of the arrow key.</summary>
    void MoveFocus(int right, int down)
    {
        if (focus < 0 || focus >= spots.Count)
        {
            wish = Group.Buttons;
            return;
        }
        Spot from = spots[focus];
        // From the tabs the way down always leads to the beginning of the page. Some pages have nothing but the buttons.
        int next = down > 0 && from.Group == Group.Tabs ? PageStart() : -1;
        if (next < 0) next = Closest(from, right, down);
        Group group = spots[next].Group;
        if (group != Group.None && group != from.Group && spots.FindIndex(s => s.Group == group && s.Entry) is >= 0 and int entry) next = entry;
        if (next != focus && group != Group.None && group == from.Group) arrived = next;
        focus = next;
        ScrollToFocus();
    }

    /// <summary>What is closest to the top left corner of the page, or -1.</summary>
    int PageStart()
    {
        int start = -1;
        float best = float.MaxValue;
        for (int i = 0; i < spots.Count; i++)
        {
            float away = MathF.Max(0f, spots[i].Area.X) + spots[i].Area.Y;
            if (spots[i].Group is not (Group.Tabs or Group.Buttons) && away < best) (best, start) = (away, i);
        }
        return start;
    }

    /// <summary>The closest widget in this direction, or the selected one if there is no other.</summary>
    int Closest(Spot from, int right, int down)
    {
        int next = focus;
        float best = float.MaxValue;
        for (int i = 0; i < spots.Count; i++)
        {
            Rectangle to = spots[i].Area;
            Vector2 way = Center(to) - Center(from.Area);
            float beside = MathF.Max(0f, MathF.Abs(way.X) - (from.Area.Width + to.Width) / 2), above = MathF.Max(0f, MathF.Abs(way.Y) - (from.Area.Height + to.Height) / 2);
            // Groups are whole lines: nobody leaves them sideways into another line, or skips one on the way up or down.
            bool loose = from.Group == Group.None && spots[i].Group == Group.None;
            float cost;
            if (right != 0)
            {
                // To the left and to the right only within reach, and rather in the same line.
                float ahead = way.X * right;
                if (ahead < 1f || above > (loose ? ahead : 0f)) continue;
                cost = ahead + above * 30f;
            }
            else
            {
                // Up and down there is always a way, however far it is to the side. What starts at the same height is no step.
                float ahead = way.Y * down;
                if (ahead < (from.Area.Height + to.Height) / 4) continue;
                cost = ahead + beside * (loose ? 3f : 0.3f);
            }
            cost += way.Length() * 0.01f;
            if (cost < best) (best, next) = (cost, i);
        }
        return next;

        static Vector2 Center(Rectangle r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);
    }

    /// <summary>Scrolls as far as necessary to show the choice with a bit of space around it.</summary>
    void ScrollToFocus()
    {
        if (focus < listStart || focus >= listEnd) return;
        Rectangle chosen = spots[focus].Area;
        if (sideways) ScrollTo(chosen.X + scroll - list.X, chosen.Width);
        else ScrollTo(chosen.Y - list.Y, chosen.Height);
    }

    /// <param name="from">Where something in the list begins, measured from the start of the list.</param>
    void ScrollTo(float from, float length)
    {
        float space = sideways ? 90f : 40f, visible = sideways ? list.Width : list.Height;
        scroll = Math.Clamp(Math.Clamp(scroll, from + length + space - visible, from - space), 0f, scrollRange);
    }

    /// <summary>Registers something that can be used and returns what the player does with it.</summary>
    /// <param name="entry">Where the arrow keys enter the group.</param>
    Touch Widget(float x, float y, float w, float h, Group group = Group.None, bool entry = false)
    {
        int id = spots.Count;
        // The arrow keys need to know where things are when nothing is scrolled up or down.
        spots.Add(new(new Rectangle(x, sideways ? y : inList ? y + scroll : id >= listEnd ? y + scrollRange : y, w, h), group, entry));
        bool inside = Over(new(x, y, w, h)) && (!inList || Over(list));
        if (entry && group == wish) (focus, wish) = (id, Group.None);
        if (inside && (input.MouseMoved || input.Clicked || input.Wheel != 0f)) focus = id;
        // Nobody should change something they can't see: the first key only brings it back into view.
        bool hidden = inList && (sideways ? x < list.X - 1 || x + w > list.X + list.Width + 1 : y < list.Y || y + h > list.Y + list.Height);
        if (hidden && focus == id && !inside && (input.Confirm || (!sideways && input.MoveX != 0)))
        {
            input = input with { Confirm = false, MoveX = 0 };
            showFocus = true;
        }
        return new(focus == id, (focus == id && input.Confirm) || (inside && input.Clicked), arrived == id);
    }

    bool Over(Rectangle area) => mouse.X >= area.X && mouse.X < area.X + area.Width && mouse.Y >= area.Y && mouse.Y < area.Y + area.Height;

    /// <summary>One of the buttons at the bottom of the page.</summary>
    /// <param name="main">The bigger button that leads on. The arrow keys come here first.</param>
    /// <param name="bright">White instead of dark; by default that is the main button.</param>
    bool Button(string text, string key, float x, float w, bool main = false, bool? bright = null, bool? entry = null)
    {
        const float h = 66f;
        float y = ButtonY;
        Touch touch = Widget(x, y, w, h, Group.Buttons, entry ?? main);
        bool white = bright ?? main;
        Color word = white ? Ui.Black : touch.Selected ? Ui.White : Ui.Light;
        if (white) ui.Slab(x, y, touch.Selected ? w + 8 : w, h, touch.Selected ? Ui.White : Ui.Light);
        else
        {
            ui.Slab(x, y, w, h, Ui.Dark);
            if (touch.Selected) ui.Frame(x, y, w, h, 2.5f, Ui.White);
        }
        float size = main ? MathF.Min(34f, w * 0.1f) : 24f;
        if (key == "") ui.Fast(text, x + w / 2, y + h / 2, ui.Fit(text, size, w - 24), word, 0.5f);
        else
        {
            ui.Fast(text, x + 26, y + h / 2, size, word);
            ui.Text(key, x + w - 22, y + h / 2 + 1, 16, white ? Ui.Dark : Ui.Grey, 1f, 1);
        }
        return touch.Used;
    }

    /// <summary>One of several options: white if it is the chosen one, with a frame around it if it is selected.</summary>
    Touch Card(float x, float y, float w, float h, bool chosen, Group group)
    {
        Touch touch = Widget(x, y, w, h, group, chosen);
        ui.Slab(x, y, w, h, chosen ? Ui.White : Ui.Dark);
        if (!touch.Selected) return touch;
        if (chosen) ui.Frame(x - 7, y - 7, w + 14, h + 14, 2.5f, Ui.White);
        else ui.Frame(x, y, w, h, 2.5f, Ui.White);
        return touch;
    }

    /// <summary>The same for options that cost nothing. Returns true if the player wants this one.</summary>
    bool Choice(float x, float y, float w, float h, bool chosen, Group group)
    {
        Touch touch = Card(x, y, w, h, chosen, group);
        return touch.Used || touch.Arrived;
    }

    /// <summary>A small option with nothing but a word on it.</summary>
    bool Option(string text, float x, float y, float w, float h, bool chosen, Group group)
    {
        bool wanted = Choice(x, y, w, h, chosen, group);
        ui.Fast(text, x + w / 2, y + h / 2, ui.Fit(text, MathF.Min(28f, h * 0.6f), w - 14), chosen ? Ui.Black : Ui.Light, 0.5f);
        return wanted;
    }

    /// <summary>One colour out of a line of them. The chosen one has a frame around it.</summary>
    /// <param name="x">Where the colour begins.</param>
    /// <param name="y">Middle of the line.</param>
    /// <param name="pitch">The distance to the next colour.</param>
    Touch Swatch(float x, float y, float pitch, Color color, bool chosen, Group group = Group.None, bool entry = false)
    {
        const float h = 30f;
        float w = pitch - 8f;
        Touch touch = Widget(x - 4, y - 23, pitch, 46, group, entry);
        ui.Slab(x, y - h / 2, w, h, color);
        // Black on black needs an edge.
        if (Math.Max(color.R, Math.Max(color.G, color.B)) < 40) ui.Frame(x, y - h / 2, w, h, 1.5f, Ui.Dark);
        if (chosen) ui.Frame(x - 5, y - h / 2 - 5, w + 10, h + 10, 2.5f, Ui.White);
        else if (touch.Selected) ui.Frame(x - 4, y - h / 2 - 4, w + 8, h + 8, 1.5f, Ui.Light);
        return touch;
    }

    /// <summary>One line with two options. Returns the one the player wants.</summary>
    bool Switch(string label, float x, float y, float width, bool value, string off, string on, Group group)
    {
        const float gap = 10f, h = 34f;
        float w = (width - SliderX - gap) / 2, first = x + SliderX;
        ui.Text(label, x, y, 21, Ui.Light);
        bool wanted = value;
        if (Option(off, first, y - h / 2, w, h, !value, group)) wanted = false;
        if (Option(on, first + w + gap, y - h / 2, w, h, value, group)) wanted = true;
        unsaved |= wanted != value;
        return wanted;
    }

    /// <summary>Where the sliders and switches begin, measured from the start of their line.</summary>
    const float SliderX = 196f;

    /// <summary>One line with a slider for the mouse and the arrow keys. Returns the value the player wants.</summary>
    float Slider(string label, float x, float y, float width, float value, float min, float max, float step, string shown)
    {
        float bar = x + SliderX, length = width - SliderX - 78f;
        int id = spots.Count;
        Touch touch = Widget(bar - 12, y - 20, length + 24, 40);
        if (touch.Used && input.Clicked) dragged = id;
        if (!input.Held && dragged == id) dragged = -1;
        float wanted = value;
        if (dragged == id) wanted = min + (max - min) * Math.Clamp((mouse.X - bar) / length, 0f, 1f);
        else if (touch.Selected && input.MoveX != 0)
        {
            wanted = value + step * input.MoveX;
            input = input with { MoveX = 0 };
        }

        Color color = touch.Selected ? Ui.White : Ui.Light;
        float at = length * (value - min) / (max - min);
        ui.Text(label, x, y, 21, color);
        ui.Slab(bar, y - 4, length, 8, Ui.Dark);
        ui.Slab(bar, y - 4, at, 8, color);
        ui.Slab(bar + at - 6, y - 13, 12, 26, color);
        ui.Fast(shown, x + width, y, 24, Ui.White, 1f);
        return wanted;
    }

    /// <summary>
    /// Everything until <see cref="EndList"/> is part of a list. If it is longer than the area, it can be scrolled with the
    /// mouse wheel and a bar.
    /// </summary>
    /// <param name="content">How much space everything in the list needs.</param>
    void BeginList(Rectangle area, float content, bool sideways)
    {
        (list, this.sideways) = (area, sideways);
        float visible = sideways ? area.Width : area.Height;
        scrollRange = MathF.Max(0f, content - visible);
        scroll = Math.Clamp(scroll - input.Wheel * (sideways ? 140f : 60f), 0f, scrollRange);
        if (scrollRange > 0f)
        {
            const float thick = 5f, away = 14f;
            float thumb = visible * visible / content, start = sideways ? area.X : area.Y;
            bool over = Over(sideways ? new(area.X, area.Y + area.Height + away - 9, area.Width, thick + 18) : new(area.X + area.Width + away - 9, area.Y, thick + 18, area.Height));
            if (over && input.Clicked) dragged = DraggedScrollBar;
            if (!input.Held && dragged == DraggedScrollBar) dragged = -1;
            if (dragged == DraggedScrollBar) scroll = scrollRange * Math.Clamp(((sideways ? mouse.X : mouse.Y) - start - thumb / 2) / (visible - thumb), 0f, 1f);
            Bar(0f, visible, Ui.Dark);
            Bar((visible - thumb) * scroll / scrollRange, thumb, over || dragged == DraggedScrollBar ? Ui.White : Ui.Light);

            void Bar(float from, float length, Color color)
            {
                if (sideways) ui.Slab(area.X + from, area.Y + area.Height + away, length, thick, color);
                else ui.Box(area.X + area.Width + away, area.Y + from, thick, length, color);
            }
        }
        inList = true;
        listStart = spots.Count;
        // Slanted cards and their frames reach a bit further.
        float lean = Ui.Slant * area.Height / 2 + 12;
        if (sideways) ui.BeginClip(area.X - lean, area.Y - 12, area.Width + 2 * lean, area.Height + 24);
        else ui.BeginClip(0, area.Y, area.X + area.Width + 8, area.Height);
    }

    void EndList()
    {
        ui.EndClip();
        inList = false;
        listEnd = spots.Count;
    }

    const float CardGap = 14f;

    /// <summary>A list of cards next to each other over the whole width of the page.</summary>
    /// <param name="chosen">The number of the card that has to be visible when the page opens.</param>
    /// <returns>Where the first card is, and how wide each of them is.</returns>
    (float X, float Width) BeginCards(float y, float h, int count, float min, float max, int chosen)
    {
        float card = Math.Clamp((PageWidth + CardGap) / count - CardGap, min, max), content = count * (card + CardGap) - CardGap;
        if (reveal)
        {
            (list, sideways, scrollRange) = (new(Left, y, PageWidth, h), true, MathF.Max(0f, content - PageWidth));
            ScrollTo(chosen * (card + CardGap), card);
            reveal = false;
        }
        BeginList(new(Left, y, PageWidth, h), content, sideways: true);
        return (Left - scroll, card);
    }

    void Heading(string text, float x, float y, float anchor = 0f) => ui.Text(text, x, y, 17, Ui.Grey, anchor, 3);

    /// <summary>Lines with a name on the left and a value on the right. Returns the y of the line after them.</summary>
    float Rows(float x, float y, float width, float pitch, float labelSize, float valueSize, ReadOnlySpan<(string Label, string Value)> rows)
    {
        foreach (var (label, value) in rows)
        {
            ui.Text(label, x, y, labelSize, Ui.Light);
            ui.Fast(value, x + width, y, valueSize, Ui.White, 1f);
            ui.Box(x, y + pitch / 2 - 1, width, 1.5f, Ui.Dark);
            y += pitch;
        }
        return y;
    }

    /// <summary>All keys that matter during a ride, in as many lines as necessary. Returns the height of all of them.</summary>
    /// <param name="y">Middle of the first line.</param>
    float KeyHints(float x, float y, float width, bool visible = true)
    {
        const float line = 42f;
        BikeType bike = garage.Bike;
        float start = x, first = y;
        Hint("Gas", Keys(GameAction.Gas));
        Hint("Brake", Keys(GameAction.Brake));
        Hint(bike.Flies ? "Bank" : bike.IsBike ? "Lean" : "Steer", First(GameAction.LeanLeft), First(GameAction.LeanRight));
        Hint("Look around", "MOUSE");
        if (bike.Flies)
        {
            Hint("Climb", First(GameAction.GearUp));
            Hint("Dive", First(GameAction.GearDown));
        }
        else if (settings.ManualGears) Hint("Shift", First(GameAction.GearDown), First(GameAction.GearUp));
        Hint("Headlight", Keys(GameAction.Light));
        Hint("View", Keys(GameAction.View));
        if (bike.IsBike) Hint("Wheelie", Keys(GameAction.Wheelie));
        if (bike.Shoots) Hint("Fire", First(GameAction.Wheelie), "CLICK");
        return y - first + line;

        void Hint(string text, params string[] keys)
        {
            float end = ui.KeyHint(text, keys, x, y, 0f) - 30f;
            if (end > start + width && x > start) (x, y) = (start, y + line);
            x = ui.KeyHint(text, keys, x, y, visible ? 1f : 0f);
        }

        string[] Keys(GameAction action) =>
            [.. Enumerable.Range(0, Settings.Slots).Select(s => Settings.KeyName(settings.Key(action, s))).Where(k => k != "")];
        string First(GameAction action) => Keys(action)[0];
    }

    static string Percent(float volume) => MathF.Round(volume * 100f).ToString(CultureInfo.InvariantCulture) + "%";
}
