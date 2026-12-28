using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the player wants to do this frame.</summary>
/// <param name="Light">The light switch was pressed.</param>
/// <param name="Shift">+1 to shift up, -1 to shift down; only used by the manual gearbox.</param>
/// <param name="Wheelie">The key for the wheelie is held. In the tank it fires the cannon.</param>
/// <param name="Fire">Another way to fire: the left mouse button is held.</param>
/// <param name="View">The key that changes between first and third person was pressed.</param>
readonly record struct Controls(
    float Steer, float Throttle, float Brake, Vector2 Look, bool Start, bool Light = false, int Shift = 0, bool Wheelie = false, bool Fire = false,
    bool View = false);

enum Mode { Title, Riding, Crashed }

sealed class Game
{
    static readonly string[] Quips =
    [
        "That was not a parking spot.", "You have arrived. Sort of.", "The bumper says hi.", "Insurance has left the chat.",
        "Technically, you were first.", "Flying is not a riding style.", "Lane splitting: one lane too few.", "Ten out of ten for the landing.",
    ];

    /// <summary>For crashes with oncoming traffic.</summary>
    static readonly string[] HeadOnQuips =
        ["That lane was taken.", "Oncoming traffic. The clue is in the name.", "You met in the middle.", "The other lane said no."];

    /// <summary>What the sign says after a hit. It is a polite tank.</summary>
    static readonly string[] ThankYous = ["BOOM", "THANK YOU", "SO SORRY", "PARDON ME", "HOW KIND"];

    /// <summary>What drivers say when they make room for a flashing headlight.</summary>
    static readonly string[] MakeRoomShouts =
        ["OKAY, OKAY!", "AFTER YOU!", "MY EYES!", "YES, I SAW YOU!", "GO ON THEN!", "SOMEBODY IS IN A HURRY!", "IS THAT THE SUN?!"];

    readonly Random rng;
    readonly Renderer renderer = new();
    readonly World world = new();
    /// <summary>One for every kind of bike.</summary>
    readonly BikeModel[] bikeModels = [.. BikeType.All.Select(type => new BikeModel(type))];
    readonly RiderModel riderModel = new();
    readonly Ui ui = new();
    readonly Hud hud;
    readonly Menu menu;
    readonly Settings settings;
    readonly Garage garage;
    readonly Audio? audio;
    /// <summary>One for every road by day and at night.</summary>
    readonly HighScore[] highScores;
    readonly Traffic traffic;
    readonly Particles particles;
    readonly Tailgater tailgater;
    readonly Cannon cannon;
    readonly ChaseCamera chase = new();
    readonly RenderTexture2D rearView;
    /// <summary>One for every kind of bike.</summary>
    readonly Mesh[] shadows = [.. BikeType.All.Select(BuildShadow)];
    readonly List<Speech> speeches = [];
    readonly List<(Vehicle Vehicle, float Clearance)> overtakes = [];
    readonly List<Vehicle> flashed = [];
    readonly Vector3[] joints = new Vector3[Rider.JointCount];

    /// <summary>Something a driver shouts. The side decides where it appears if the driver is out of sight.</summary>
    sealed class Speech
    {
        public required Vehicle Speaker;
        public required string Text;
        public required float Side;
        public float Age;
    }

    const float SpeechLife = 1.9f;
    /// <summary>Seconds between the crash and the results.</summary>
    const float ResultsDelay = 1.7f;
    /// <summary>250 km/h, the speed at which the world already looks and sounds fast. Faster bikes go beyond it.</summary>
    public const float FastSpeed = 69.5f;
    /// <summary>
    /// Up to 400 km/h one can see as far as ever. Beyond that the view reaches further and further, so there is still time
    /// to react at 800 km/h.
    /// </summary>
    const float FarSightFrom = 112f, FarSightAt = 222f, FarSight = 1.55f;

    Bike bike = new();
    Score score = new();
    CrashScene? crash;

    float time, modeTime, frameTime, scrapePause, lookIdle, lastPassTime, lastPassSide;
    Vector2 look;
    Vector3 cameraPosition, crashEye, crashShift;
    /// <summary>Where the camera looked when the crash happened, and how wide its picture was.</summary>
    Vector3 crashView;
    float crashFov;
    /// <summary>See <see cref="FarSight"/>; 1 is normal.</summary>
    float sight = 1f;
    /// <summary>While granny is behind a player who watches from outside: how far the mirror has slid into the picture, from 0 to 1.</summary>
    float mirrorShown;
    /// <summary>While the rider tries on clothes on a car or a tank: how far they have climbed onto the roof, from 0 to 1.</summary>
    float onRoof;
    bool newRecord, paidOut, lightOn, shownNight;
    string quip = "";
    /// <summary>The camera on the title screen glides between the whole scene, the things in the shop and the rider.</summary>
    TitleView titleView = TitleView.Road;

    Track Track => Track.Of(settings.Track);
    Lighting Lighting => settings.Night ? Lighting.Night : Lighting.Day;
    /// <summary>What the traffic needs to know about free roam; null in the classic mode.</summary>
    TrafficDensity? Density => settings.FreeRoam ? settings.Density : null;
    /// <summary>True while the player watches the ride from outside.</summary>
    bool Outside => Mode == Mode.Riding && settings.ThirdPerson;
    HighScore HighScore => highScores[(int)settings.Track * 2 + (settings.Night ? 1 : 0)];
    /// <summary>On the title the rider also tries on what is not paid for yet.</summary>
    Outfit Outfit => Mode == Mode.Title
        ? new(garage.Look, menu.ShownSuit.Kind, menu.ShownHelmet.Kind) : new(garage.Look, garage.Suit.Kind, garage.Helmet.Kind);
    BikeModel BikeModel => bikeModels[(int)bike.Type.Kind];
    /// <summary>True while the bike or the rider is what the player wants to look at.</summary>
    bool Showroom => Mode == Mode.Title && (menu.ShowsShop || menu.ShowsRider);

