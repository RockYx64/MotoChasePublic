using Raylib_cs;

namespace MotoChase;

/// <summary>The paint shop, one step behind the garage: every part of the vehicle in use can have its own colour, free of charge.</summary>
sealed partial class Menu
{
    bool painting;

    /// <summary>On the vehicle page of the garage, with the colours of the vehicle on it. Leads to the paint shop.</summary>
    void PaintButton(float x, float w)
    {
        const float pitch = 22f, h = 28f;
        VehiclePaint paint = garage.PaintOf(garage.Bike);
        if (Button("PAINT THIS " + garage.Bike.Noun, " ", x, w))
        {
            (painting, sideways) = (true, false);
            scroll = scrollRange = listStart = listEnd = 0;
            // The arrow keys start at the first part.
            wish = Group.Paint;
        }
        int parts = garage.Bike.Parts.Length;
        float first = x + w - 22 - parts * pitch, top = ButtonY + (66f - h) / 2;
        ui.Slab(first - 5, top - 5, parts * pitch + 5, h + 10, Ui.Black);
        for (int i = 0; i < parts; i++) ui.Slab(first + i * pitch, top, pitch - 5f, h, paint.ColorOf(i, paint.ShadeOf(i)));
    }

    /// <summary>Back to the vehicles in the garage.</summary>
    void StopPainting()
    {
        Show(GarageSection.Vehicles);
        wish = Group.Items;
    }

    /// <summary>Like the page of the rider: one line for every part. The vehicle in the showroom changes right away.</summary>
    MenuCommand PaintPage()
    {
        const float rowHeight = 50f, indent = 128f, gap = 14f;
        BikeType bike = garage.Bike;
        VehiclePaint paint = garage.PaintOf(bike);
        float y = Top;
        Heading($"PAINT YOUR {bike.Noun} FOR FREE", Left, y);
        ui.Fast(bike.Name, Left + 6, y + 46, 52, Ui.White);
        ui.Text("The first colour in every line is the one it came with.", Left, y + 94, 19, Ui.Light);

        y += 96f;
        // One more than there are shades: the original comes first, a bit away from the others.
        float optionsX = Left + indent, pitch = (Column - indent - gap + 8f) / (VehiclePaint.ShadeCount + 1);
        for (int part = 0; part < bike.Parts.Length; part++)
        {
            y += rowHeight;
            bool here = false;
            for (int shade = VehiclePaint.Original; shade < VehiclePaint.ShadeCount; shade++)
            {
                bool original = shade == VehiclePaint.Original, chosen = paint.ShadeOf(part) == shade;
                float x = original ? optionsX : optionsX + gap + (shade + 1) * pitch;
                Touch touch = Swatch(x, y, pitch, paint.ColorOf(part, shade), chosen, Group.Paint, entry: chosen && part == 0 && wish == Group.Paint);
                here |= touch.Selected;
                if (touch.Used) garage.ChangePaint(paint.With(part, shade));
            }
            ui.Text(PartName(bike.Parts[part].Part), Left, y, 22, here ? Ui.White : Ui.Light);
        }

        y += 62f;
        if (Link("RANDOM", Left, y, 96f)) garage.ChangePaint(paint.Shuffled(rng));
        if (Link("ORIGINAL COLOURS", Left + 116f, y, 190f)) garage.ChangePaint(VehiclePaint.OriginalOf(bike));

        var command = MainButtons();
        const float w = 440f;
        if (Button("BACK TO THE GARAGE", "ESC", Right - w - 8, w)) StopPainting();
        return command;

        static string PartName(PaintPart part) => part switch
        {
            PaintPart.LeftCase => "Left case",
            PaintPart.RightCase => "Right case",
            _ => part.ToString(),
        };
    }
}
