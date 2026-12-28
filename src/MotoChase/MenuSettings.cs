using System.Globalization;
using Raylib_cs;

namespace MotoChase;

/// <summary>Keys on the left, everything else on the right.</summary>
sealed partial class Menu
{
    MenuCommand SettingsPage(bool paused)
    {
        float keys = Math.Clamp(PageWidth * 0.45f, 540f, 660f), x = Left + keys + Math.Clamp(PageWidth * 0.07f, 48f, 120f);
        // Before the keys: whatever is drawn after a list has to know how long it is.
        OtherSettings(x, MathF.Min(Right - x, 620f));
        KeySettings(keys);

        ui.Text(WaitingForKey ? "Press the new key. Esc cancels." : note != "" ? note : "Select a key to change it.",
            Left, ButtonY - 28, 18, WaitingForKey || note != "" ? Ui.White : Ui.Grey);

        var command = MenuCommand.None;
        if (paused)
        {
            if (Button("CONTINUE", "ESC", Left, 256, main: true)) command = MenuCommand.Continue;
            if (Button("MENU", "", Left + 272, 122)) command = MenuCommand.MainMenu;
            if (Button("QUIT", "", Left + 410, 112)) command = MenuCommand.Quit;
        }
        else command = MainButtons();

        const float resetWidth = 300f;
        if (Button("RESET TO DEFAULTS", "", Right - resetWidth - 8, resetWidth))
        {
            settings.Reset();
            unsaved = true;
            note = "";
        }
        return command;
    }

    void OtherSettings(float x, float width)
    {
        const float line = 46f;
        float y = Top;
        Heading(settings.Muted ? "SOUND (MUTED)" : "SOUND", x, y);
        float master = settings.MasterVolume, engine = settings.EngineVolume, effects = settings.EffectsVolume;
        settings.MasterVolume = Slider("Master volume", x, y += line, width, master, 0f, 1f, 0.05f, Percent(master));
        settings.EngineVolume = Slider("Engine and wind", x, y += line, width, engine, 0f, 1f, 0.05f, Percent(engine));
        settings.EffectsVolume = Slider("Horns and effects", x, y += line, width, effects, 0f, 1f, 0.05f, Percent(effects));
        if (settings.MasterVolume != master || settings.EngineVolume != engine || settings.EffectsVolume != effects)
        {
            settings.Muted = false;
            unsaved = volumeChanged = true;
        }

        Heading("CONTROLS", x, y += 72);
        settings.ManualGears = Switch("Gearbox", x, y += line, width, settings.ManualGears, "AUTOMATIC", "MANUAL", Group.Gearbox);
        float sensitivity = settings.MouseSensitivity;
        settings.MouseSensitivity = Slider("Mouse sensitivity", x, y += line, width, sensitivity, Settings.MinSensitivity, Settings.MaxSensitivity, 0.1f,
            sensitivity.ToString("0.0", CultureInfo.InvariantCulture));
        unsaved |= settings.MouseSensitivity != sensitivity;

        Heading("FOR DEVELOPERS", x, y += 72);
        settings.DeveloperMode = garage.DeveloperMode = Switch("Developer mode", x, y += line, width, settings.DeveloperMode, "OFF", "ON", Group.Developer);
        ui.Paragraph("While this is on, everything in the garage is free to use.", x, y + 38, width, 18, Ui.Grey);
    }

    void KeySettings(float width)
    {
        GameAction[] actions = Enum.GetValues<GameAction>();
        const float first = 40f, slotWidth = 146f, gap = 10f;
        Heading("KEYS", Left, Top);
        // As airy as possible. Only if there are too many of them, the list gets longer than the page.
        float top = Top + first - 18, height = ButtonY - 48 - top, line = Math.Clamp(height / actions.Length, 31f, 42f);
        BeginList(new(Left, top, width, height), line * actions.Length, sideways: false);
        float y = top + line / 2 - scroll, slotHeight = MathF.Min(line - 5, 34f);
        foreach (GameAction action in actions)
        {
            bool unused = action is GameAction.GearUp or GameAction.GearDown && !settings.ManualGears && !garage.Bike.Flies;
            ui.Text(Settings.Label(action), Left, y, 21, unused ? Ui.Grey : Ui.Light);
            for (int slot = 0; slot < Settings.Slots; slot++)
                KeySlot(action, slot, Left + width - (Settings.Slots - slot) * (slotWidth + gap) + gap - 4, y - slotHeight / 2, slotWidth, slotHeight);
            y += line;
        }
        EndList();
    }

    void KeySlot(GameAction action, int slot, float x, float y, float w, float h)
    {
        Touch touch = Widget(x, y, w, h);
        bool waiting = changing == (action, slot);
        if (touch.Used)
        {
            changing = (action, slot);
            note = "";
        }
        ui.Slab(x, y, w, h, waiting ? Ui.White : Ui.Dark);
        if (touch.Selected && !waiting) ui.Frame(x, y, w, h, 2f, Ui.White);
        string name = waiting ? "PRESS A KEY" : Settings.KeyName(settings.Key(action, slot));
        ui.Text(name == "" ? "-" : name, x + w / 2, y + h / 2, ui.Fit(name, 18, w - 16), waiting ? Ui.Black : name == "" ? Ui.Grey : Ui.White, 0.5f);
    }
}