    public Mode Mode { get; private set; }
    public bool Paused { get; private set; }
    /// <summary>True once the player has chosen to leave the game.</summary>
    public bool Quit { get; private set; }
    public Menu Menu => menu;
    public Bike Bike => bike;
    public bool LightOn => lightOn;
    public Score Score => score;
    public Garage Garage => garage;
    public Traffic Traffic => traffic;
    public Tailgater Tailgater => tailgater;
    public Cannon Cannon => cannon;

    public Game(Settings settings, Garage garage, string? highScorePath, Audio? audio, int? seed = null)
    {
        rng = seed is int s ? new Random(s) : new Random();
        this.settings = settings;
        this.garage = garage;
        garage.DeveloperMode = settings.DeveloperMode;
        this.audio = audio;
        hud = new Hud(ui, settings);
        menu = new Menu(ui, settings, garage)
        {
            VolumeChanged = () => audio?.Horn(HornSound.Car, 0f, 0.55f, 1f),
            Bought = () => audio?.Purchase(),
        };
        highScores = [.. ((string[])["", "-highway-night", "-country-day", "-country-night"]).Select(road => new HighScore(
            highScorePath == null ? null : Path.Combine(Path.GetDirectoryName(highScorePath)!, Path.GetFileNameWithoutExtension(highScorePath) + road + ".txt")))];
        particles = new Particles(rng);
        VehicleType[] types = VehicleModels.BuildAll();
        traffic = new Traffic(types, rng) { Honk = v => Honk(v, 0.55f) };
        tailgater = new Tailgater(traffic, types.First(t => t.Class == VehicleClass.Granny), rng)
        {
            Honk = v => Honk(v, 0.8f),
            Shout = Say,
            Announce = (text, detail) => hud.AddSign(text, detail, SignStyle.Warning),
        };
        cannon = new Cannon(traffic, particles, rng) { Hit = Hit, Reloaded = () => audio?.Reload() };
        rearView = Raylib.LoadRenderTexture(1024, 320);
        Raylib.SetTextureFilter(rearView.Texture, TextureFilter.Bilinear);
        ShowTitle();
    }

    void ShowTitle()
    {
        Mode = Mode.Title;
        Paused = false;
        modeTime = 0f;
        crash = null;
        cannon.Reset();
        particles.Clear();
        speeches.Clear();
        ShowRoad();
        menu.Open();
    }

    /// <summary>Puts the chosen road behind the title.</summary>
    void ShowRoad()
    {
        bike = new Bike { Type = garage.Bike, X = Track.LaneX(Track.TitleLane), Speed = 25f, Gear = garage.Bike.IsBike ? 2 : 0 };
        traffic.Sight = sight = 1f;
        traffic.Reset(Track, new Obstacle(bike), Density);
        lightOn = shownNight = settings.Night;
    }

    public void Pause()
    {
        if (Mode != Mode.Riding || Paused) return;
        Paused = true;
        menu.Open();
    }

    /// <summary>The Esc key: closes what is open, or pauses the ride.</summary>
    public void Back()
    {
        if (Paused) Paused = false;
        else if (Mode == Mode.Riding) Pause();
        else if (Mode == Mode.Crashed) ShowTitle();
        else menu.Back();
    }

    /// <summary>Points still count when the player leaves in the middle of a ride.</summary>
    public void SaveScore()
    {
        if (Mode == Mode.Riding) EndRide();
    }

    /// <summary>
    /// The points of the ride become the player's, but only once. Returns true for a new high score. Free roam has nothing
    /// to do with either.
    /// </summary>
    bool EndRide()
    {
        if (paidOut || !score.Counts) return false;
        paidOut = true;
        garage.Earn(score.Points);
        return HighScore.Submit(score.Points);
    }

    void Execute(MenuCommand command)
    {
        switch (command)
        {
            case MenuCommand.Ride: StartRun(); break;
            case MenuCommand.Continue: Paused = false; break;
            case MenuCommand.MainMenu:
                SaveScore();
                ShowTitle();
                break;
            case MenuCommand.ChangeRoad:
                ShowTitle();
                menu.ChooseRoad();
                break;
            case MenuCommand.Quit: Quit = true; break;
        }
    }

    void StartRun()
    {
        Mode = Mode.Riding;
        modeTime = 0f;
        const float speed = 25f;
        bike = new Bike { Type = garage.Bike, X = Track.LaneX(Track.StartLane), Speed = speed, Gear = garage.Bike.GearFor(speed), Rpm = 0.6f };
        score = new Score(counts: !settings.FreeRoam);
        crash = null;
        look = Vector2.Zero;
        scrapePause = 0f;
        lastPassTime = -10f;
        newRecord = paidOut = false;
        cannon.Reset();
        particles.Clear();
        hud.ClearSigns();
        speeches.Clear();
        traffic.Sight = sight = 1f;
        mirrorShown = 0f;
        traffic.Reset(Track, new Obstacle(bike), Density);
        tailgater.Reset();
        chase.Reset(bike, traffic);
        lightOn = settings.Night;
        audio?.Start();
    }

    /// <summary>
    /// The light can be switched at any time. Whenever it comes on, the drivers ahead take it as a request to make room,
    /// so switching it off and on again flashes them at night, too.
    /// </summary>
    void SwitchLight()
    {
        lightOn = !lightOn;
        audio?.Click(lightOn);
        if (!lightOn || Mode != Mode.Riding) return;
        traffic.Flash(new Obstacle(bike), flashed);
        foreach (Vehicle v in flashed)
            if (v.S - bike.S < 120 && rng.NextSingle() < 0.6f) Say(v, MakeRoomShouts[rng.Next(MakeRoomShouts.Length)]);
    }

