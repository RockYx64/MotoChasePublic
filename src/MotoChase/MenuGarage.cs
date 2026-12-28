using System.Globalization;
using Raylib_cs;

namespace MotoChase;

/// <summary>
/// The garage with everything the player owns or can buy, and the page for the look of the rider. Whatever the player picks
/// shows up in the showroom: things they own are put to use at once, everything else is only tried on.
/// </summary>
sealed partial class Menu
{
    const float CardsHeight = 116f;

    readonly Random rng = new();
    /// <summary>What the garage shows and describes at the moment.</summary>
    ShopItem picked = BikeType.All[0];
    /// <summary>Things the player only looks at or tries on.</summary>
    BikeType? triedBike;
    SuitType? triedSuit;
    HelmetType? triedHelmet;

    /// <summary>What the vehicle and the rider in the showroom look like. Leaving the garage puts back what is not in use.</summary>
    public BikeType ShownBike => triedBike ?? garage.Bike;
    public SuitType ShownSuit => triedSuit ?? garage.Suit;
    public HelmetType ShownHelmet => triedHelmet ?? garage.Helmet;

    /// <summary>What the garage shows at the moment.</summary>
    GarageSection Section { get; set; }

    float CardsY => ButtonY - CardsHeight - 32f;

    void Show(GarageSection section)
    {
        Section = section;
        reveal = true;
        scroll = 0f;
        picked = section switch { GarageSection.Suits => ShownSuit, GarageSection.Helmets => ShownHelmet, _ => ShownBike };
    }

    /// <summary>Everything that is only tried on goes back onto the shelf.</summary>
    void TakeOff() => (triedBike, triedSuit, triedHelmet) = (null, null, null);

    /// <summary>Puts something into the showroom without buying or using it.</summary>
    void TryOn(ShopItem item)
    {
        picked = item;
        bool tried = !garage.Uses(item);
        switch (item)
        {
            case BikeType bike: triedBike = tried ? bike : null; break;
            case SuitType suit: triedSuit = tried ? suit : null; break;
            case HelmetType helmet: triedHelmet = tried ? helmet : null; break;
        }
    }

    void Use(ShopItem item)
    {
        garage.Use(item);
        TryOn(item);
    }

    MenuCommand GaragePage()
    {
        const float optionWidth = 142f, optionHeight = 42f;
        float x = Left;
        foreach (GarageSection section in Enum.GetValues<GarageSection>())
        {
            bool chosen = Section == section;
            if (Option(section.ToString().ToUpperInvariant(), x, Top - 16, optionWidth, optionHeight, chosen, Group.Section) && !chosen) Show(section);
            x += optionWidth + CardGap;
        }
        PointsToSpend();
        Description();
        Cards();

        bool sale = garage.CanBuy(picked), spare = garage.Owns(picked) && !garage.Uses(picked);
        var command = MainButtons(sale || spare);
        // Buying or using something is done: from here it goes on to the ride.
        if (PickedButton(sale, spare)) wish = Group.Buttons;
        return command;
    }

    /// <summary>What it is, what it can do and what it costs.</summary>
    void Description()
    {
        float x = Left, y = Top + 70, width = Column;
        Heading(picked is BikeType vehicle ? vehicle.Noun : picked is SuitType ? "SUIT, GLOVES AND BOOTS" : "HELMET", x, y);
        ui.Fast(picked.Name, x + 6, y + 48, ui.Fit(picked.Name, 64, width - 14), Ui.White);
        ui.Fast(picked.Title, x + 4, y + 100, ui.Fit(picked.Title, 24, width - 8), Ui.Light);
        y = ui.Paragraph(picked.Text, x, y + 140, width, 19, Ui.Light) + 14;
        if (picked is not BikeType bike)
        {
            Fact("PRICE", picked.Price == 0 ? "FREE" : Hud.Number(picked.Price), null);
            return;
        }

        // Fast ones are so much faster that the others would not have a bar at all without the root.
        Fact("TOP SPEED", Hud.Kmh(bike.TopSpeed) + " KM/H", MathF.Sqrt(bike.TopSpeed / BikeType.All.Max(b => b.TopSpeed)));
        float sprint = Sprint(bike);
        Fact("0 TO 100 KM/H", sprint.ToString("0.0", CultureInfo.InvariantCulture) + " S", BikeType.All.Min(Sprint) / sprint);
        Fact("BRAKES", "", bike.Brakes / BikeType.All.Max(b => b.Brakes));
        ui.Paragraph(bike.PointsHint, x, y + 6, width, 19, Ui.White);

        void Fact(string label, string value, float? share)
        {
            ui.Text(label, x, y, 17, Ui.Grey, spacing: 1);
            if (value != "") ui.Fast(value, x + width - 4, y, 24, Ui.White, 1f);
            if (share is float part)
            {
                float bar = value == "" ? x + 164 : x, length = value == "" ? width - 164 : width, at = value == "" ? y - 3 : y + 17;
                ui.Slab(bar, at, length, 6, Ui.Dark);
                ui.Slab(bar, at, length * Math.Clamp(part, 0f, 1f), 6, Ui.Light);
                y += value == "" ? 32 : 46;
            }
            else y += 32;
        }
    }

