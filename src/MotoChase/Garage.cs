using System.Globalization;

namespace MotoChase;

/// <summary>
/// What belongs to the player: points to spend, motorbikes, suits, helmets and the look of the rider. Kept in a small
/// text file; without a path it only lives in memory.
/// </summary>
sealed class Garage
{
    /// <summary>Everything the shop sells.</summary>
    static readonly ShopItem[] Items = [.. BikeType.All, .. SuitType.All, .. HelmetType.All];
    /// <summary>Up to version 0.5.1 the black suit and the black helmet were one item.</summary>
    const string OldBlackClothes = "black";
    /// <summary>
    /// Up to version 0.7.0 some clothes had the names of real makers. The old names may stay here and nowhere else: they
    /// are in the save files, and without them the players would lose what they have bought.
    /// </summary>
    static readonly Dictionary<string, string> OldIds = new()
    {
        ["rst-suit"] = "bratwurst-suit", ["alpinestars-suit"] = "alpacastars-suit", ["dainese-suit"] = "bolognese-suit",
        ["hjc-helmet"] = "huge-juice-helmet", ["shoei-helmet"] = "hatchooey-helmet", ["agv-helmet"] = "anchovy-helmet",
    };

    readonly string? path;
    readonly HashSet<string> owned = [];
    /// <summary>What really belongs to the player and was in use last, one of every kind. Developer mode gives it back.</summary>
    readonly Dictionary<Type, ShopItem> lastOwned = [];
    /// <summary>One for every vehicle.</summary>
    readonly VehiclePaint[] paints = [.. BikeType.All.Select(VehiclePaint.OriginalOf)];
    /// <summary>Lines of the save file from a newer version of the game. They are written back as they are.</summary>
    readonly List<string> unknown = [];
    bool developerMode;

    /// <summary>What the player has earned and not spent yet.</summary>
    public long Points { get; private set; }

    public BikeType Bike { get; private set; } = BikeType.All[0];
    public SuitType Suit { get; private set; } = SuitType.All[0];
    public HelmetType Helmet { get; private set; } = HelmetType.All[0];
    public RiderLook Look { get; } = new();

    /// <param name="developerMode">Has to be known before loading, because the player may use things they do not own.</param>
    public Garage(string? path, bool developerMode = false)
    {
        this.path = path;
        this.developerMode = developerMode;
        Load();
    }

    /// <summary>
    /// Everything is free while this is on. Nothing is bought that way, so switching it off puts away whatever the player
    /// does not own.
    /// </summary>
    public bool DeveloperMode
    {
        get => developerMode;
        set
        {
            if (developerMode == value) return;
            developerMode = value;
            foreach (ShopItem item in Items)
                if (Uses(item) && !Owns(item)) Use(lastOwned.GetValueOrDefault(item.GetType()) ?? Items.First(i => i.GetType() == item.GetType() && Owns(i)));
        }
    }

    /// <summary>What the player has to pay. Prices are only read here.</summary>
    public long PriceOf(ShopItem item) => developerMode ? 0 : item.Price;

    public bool Owns(ShopItem item) => PriceOf(item) == 0 || owned.Contains(item.Id);

    /// <summary>Like <see cref="Owns"/>, but not fooled by developer mode.</summary>
    bool PaidFor(ShopItem item) => item.Price == 0 || owned.Contains(item.Id);

    public bool Uses(ShopItem item) => item == Bike || item == Suit || item == Helmet;

    public bool CanBuy(ShopItem item) => !Owns(item) && Points >= PriceOf(item);

    public void Earn(double points)
    {
        if (!(points >= 1)) return;
        Points = (long)Math.Min(long.MaxValue / 2, Points + Math.Floor(points));
        Save();
    }

    /// <summary>Pays for an item and puts it to use right away. Returns false if there are not enough points.</summary>
    public bool Buy(ShopItem item)
    {
        if (!CanBuy(item)) return false;
        Points -= PriceOf(item);
        owned.Add(item.Id);
        Use(item);
        return true;
    }

    public void Use(ShopItem item)
    {
        if (!Owns(item)) return;
        foreach (ShopItem used in Items)
            if (Uses(used) && PaidFor(used)) lastOwned[used.GetType()] = used;
        Equip(item);
        Save();
    }

    void Equip(ShopItem item)
    {
        switch (item)
        {
            case BikeType bike: Bike = bike; break;
            case SuitType suit: Suit = suit; break;
            case HelmetType helmet: Helmet = helmet; break;
        }
    }