    /// <summary>From the rider's eyes to outside or back. The next ride starts with the view that was chosen last.</summary>
    void SwitchView()
    {
        settings.ThirdPerson = !settings.ThirdPerson;
        settings.Save();
        look = Vector2.Zero;
        chase.Reset(bike, traffic);
    }

    public void Update(in Controls controls, float dt)
    {
        if (Paused)
        {
            if (controls.Start) Paused = false;
            return;
        }

        time += dt;
        modeTime += dt;
        frameTime = dt;
        hud.Update(dt);
        foreach (Speech s in speeches) s.Age += dt;
        speeches.RemoveAll(s => s.Age > SpeechLife);
        if (controls.Light && Mode != Mode.Crashed) SwitchLight();
        if (controls.View && Mode == Mode.Riding) SwitchView();
        switch (Mode)
        {
            case Mode.Title: UpdateTitle(controls, dt); break;
            case Mode.Riding: UpdateRide(controls, dt); break;
            case Mode.Crashed: UpdateCrash(controls, dt); break;
        }
    }

    /// <summary>Keeps the engine sound alive, also while the game is paused.</summary>
    public void UpdateAudio()
    {
        if (audio == null) return;
        // In the settings the engine keeps idling, so changes to its volume can be heard.
        float volume = Paused ? (menu.ShowsSettings ? 0.35f : 0f) : Mode switch { Mode.Riding => 1f, Mode.Title => 0.35f, _ => 0f };
        audio.Apply(settings);
        audio.SetRide(bike.Rpm, bike.Throttle, MathF.Min(bike.Speed / FastSpeed, 1.2f), volume, bike.Type.Tone);
        audio.Update();
    }

    void UpdateTitle(in Controls controls, float dt)
    {
        if (traffic.Track != Track) ShowRoad();
        if (settings.Night != shownNight) lightOn = shownNight = settings.Night;
        if (traffic.Density != Density) traffic.Reset(Track, new Obstacle(bike), Density);

        // The bike follows the traffic on its own behind the title.
        float gap = float.MaxValue, target = 27f;
        foreach (Vehicle v in traffic.Vehicles)
        {
            float g = (float)(v.S - bike.S) - v.HalfLength;
            if (v.Direction > 0 && g > 0f && g < gap && MathF.Abs(v.X - bike.X) < 2.2f) (gap, target) = (g, g < 22f ? v.Speed - 2f : 27f);
        }
        bike.Type = menu.ShownBike;
        bike.Speed = Util.Damp(bike.Speed, target, 1.5f, dt);
        // In the shop the camera needs some room between the bike and the guard rail. Nobody may leave their side of the road.
        float place = Track.LaneX(Track.TitleLane), room = bike.Type.IsBike ? Track.RailX - 4.1f : MathF.Max(Track.RailX - 4.4f, bike.HalfWidth + 0.15f);
        bike.X = Util.Damp(bike.X, Showroom ? MathF.Min(place, room) : place, 2.5f, dt);
        bool clothes = menu.ShowsRider || (menu.ShowsShop && menu.Section != ShopSection.Vehicles);
        TitleView view = menu.ShowsRider ? TitleView.Rider : !menu.ShowsShop ? (bike.Type.IsBike ? TitleView.Road : TitleView.WideRoad)
            : menu.Section switch
            {
                ShopSection.Suits => TitleView.Suit,
                ShopSection.Helmets => TitleView.Helmet,
                _ => bike.Type.IsBike ? TitleView.Shop : TitleView.WideShop,
            };
        titleView = titleView.Glide(view, dt);
        onRoof = bike.Type.IsBike ? 0f : Util.Damp(onRoof, clothes ? 1f : 0f, 4f, dt);
        double before = bike.S;
        bike.Update(0f, 0.35f, 0f, dt);
        particles.Update(dt);
        traffic.Update(new Obstacle(bike), 0f, dt);
        world.Update(Track, bike.S, (float)(bike.S - before), dt);
        if (!controls.Start) return;
        if (menu.ChoosingRoad) StartRun();
        else if (menu.ChoosingMode) menu.ChooseRoad();
        else menu.ChooseMode();
    }

    void UpdateRide(in Controls controls, float dt)
    {
        Vector2 mouse = controls.Look * (0.0024f * settings.MouseSensitivity);
        if (!Outside) UpdateLook(mouse, dt);
        float difficulty = 1f - MathF.Exp(-(float)score.Distance / 5000f);
        double before = bike.S;
        // The gearbox can be changed in the pause menu.
        bike.Manual = settings.ManualGears;
        int gear = bike.Gear;
        if (bike.Manual && controls.Shift != 0) bike.Shift(controls.Shift);
        sight = Util.Damp(sight, Util.Lerp(1f, FarSight, Math.Clamp((bike.Speed - FarSightFrom) / (FarSightAt - FarSightFrom), 0f, 1f)), 0.8f, dt);
        traffic.Sight = sight;
        if (bike.Type.HasCannon && (controls.Wheelie || controls.Fire) && cannon.Fire(bike, Muzzle)) audio?.Cannon();

        // Small steps, so nothing can pass through a car even at top speed.
        int steps = Math.Max(1, (int)MathF.Ceiling(dt * 120f - 0.01f));
        float step = dt / steps;
        for (int i = 0; i < steps && Mode == Mode.Riding; i++)
        {
            double s = bike.S;
            bike.Update(controls.Steer, controls.Throttle, controls.Brake, step, controls.Wheelie);
            score.Ride(bike.S - s, bike.Speed, step, bike.Wheelie);
            traffic.Update(new Obstacle(bike), difficulty, step);
            // She is only after those who are after points.
            if (score.Counts) tailgater.Update(bike, step);
            HandleContacts(step);
        }
        if (Outside) chase.Update(bike, traffic, mouse, dt);
        // The camera hangs over her roof when she tailgates, so without a mirror nobody would see her coming.
        bool chased = Outside && tailgater.Car is Vehicle granny && granny.Chase != ChaseState.Leave && granny.S < bike.S;
        mirrorShown = Math.Clamp(mirrorShown + (chased ? dt : -dt) * 4f, 0f, 1f);
        cannon.Update(dt);
        if (Mode == Mode.Riding) HandleOvertakes();
        if (bike.Manual && bike.Gear != gear) audio?.Shift(bike.Gear > gear);
        if (Dirt > 0f && bike.Speed > 6f && rng.NextSingle() < dt * 45f)
            particles.Dust(bike.S - bike.HalfLength + 0.2, bike.X + MathF.Sign(bike.X) * bike.Type.WheelX, bike.Speed);
        world.Update(Track, bike.S, (float)(bike.S - before), dt);
        particles.Update(dt);
    }

