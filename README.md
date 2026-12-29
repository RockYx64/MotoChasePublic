# MotoChase

MotoChase is a comical endless traffic game for Windows: weave through the traffic in first or third person, on a motorbike, in a car, in a tank or above it all in a fighter jet, and pass the others as closely and as fast as you dare. The idea behind it is described in [CONCEPT.md](CONCEPT.md).

Before each ride you choose how, where and when:

- **Classic:** points for close and fast passes, traffic that gets denser, and a furious granny for everybody who is too slow.
- **Free roam:** no points, no high scores and no granny. You decide how much traffic there is: none at all, light, normal or heavy.
- **Highway:** four lanes, everybody drives your way.
- **Country road:** two lanes through the forest, one of them with oncoming traffic. Passing oncoming cars closely counts double.
- **Mountain pass:** two lanes up a mountain that never ends, with hairpins, bridges, a tunnel and oncoming traffic that counts double here, too.
- **Day or night** on all roads. In the classic mode, each combination has its own high score.

Bends have to be steered: if you only hold the gas, you run wide, first into the next lane and then into the guard rail. Tight bends also need the brakes. A sign on the screen warns you when you are too fast for the next one.

Every vehicle has its own instruments, and everything on them is real: speed, revs, distance and, on most of them, the time of day, so you know how late it is.

The points you earn can be spent in the **garage**: a 600 cc sports bike (300 km/h), a 1000 cc superbike (400 km/h), a very polite tank that blows up whoever is in the way (280 km/h), a sports coupe with a mouth full of teeth that loves bends (600 km/h), a red estate car that is the fastest thing on the road (800 km/h, if you are patient), a sleepy fighter jet that flies above the road at up to Mach 2.7 and fires its suitcases at balloons, planes and the odd flying pig, and racing suits and helmets in three price classes by makers that nobody has heard of, such as Bratwurst, Alpacastars and Anchovy. Every vehicle you own can be painted for free, part by part, and under **Rider** you can change the build and the colours of your rider.

## Download

Get the latest version as [MotoChase.zip](https://github.com/RockYx64/MotoChasePublic/releases/latest/download/MotoChase.zip) (recommended, unzip it completely first) or as a single [MotoChase.exe](https://github.com/RockYx64/MotoChasePublic/releases/latest/download/MotoChase.exe). All versions are on the [releases page](https://github.com/RockYx64/MotoChasePublic/releases). It runs on 64-bit Windows without installing anything.

Windows may show "Windows protected your PC" because the game is new and not signed. The [release notes](.github/release-notes.md) explain what to do, and [docs/smartscreen.md](docs/smartscreen.md) explains why it happens and what would remove it. If you build the game yourself, the message should not appear.

## Controls

| Key | Action |
|---|---|
| W / Up | Gas |
| S / Down | Brake |
| A, D / Left, Right | Lean or steer, also through every bend |
| Left Ctrl (hold) | On a bike: wheelie. All points count double while the front wheel is up |
| Left Ctrl or left mouse button | In the tank: fire. In the jet: keep somebody in the circle for about a second until it says LOCKED, then fire |
| E / Q | Shift up / down, if the gearbox is set to manual. In the jet: climb / dive |
| F | Headlight on or off. Whenever it comes on, the car in front makes room |
| V | First or third person, at any time during a ride |
| Mouse | Look around, in third person all the way around your vehicle (the view returns by itself). In the menu: drag to turn your vehicle |
| Space / R | Choose a ride, start it, ride again |
| Esc / P | Pause |
| F11 | Fullscreen |
| M | Mute |

In the settings you can change every key except Esc, the mouse sensitivity and the volume of the engine and the effects, and switch to a manual gearbox. Developer mode at the very bottom makes everything in the garage free for testing; switching it off puts back what you really own. The menus work with the mouse or with the arrow keys and Enter.

## Build

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), either installed or unpacked into a folder called `dotnet-sdk` next to this repo.

```
.\build.cmd            builds dist\MotoChase.exe
.\build.cmd run        builds and starts the game
.\build.cmd package    also creates dist\MotoChase.zip, as used for releases
```

The finished `MotoChase.exe` runs on its own, without .NET installed. High scores, settings, points and purchases (`garage.txt`) are stored in `%LOCALAPPDATA%\MotoChase`.

Prices and performance of the bikes, the tank, the cars and the jet are listed in [BikeType.cs](src/MotoChase/BikeType.cs), the prices of suits and helmets in [Clothes.cs](src/MotoChase/Clothes.cs).

## Publish a new version

1. Describe what is new in [.github/release-notes.md](.github/release-notes.md).
2. Raise `<Version>` in [MotoChase.csproj](src/MotoChase/MotoChase.csproj).
3. Push both to `main`. GitHub then builds the game and publishes the release within a few minutes. It is unsigned unless the signing secrets are set up, see [docs/smartscreen.md](docs/smartscreen.md).

---

All vehicles, suits, helmets and makers in the game are invented. MotoChase is a private hobby project and has no connection to any real maker.
