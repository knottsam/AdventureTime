# Pip and the Sunken Ruin

A small Zelda-style action-adventure in 2.5D, built with **MonoGame** and **C#**.

The ground under Bramblewick Village has been rumbling for three nights, and the flowers of Whisperwind Meadow are wilting. Pip the fox takes up Elder Rowan's old sword and heads for the Sunken Ruin, where the stone guardian Gravelmaw sits on the Sunstone.

In **chapter two**, a bitter frost creeps down from Frostpeak. The Sunstone melts the ice sealing the east trail, and Pip climbs to the Glacier Temple to face Shiverclaw and claim the Snowheart.

In the **final chapter**, an earthquake opens the west trail to Cinder Peak, where the crow sorcerer **Corvin Ashfeather**, the one who woke the guardians in the first place, waits in Ember Keep for the last of the three stones.

![Title screen](docs/title.png)

| Whisperwind Meadow | The Sunken Ruin | Gravelmaw |
|---|---|---|
| ![Meadow](docs/meadow.png) | ![Dungeon](docs/dungeon.png) | ![Boss](docs/boss.png) |

| Frostpeak Pass | The Glacier Temple | Shiverclaw |
|---|---|---|
| ![Frostpeak](docs/frostpeak.png) | ![Temple](docs/temple.png) | ![Shiverclaw](docs/shiverclaw.png) |

| Cinder Peak | Ember Keep | Corvin Ashfeather |
|---|---|---|
| ![Cinder Peak](docs/cinder.png) | ![Ember Keep](docs/emberkeep.png) | ![Corvin](docs/corvin.png) |

Every 3D model, the cel-shading, the pixel font, the HUD icons, the music and the sound effects are generated in code at start-up. There are no asset files and no content pipeline step.

## Running the game

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (a newer SDK works too).
2. From the repository folder, run:

   ```
   dotnet run --project src/PipGame -c Release
   ```

The first build downloads MonoGame from NuGet. The game opens in a 1280×720 window; press **F11** (or **Alt+Enter**) for fullscreen.

To make a stand-alone Windows build you can copy to another PC:

```
dotnet publish src/PipGame -c Release -r win-x64 --self-contained -o publish
```

Then run `publish/PipAndTheSunkenRuin.exe`.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | WASD / arrow keys | Left stick / D-pad |
| Sword | J or Space | X |
| Use item (bow / hookshot / bombs) | K | Y |
| Swap item | Q | RB |
| Spin attack | Hold J / Space after a swing, then release | Hold X, release |
| Roll (invulnerable) | L or Left Shift | B |
| Raise shield (hold) | I or Left Ctrl | LT / RT / LB |
| Talk / read / open | E or Enter | A |
| Pause menu | Esc or P | Start |
| Items & controls | Tab | Back |
| Fullscreen | F11 / Alt+Enter | |

Facing an NPC, sign, chest or door and pressing the sword button also talks to it or opens it.

## What's in the game

- **Bramblewick Village**: four villagers (Elder Rowan, Mira the shopkeeper, Tobbin the fisher frog and Wren the kid), each with hints that change as you progress. Mira sells a **Healing Tonic** (40 gems, carry one): if Pip would fall, it's drunk automatically and refills four hearts. She sells arrows too, once you have a bow.
- **Whisperwind Meadow**: slimes, spear goblins, an archer, an armoured beetle, cuttable bushes and a hidden clearing in the east woods.
- **The Sunken Ruin**: a 10-room dungeon with a room-locked camera and:
  - push-block and floor-switch puzzles
  - small keys and locked doors
  - shutter doors that seal until a room is cleared
  - a chasm crossed by shooting a stone eye to raise a bridge
  - a timed pair of eye switches
  - the **Bow**, a **Heart Container** and the **Big Key**
- **Gravelmaw**: a two-phase boss. After each ground slam, its chest eye opens. Hit the eye with an arrow to topple it, then strike its core with the sword. At half health it speeds up, hurls rocks and calls in slimes.
### Chapter two: Frostpeak