    /// <summary>
    /// How much of what slows down fast vehicles is below the wheels: 1 is deep gravel. A wide vehicle gets into it bit by
    /// bit, and it also picks up the dirt on the hard shoulder of the highway.
    /// </summary>
    float Dirt
    {
        get
        {
            float wheels = MathF.Abs(bike.X) + bike.Type.WheelX;
            if (bike.Type.IsBike) return wheels > Track.GravelX ? 1f : 0f;
            return MathF.Max(Math.Clamp((wheels - Track.GravelX) / 0.5f, 0f, 1f), 0.7f * Math.Clamp((wheels - Track.ShoulderX) / 0.5f, 0f, 1f));
        }
    }

    /// <summary>Where the shells leave the barrel of the tank.</summary>
    Vector3 Muzzle => Vector3.Transform(PoliteTank.Muzzle, BikeTransform());

    /// <summary>The cannon has blown something up.</summary>
    void Hit(Vehicle v)
    {
        speeches.RemoveAll(s => s.Speaker == v);
        audio?.Explosion(Math.Clamp((v.X - bike.X) * 0.1f, -0.6f, 0.6f), Math.Clamp(1f - (float)(v.S - bike.S) / 500f, 0.35f, 1f));
        if (Mode != Mode.Riding) return;
        bool granny = tailgater.Lose(v);
        score.Hit();
        hud.AddSign(granny ? "BINGO!" : ThankYous[(score.Hits - 1) % ThankYous.Length], score.Counts ? "+" + Score.HitPoints : "", SignStyle.Strong);
    }

    /// <param name="delta">How far the mouse has moved, in radians.</param>
    void UpdateLook(Vector2 delta, float dt)
    {
        look += delta;
        look.X = Math.Clamp(look.X, -2.7f, 2.7f);
        look.Y = Math.Clamp(look.Y, -0.8f, 0.7f);
        // Eyes return to the road by themselves once the mouse rests.
        lookIdle = delta.LengthSquared() > 0f ? 0f : lookIdle + dt;
        if (lookIdle > 1f) look *= MathF.Exp(-4f * dt);
    }

    void HandleContacts(float dt)
    {
        scrapePause -= dt;
        if (Dirt is > 0f and float dirt) bike.Gravel(dt, dirt);
        float limit = Track.RailX - bike.HalfWidth;
        if (MathF.Abs(bike.X) > limit)
        {
            float side = MathF.Sign(bike.X);
            bike.X = side * limit;
            Scrape(-side);
        }

        switch (traffic.Collide(bike, out Vehicle? other))
        {
            case Contact.Crash:
                Crash(other!);
                break;
            case Contact.Bump:
                bike.Wobble = 1f;
                LoseCombo("BONK");
                audio?.Boing(8f);
                tailgater.OnContact(other!);
                break;
            case Contact.Scrape:
                Scrape(bike.X < other!.X ? -1f : 1f);
                break;
        }
    }

    void Scrape(float direction)
    {
        if (scrapePause > 0f)
        {
            if (bike.SideSpeed * direction < 0f) bike.SideSpeed = 0f;
            return;
        }
        scrapePause = 0.4f;
        bike.Scrape(direction);
        LoseCombo("SCRAPE");
        particles.Sparks(bike.S + 0.4, bike.X - direction * bike.HalfWidth, 0.7f, bike.Speed, 26);
        audio?.Scrape(-direction * 0.6f);
    }

    void LoseCombo(string text)
    {
        if (score.Multiplier > 1) audio?.ComboLost();
        hud.AddSign(text, score.Multiplier > 1 ? "Combo lost" : "", SignStyle.Warning);
        score.LoseCombo();
    }