    /// <summary>Seconds from standstill to 100 km/h at full throttle.</summary>
    static float Sprint(BikeType type)
    {
        const float step = 0.02f, limit = 60f;
        float speed = 0f, time = 0f;
        for (; speed < 100f / 3.6f && time < limit; time += step)
            speed += step * (type.Curve.Length > 0 ? type.PullAt(speed) : type.Power * (1f - MathF.Pow(MathF.Min(speed / type.TopSpeed, 1f), 1.6f)));
        return time;
    }

    void Cards()
    {
        ShopItem[] items = Section switch { GarageSection.Suits => SuitType.All, GarageSection.Helmets => HelmetType.All, _ => BikeType.All };
        var (x, w) = BeginCards(CardsY, CardsHeight, items.Length, 176f, 340f, Array.IndexOf(items, picked));
        foreach (ShopItem item in items)
        {
            float y = CardsY, middle = x + w / 2;
            bool shown = item == picked;
            Color ink = shown ? Ui.Black : Ui.Grey, paper = shown ? Ui.White : Ui.Dark;
            Touch touch = Card(x, y, w, CardsHeight, shown, Group.Items);
            // The arrow keys only look at things, so nobody changes the vehicle on the way to another one.
            if (touch.Used && garage.Owns(item)) Use(item);
            else if (touch.Used || touch.Arrived) TryOn(item);
            if (item is SuitType suit) ClothesPictures.Suit(ui, suit.Kind, middle + 8, y + 7, ink, paper);
            else if (item is HelmetType helmet) ClothesPictures.Helmet(ui, helmet.Kind, middle + 6, y + 40, ink, paper);
            else if (item is BikeType bike) MenuPictures.Vehicle(ui, bike.Kind, middle + 8, y + 62, bike.IsBike ? 86 : 112, ink, paper);
            ui.Fast(item.Name, middle - 5, y + 79, ui.Fit(item.Name, 24, w - 34), shown ? Ui.Black : Ui.Light, 0.5f);
            bool uses = garage.Uses(item);
            ui.Text(uses ? "IN USE" : garage.Owns(item) ? "OWNED" : Hud.Number(garage.PriceOf(item)), middle - 10, y + 101, 17,
                shown ? Ui.Dark : uses ? Ui.White : Ui.Grey, 0.5f, 1);
            x += w + CardGap;
        }
        EndList();
    }

    /// <summary>
    /// On the right end of the buttons: buy or use what is picked. Returns true if that has just happened. If there is
    /// nothing to press, it shows how much is still missing.
    /// </summary>
    bool PickedButton(bool sale, bool spare)
    {
        const float w = 440f, h = 66f;
        float x = Right - w - 8, y = ButtonY;
        long price = garage.PriceOf(picked);
        if (sale)
        {
            if (!Button($"BUY FOR {Hud.Number(price)} POINTS", "", x, w, bright: true, entry: true) || !garage.Buy(picked)) return false;
            TryOn(picked);
            Bought?.Invoke();
            return true;
        }
        if (spare)
        {
            if (!Button(picked is BikeType unused ? "USE THIS " + unused.Noun : "PUT IT ON", "", x, w, bright: true, entry: true)) return false;
            Use(picked);
            return true;
        }

        bool owned = garage.Owns(picked);
        float share = owned ? 0f : (float)Math.Clamp((double)garage.Points / price, 0, 1);
        ui.Frame(x, y, w, h, 2f, Ui.Dark);
        ui.Slab(x, y, w * share, h, Ui.Dark);
        ui.Fast(owned ? picked is BikeType mine ? "THIS IS YOUR " + mine.Noun : "YOU'RE WEARING THIS" : $"{Hud.Number(price - garage.Points)} POINTS TO GO",
            x + w / 2, y + h / 2, 24, owned ? Ui.Grey : Ui.Light, 0.5f);
        return false;
    }

