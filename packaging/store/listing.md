# Texts for the Microsoft Store

Everything Partner Center asks for, ready to copy. The steps are in [docs/smartscreen.md](../../docs/smartscreen.md). Read the texts once before you use them: the game may have changed since.

## Pricing and availability

- **Price:** Free
- **Visibility:** Public audience. Choose **Private audience** instead if only certain Microsoft accounts should be able to install the game. That only works before the first public release.

## Properties

- **Category:** Games. A product that was published as a game can't change its category later.
- **Does the product access, collect or transmit personal information?** No
- **Privacy policy:** `https://github.com/RockYx64/MotoChasePublic/blob/main/docs/privacy.md`
- **Website:** `https://github.com/RockYx64/MotoChasePublic`
- **Support contact:** `https://github.com/RockYx64/MotoChasePublic/issues`
- **System requirements:** keyboard and mouse. Under graphics, OpenGL 3.3 if the page lets you type it in.

If the page asks about the game itself: one player, no online play, genres **Racing & flying** and **Action & adventure**.

## Age ratings

You fill in the questionnaire yourself, because the answers have to be true. This is what the game shows:

- Crashes in a cartoon style. The rider flies off like a rag doll. No blood and no wounds.
- The tank fires at vehicles, and the jet fires its suitcases at other aircraft. They blow up. Drivers, pilots and passengers are fine and come down on parachutes. Nobody is killed.
- No bad language, sex, drugs, alcohol or real gambling.
- Nothing to buy with real money, no advertising, no contact with other players, no sharing of location or personal data.

Don't use the rating ID of another game, not even for a test.

## Packages

Upload the `.msix` file and tick only **Windows 10/11 Desktop**.

## Store listing, English (United States)

**Product name:** MotoChase

**Description:**

```
MotoChase is a comical endless traffic game. Weave through the traffic on a motorbike, in a car, in a tank or high above it all in a fighter jet, and pass the others as closely and as fast as you dare.

Close passes earn points, and every one that is fast as well raises your combo, up to ten times the points. If you are too slow, a furious granny comes after you.

Ride on the highway, on a country road through the forest or up a mountain pass that never ends, by day or by night. Every bend has to be steered, and in the hairpins you need the brakes.

Spend your points in the garage: faster bikes, a very polite tank, a sports coupe with a mouth full of teeth, a surprisingly fast estate car, a sleepy fighter jet that fires its luggage, and racing suits and helmets by makers that nobody has heard of. Every vehicle can be painted in your own colours for free. Everything is earned by riding. There is nothing to buy with real money.

If you just want to ride, choose free roam: no points, no granny, and as much or as little traffic as you like.

All vehicles, suits, helmets and makers in the game are invented.
```

**What's new in this version:** leave it empty the first time. Later, copy the list from the release notes.

**Product features**, one per line:

```
Motorbikes, a car, a tank and a fighter jet
First or third person, with a camera you can turn all the way around
Highway, country road and an endless mountain pass, by day and by night
Classic mode with combos and high scores, or free roam without any pressure
Garage with vehicles, suits and helmets that you earn by riding
Your own colours for every part of every vehicle
Automatic or manual gearbox, and keys you can change
```

**Short description:**

```
Weave through endless traffic on a motorbike, in a car, in a tank or in a fighter jet. Pass as closely and as fast as you dare, and don't let the furious granny catch you.
```

**Search terms**, seven at most:

```
motorcycle
traffic
racing
endless
tank
fighter jet
arcade
```

**Screenshots:** at least one, better four or more, as PNG with at least 1366 x 768 pixels. Start the game in full screen (F11) and press **Windows + Print Screen**. Windows puts the pictures into **Pictures > Screenshots**. Good ones to take: a close pass on the highway, a hairpin on the mountain pass, the jet above the road, the garage.

**Store logos:**

- 2:3 poster art: [poster.png](poster.png)
- 1:1 box art: [boxart.png](boxart.png)
- 1:1 app tile icon (300 x 300): [Square150x150Logo.scale-200.png](Assets/Square150x150Logo.scale-200.png)

## Submission options

**Why does the product need the runFullTrust capability?**

```
MotoChase is a classic Win32 desktop game written in C# (.NET) with OpenGL. runFullTrust is only needed because every packaged desktop program needs it to start. The game runs with the normal rights of the user and never asks for administrator rights. It uses no network and only writes its own settings, high scores and save files below %LOCALAPPDATA%\MotoChase.
```

**Notes for certification:**

```
Single player desktop game. No account, sign-in or internet connection is needed.
Press Space to choose a ride and Space again to start it. W = gas, S = brake, A and D = steer, Left Ctrl or left click = fire in the tank and the jet, Esc = pause.
To try every vehicle at once, open Settings and switch on "Developer mode" at the bottom of the page.
The game needs a graphics driver with OpenGL 3.3.
```