    void HandleOvertakes()
    {
        traffic.CollectOvertakes(bike, overtakes);
        foreach (var (vehicle, clearance) in overtakes)
        {
            float side = vehicle.X > bike.X ? 1f : -1f;
            float distance = MathF.Abs(vehicle.X - bike.X);
            bool oncoming = vehicle.Direction < 0;
            // Squeezing past somebody who has just made room is no feat.
            PassGrade grade = bike.Speed - vehicle.Speed > 3f && !vehicle.MadeRoom ? Score.Grade(clearance, bike.Speed) : PassGrade.None;
            if (grade == PassGrade.None)
            {
                if (distance < 6f) audio?.Pass(side * 0.7f, oncoming ? 0.55f : 0.3f * bike.Speed / FastSpeed);
                continue;
            }

            if (!score.Counts)
            {
                // No signs without points, but the drivers mind all the same.
                audio?.Pass(side * 0.7f, 0.55f);
                React(vehicle, grade, side);
                continue;
            }

            int points = score.NearMiss(grade, bike.Speed, oncoming, bike.Wheelie);
            var (text, style) = grade switch
            {
                PassGrade.Insane => ("INSANE", SignStyle.Strong),
                PassGrade.Tight => (oncoming ? "HEAD-ON" : "TIGHT", SignStyle.Normal),
                _ => (oncoming ? "ONCOMING" : "CLOSE", SignStyle.Normal),
            };
            if (modeTime - lastPassTime < 0.4f && side != lastPassSide)
            {
                points += score.NearMiss(PassGrade.Insane, bike.Speed, wheelie: bike.Wheelie);
                (text, style) = ("SANDWICH", SignStyle.Strong);
            }
            (lastPassTime, lastPassSide) = (modeTime, side);
            hud.AddSign(text, "+" + points, style);
            audio?.NearMiss(side * 0.7f, score.Multiplier);
            React(vehicle, grade, side);
        }
    }

    /// <summary>Drivers do not like close passes: they shake a fist, honk and shout.</summary>
    void React(Vehicle vehicle, PassGrade grade, float side)
    {
        bool silly = vehicle.Type.Class == VehicleClass.Silly;
        if (!silly && rng.NextSingle() > (grade == PassGrade.Close ? 0.5f : 0.8f)) return;
        vehicle.AngryTime = 2.6f;
        audio?.Horn(vehicle.Type.Horn, side * 0.6f, 0.55f, 0.92f + (vehicle.Paint - 3) * 0.03f);
        // One bubble per side at a time, otherwise nobody can read them.
        if (speeches.Exists(s => s.Side == side && s.Age < 0.7f)) return;
        Say(vehicle, vehicle.Type.Shouts[rng.Next(vehicle.Type.Shouts.Length)]);
    }

    void Say(Vehicle speaker, string text)
    {
        float side = speaker.X > bike.X + 0.5f ? 1f : -1f;
        speeches.RemoveAll(s => s.Side == side);
        speeches.Add(new Speech { Speaker = speaker, Text = text, Side = side });
    }

    void Honk(Vehicle v, float volume)
    {
        if (Mode == Mode.Riding) audio?.Horn(v.Type.Horn, 0f, volume, 1f + (v.Paint - 3) * 0.03f);
    }

    void Crash(Vehicle other)
    {
        (crashEye, crashView, crashFov) = (Eye, -Vector3.UnitZ, 70f);
        if (settings.ThirdPerson)
        {
            // Whoever is outside already goes on from there.
            Camera3D last = chase.View(bike, time);
            (crashEye, crashView, crashFov) = (last.Position, last.Target - last.Position, last.FovY);
        }
        // Cut to the outside straight away instead of flying through seats and roof while the car rolls over.
        else if (bike.Type.Class == BikeClass.Car) crashEye += new Vector3(bike.X > 0f ? -2.6f : 2.6f, 0.9f, 2.2f);
        crashShift = Vector3.Zero;
        cannon.Silence();
        crash = new CrashScene(bike, BikeTransform(), traffic, rng) { Thud = speed => audio?.Boing(speed) };
        bool granny = other == tailgater.Car;
        tailgater.Release();
        other.Wrecked = true;
        other.AngryTime = 6f;
        speeches.Clear();
        if (granny) Say(other, "BINGO!");
        particles.Burst(bike.S + 0.8, bike.X, other.Speed);
        audio?.Crash();
        audio?.Whistle();
        hud.ClearSigns();
        menu.Open();
        newRecord = EndRide();
        string[] quips = other.Direction < 0 ? HeadOnQuips : Quips;
        quip = other.Type.Quip ?? quips[rng.Next(quips.Length)];
        Mode = Mode.Crashed;
        modeTime = 0f;
    }

    void UpdateCrash(in Controls controls, float dt)
    {
        // Slow motion for the flight, then back to normal speed.
        float slow = dt * Util.Lerp(0.3f, 1f, Util.SmoothStep((modeTime - 1.5f) / 1.4f));
        int steps = Math.Max(1, (int)MathF.Ceiling(slow * 120f - 0.01f));
        double before = crash!.RiderS;
        for (int i = 0; i < steps; i++)
        {
            crash.Update(slow / steps);
            traffic.Update(new Obstacle(crash.RiderS, crash.RiderPosition.X, crash.RiderSpeed), 0f, slow / steps);
        }
        if (crash.WreckSliding && rng.NextSingle() < 0.6f)
            particles.Sparks(bike.S - crash.WreckPosition.Z, crash.WreckPosition.X, 0.15f, 6f, 2);
        cannon.Update(slow);
        particles.Update(slow);
        world.Update(Track, crash.RiderS, (float)(crash.RiderS - before), slow);
        if (controls.Start && modeTime > 0.4f) StartRun();
    }

    /// <summary>In a wheelie the bike stands up around its rear axle, so the rear wheel stays exactly on the road.</summary>
    Matrix4x4 BikeTransform() =>
        Matrix4x4.CreateRotationX(bike.LiftAngle, bike.Type.RearAxle)
        * Matrix4x4.CreateRotationX(bike.Pitch * (1f - bike.Lift))
        * Matrix4x4.CreateRotationZ(-bike.Roll + bike.WobbleAngle)
        * Matrix4x4.CreateRotationY(-bike.Heading * 0.7f)
        * Matrix4x4.CreateTranslation(bike.X, 0, 0);

    /// <summary>Where the rider's eyes are. In a wheelie the rider stretches to look over the handlebar.</summary>
    Vector3 Eye => Vector3.Transform(bike.Type.Eye + new Vector3(0, 0.3f * bike.Lift, 0), BikeTransform());

