using System.Numerics;
using System.Runtime.InteropServices;
using MotoChase;
using Raylib_cs;

string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MotoChase");
try
{
    Run();
}
catch (Exception e)
{
    // The game has no console window, so leave a trace of what went wrong.
    string log = Path.Combine(dataFolder, "error.log");
    Directory.CreateDirectory(dataFolder);
    File.WriteAllText(log, e.ToString());
    ShowError(e is DllNotFoundException
        ? "raylib.dll is missing.\n\nPlease unzip all files into one folder first and start MotoChase.exe from there."
        : $"MotoChase had to stop because of an error:\n\n{e.Message}\n\nDetails: {log}");
    return 1;
}
return 0;

static void ShowError(string text)
{
    const uint errorIcon = 0x10;
    MessageBox(0, text, "MotoChase", errorIcon);

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode)]
    static extern int MessageBox(nint window, string text, string caption, uint type);
}

void Run()
{
    Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
    Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint | ConfigFlags.Msaa4xHint);
    Raylib.InitWindow(1280, 720, "MotoChase");
    Raylib.SetExitKey(KeyboardKey.Null);
    Raylib.SetWindowMinSize(800, 450);
    Raylib.SetTargetFPS(240);
    UseMostOfTheScreen();
    SetIcon();

    var audio = new Audio();
    var settings = new Settings(Path.Combine(dataFolder, "settings.txt"));
    var garage = new Garage(Path.Combine(dataFolder, "garage.txt"), settings.DeveloperMode);
    var game = new Game(settings, garage, Path.Combine(dataFolder, "highscore.txt"), audio);
    RefreshIconAfterUpdate(settings);
    bool cursorCaptured = false, ignoreMouse = true, mouseArmed = false;

    while (!game.Quit && !Raylib.WindowShouldClose())
    {
        MenuInput menuInput = ReadMenuInput();
        bool start = false, light = false, view = false;
        // While the settings wait for a new key, that key must not do anything else.
        if (!game.Menu.WaitingForKey)
        {
            if (settings.Pressed(GameAction.Fullscreen)) Raylib.ToggleBorderlessWindowed();
            if (settings.Pressed(GameAction.Mute)) settings.Muted = !settings.Muted;
            if (menuInput.Back || (game.Mode == Mode.Riding && settings.Pressed(GameAction.Pause))) game.Back();
            // Enter always belongs to the selected button.
            start = settings.Pressed(GameAction.Ride) && !menuInput.Confirm;
            light = settings.Pressed(GameAction.Light);
            view = settings.Pressed(GameAction.View);
        }
        if (!Raylib.IsWindowFocused()) game.Pause();

        // The mouse belongs to the game while riding and to Windows otherwise.
        bool capture = game.Mode == Mode.Riding && !game.Paused;
        if (capture != cursorCaptured)
        {
            if (capture) Raylib.DisableCursor(); else Raylib.EnableCursor();
            cursorCaptured = capture;
            ignoreMouse = true;
            mouseArmed = false;
        }
        // The click that starts the ride must not fire a shot as well.
        mouseArmed |= capture && !Raylib.IsMouseButtonDown(MouseButton.Left);

        float dt = Math.Clamp(Raylib.GetFrameTime(), 0.0001f, 0.05f);
        game.Update(ReadControls(settings, start, light, view, capture && !ignoreMouse, mouseArmed), dt);
        ignoreMouse = false;
        game.UpdateAudio();

        game.DrawMirrors();
        Raylib.BeginDrawing();
        game.Draw(Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), menuInput);
        Raylib.EndDrawing();
    }

    game.SaveScore();
    audio.Close();
    Raylib.CloseWindow();
}

static Controls ReadControls(Settings settings, bool start, bool light, bool view, bool mouse, bool mouseFires)
{
    float Down(GameAction action) => settings.Down(action) ? 1f : 0f;
    int Pressed(GameAction action) => settings.Pressed(action) ? 1 : 0;
    return new Controls(
        Down(GameAction.LeanRight) - Down(GameAction.LeanLeft), Down(GameAction.Gas), Down(GameAction.Brake),
        mouse ? Raylib.GetMouseDelta() : Vector2.Zero,
        start, light, Pressed(GameAction.GearUp) - Pressed(GameAction.GearDown), settings.Down(GameAction.Wheelie),
        mouseFires && Raylib.IsMouseButtonDown(MouseButton.Left), view, Down(GameAction.GearUp) - Down(GameAction.GearDown));
}

static MenuInput ReadMenuInput()
{
    static int Step(KeyboardKey key) => Raylib.IsKeyPressed(key) || Raylib.IsKeyPressedRepeat(key) ? 1 : 0;
    return new MenuInput(
        Raylib.GetMousePosition(), Raylib.GetMouseDelta() != Vector2.Zero,
        Raylib.IsMouseButtonPressed(MouseButton.Left), Raylib.IsMouseButtonDown(MouseButton.Left),
        Step(KeyboardKey.Right) - Step(KeyboardKey.Left), Step(KeyboardKey.Down) - Step(KeyboardKey.Up),
        Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.KpEnter), Raylib.IsKeyPressed(KeyboardKey.Escape),
        (KeyboardKey)Raylib.GetKeyPressed(), Raylib.GetMouseWheelMove());
}

/// <summary>
/// If a new version replaces an old file with the same name, Windows keeps showing the old icon on the desktop.
/// This tells it to look again, once per version.
/// </summary>
static void RefreshIconAfterUpdate(Settings settings)
{
    string version = typeof(Game).Assembly.GetName().Version?.ToString(3) ?? "";
    if (settings.LastVersion == version) return;
    const int associationsChanged = 0x08000000;
    const uint flush = 0x1000;
    SHChangeNotify(associationsChanged, flush, 0, 0);
    settings.LastVersion = version;
    settings.Save();

    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int what, uint flags, nint item1, nint item2);
}

/// <summary>Hands all sizes in icon.ico to the window, so title bar and taskbar can each pick a sharp one.</summary>
static unsafe void SetIcon()
{
    using Stream? stream = typeof(Game).Assembly.GetManifestResourceStream("icon.ico");
    if (stream == null) return;
    var file = new byte[stream.Length];
    stream.ReadExactly(file);
    // A list of 16 byte entries follows the header; the pictures themselves are PNG files.
    var images = new Image[BitConverter.ToUInt16(file, 4)];
    for (int i = 0; i < images.Length; i++)
    {
        int entry = 6 + 16 * i, size = BitConverter.ToInt32(file, entry + 8), start = BitConverter.ToInt32(file, entry + 12);
        images[i] = Raylib.LoadImageFromMemory(".png", file[start..(start + size)]);
    }
    fixed (Image* first = images) Raylib.SetWindowIcons(first, images.Length);
    foreach (Image image in images) Raylib.UnloadImage(image);
}

static void UseMostOfTheScreen()
{
    int monitor = Raylib.GetCurrentMonitor(), w = Raylib.GetMonitorWidth(monitor), h = Raylib.GetMonitorHeight(monitor);
    int height = Math.Min(h * 4 / 5, w * 4 / 5 * 9 / 16), width = height * 16 / 9;
    if (height < 450) return;
    Raylib.SetWindowSize(width, height);
    Vector2 corner = Raylib.GetMonitorPosition(monitor);
    Raylib.SetWindowPosition((int)corner.X + (w - width) / 2, (int)corner.Y + (h - height) / 2);
}