    /// <summary>The look of the rider, free of charge. The rider in the showroom changes right away.</summary>
    MenuCommand RiderPage()
    {
        const float rowHeight = 50f, indent = 158f;
        float optionsX = Left + indent, optionsWidth = Column - indent, y = Top;
        Heading("CHANGE YOUR RIDER FOR FREE", Left, y);
        y += 46;

        ui.Text("Build", Left, y, 22, Ui.Light);
        RiderBuild[] builds = Enum.GetValues<RiderBuild>();
        const float buildGap = 10f;
        float buildWidth = (optionsWidth - buildGap * (builds.Length - 1)) / builds.Length;
        for (int i = 0; i < builds.Length; i++)
            if (Option(builds[i].ToString().ToUpperInvariant(), optionsX + i * (buildWidth + buildGap), y - 18, buildWidth, 36, garage.Look.Build == builds[i], Group.Build)
                && garage.Look.Build != builds[i]) garage.ChangeBuild(builds[i]);

        bool ownSuit = garage.Suit.Kind == SuitKind.Own, ownHelmet = garage.Helmet.Kind == HelmetKind.Own;
        float pitch = (optionsWidth + 6f) / RiderLook.ShadeCount;
        y += 6;
        foreach (RiderPart part in Enum.GetValues<RiderPart>())
        {
            y += rowHeight;
            bool own = RiderLook.OnHelmet(part) ? ownHelmet : ownSuit;
            ui.Text(PartName(part), Left, y, 22, Ui.Light);
            for (int shade = 0; shade < RiderLook.ShadeCount; shade++)
            {
                const float h = 30f;
                float x = optionsX + shade * pitch, w = pitch - 8f;
                Touch touch = Widget(x - 4, y - 23, pitch, 46);
                bool chosen = own && garage.Look[part] == shade;
                Color color = RiderLook.ColorOf(part, shade);
                ui.Slab(x, y - h / 2, w, h, own ? color : Util.Fade(color, 0.45f));
                if (chosen) ui.Frame(x - 5, y - h / 2 - 5, w + 10, h + 10, 2.5f, Ui.White);
                else if (touch.Selected) ui.Frame(x - 4, y - h / 2 - 4, w + 8, h + 8, 1.5f, Ui.Light);
                if (touch.Used) garage.ChangeColor(part, shade);
            }
        }

        y += 62f;
        if (Link("RANDOM", Left, y, 96f)) garage.ChangeLook(look => look.Shuffle(rng));
        if (Link("RESET", Left + 116f, y, 78f)) garage.ChangeLook(look => look.Reset());
        string bought = (ownHelmet, ownSuit) switch
        {
            (true, true) => "",
            (false, true) => "The helmet is from the garage. Pick a colour for helmet, crest or visor to put your own one back on.",
            (true, false) => "The suit is from the garage. Pick a colour from the jacket down to put your own one back on.",
            _ => "Suit and helmet are from the garage. Pick a colour to put your own suit or your own helmet back on.",
        };
        ui.Paragraph(bought, Left + 226, y - 4, Column - 226, 17, Ui.White);

        var command = MainButtons();
        const float shopWidth = 340f;
        if (Button("SUITS AND HELMETS", "", Right - shopWidth - 8, shopWidth))
        {
            Show(Tab.Garage);
            Show(GarageSection.Suits);
            wish = Group.Items;
        }
        return command;

        static string PartName(RiderPart part) => part switch
        {
            RiderPart.Crest => "Helmet crest",
            RiderPart.Stripes => "Jacket stripes",
            _ => part.ToString(),
        };
    }

    /// <summary>A word that can be used like a button, for things that matter less.</summary>
    bool Link(string text, float x, float y, float w)
    {
        Touch touch = Widget(x - 8, y - 18, w, 36);
        ui.Text(text, x, y, 18, touch.Selected ? Ui.White : Ui.Grey, spacing: 1);
        if (touch.Selected) ui.Box(x, y + 13, w - 16, 1.5f, Ui.White);
        return touch.Used;
    }
}