    /// <summary>Films the road behind for the mirrors. Has to happen before the frame itself is drawn.</summary>
    public void DrawMirrors()
    {
        if (Mode != Mode.Riding) return;
        // The camera leans with the bike, just like the mirrors do. In a wheelie they look down a little.
        Vector3 up = Vector3.Transform(Vector3.UnitY, Matrix4x4.CreateRotationZ(-bike.Roll));
        var position = new Vector3(bike.X, MathF.Max(1.5f, bike.Type.Height), bike.HalfLength - 0.1f);
        Camera3D camera = Camera(position, position + new Vector3(0, -0.035f - 0.2f * bike.LiftAngle, 1f), up, 26f);

        Raylib.BeginTextureMode(rearView);
        Raylib.ClearBackground(Lighting.Horizon);
        renderer.Begin(camera, Track.Bend(bike.S), Lighting, headlight: null);
        world.Draw(renderer, Track, Lighting, bike.S, position, 1f, lampZ: null);
        traffic.Draw(renderer, bike.S, settings.Night);
        cannon.Draw(renderer, bike.S, position);
        particles.Draw(renderer, bike.S);
        renderer.BeginGlow();
        traffic.DrawLights(renderer, bike.S, settings.Night, 1f);
        renderer.EndGlow();
        renderer.End();
        Raylib.EndTextureMode();
    }

    /// <summary>Draws the whole picture. Menus also react to the player's input while they are being drawn.</summary>
    public void Draw(int width, int height, in MenuInput input = default)
    {
        Raylib.ClearBackground(Lighting.Horizon);
        double origin = Mode == Mode.Crashed ? crash!.RiderS : bike.S;
        Camera3D camera = Mode switch
        {
            Mode.Riding => Outside ? chase.View(bike, time) : RiderCamera(),
            Mode.Crashed => CrashCamera(),
            _ => TitleCamera(),
        };
        cameraPosition = camera.Position;

        // Two lamps make one beam from the middle.
        Matrix4x4 bikePlace = Mode == Mode.Crashed ? WreckTransform(origin) : BikeTransform();
        Headlight lamp = Headlight.Of(bikePlace, bike.Type.Lamp with { X = 0f });
        // In a wheelie the beam rises less than the bike, otherwise the road would be black at night.
        if (Mode == Mode.Riding) lamp = lamp with { Forward = Vector3.Transform(lamp.Forward, Matrix4x4.CreateFromAxisAngle(lamp.Right, -0.8f * bike.LiftAngle)) };
        bool filming = (Mode == Mode.Crashed || Showroom) && settings.Night;
        renderer.Begin(camera, Track.Bend(origin), Lighting, filming ? Headlight.Of(camera) : lightOn ? lamp : null, sight);
        Vector3 view = Vector3.Normalize(camera.Target - camera.Position);
        world.Draw(renderer, Track, Lighting, origin, cameraPosition, view.Z, lightOn && settings.Night ? Outside ? lamp.Position.Z : cameraPosition.Z : null, sight);
        traffic.Draw(renderer, origin, settings.Night);
        DrawBike(origin);
        cannon.Draw(renderer, origin, cameraPosition);
        particles.Draw(renderer, origin);
        renderer.BeginGlow();
        traffic.DrawLights(renderer, origin, settings.Night, view.Z);
        cannon.DrawLights(renderer, origin);
        float glare = Vector3.Dot(Vector3.Normalize(cameraPosition - lamp.Position), lamp.Forward);
        if (lightOn && (Mode != Mode.Riding || Outside) && glare > 0f)
            foreach (int side in bike.Type.Lamp.X == 0f ? (int[])[1] : Util.Sides)
                renderer.Halo(Vector3.Transform(MeshBuilder.Mirror(bike.Type.Lamp, side), bikePlace), 1.1f * glare, new(255, 240, 200, 255));
        renderer.EndGlow();
        renderer.End();

        ui.Begin(width, height);
        if (Mode == Mode.Title || Paused)
        {
            Execute(menu.Draw(Paused ? score : null, score.Counts || !Paused ? HighScore.Value : 0, input));
            return;
        }
        if (Outside && mirrorShown > 0f) hud.DrawMirror(rearView.Texture, mirrorShown);
        foreach (Speech s in speeches) DrawSpeech(s, camera, view, origin, width, height);
        long best = score.Counts ? HighScore.Value : 0;
        if (Mode == Mode.Riding) hud.DrawRide(score, best, bike, lightOn, cannon.Loaded, Math.Clamp(6f - modeTime, 0f, 1f));
        else if (modeTime > ResultsDelay)
            Execute(menu.Results(score, best, newRecord, quip, (modeTime - ResultsDelay) / 0.35f, input));
    }

    Matrix4x4 WreckTransform(double origin) => crash!.WreckTransform * Matrix4x4.CreateTranslation(0, 0, crash.OffsetTo(origin));

