# MotoChase – Game Concept

You weave a motorcycle, and later also a tank, a car or a fighter jet, through endless traffic in first or third person. The closer and faster you pass the others, the more points you get.

**Status:** all four steps of the build order are playable.

## Technology

- C# with [raylib](https://www.raylib.com/), without a game engine. raylib only handles the window, 3D drawing, input and sound.
- Delivered as a Windows `.exe` that bundles .NET, so players don't have to install anything.
- 3D models are assembled from simple shapes in code.
- Sound effects (engine, horns, wind, crash) are generated in code. Music may follow later.

## Gameplay

### View and controls

- First-person view from the rider's position: over the handlebars of a bike, through the windscreen of the car, out of the hatch of the tank, out of the cockpit of the jet.
- One key (V) switches to third person and back at any time during a ride. The camera then follows the vehicle from behind and above, and the mouse turns it all the way around the vehicle. When the mouse rests, it goes back behind the vehicle by itself. It stays between the guard rails and out of the other vehicles. While the granny is behind you, a mirror slides into the picture, because the camera looks over her. The game remembers the view.
- The view changes nothing about the ride itself: same traffic, same points.
- The keyboard controls steering, throttle and brake. The mouse looks around.
- Volume, mouse sensitivity and all keys except Esc can be changed in the settings.

### Instruments and details

- Every vehicle has instruments that suit it: a round speedometer on the 200 cc, a big rev counter on the 600 cc, a colour screen on the 1000 cc, chunky round gauges in the tank, two classic dials in the estate car, one wide screen in the sports coupe and three screens with a radar in the jet.
- Whatever they show is real: speed, revs, gear, distance, average speed, on most of them the time of day outside of the game, how far the cannon is loaded and which aircraft are ahead. Only the fuel never runs out.
- Wheels roll and steer, also those of the traffic, and the tracks of the tank run. Very fast wheels turn a little slower than in reality and get blurred, because they would seem to stand still or run backwards otherwise.
- Brake lights, indicators, glowing brake discs, flames from the exhaust, dice on the mirror and a dog that nods are only there to be looked at. They change nothing about the ride.
- A small orange lamp at the mirror shows that somebody is right next to you, where the mirror does not reach.

### Modes

Before each ride the player chooses everything on one page: mode, road, time of day, vehicle and, in free roam, the traffic. The last choice is preselected.

- **Classic:** the game as described here, with points, combo, high scores, traffic that gets denser and the furious granny.
- **Free roam:** riding just for fun. There are no points, no combo and no high scores, nothing is paid out for the garage, and the granny stays at home. The screen shows the distance and the top speed instead. The player chooses the traffic: none (the default), light, normal (about as much as in the middle of a long classic ride) or heavy (more than at the end of one). It stays that way for the whole ride. Hard hits still end the ride, and the tank and the jet can still fire. All vehicles and clothes can be used.

### Riding

- The road really turns, and the vehicle does not turn by itself: every bend has to be steered. If the player only holds the gas, the vehicle runs wide, into the next lane and then into the guard rail.
- How fast a bend can be taken depends on its radius and on the vehicle. The long bends of the highway only need steering, the country road is tighter, and the hairpins of the mountain pass also need the brakes: about 75 to 80 km/h is the limit, about 70 km/h for the tank, and 60 to 70 km/h is comfortable. The mountain pass is kinder than the other roads: whoever steers a little late or comes in a little too fast loses speed instead of ending up in the guard rail every time. Holding the key through a whole hairpin does not lead into the guard rail on the inside either. Too fast means that the tyres squeal, smoke and slide outwards. On the rear wheel, a bike has less grip.
- Red and white arrows stand at the bends. A sign on the screen shows the direction and a safe speed, but only when the player is too fast for the next bend.
- The camera looks into the bend and leans with the vehicle, also in third person.
- The bike leans freely from side to side and does not snap to lanes, so you can squeeze between two cars.
- Speed is entirely up to the player. The game never forces a minimum speed.
- The gearbox is automatic unless the player chooses manual in the settings. Then every gear has a limit, a gear that is too high pulls weakly, and good shifting is about as fast as the automatic.
- Holding Left Ctrl pulls a wheelie above 50 km/h. Everything earned on the rear wheel counts double, but the bike steers more slowly, and braking or scraping ends it. Nobody can fall over backwards.

### Cars and tank