- **The east trail**: a wall of ice in the meadow's east woods. Once you have the Sunstone, examine it to melt it.
- **Frostpeak Pass**: a snowy mountain with a slippery frozen lake, ice bats, frost slimes, frost goblins and archers, and Old Pell the owl hermit at his camp. A hookshot-only ledge over a crevasse hides a purse of gems.
- **The Glacier Temple**: another 10-room dungeon built around ice and the new item:
  - floors of slippery ice, and push blocks that glide until something stops them
  - crystal turrets that fire ice shards along rows and columns
  - the **Hookshot**: it pulls you to wooden posts across chasms, dazes and drags in small foes, grabs far-off pickups and flips beetles
  - a chasm hall, an island you can only reach by hookshot (with a **Heart Container**), an ice rink with pits, and a sliding-block puzzle for the **Big Key**
- **Shiverclaw**: a giant frost crab. Its crystal shell turns swords and arrows. When it rears up, hookshot the iron ring under its shell to flip it, then strike its belly. At half health it scuttles faster, sprays more shards and shakes icicles from the ceiling.
- Press **Q / RB** to swap between the bow and the hookshot. Each dungeon keeps its own small keys and Big Key.

### Chapter three: Cinder Peak (the final chapter)

- **The west trail**: past the meadow's pond. A rockfall blocks it until the chapter-three earthquake shakes it loose.
- **Cinder Peak**: a volcano slope of ash and lava rivers, with fire vents, fire slimes, imps, fire bats and a magma beetle. Dagny the mole miner camps near the trail. Optional extras: a lava island reached with the hookshot, and a boulder you can bomb open to find a hidden cave.
- **Ember Keep**: the third 10-room dungeon. It has:
  - lava that burns (fall in and it costs two hearts)
  - rotating fire bars, flame vents and fire turrets
  - the **Bombs**: blast cracked walls and boulders, destroy turrets and magma beetles. Bombs set each other off, and they hurt Pip too.
  - puzzles that need every item: hookshot across a lava lake, shoot an eye with the bow to raise a bridge, bomb through cracked walls, push a block past a fire bar for the **Big Key**, plus a **Heart Container**
- **Corvin Ashfeather**: the final boss. He floats out of reach and hurls great fireballs: swing your sword to hit them back, and when one strikes him he drops to the floor for you to attack. At half health he wraps himself in orbiting flames and calls fire bats. Plant a bomb under him while he's chanting to break the shield. Arrows interrupt his spells, and the hookshot can drag him down when he isn't shielded. He hits back sometimes, so be ready to return the fireball twice.
- Mira now sells bombs too (5 for 20 gems). Bombs and arrows drop from pots and enemies when you're running low.

### Side quests and Heart Pieces

Talk to everyone: villagers ask favours as the story goes on. Open the pack (Tab / Back) and press Left/Right to see the **side quest log** and your Heart Pieces.

| Quest | From | Available | Reward |
|---|---|---|---|
| Tobbin's Lucky Lure | Tobbin (village pond) | once you have the sword | Heart Piece |
| A Flower in the Snow | Wren | chapter two | Heart Piece |
| Pell's Lost Purse | Old Pell (Frostpeak) | needs the hookshot | Heart Piece |
| Dagny's Pickaxe | Dagny (Cinder Peak) | needs the hookshot | Heart Piece |
| Mira's Fire Opal | Mira (shop) | chapter three, needs bombs | Big Quiver (50 arrows) and Big Bomb Bag (30 bombs) |

