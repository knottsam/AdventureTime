# Pip and the Sunken Ruin

A small Zelda-style action-adventure in 2.5D, built with **MonoGame** and **C#**.

The ground under Bramblewick Village has been rumbling for three nights, and the flowers of Whisperwind Meadow are wilting. Pip the fox takes up Elder Rowan's old sword and heads for the Sunken Ruin, where the stone guardian Gravelmaw sits on the Sunstone.

![Title screen](docs/title.png)

| Whisperwind Meadow | The Sunken Ruin | Gravelmaw |
|---|---|---|
| ![Meadow](docs/meadow.png) | ![Dungeon](docs/dungeon.png) | ![Boss](docs/boss.png) |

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
| Bow (fire arrow) | K | Y |
| Roll (invulnerable) | L or Left Shift | B |
| Raise shield (hold) | I or Left Ctrl | LT / RT / LB |
| Talk / read / open | E or Enter | A |
| Pause menu | Esc or P | Start |
| Items & controls | Tab | Back |
| Fullscreen | F11 / Alt+Enter | |

Facing an NPC, sign, chest or door and pressing the sword button also talks to it or opens it.

## What's in the game

- **Bramblewick Village**: four villagers (Elder Rowan, Mira the shopkeeper, Tobbin the fisher frog and Wren the kid), each with hints that change as you progress. Mira sells arrows once you have a bow.
- **Whisperwind Meadow**: slimes, spear goblins, an archer, an armoured beetle, cuttable bushes and a hidden clearing in the east woods.
- **The Sunken Ruin**: a 10-room dungeon with a room-locked camera and:
  - push-block and floor-switch puzzles
  - small keys and locked doors
  - shutter doors that seal until a room is cleared
  - a chasm crossed by shooting a stone eye to raise a bridge
  - a timed pair of eye switches
  - the **Bow**, a **Heart Container** and the **Big Key**
- **Gravelmaw**: a two-phase boss. After each ground slam, its chest eye opens. Hit the eye with an arrow to topple it, then strike its core with the sword. At half health it speeds up, hurls rocks and calls in slimes.
- Title screen, pause menu (save, music volume, quit), inventory and controls screen, game over and continue, and an ending.
- One save slot, stored at `%APPDATA%\PipAndTheSunkenRuin\save1.json` on Windows.

### Tips

- Beetles' shells block sword hits from the front. Sidestep their charge so they hit a wall and get dizzy, strike from behind, or flip them with an arrow.
- You can't be hurt mid-roll, and the shield stops spears and arrows from the front.
- If a push block gets stuck, leave the room and come back: unsolved blocks reset.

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

Scripts: `smoke` (title and start), `tour` (a visit to every area), `menus` (pause, save, shop, game over, continue), `action` (shield, roll, bow, room transition, boss phases) and `play`. The `play` script runs a full playthrough: it gets the sword, cuts the brambles, solves every dungeon puzzle, beats Gravelmaw with arrows and the sword, and reaches the ending. The process exits with code 1 if any check fails.
