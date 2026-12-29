using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// What the keys do. The names are also what settings.txt calls them, so they stay as they are. The wheelie key
/// also fires: the cannon of the tank and the suitcases of the jet.
/// </summary>
enum GameAction { Gas, Brake, LeanLeft, LeanRight, GearUp, GearDown, Wheelie, Light, View, Ride, Pause, Fullscreen, Mute }

/// <summary>
/// Volume, gearbox, mouse sensitivity, key bindings, the view and the chosen ride, kept in a small text file. Without a
/// path they only live in memory.
/// </summary>
sealed class Settings
{
    /// <summary>Every action can have two keys.</summary>
    public const int Slots = 2;
    public const float MinSensitivity = 0.2f, MaxSensitivity = 3f;

    static readonly (string Label, KeyboardKey[] Keys)[] Defaults =
    [
        ("Gas", [KeyboardKey.W, KeyboardKey.Up]), ("Brake", [KeyboardKey.S, KeyboardKey.Down]),
        ("Steer / lean left", [KeyboardKey.A, KeyboardKey.Left]), ("Steer / lean right", [KeyboardKey.D, KeyboardKey.Right]),
        ("Shift up / climb", [KeyboardKey.E, KeyboardKey.PageUp]), ("Shift down / dive", [KeyboardKey.Q, KeyboardKey.PageDown]),
        ("Wheelie / fire", [KeyboardKey.LeftControl, KeyboardKey.Null]), ("Headlight", [KeyboardKey.F, KeyboardKey.Null]),
        ("First / third person", [KeyboardKey.V, KeyboardKey.Null]), ("Ride / ride again", [KeyboardKey.Space, KeyboardKey.R]),
        ("Pause", [KeyboardKey.P, KeyboardKey.Null]), ("Fullscreen", [KeyboardKey.F11, KeyboardKey.Null]),
        ("Mute", [KeyboardKey.M, KeyboardKey.Null]),
    ];

    static readonly Version OneLightKey = new(0, 6, 0);

    readonly string? path;
    readonly KeyboardKey[,] keys = new KeyboardKey[Defaults.Length, Slots];
    float mouseSensitivity = 1f, masterVolume = 1f, engineVolume = 1f, effectsVolume = 1f;

    public Settings(string? path)
    {
        this.path = path;
        Reset();
        Load();
    }

    /// <summary>1 is the normal speed.</summary>
    public float MouseSensitivity
    {
        get => mouseSensitivity;
        set => mouseSensitivity = float.IsFinite(value) ? Math.Clamp(MathF.Round(value, 1), MinSensitivity, MaxSensitivity) : 1f;
    }

    /// <summary>Volumes go from 0 to 1. Everything is multiplied by the master volume.</summary>
    public float MasterVolume { get => masterVolume; set => masterVolume = Volume(value); }
    public float EngineVolume { get => engineVolume; set => engineVolume = Volume(value); }
    public float EffectsVolume { get => effectsVolume; set => effectsVolume = Volume(value); }

    /// <summary>The player shifts gears instead of the bike.</summary>
    public bool ManualGears { get; set; }

    /// <summary>Everything in the shop is free, for testing. See <see cref="Garage.DeveloperMode"/>.</summary>
    public bool DeveloperMode { get; set; }

    /// <summary>The mute key; not remembered for the next start.</summary>
    public bool Muted { get; set; }

    /// <summary>The version that was started last.</summary>
    public string LastVersion { get; set; } = "";

    /// <summary>Where and when the player wants to ride.</summary>
    public TrackKind Track { get; set; }
    public bool Night { get; set; }

    /// <summary>A ride without points and without granny instead of a classic one, and how much traffic there is then.</summary>
    public bool FreeRoam { get; set; }
    public TrafficDensity Density { get; set; }

    /// <summary>The player watches the ride from outside.</summary>
    public bool ThirdPerson { get; set; }

    static float Volume(float value) => float.IsFinite(value) ? Math.Clamp(MathF.Round(value * 20f) / 20f, 0f, 1f) : 1f;

    public static string Label(GameAction action) => Defaults[(int)action].Label;

    public KeyboardKey Key(GameAction action, int slot) => keys[(int)action, slot];

    public bool Down(GameAction action) => Raylib.IsKeyDown(Key(action, 0)) || Raylib.IsKeyDown(Key(action, 1));

    public bool Pressed(GameAction action) => Raylib.IsKeyPressed(Key(action, 0)) || Raylib.IsKeyPressed(Key(action, 1));

    /// <summary>Everything on the settings page. The chosen ride, the view and developer mode are not part of that.</summary>
    public void Reset()
    {
        mouseSensitivity = masterVolume = engineVolume = effectsVolume = 1f;
        Muted = ManualGears = false;
        for (int action = 0; action < Defaults.Length; action++) ResetKeys(action);
    }

    void ResetKeys(int action)
    {
        for (int slot = 0; slot < Slots; slot++) keys[action, slot] = Defaults[action].Keys[slot];
    }

    /// <summary>
    /// Gives the key to an action. If another action uses it already, the two swap keys. The one case that is refused is
    /// taking away the only key of another action without giving one back; that action is returned then.
    /// </summary>
    public GameAction? Assign(GameAction action, int slot, KeyboardKey key)
    {
        ref KeyboardKey target = ref keys[(int)action, slot];
        for (int other = 0; other < Defaults.Length; other++)
            for (int s = 0; s < Slots; s++)
            {
                if (keys[other, s] != key || (other == (int)action && s == slot)) continue;
                if (other != (int)action && target == KeyboardKey.Null && keys[other, 1 - s] == KeyboardKey.Null) return (GameAction)other;
                keys[other, s] = target;
            }
        target = key;
        return null;
    }