    void DrawSpeech(Speech s, Camera3D camera, Vector3 view, double origin, int width, int height)
    {
        Vehicle v = s.Speaker;
        var head = new Vector3(v.X, v.Type.Height + 0.15f, -(float)(v.S - origin));
        // Seen from high up, the bubble of a driver at the lower edge would hang in the middle of the player's own vehicle.
        bool inMirror = Outside && v == tailgater.Car && mirrorShown > 0f && view.Z < 0f;
        if (!inMirror && Vector3.Dot(head - camera.Position, view) > 1f)
        {
            Vector2 p = Raylib.GetWorldToScreenEx(head, camera, width, height);
            if (p.X > 0 && p.X < width && p.Y > 0 && p.Y < height)
            {
                hud.DrawSpeech(s.Text, p, p - new Vector2(0, height * 0.12f), s.Age, SpeechLife);
                return;
            }
        }
        if (Mode != Mode.Riding) return;
        if (Outside)
        {
            if (inMirror)
            {
                hud.DrawSpeech(s.Text, hud.MirrorFoot, hud.MirrorFoot + new Vector2(0, height * 0.11f), s.Age, SpeechLife);
                return;
            }
            // Out of sight: the bubble waits at the edge of the picture where the driver has left it. For those who look ahead
            // or back that is always the side of the pass, for the others it depends on what is in front and what behind.
            Vector3 right = Vector3.Normalize(Vector3.Cross(view, camera.Up));
            bool along = MathF.Abs(right.X) > 0.7f;
            float edge = (along ? s.Side * right.X : Vector3.Dot(head - camera.Position, right)) < 0f ? 0f : width;
            // Two drivers may be at the same edge then.
            float y = height * (along || s.Side > 0f ? 0.62f : 0.5f);
            hud.DrawSpeech(s.Text, new Vector2(edge, y + height * 0.1f), new Vector2(edge, y), s.Age, SpeechLife);
            return;
        }
        // Out of sight behind the player: the bubble comes out of the mirror on that side.
        var mirror = new Vector2(width * (0.5f + s.Side * 0.2f), height * 0.52f);
        if (!bike.Type.IsBike)
        {
            // Whoever looks over the shoulder has the mirrors behind the eyes, where they have no place on the screen.
            Vector3 glass = BikeModel.Mirror(BikeTransform(), s.Side < 0f ? -1 : 1);
            if (Vector3.Dot(glass - camera.Position, view) > 0.1f) mirror = Raylib.GetWorldToScreenEx(glass, camera, width, height);
        }
        hud.DrawSpeech(s.Text, mirror, new Vector2(width * (0.5f + s.Side * 0.33f), height * 0.37f), s.Age, SpeechLife);
    }

    void DrawBike(double origin)
    {
        if (Mode == Mode.Crashed)
        {
            Matrix4x4 shift = Matrix4x4.CreateTranslation(0, 0, crash!.OffsetTo(origin));
            BikeModel.Draw(renderer, WreckTransform(origin), new BikeState(0.3f, 0f, 0f, 0, lightOn));
            for (int i = 0; i < joints.Length; i++) joints[i] = Vector3.Transform(crash.Joints[i], shift);
            riderModel.Draw(renderer, joints, Outfit);
            // The rider has just left the car through the window.
            if (bike.Type.IsBike) BikeModel.DrawGlass(renderer, WreckTransform(origin));
            return;
        }

        Matrix4x4 transform = BikeTransform();
        var state = new BikeState(bike.Steer * 0.12f + bike.WobbleAngle * 1.5f, bike.Speed, bike.Rpm, bike.Gear, lightOn, cannon.Recoil);
        // Seen from above, a bike on its rear wheel is shorter.
        Matrix4x4 shorter = Matrix4x4.CreateScale(1f, 1f, MathF.Cos(bike.LiftAngle), bike.Type.RearAxle with { Y = 0f });
        renderer.Draw(shadows[(int)bike.Type.Kind], shorter * Matrix4x4.CreateRotationY(-bike.Heading * 0.7f) * Matrix4x4.CreateTranslation(bike.X, 0, 0));
        BikeModel.Draw(renderer, transform, state, Mode == Mode.Riding ? rearView.Texture : null);
        bool inside = Mode == Mode.Riding && !Outside;
        if (inside) riderModel.DrawArms(renderer, BikeModel.Arms(transform, state.Steer), Outfit);
        else
        {
            Rider.Pose(bike.Type, transform, joints, Outside ? 0f : Util.SmoothStep(onRoof));
            // The hands stay on the handlebar when it turns.
            if (Outside)
                foreach (int hand in (int[])[Rider.HandL, Rider.HandR])
                    joints[hand] = Vector3.Transform(BikeModel.Turned(bike.Type.Pose[hand], state.Steer), transform);
            riderModel.Draw(renderer, joints, Outfit);
        }
        // Clean windows cannot be seen from inside.
        if (!inside || bike.Type.IsBike) BikeModel.DrawGlass(renderer, transform);
    }

    static Mesh BuildShadow(BikeType type)
    {
        var b = new MeshBuilder();
        const float y = 0.045f;
        var (x, z) = type.IsBike ? (0.26f, 1.05f) : (type.HalfWidth + 0.04f, type.HalfLength + 0.05f);
        b.Quad(new(-x, y, z), new(x, y, z), new(x, y, -z), new(-x, y, -z), Palette.Shadow);
        return b.Build();
    }

    Camera3D RiderCamera()
    {
        // Nothing gets wider or shakier any more beyond 500 km/h.
        float ratio = MathF.Min(bike.Speed / FastSpeed, 2f), usual = MathF.Min(ratio, 1f), beyond = ratio - usual;
        Vector3 eye = Eye;
        float shake = 0.0015f + 0.006f * usual * usual + 0.005f * beyond + 0.02f * bike.Wobble;
        eye += new Vector3(MathF.Sin(time * 47f), MathF.Sin(time * 61f + 1f), 0) * shake;

        float roll = -bike.Roll * 0.62f + bike.WobbleAngle * 0.7f;
        Matrix4x4 rotation = Matrix4x4.CreateRotationX(-0.07f - look.Y + bike.Pitch * 0.6f + bike.LiftAngle * 0.2f)
            * Matrix4x4.CreateRotationY(-look.X - bike.Heading * 0.35f)
            * Matrix4x4.CreateRotationZ(roll);
        return Camera(eye, eye + Vector3.Transform(-Vector3.UnitZ, rotation), Vector3.Transform(Vector3.UnitY, rotation),
            64f + bike.Type.ViewGrowth * (20f * MathF.Pow(usual, 1.6f) + 13f * beyond));
    }