There are **8 Heart Pieces** in all: four from quests and four hidden in the world (one needs bombs, two need the hookshot, one is out on Frostpeak's frozen lake). Every four pieces make a new heart.

![Quest log](docs/quests.png)

### Menus and saving

- Title screen, pause menu (save, music volume, quit), inventory and controls screen, game over and continue, chapter endings that lead into the next chapter, and a final ending.
- One save slot, stored at `%APPDATA%\PipAndTheSunkenRuin\save1.json` on Windows. The title screen shows a summary of it (chapter, hearts, gems, play time).
- Pause menu settings: music volume, sound volume and controller rumble, saved to `settings.json` next to the save.
- In dungeons, a minimap in the bottom-right corner fills in as you explore. The boss room is marked once you have its Big Key.
- Once a dungeon's boss door is unlocked, a game over (or loading a save made in that dungeon) puts Pip just outside it instead of back at the entrance.
- Game feel: a brief hit-stop when blows land, controller rumble when you're hurt or near a blast, and a chime when a sealed room opens.

### Tips

- Beetles' shells block sword hits from the front. Sidestep their charge so they hit a wall and get dizzy, strike from behind, or flip them with an arrow.
- You can't be hurt mid-roll, and the shield stops spears and arrows from the front.
- Frostpeak's slimes and goblins are tougher, and a touch or a spear jab leaves Pip chilled: walking slowly for a couple of seconds. Rolling is still full speed.
- Cinder Peak's fire slimes leave embers where they land, and imps charge faster and jab harder than goblins. Roll through embers rather than walking.
- If a push block gets stuck, leave the room and come back: unsolved blocks reset.
- On ice, let go early: Pip keeps sliding. Blocks pushed onto ice glide until they hit something.
- The hookshot only grabs wooden posts with iron rings (and Shiverclaw's ring). Aim straight at them.
- Set a bomb down and walk away: the blast reaches about two tiles. Press E on a cracked wall to check it's breakable.

## How it's built

```
src/PipGame/
  Core/       renderer (CPU cel-shading + inverted-hull outlines), mesh builder, procedural models,
              pixel font, HUD icons, input, synthesised audio, save data
  World/      tile maps, the overworld and dungeon layouts, villagers, the world/camera/collision
  Entities/   the hero, enemies, the boss, props, pickups and projectiles
  Scenes/     title, play (HUD, dialogue, menus) and ending
  Testing/    a scripted test runner that plays the game and saves screenshots
```

- **No shaders to compile.** Lighting is quantised into three cel-shade bands on the CPU and written into vertex colours, so the stock `BasicEffect` is enough. Outlines use the inverted-hull trick: the back faces of a slightly inflated copy of each mesh, drawn in dark ink. Static scenery is pre-lit into vertex buffers, one per dungeon room.
- **No audio files.** Sound effects come from oscillators and filtered noise. The four music tracks (title, meadow, ruin, boss) and a victory fanfare are rendered by a small step sequencer with square, triangle and noise voices.

### Automated play-testing

The game can drive itself from a script, with virtual input at a fixed 60 fps, and save screenshots. This is how it was tested during development:

```
dotnet build src/PipGame -c Release
dotnet src/PipGame/bin/Release/net8.0/PipAndTheSunkenRuin.dll --test play --out screenshots
```

Scripts: `smoke` (title and start), `quests` (every side quest and Heart Piece), `tour`, `tour2` and `tour3` (a visit to every area in each chapter), `menus` (pause, save, shop, game over, continue, the Healing Tonic), `dialogue` (turning pages, closing, answering), `checkpoint` (respawning by the boss door; the frost and fire foes' tricks), `action` (shield, roll, bow, room transition, boss phases), `play`, `play2` and `play3`.

- `play` runs chapter one from new game: it gets the sword, cuts the brambles, solves every puzzle in the Sunken Ruin, beats Gravelmaw with arrows and the sword, and goes through the chapter-one ending into chapter two.
- `play2` runs chapter two: it melts the ice wall, climbs Frostpeak, solves the ice-block puzzles, gets the hookshot, hooks across every chasm, beats Shiverclaw with the hookshot and sword, and goes through the chapter-two ending into chapter three.
- `play3` runs the final chapter: it crosses Cinder Peak, gets the bombs, blasts the cracked walls, hooks across the lava lake, raises the lava bridge with the bow, beats Corvin by returning his fireballs and bombing his shield, and reaches the final ending.

The process exits with code 1 if any check fails.