    void Load()
    {
        string[] lines;
        try
        {
            if (path == null || !File.Exists(path)) return;
            lines = File.ReadAllLines(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }

        var known = new HashSet<int>();
        foreach (string line in lines)
        {
            string[] parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts.Length < 2) continue;
            if (float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                switch (parts[0])
                {
                    case nameof(MouseSensitivity): MouseSensitivity = value; break;
                    case nameof(MasterVolume): MasterVolume = value; break;
                    case nameof(EngineVolume): EngineVolume = value; break;
                    case nameof(EffectsVolume): EffectsVolume = value; break;
                }
            if (parts[0] == nameof(LastVersion)) LastVersion = parts[1];
            if (parts[0] == nameof(ManualGears)) ManualGears = parts[1] == bool.TrueString;
            if (parts[0] == nameof(DeveloperMode)) DeveloperMode = parts[1] == bool.TrueString;
            if (parts[0] == nameof(Track)) Track = (TrackKind)Math.Max(0, Array.IndexOf(Enum.GetNames<TrackKind>(), parts[1]));
            if (parts[0] == nameof(Night)) Night = parts[1] == bool.TrueString;
            if (parts[0] == nameof(FreeRoam)) FreeRoam = parts[1] == bool.TrueString;
            if (parts[0] == nameof(Density)) Density = (TrafficDensity)Math.Max(0, Array.IndexOf(Enum.GetNames<TrafficDensity>(), parts[1]));
            if (parts[0] == nameof(ThirdPerson)) ThirdPerson = parts[1] == bool.TrueString;
            int action = Array.IndexOf(Enum.GetNames<GameAction>(), parts[0]);
            if (action < 0) continue;
            known.Add(action);
            string[] names = parts[1].Split(',', StringSplitOptions.TrimEntries);
            for (int slot = 0; slot < Slots; slot++)
                keys[action, slot] = slot < names.Length && Enum.IsDefined(typeof(KeyboardKey), names[slot])
                    ? Enum.Parse<KeyboardKey>(names[slot]) : KeyboardKey.Null;
            // Whatever happened to the file, every action stays usable.
            if (keys[action, 0] == KeyboardKey.Null && keys[action, 1] == KeyboardKey.Null) ResetKeys(action);
        }
        // Up to version 0.5.1 the light had two keys, which looked like one for on and one for off. Whoever chose something
        // else, or chooses these two again, keeps them.
        if (!(Version.TryParse(LastVersion, out Version? last) && last >= OneLightKey)
            && Key(GameAction.Light, 0) == KeyboardKey.L && Key(GameAction.Light, 1) == KeyboardKey.F) ResetKeys((int)GameAction.Light);
        for (int action = 0; action < Defaults.Length; action++)
            if (!known.Contains(action)) AvoidUsedKeys(action);
    }

    /// <summary>An action that is newer than the settings file must not claim a key the player already uses for something else.</summary>
    void AvoidUsedKeys(int action)
    {
        for (int slot = 0; slot < Slots; slot++)
            if (UsedElsewhere(keys[action, slot])) keys[action, slot] = KeyboardKey.Null;
        if (keys[action, 0] != KeyboardKey.Null || keys[action, 1] != KeyboardKey.Null) return;
        for (KeyboardKey key = KeyboardKey.A; key <= KeyboardKey.Z; key++)
            if (!UsedElsewhere(key))
            {
                keys[action, 0] = key;
                return;
            }

        bool UsedElsewhere(KeyboardKey key)
        {
            for (int other = 0; other < Defaults.Length; other++)
                for (int slot = 0; slot < Slots; slot++)
                    if (other != action && keys[other, slot] == key && key != KeyboardKey.Null) return true;
            return false;
        }
    }

    public void Save()
    {
        if (path == null) return;
        var lines = new List<string>
        {
            Line(nameof(MasterVolume), masterVolume), Line(nameof(EngineVolume), engineVolume),
            Line(nameof(EffectsVolume), effectsVolume), Line(nameof(MouseSensitivity), mouseSensitivity),
        };
        foreach (GameAction action in Enum.GetValues<GameAction>()) lines.Add($"{action}={Key(action, 0)},{Key(action, 1)}");
        lines.Add($"{nameof(ManualGears)}={ManualGears}");
        lines.Add($"{nameof(Track)}={Track}");
        lines.Add($"{nameof(Night)}={Night}");
        lines.Add($"{nameof(FreeRoam)}={FreeRoam}");
        lines.Add($"{nameof(Density)}={Density}");
        lines.Add($"{nameof(ThirdPerson)}={ThirdPerson}");
        lines.Add($"{nameof(DeveloperMode)}={DeveloperMode}");
        lines.Add($"{nameof(LastVersion)}={LastVersion}");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, lines);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    static string Line(string name, float value) => $"{name}={value.ToString("0.0#", CultureInfo.InvariantCulture)}";

    /// <summary>What is printed on the key, following the player's keyboard layout.</summary>
    public static unsafe string KeyName(KeyboardKey key)
    {
        if (key == KeyboardKey.Null) return "";
        string name = key.ToString();
        if (name.StartsWith("Kp")) return "NUM " + name[2..].ToUpperInvariant();
        string? printed = Marshal.PtrToStringUTF8((nint)Raylib.GetKeyName(key))?.Trim();
        // The font has no letters beyond Latin ones, so other alphabets fall back to the English name.
        if (!string.IsNullOrEmpty(printed) && printed.All(c => c is > ' ' and <= 'ÿ')) return printed.ToUpperInvariant();
        return Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ").Replace("Control", "Ctrl").ToUpperInvariant();
    }
}
