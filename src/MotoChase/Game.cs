using System.Numerics;
using Raylib_cs;

namespace MotoChase;

/// <summary>What the player wants to do this frame.</summary>
/// <param name="Light">The light switch was pressed.</param>
/// <param name="Shift">+1 to shift up, -1 to shift down; only used by the manual gearbox.</param>
/// <param name="Wheelie">The key for the wheelie is held. In the tank and in the jet it fires.</param>
/// <param name="Fire">Another way to fire: the left mouse button is held.</param>
/// <param name="View">The key that changes between first and third person was pressed.</param>
/// <param name="Climb">Only for the jet: +1 as long as the key for shifting up is held, -1 for the other one.</param>
readonly record struct Controls(
    float Steer, float Throttle, float Brake, Vector2 Look, bool Start, bool Light = false, int Shift = 0, bool Wheelie = false, bool Fire = false,
    bool View = false, float Climb = 0f);

enum Mode { Title, Riding, Crashed }

sealed partial class Game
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
    readonly BikeModel[] bikeModels;
    readonly RiderModel riderModel = new();
    /// <summary>What can be seen next to the menu on the title.</summary>
    readonly Showroom showroom = new();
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
    readonly RideView ride = new();
    readonly RideDetails details = new();
    readonly ChaseCamera chase;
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
    bool newRecord, paidOut, lightOn;
    string quip = "";

    Track Track => Track.Of(settings.Track, Flying);
    Lighting Lighting => Lighting.Of(Track, settings.Night);
    /// <summary>What the traffic needs to know about free roam; null in the classic mode.</summary>
    TrafficDensity? Density => settings.FreeRoam ? settings.Density : null;
    /// <summary>True while the player watches the ride from outside.</summary>
    bool Outside => Mode == Mode.Riding && settings.ThirdPerson;
    HighScore HighScore => HighScoreOf(settings.Track, settings.Night);
    Outfit Outfit => new(garage.Look, garage.Suit.Kind, garage.Helmet.Kind);
    BikeModel BikeModel => ModelOf(bike.Type);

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
        bikeModels = [.. BikeType.All.Select(type => new BikeModel(type, garage.PaintOf(type)))];
        this.audio = audio;
        hud = new Hud(ui, settings);
        menu = new Menu(ui, settings, garage)
        {
            Best = (road, night) => HighScoreOf(road, night).Value,
            VolumeChanged = () => audio?.Horn(HornSound.Car, 0f, 0.55f, 1f),
            Bought = () => audio?.Purchase(),
        };
        // The highway by day was there first, so its file has no name of its own.
        highScores = [.. Track.All.SelectMany(road => (string[])[road.Kind == TrackKind.Highway ? "" : $"-{road.Id}-day", $"-{road.Id}-night"]).Select(road => new HighScore(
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
        chase = new ChaseCamera(ride);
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
        // Nobody rides it, but its engine can be heard in the settings.
        bike = new Bike { Type = garage.Bike, Speed = 25f, Rpm = 0.5f, Throttle = 0.35f };
        menu.Open();
    }

    HighScore HighScoreOf(TrackKind road, bool night) => highScores[(int)road * 2 + (night ? 1 : 0)];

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
            case MenuCommand.ChangeRide:
                ShowTitle();
                menu.ChooseRide();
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
        score = new Score(counts: !settings.FreeRoam, Track.MinPassSpeed);
        crash = null;
        look = Vector2.Zero;
        scrapePause = 0f;
        lastPassTime = -10f;
        newRecord = paidOut = false;
        cannon.Reset();
        particles.Clear();
        hud.ClearSigns();
        hud.Bend.Clear();
        speeches.Clear();
        traffic.Sight = sight = 1f;
        mirrorShown = 0f;
        if (Flying) TakeOff();
        else traffic.Reset(Track, new Obstacle(bike), Density);
        tailgater.Reset();
        ride.Reset();
        details.Reset(bike);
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
        if (!lightOn || Flying) return;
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
        if (controls.Light && Mode == Mode.Riding) SwitchLight();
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
        // The menus are quiet. Only in the settings the engine idles, so changes to its volume can be heard.
        float volume = Paused || Mode == Mode.Title ? (menu.ShowsSettings ? 0.35f : 0f) : Mode == Mode.Riding ? 1f : 0f;
        audio.Apply(settings);
        audio.SetRide(bike.Rpm, bike.Throttle, MathF.Min(bike.Speed / bike.Type.FastSpeed, 1.2f), volume, bike.Type.Tone);
        audio.SetSqueal(Mode == Mode.Riding && !Paused ? bike.Squeal : 0f);
        audio.Update();
    }

    void UpdateTitle(in Controls controls, float dt)
    {
        showroom.Update(menu.Turned, dt);
        bike.Type = garage.Bike;
        if (!controls.Start) return;
        if (menu.ChoosingRide) StartRun();
        else menu.ChooseRide();
    }

    void UpdateRide(in Controls controls, float dt)
    {
        if (Flying)
        {
            UpdateFlight(controls, dt);
            return;
        }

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
            bike.Update(controls.Steer, controls.Throttle, controls.Brake, step, controls.Wheelie, Track.Curvature(bike.S), Track.Grip, Track.Mercy, Track.RailX);
            score.Ride(bike.S - s, bike.Speed, step, bike.Wheelie);
            traffic.Update(new Obstacle(bike), difficulty, step);
            // She is only after those who are after points.
            if (score.Counts) tailgater.Update(bike, step);
            HandleContacts(step);
        }
        ride.Update(bike, Track, dt);
        details.Update(bike, score, dt);
        details.Watch(bike, traffic);
        if (Outside) chase.Update(bike, traffic, mouse, dt);
        // The camera hangs over her roof when she tailgates, so without a mirror nobody would see her coming.
        bool chased = Outside && tailgater.Car is Vehicle granny && granny.Chase != ChaseState.Leave && granny.S < bike.S;
        mirrorShown = Math.Clamp(mirrorShown + (chased ? dt : -dt) * 4f, 0f, 1f);
        cannon.Update(dt);
        (details.Loaded, details.Hits) = (cannon.Loaded, score.Hits);
        if (Mode == Mode.Riding) HandleOvertakes();
        if (bike.Manual && bike.Gear != gear) audio?.Shift(bike.Gear > gear);
        if (Dirt > 0f && bike.Speed > 6f && rng.NextSingle() < dt * 45f)
            particles.Dust(bike.S - bike.HalfLength + 0.2, bike.X + MathF.Sign(bike.X) * bike.Type.WheelX, bike.Speed);
        if (bike.Bend.Slide > 0.1f && bike.Speed > 6f && rng.NextSingle() < dt * 40f * bike.Bend.Slide)
            particles.Smoke(bike.S - bike.HalfLength + 0.3, bike.X + (rng.Next(2) * 2 - 1) * bike.Type.WheelX, bike.Speed * 0.3f, 0.17f);
        hud.Bend.Update(BendAhead.Find(bike, Track), dt);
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
            bike.Rub(direction);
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
        if (Flying) AirTraffic.CollectOvertakes(bike, overtakes);
        else traffic.CollectOvertakes(bike, overtakes);
        // For the jet, close is a bit further away, and speed is worth less.
        float closeness = bike.Type.Closeness, worth = bike.Speed * bike.Type.Worth;
        foreach (var (vehicle, clearance) in overtakes)
        {
            float side = vehicle.X > bike.X ? 1f : -1f;
            float distance = MathF.Max(MathF.Abs(vehicle.X - bike.X), MathF.Abs(vehicle.Y - bike.Y)) / closeness;
            bool oncoming = vehicle.Direction < 0;
            // Squeezing past somebody who has just made room is no feat.
            PassGrade grade = bike.Speed - vehicle.Speed > 3f && !vehicle.MadeRoom ? score.Grade(clearance / closeness, bike.Speed) : PassGrade.None;
            if (grade == PassGrade.None)
            {
                if (distance < 6f) audio?.Pass(side * 0.7f, oncoming ? 0.55f : 0.3f * bike.Speed / bike.Type.FastSpeed);
                continue;
            }

            if (!score.Counts)
            {
                // No signs without points, but the drivers mind all the same.
                audio?.Pass(side * 0.7f, 0.55f);
                React(vehicle, grade, side);
                continue;
            }

            int points = score.NearMiss(grade, worth, oncoming, bike.Wheelie);
            var (text, style) = grade switch
            {
                PassGrade.Insane => ("INSANE", SignStyle.Strong),
                PassGrade.Tight => (oncoming ? "HEAD-ON" : "TIGHT", SignStyle.Normal),
                _ => (oncoming ? "ONCOMING" : "CLOSE", SignStyle.Normal),
            };
            if (modeTime - lastPassTime < 0.4f && side != lastPassSide)
            {
                points += score.NearMiss(PassGrade.Insane, worth, wheelie: bike.Wheelie);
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
        luggage?.Silence();
        crash = new CrashScene(bike, BikeTransform(), traffic, rng) { Thud = speed => audio?.Boing(speed) };
        bool granny = other == tailgater.Car;
        tailgater.Release();
        other.Wrecked = true;
        other.AngryTime = 6f;
        speeches.Clear();
        if (granny) Say(other, "BINGO!");
        if (Flying) particles.Explosion(bike.S + 2, bike.X, bike.Y, 60f, 4f);
        else particles.Burst(bike.S + 0.8, bike.X, other.Speed);
        audio?.Crash();
        audio?.Whistle();
        hud.ClearSigns();
        menu.Open();
        newRecord = EndRide();
        string[] quips = Flying ? AirQuips : other.Direction < 0 ? HeadOnQuips : Quips;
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
        if (Flying) UpdateBailOut(slow, steps);
        else for (int i = 0; i < steps; i++)
        {
            crash.Update(slow / steps);
            traffic.Update(new Obstacle(crash.RiderS, crash.RiderPosition.X, crash.RiderSpeed), 0f, slow / steps);
        }
        if (crash.WreckSliding && rng.NextSingle() < 0.6f)
            particles.Sparks(bike.S - crash.WreckPosition.Z, crash.WreckPosition.X, 0.15f, 6f, 2);
        cannon.Update(slow);
        details.RunOut(slow);
        particles.Update(slow);
        world.Update(Track, crash.RiderS, (float)(crash.RiderS - before), slow);
        if (controls.Start && modeTime > 0.4f) StartRun();
    }

    /// <summary>In a wheelie the bike stands up around its rear axle, so the rear wheel stays exactly on the road.</summary>
    Matrix4x4 BikeTransform() => Flying ? flight.Place(bike) :
        Matrix4x4.CreateRotationX(bike.LiftAngle, bike.Type.RearAxle)
        * Matrix4x4.CreateRotationX(bike.Pitch * (1f - bike.Lift))
        * Matrix4x4.CreateRotationZ(-bike.Roll + bike.WobbleAngle)
        * Matrix4x4.CreateRotationY(-bike.Nose)
        * Matrix4x4.CreateTranslation(bike.X, 0, 0);

    /// <summary>Where the rider's eyes are. In a wheelie the rider stretches to look over the handlebar.</summary>
    Vector3 Eye => Vector3.Transform(bike.Type.Eye + new Vector3(0, 0.3f * bike.Lift, 0), BikeTransform());

    /// <summary>Films the road behind for the mirrors. Has to happen before the frame itself is drawn.</summary>
    public void DrawMirrors()
    {
        if (Mode != Mode.Riding) return;
        // The camera leans with the bike, just like the mirrors do. In a wheelie they look down a little.
        Vector3 up = Vector3.Transform(Vector3.UnitY, Matrix4x4.CreateRotationZ(-bike.Roll));
        var position = new Vector3(bike.X, bike.Y + MathF.Max(1.5f, bike.Type.Height), bike.HalfLength - 0.1f);
        renderer.Follow(Track, bike.S);
        // In a hairpin they show where the road comes from, not the slope beside it.
        Camera3D camera = renderer.Path.Place(Camera(position, position + new Vector3(0, -0.035f - 0.2f * bike.LiftAngle, 1f), up, 26f), 9f);

        Raylib.BeginTextureMode(rearView);
        Raylib.ClearBackground(Lighting.Horizon);
        float far = Flying ? MirrorSightFromAbove : 1f;
        renderer.Begin(camera, Track, bike.S, Lighting, headlight: null, far);
        world.Draw(renderer, Track, Lighting, bike.S, position, 1f, lampZ: null, far);
        if (Flying) AirTraffic.Draw(renderer, bike.S, settings.Night, position, 1f);
        traffic.Draw(renderer, bike.S, settings.Night);
        cannon.Draw(renderer, bike.S, position);
        if (Flying) Luggage.Wrecks.Draw(renderer, bike.S, position);
        particles.Draw(renderer, bike.S);
        renderer.BeginGlow();
        if (Flying) AirTraffic.DrawLights(renderer, bike.S, settings.Night);
        if (Flying) Luggage.Wrecks.DrawLights(renderer, bike.S, settings.Night);
        traffic.DrawLights(renderer, bike.S, settings.Night);
        renderer.EndGlow();
        renderer.End();
        Raylib.EndTextureMode();
    }

    /// <summary>Draws the whole picture. Menus also react to the player's input while they are being drawn.</summary>
    public void Draw(int width, int height, in MenuInput input = default)
    {
        if (Mode == Mode.Title)
        {
            DrawTitle(width, height, input);
            return;
        }
        Raylib.ClearBackground(Lighting.Horizon);
        double origin = Mode == Mode.Crashed ? crash!.RiderS : bike.S;
        Camera3D camera = Mode == Mode.Crashed ? Flying ? BailOutCamera() : CrashCamera() : Outside ? chase.View(bike, time) : Flying ? PilotCamera() : RiderCamera();
        // Remembered as if the road was straight. From here on the camera is where the road really goes.
        cameraPosition = camera.Position;
        renderer.Follow(Track, origin);
        if (Outside) camera = renderer.Path.Place(camera, chase.Reach);
        else if (Mode != Mode.Riding) camera = renderer.Path.Place(camera, 4f);

        // Two lamps make one beam from the middle.
        Matrix4x4 bikePlace = Mode == Mode.Crashed ? WreckTransform(origin) : BikeTransform();
        Headlight lamp = Headlight.Of(bikePlace, bike.Type.Lamp with { X = 0f });
        // In a wheelie the beam rises less than the bike, otherwise the road would be black at night.
        if (Mode == Mode.Riding) lamp = lamp with { Forward = Vector3.Transform(lamp.Forward, Matrix4x4.CreateFromAxisAngle(lamp.Right, -0.8f * bike.LiftAngle)) };
        // It also looks a little into the bend, otherwise it would only show the trees on the outside.
        var aim = Matrix4x4.CreateRotationY(-0.7f * ride.Gaze);
        if (Mode == Mode.Riding) lamp = lamp with { Forward = Vector3.Transform(lamp.Forward, aim), Right = Vector3.Transform(lamp.Right, aim) };
        bool filming = Mode == Mode.Crashed && settings.Night;
        renderer.Begin(camera, Track, origin, Lighting, filming ? Headlight.Of(camera) : lightOn ? lamp : null, sight);
        Vector3 view = Vector3.Normalize(camera.Target - camera.Position);
        world.Draw(renderer, Track, Lighting, origin, camera.Position, view.Z, lightOn && settings.Night ? Outside ? lamp.Position.Z : cameraPosition.Z : null, sight);
        traffic.Draw(renderer, origin, settings.Night);
        if (Flying) AirTraffic.Draw(renderer, origin, settings.Night, cameraPosition, view.Z);
        DrawBike(origin);
        renderer.EndRigid();
        crash?.DrawChute(renderer, origin);
        cannon.Draw(renderer, origin, camera.Position);
        if (Flying) Luggage.Draw(renderer, origin, cameraPosition, garage.PaintOf(bike.Type));
        particles.Draw(renderer, origin);
        renderer.BeginGlow();
        traffic.DrawLights(renderer, origin, settings.Night);
        cannon.DrawLights(renderer, origin);
        float glare = Vector3.Dot(Vector3.Normalize(cameraPosition - lamp.Position), lamp.Forward);
        if (lightOn && (Mode != Mode.Riding || Outside) && glare > 0f)
            foreach (int side in bike.Type.Lamp.X == 0f ? (int[])[1] : Util.Sides)
                renderer.Halo(Vector3.Transform(MeshBuilder.Mirror(bike.Type.Lamp, side), bikePlace), 1.1f * glare, new(255, 240, 200, 255));
        if (Mode == Mode.Riding && Outside && settings.Night && bike.Brake > 0.05f) BikeModel.DrawBrakeGlow(renderer, bikePlace);
        if (Flying) DrawFlightLights(origin);
        renderer.EndGlow();
        renderer.End();

        ui.Begin(width, height);
        if (Paused)
        {
            Execute(menu.Draw(score, input));
            return;
        }
        if (Outside && mirrorShown > 0f) hud.DrawMirror(rearView.Texture, mirrorShown);
        if (Flying && Mode == Mode.Riding) MarkAircraft(camera, view, origin, width, height);
        foreach (Speech s in speeches) DrawSpeech(s, camera, view, origin, width, height);
        long best = score.Counts ? HighScore.Value : 0;
        if (Mode == Mode.Riding && Flying) hud.DrawFlight(score, best, bike, lightOn, Math.Clamp(8f - modeTime, 0f, 1f));
        else if (Mode == Mode.Riding) hud.DrawRide(score, best, bike, lightOn, cannon.Loaded, Math.Clamp(6f - modeTime, 0f, 1f));
        else if (modeTime > ResultsDelay)
            Execute(menu.Results(score, newRecord, quip, (modeTime - ResultsDelay) / 0.35f, input));
    }

    /// <summary>The title has no road any more: only the menu, and the showroom where the menu leaves room for it.</summary>
    void DrawTitle(int width, int height, in MenuInput input)
    {
        Raylib.ClearBackground(Ui.Black);
        ui.Begin(width, height);
        BikeType type = menu.ShownBike;
        showroom.Draw(renderer, ui, menu.Exhibit, menu.Room, type, ModelOf(type), riderModel,
            new Outfit(garage.Look, menu.ShownSuit.Kind, menu.ShownHelmet.Kind));
        Execute(menu.Draw(ride: null, input));
    }

    /// <summary>The model of a vehicle in the colours the player has chosen for it.</summary>
    BikeModel ModelOf(BikeType type)
    {
        BikeModel model = bikeModels[(int)type.Kind];
        model.Paint(garage.PaintOf(type));
        return model;
    }

    Matrix4x4 WreckTransform(double origin) => crash!.WreckTransform * Matrix4x4.CreateTranslation(0, 0, crash.OffsetTo(origin));

    void DrawSpeech(Speech s, Camera3D camera, Vector3 view, double origin, int width, int height)
    {
        Vehicle v = s.Speaker;
        Vector3 head = renderer.Path.Place(new(v.X, v.Y + v.Type.Height + 0.15f, -(float)(v.S - origin)));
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
            renderer.BeginRigid(renderer.Path.Stand(WreckTransform(origin).Translation));
            BikeModel.Draw(renderer, WreckTransform(origin), new BikeState(0.3f, 0f, 0f, 0, lightOn, Flying: Flying, Rolled: details.Rolled, Live: details));
            renderer.EndRigid();
            for (int i = 0; i < joints.Length; i++) joints[i] = Vector3.Transform(crash.Joints[i], shift);
            riderModel.Draw(renderer, joints, Outfit);
            // The rider has just left the car through the window.
            if (bike.Type.IsBike) BikeModel.DrawGlass(renderer, WreckTransform(origin));
            return;
        }

        // Here the picture and the road are the same.
        renderer.BeginRigid(Matrix4x4.Identity);

        Matrix4x4 transform = BikeTransform();
        var state = new BikeState(bike.Bars, bike.Speed, bike.Rpm, bike.Gear, lightOn, cannon.Recoil, Flying,
            Flying ? MathF.Max(0f, bike.Throttle * (0.75f + 0.25f * bike.Speed / bike.Type.TopSpeed) * (1f + 0.07f * MathF.Sin(time * 71f)) - 0.02f) : 0f, bike.Lean,
            Flying ? Luggage.Rack(-1) : 1f, Flying ? Luggage.Rack(1) : 1f, details.Rolled, bike.Brake, bike.Throttle, details);
        // Seen from above, a bike on its rear wheel is shorter.
        Matrix4x4 shorter = Matrix4x4.CreateScale(1f, 1f, MathF.Cos(bike.LiftAngle), bike.Type.RearAxle with { Y = 0f });
        renderer.Draw(shadows[(int)bike.Type.Kind], shorter * Matrix4x4.CreateRotationY(-bike.Nose) * Matrix4x4.CreateTranslation(bike.X, 0, 0));
        BikeModel.Draw(renderer, transform, state, rearView.Texture);
        if (!Outside) riderModel.DrawArms(renderer, BikeModel.Arms(transform, state.Steer), Outfit);
        else
        {
            Rider.Pose(bike.Type, transform, joints);
            // The hands stay on the handlebar when it turns.
            foreach (int hand in (int[])[Rider.HandL, Rider.HandR])
                joints[hand] = Vector3.Transform(BikeModel.Turned(bike.Type.Pose[hand], state.Steer), transform);
            riderModel.Draw(renderer, joints, Outfit);
        }
        // Clean windows cannot be seen from inside.
        if (Outside || bike.Type.IsBike) BikeModel.DrawGlass(renderer, transform);
    }

    static Mesh BuildShadow(BikeType type)
    {
        var b = new MeshBuilder();
        const float y = 0.045f;
        if (type.Flies) return FighterJet.BuildShadow();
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

        // In a car the horizon tilts only a little, and not together with the body.
        float roll = (bike.Type.IsBike ? -0.42f : -0.07f) * ride.Tilt + bike.WobbleAngle * 0.7f;
        Matrix4x4 rotation = Matrix4x4.CreateRotationX(-0.07f - look.Y + bike.Pitch * 0.6f + bike.LiftAngle * 0.2f)
            * Matrix4x4.CreateRotationY(-look.X - bike.Nose * 0.5f - ride.Gaze * 0.8f)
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

    static Camera3D Camera(Vector3 position, Vector3 target, Vector3 up, float fov) =>
        new() { Position = position, Target = target, Up = up, FovY = fov, Projection = CameraProjection.Perspective };
}