- They are steered instead of leaned, cannot do wheelies and fill a lane: nobody squeezes between two cars with them. That is why the gaps in the traffic get longer the faster they are, new vehicles do not appear where they would block all lanes at once, and nobody pulls out right in front of them. For the bikes the traffic stays as it is.
- The sports coupe is the quicker one up to 300 km/h and better in every bend, with eight gears and 600 km/h. On a long straight the estate car comes past.
- The estate car is quick up to 500 km/h. The rest up to 800 km/h takes about a minute and a half of full throttle, so every time the player has to brake hurts. All six gears are needed. At that speed, vehicles are already visible from further away. The hard shoulder of the highway is dirty and slows both cars down, so it is no way around the traffic.
- The tank is slow and heavy, and its tracks do not mind gravel.
- The tank fires with the key for the wheelie, or with the left mouse button. A shell flies straight ahead and blows up whatever it hits: cars, trucks, oncoming traffic, silly vehicles and the granny. The drivers are fine and come down on a parachute. Loading the next shell takes 1.6 seconds, which the screen shows next to the speed.

### Jet

- The jet flies above the chosen road, high enough that nothing down there can touch it: the sky is 320 m wide, and the jet can climb and dive between 45 and 235 m. At the edges the air gets rough and slows it down.
- It takes off at 900 km/h. The gas leads through the sound barrier at 1,235 km/h, with a vapour cone and a bang, and on to Mach 2.7. The last part takes patience. It cannot stop: 450 km/h is the slowest.
- Its traffic is in the air: hot air balloons, airliners, planes with banners and, now and then, something that should not be able to fly. Close passes count as they do on the road, and the first aircraft leave the pilot some time to get used to it. In free roam, the traffic setting is for the sky.
- The way of the jet has wider bends than the road below. There is no granny up there, no gears and no grip to lose.
- It carries suitcases instead of missiles, and fires them with the same keys as the tank. Whoever is in the large circle in the middle of the picture gets a frame, and after 1 to 1.3 seconds they are locked on. The suitcase then finds its way by itself, and the next one is ready after 1.2 seconds. Without a lock it flies straight ahead and can still hit somebody.
- Nobody gets hurt: pilots, passengers, the pig and the cow come down safely, most of them on parachutes. The wreck cannot hit the player.
- Speed and distance count only 15 % for the points, because the jet is so fast. A good flight still earns a bit more than a good ride with the best car.

### Roads

The player chooses the road and the time of day before each ride. In the classic mode, each combination has its own high score.

- **Highway:** four lanes, all going the player's way.
- **Country road:** two lanes through a dense forest, one of them with oncoming traffic. Passing oncoming cars closely counts double. Drivers do not keep to the middle of their lane, so the centre line is not a safe place. Gravel along the edges slows bikes and cars down.
- **Mountain pass:** two lanes up a mountain, with oncoming traffic that counts double, too. A lap is about six kilometres long and 484 m high: 20 tight bends, many of them hairpins of almost 180 degrees, two viaducts, a bridge that loops over its own road, an avalanche gallery and a tunnel. It starts between meadows and goes through forest and rock up to the snow, and then it begins again, higher up. Traffic is slow here, and the granny only comes for those who are slower than 34 km/h.
- **Day or night** on all roads. At night, only the headlights show the way.

### Headlight

- One key (F) switches the headlight on and off at any time, by day and at night.
- Whenever the light comes on, the car in front makes room: it changes lanes or pulls over to the edge. On the country road, oncoming cars do the same.
- Passing a car that has pulled over gives no points for a close pass.

### Crashes

- A light side scrape makes the bike wobble and costs speed.
- A hard hit ends the run. The camera switches outside and shows the rider flying off as a ragdoll in slow motion. The car rolls onto its roof, the tank stays on its tracks and only throws out its driver. The pilot of the jet comes down on a parachute.
- The next run can start immediately.

### Scoring

- Distance gives base points.
- Passing cars closely at high speed builds a combo multiplier. It drops when you ride cautiously or scrape a car.
- Everything the tank or the jet blows up is worth 50 points, as much as the cheapest close pass. This is never multiplied and does not count for the combo, and whoever is gone can no longer be passed. So shooting clears the way, but close passes earn more.

### Slow riding

- If you ride too slowly, angry tailgaters show up behind you, such as a furious granny in a tiny car. They honk, push up close and finally ram you.
- All mirrors show the real road behind you. You can also turn your head with the mouse.

## Style and humour

- Chunky, colourful low-poly cartoon look. The world always keeps its colours: green grass, blue sky, colourful traffic.
- Only what lies on top of the picture is black, white and grey: logo, menus, score and combo signs. They are slanted and look fast.
- Absurd vehicles, such as a hot dog truck, a bathtub on wheels or a cow trailer.
- Drivers who react when you pass closely: they shake their fists, honk silly horns and shout in speech bubbles.