    Camera3D CrashCamera()
    {
        Vector3 rider = crash!.RiderPosition;
        rider.Z += crash.OffsetTo(crash.RiderS);
        float side = rider.X > 0f ? -1f : 1f, angle = 0.75f + modeTime * 0.16f;
        var outside = new Vector3(rider.X + side * MathF.Sin(angle) * 6.2f, 2.3f + MathF.Max(0f, rider.Y - 1f) * 0.6f, MathF.Cos(angle) * 6.2f);
        foreach (Vehicle v in traffic.Vehicles)
        {
            // Look over vehicles instead of standing inside them.
            float dz = outside.Z + (float)(v.S - crash.RiderS);
            if (MathF.Abs(dz) < v.HalfLength + 0.8f && MathF.Abs(outside.X - v.X) < v.HalfWidth + 0.8f)
                outside.Y = MathF.Max(outside.Y, v.Type.Height + 1.2f);
        }
        // A bike is easy to look past, a car or a tank is not.
        Vector3 wreck = crash.WreckPosition + new Vector3(0, 0, crash.OffsetTo(crash.RiderS));
        if (!bike.Type.IsBike && Vector2.Distance(new(wreck.X, wreck.Z), new(outside.X, outside.Z)) < bike.HalfLength + 1.2f)
            outside.Y = MathF.Max(outside.Y, wreck.Y + 3f);

        float blend = Util.SmoothStep(modeTime / 0.45f);
        Vector3 eye = crashEye with { Z = crashEye.Z + crash.OffsetTo(crash.RiderS) };
        Vector3 position = Vector3.Lerp(eye, outside, blend);
        if (modeTime > 0.45f) position = Util.Damp(cameraPosition - crashShift, outside, 9f, frameTime);
        Vector3 target = Vector3.Lerp(eye + crashView * 6f, rider + new Vector3(0, 0.15f, 0), blend);
        // Make room for the results on the left.
        Vector3 left = Vector3.Normalize(Vector3.Cross(position - target, Vector3.UnitY));
        crashShift = left * (1.7f * Util.SmoothStep((modeTime - 1.1f) / 0.9f));
        return Camera(position + crashShift, target + crashShift, Vector3.UnitY, Util.Lerp(crashFov, 52f, blend));
    }

    /// <summary>Films from the hard shoulder, so no car can drive through the camera.</summary>
    Camera3D TitleCamera()
    {
        TitleView view = titleView;
        float angle = view.Angle + MathF.Sin(time * 0.25f) * view.Swing;
        var target = new Vector3(bike.X, view.TargetHeight, -0.2f);
        var offset = new Vector3(MathF.Sin(angle) * view.Distance, view.Above, MathF.Cos(angle) * view.Distance);
        if (!bike.Type.IsBike)
        {
            // Up to the rider on the roof, and never into the bushes behind the guard rail.
            Vector3 up = bike.Type.RoofPose![Rider.Neck] - BikeType.Of(BikeKind.Cc600).Pose[Rider.Neck];
            target += up * Util.SmoothStep(onRoof);
            offset.X = MathF.Min(offset.X, Track.RailX + 0.6f - bike.X);
        }
        Vector3 left = Vector3.Normalize(Vector3.Cross(offset, Vector3.UnitY)) * view.Shift;
        return Camera(target + offset + left, target + left, Vector3.UnitY, 50f);
    }

    /// <param name="Angle">0 is behind the bike, a quarter turn is right next to it.</param>
    /// <param name="Swing">How far the camera moves to and fro around that angle.</param>
    /// <param name="Above">How much higher than its target the camera is.</param>
    /// <param name="Shift">Moves the picture to the right, where the menu does not cover it.</param>
    readonly record struct TitleView(float Angle, float Swing, float Distance, float Above, float TargetHeight, float Shift)
    {
        public static readonly TitleView Road = new(0.5f, 0.35f, 4.4f, 0.7f, 1.2f, 1.15f);
        public static readonly TitleView Shop = new(1.6f, 0.85f, 3.5f, 0.35f, 0.72f, 0.95f);
        /// <summary>The same for the car and the tank, which need more room. The shop shows them from the front.</summary>
        public static readonly TitleView WideRoad = new(0.44f, 0.2f, 8.2f, 1.2f, 1.35f, 2.05f);
        public static readonly TitleView WideShop = new(2.45f, 0.3f, 6.4f, 0.95f, 0.95f, 1.65f);
        public static readonly TitleView Rider = new(1.9f, 0.6f, 2.75f, 0.3f, 1.08f, 0.8f);
        /// <summary>From the back, where the hump is, round to the front.</summary>
        public static readonly TitleView Suit = new(1.35f, 1.0f, 2.7f, 0.35f, 1.02f, 0.78f);
        public static readonly TitleView Helmet = new(1.8f, 1.05f, 1.55f, 0.24f, 1.4f, 0.46f);

        public TitleView Glide(TitleView to, float dt)
        {
            const float rate = 3.5f;
            return new(Util.Damp(Angle, to.Angle, rate, dt), Util.Damp(Swing, to.Swing, rate, dt), Util.Damp(Distance, to.Distance, rate, dt),
                Util.Damp(Above, to.Above, rate, dt), Util.Damp(TargetHeight, to.TargetHeight, rate, dt), Util.Damp(Shift, to.Shift, rate, dt));
        }
    }

    static Camera3D Camera(Vector3 position, Vector3 target, Vector3 up, float fov) =>
        new() { Position = position, Target = target, Up = up, FovY = fov, Projection = CameraProjection.Perspective };
}