    /// <summary>
    /// Changes one colour of the rider. That can only be seen on the player's own helmet or suit, so that one goes back on.
    /// </summary>
    public void ChangeColor(RiderPart part, int shade)
    {
        Look[part] = shade;
        if (RiderLook.OnHelmet(part)) Helmet = HelmetType.All[0];
        else Suit = SuitType.All[0];
        Save();
    }

    /// <summary>Changes all colours at once.</summary>
    public void ChangeLook(Action<RiderLook> change)
    {
        change(Look);
        (Suit, Helmet) = (SuitType.All[0], HelmetType.All[0]);
        Save();
    }

    public void ChangeBuild(RiderBuild build)
    {
        Look.Build = build;
        Save();
    }

    /// <summary>Nobody can paint what they do not own. In the shop everything has its original colours.</summary>
    public VehiclePaint PaintOf(BikeType bike) => Owns(bike) ? paints[(int)bike.Kind] : VehiclePaint.OriginalOf(bike);

    /// <summary>Paints a vehicle, free of charge.</summary>
    public void ChangePaint(VehiclePaint paint)
    {
        if (!Owns(paint.Type)) return;
        paints[(int)paint.Type.Kind] = paint;
        Save();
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

        string bike = "", suit = "", helmet = "", clothes = "";
        string[] kept = [];
        foreach (string line in lines)
        {
            string[] parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts.Length < 2) continue;
            switch (parts[0])
            {
                case nameof(Points):
                    if (long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out long points)) Points = Math.Min(points, long.MaxValue / 2);
                    break;
                case "Owned": owned.UnionWith(parts[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Renamed)); break;
                case "LastOwned": kept = [.. parts[1].Split(',', StringSplitOptions.TrimEntries).Select(Renamed)]; break;
                case nameof(Bike): bike = parts[1]; break;
                // "Helmet" is already the colour of the player's own one.
                case "WearsSuit": suit = Renamed(parts[1]); break;
                case "WearsHelmet": helmet = Renamed(parts[1]); break;
                case "Clothes": clothes = parts[1]; break;
                default:
                    if (VehiclePaint.Load(parts[0], parts[1]) is VehiclePaint paint) paints[(int)paint.Type.Kind] = paint;
                    else if (!Look.Load(parts[0], parts[1])) unknown.Add(line);
                    break;
            }
        }

        // Whoever has bought the black clothes gets both parts of them. The old entry stays, so an older version finds it, too.
        if (owned.Contains(OldBlackClothes))
        {
            string blackSuit = SuitType.All[(int)SuitKind.Black].Id, blackHelmet = HelmetType.All[(int)HelmetKind.Black].Id;
            owned.UnionWith([blackSuit, blackHelmet]);
            if (clothes == OldBlackClothes) (suit, helmet) = (blackSuit, blackHelmet);
        }
        foreach (ShopItem item in Items.Where(i => kept.Contains(SaveName(i)) && PaidFor(i))) Equip(lastOwned[item.GetType()] = item);
        foreach (ShopItem item in Items)
            if (Owns(item) && item.Id == item switch { BikeType => bike, SuitType => suit, _ => helmet }) Equip(item);
    }

    /// <summary>What an item from the save file is called today, with or without its kind in front of the id.</summary>
    static string Renamed(string saved)
    {
        int id = saved.IndexOf(':') + 1;
        return saved[..id] + OldIds.GetValueOrDefault(saved[id..], saved[id..]);
    }

    /// <summary>Items of different kinds may have the same id.</summary>
    static string SaveName(ShopItem item) => $"{item.GetType().Name}:{item.Id}";

    void Save()
    {
        if (path == null) return;
        string[] lines =
        [
            $"{nameof(Points)}={Points.ToString(CultureInfo.InvariantCulture)}", $"Owned={string.Join(',', owned)}",
            $"{nameof(Bike)}={Bike.Id}", $"WearsSuit={Suit.Id}", $"WearsHelmet={Helmet.Id}", .. Look.Save(),
            .. paints.SelectMany(paint => paint.Save()), .. unknown,
            .. developerMode ? [$"LastOwned={string.Join(',', lastOwned.Values.Select(SaveName))}"] : (string[])[],
        ];
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // Written next to the old file first, so a power cut can never wipe out everything the player has earned.
            string fresh = path + ".new";
            File.WriteAllLines(fresh, lines);
            File.Move(fresh, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