## Progression

- More roads can follow, for example through a desert or a city.
- The points of every ride can be spent in the garage. They are paid out when the ride ends, no matter how it ends. Spending them does not change the high scores.

### Menu

The menu fills the whole window: Home, Garage, Rider and Settings. There is no road behind it. The vehicle and its rider stand on a turntable in a showroom, and dragging with the mouse turns them. Everything works with the mouse alone and with the keyboard alone.

### Garage

The garage is a tab in the main menu, with vehicles, suits and helmets. Whatever the player picks shows up in the showroom right away, also before it is paid for.

| Item | Price in points | What it is |
|---|---|---|
| 200 cc | free | The beginner bike, 250 km/h |
| 600 cc | 10,000 | A sports bike without a real model, 300 km/h |
| 1000 cc | 100,000 | A superbike without a real model, 400 km/h |
| TANK YOU | 250,000 | A polite tank with a cannon, without a real model, 280 km/h |
| EMMA FOUR | 500,000 | "The Incompetition": a wide sports coupe without a real model, with a grin instead of a grille, a carbon roof and bucket seats, 600 km/h. Loves bends |
| NUSSAT | 750,000 | An estate car without a real model, red unless it is painted, "FAST" on both sides, 800 km/h. The fastest vehicle on the road |
| JET LAG | 2,000,000 | A sleepy purple fighter jet without a real model, Mach 2.7. The fastest vehicle and the most expensive item |
| Bratwurst Tractor Evo 4 | 15,000 | Cheap suit in black and neon green |
| Alpacastars Misstep V2 | 80,000 | Mid-priced suit in black and red |
| Bolognese Mozzarello RR Hot-Air | 400,000 | Expensive white suit with titanium dinner plates on shoulders, elbows and knees |
| All-black suit | 500,000 | Black suit without a maker |
| Huge Juice Vitamin C | 5,000 | Cheap, plain helmet |
| Hatchooey Nose-Spray Pro | 40,000 | Mid-priced helmet with a stabiliser and a sneeze across the sides |
| Anchovy Pizza GP RR | 200,000 | Expensive carbon helmet with the tail fin of a fish |
| All-black helmet | 250,000 | Black helmet with a black visor |

- There are no real brands in the game. All makers and models are invented, some of them as a play on words.
- Suits come with gloves and boots, which the player sees in first person. Suit and helmet are bought and worn separately and can be combined with the free ones in own colours. Whoever bought the all-black clothes before version 0.6 owns both parts.
- Developer mode, at the end of the settings, sets all prices to 0 for testing. Nothing is really bought that way.
- Bigger bikes also accelerate and brake harder. Points grow with speed, so every bike earns the next one faster.
- The bikes are cheap for now. For a real grind, 2,000,000 points were about half an hour of good riding for the 600 cc, and 7,500,000 about another hour for the 1000 cc.

### Paint

Every vehicle the player owns can be painted, free of charge and part by part: for example primary, secondary and accent colour, rims, seat, frame, the roof and the lettering of the car, the daisies of the tank or the suitcases of the jet. There are 16 colours, black among them, and the one each part came with. One button chooses at random, another one brings back the original. The way in is the button for the vehicle in use, in the garage. The game remembers the colours of every vehicle.

### Rider

A separate tab, free of charge: build and the colours of helmet, crest, visor, jacket, stripes, trousers, gloves and boots. Black is missing there on purpose, because it is sold in the garage.

## Build order

| Step | Goal | Contents |
|---|---|---|
| 1 | Core loop | One biome, one-way traffic, leaning, mouse look, near-miss combo, crash with outside camera, restart, high score |
| 2 | Character | Tailgaters, working mirrors, reacting drivers, first absurd vehicles |
| 3 | Variety | Choice between highway, country road with oncoming traffic and mountain pass, bends that have to be steered, day and night, headlight |
| 4 | Motivation | Garage with two faster bikes, a tank, two cars, a jet, suits and helmets, free customisation of the rider |

After step 1, we test whether riding is fun before adding more. Riding slowly earns almost nothing, and since step 2 it also attracts the furious granny.

## Assumptions

These defaults have not been explicitly decided and are easy to change:

- WASD or arrow keys for riding, unless the player changes them
- Speed shown in km/h
- Game text in English
- Six separate high scores, one for each road by day and at night, for the classic mode only
- High scores, settings, points and purchases saved only on the player's PC
- One points account and one set of high scores for all vehicles, also for rides in developer mode
