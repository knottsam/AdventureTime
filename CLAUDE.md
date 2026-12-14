# Pip and the Sunken Ruin

A top-down 3D action-adventure game in C# with MonoGame 3.8 DesktopGL on .NET 10. It has six chapters, each with an overworld area and a dungeon (chapter five's is the flooded Mossbrook Vale and the Mirewood Sanctum; chapter six, the last, greys every land and goes down through the Sunken Ruin into the Vault of Seasons). Everything is generated in code at start-up, including models, the pixel font, HUD icons, music and sound, so there are no asset files and no content pipeline. The README covers the game itself, the controls and the test scripts; read it for anything about what the game contains.

## Working with Sam

- **Ask before committing or pushing.** Put the question in its own paragraph at the end of the message. A yes covers that one commit only.
- **Never close or kill the game if Sam has it running.** While it runs, its build output is locked, so build to a separate folder instead (see Build).
- After finishing a change, build it, run the relevant test scripts with `tools/run-tests.sh` (all of them if the change touches movement, enemies, maps or randomness), look at the screenshots for anything visual, then report and ask about committing.
- When Sam reports a bug from play-testing, reproduce it with a test or probe before fixing it, and add a check that fails without the fix where practical.
- When Sam asks "what would be your next improvement?", propose one change with a short reason and wait for a yes before starting it.
- Sam uses this machine while tests run. If asked to stop, stop the background runs at once, then resume when asked.

## Build and run

```
dotnet run --project src/PipGame -c Release
```

If the game is already running, build into a separate folder so the locked files don't make the build fail silently:

```
dotnet build src/PipGame -c Release -o "$TEMP/pip-build"
```

A stand-alone Windows build: `dotnet publish src/PipGame -c Release -r win-x64 --self-contained -o publish` (the `publish/` folder is ignored by git).

## Tests

The game plays itself from scripts in `src/PipGame/Testing/TestScripts*.cs` (one file per chapter, plus Quests, Systems and others), with virtual input at a fixed 60 fps, and saves screenshots:

```
dotnet "$TEMP/pip-build/PipAndTheSunkenRuin.dll" --test menus --out "$TEMP/pip-tests/menus" --mute
```

- The exit code is 1 if any check failed; search the output for `FAIL`.
- `tools/run-tests.sh` (Git Bash) builds to `$TEMP/pip-build` and runs every script eight at a time in about 20 seconds, slowest first, then prints one summary. Give names to run only those; `--no-build`, `-j N` and `--silent` as in its header. Output goes to `$TEMP/pip-tests/<name>` and `<name>.txt`. Under that load the game runs slower than real time, so a wait on background work (music building) must use `UntilSeconds`, not a frame count. About one full run in five takes about three minutes instead of 20 seconds: a few of the first scripts to start run very slowly while the rest run normally, and every check still passes. The cause is unknown (perhaps Windows throttling some game windows); it costs only time.
- The 31 scripts: smoke menus action tour tour2 tour3 quests play play2 play3 checkpoint dialogue gale play4 quests4 spawns traps audio saving vale caves collect play5 play6 bigrooms floors world gallery farm lodge mine. One after another they take about two minutes.
- In test mode the save and settings go to the `--out` folder (via `PIP_SAVE_DIR`), never Sam's real save. That save folder is emptied when a run starts, so re-running a script into the same folder starts fresh (otherwise Continue would top the title menu and the script would carry on the old game).
- Shared helpers (in TestScripts.cs, or TestRunner.cs for the basic steps): `Do`, `Wait`, `Check`, `Until`, `Press`, `Move`, `PathTo`, `WalkTo`, `Fight`, `Hook`, `OpenChest`, `SkipDialogue`, `Teleport`, `Room`, `G(cx, cy, lx, ly)` (a point in dungeon room cx,cy), `Chapter2Start` to `Chapter6Start`, `Shot(name)`. Test mode only draws for screenshots, so checks on what's drawn (HUD fades, banners) wait with `Drawn(frames)`.
- `Room` and `Teleport` into another dungeon room trigger the room-transition slide; teleport within the current room when that matters.
- **Each map has its own random sequence** (`GameWorld.Rng`), restarted as the map loads from its name and how many times it has loaded (`GameWorld.SeedFor`). So a change to one map can no longer upset another, but within a map, changing how an enemy moves or removing a single tree or boulder can still change its drops and fights later on. When a script breaks far from the change, look for that before blaming the change; fix the script's fragile step (clear drops, kill bats first and so on) rather than the game.
- `spawns` checks no enemy starts inside anything solid and no doorway is blocked; `traps` searches every map for spots Pip can reach but not leave (`TrapSearch.cs`), and with jump edges checks the Jump Feather opens nothing new on the older maps but the listed jump secrets (`JumpSecrets` in TestScripts.Systems.cs: and with swimming checks the Flippers open nothing but the listed `SwimSecrets` (same file), while the Sanctum has no traps at either water level and the Vault of Seasons none at any season (checked in `play6`). Add any new one there).
- `audio` builds every sound offline and checks it (silence, clipping, loop clicks, stereo), then checks live playback. It always runs with real audio at zero volume, even with `--mute`; `--silent` does the same for any other script. Every script fails if the game asks for a music track missing from `Audio.Tracks`. `--dump-audio <dir>` writes all sounds to WAV for listening.

## Code map

```
src/PipGame/
  PipApp.cs   the Game class: scenes, settings, rumble, test mode
  Core/       Renderer3D (CPU cel-shading, inverted-hull outlines; its Grey drains colour), Mesh, Rig (jointed models: parts turning on pivots, poses that ease into each other), Models*, PixelFont, Ui,
              Input + Bindings (remappable controls), UiFrames (the menus' frame, ribbon, tabs, key caps, meters and bars), Audio (synthesised), SaveData, Settings
  World/      Map (tiles), GameWorld (entities, camera, collision), Maps (which map is which),
              one file per later chapter (Frostpeak, Cinder (and Mine: Cinder Peak grew south only, from 44 by 40 to `Mine.CinderW` by `CinderH`, with the lower camp; Dagny's mine is a map of its own, its carts running on `Map.Rails`), Gale, GaleSpire, Mossbrook, Sanctum (chapter five's dungeon and its tide), Vault (chapter six's dungeon, its seasons and middle-room puzzles), Caves (the five small caves and their mouths); chapter one's
              meadow and Sunken Ruin are in Maps.cs, and Maps.All lists every map), Farm (Bramble Farm, the copse and the Old Orchard, the meadow's newer ground; the meadow grew east and south only, from 48 by 44 to `Maps.MeadowW` by `MeadowH`, so no older coordinate moved; `Maps.FormerSizes` lets the map page keep an older save's explored blocks), Lodge (Hoarfrost Lodge and the Upper Slopes: Frostpeak grew east only, from 44 by 40 to `Lodge.FrostW` by `FrostH`, its old east edge kept as a belt of woods; the slopes are a map of their own up the cable car), RoomBuilder (dungeon rooms), Npcs, Quests (side quests, Marlo, the Long Swap),
              Shells (where the thirty glimmer shells are), OwlPost (Pell's owl perches, one in each land)
  Entities/   Player, Enemies (base Enemy class and chapter-one foes), Frost, Fire, Wind, Vale (Gulper), Mire (tide crystals, pike,
              mud crabs, Snapjaw, Dredgemaw), Seasons (the vault's season crystals, dial sockets, great sails, ice wall, orchard trees and the ruin's stair), Guardians (the vault's four wing guardians), Seasonbound (Corvin's last fight, the core's sockets, the little crow), Farm (the field moles), Lodge (the snow wolves, which share `WolfPose` with Rimefang, Flurry the leveret, the cable car), Mine (the rock crawlers, mine carts and points levers), Boss1-4,
              Props, Pickups
  Scenes/     PlayScene (life cycle, update, draw, saving) with .Dialogue, .Hud, .Items and .Menus
              (pause, Controls screen, inventory, game over) as partial-class files, MenuScenes (title,
              chapter endings)
  Testing/    TestRunner, TestScripts (list and helpers) with .Chapter1-.Chapter4, .Quests and
              .Systems, .Vale, .Caves, .Collect, .World, .Farm, .Lodge, .Mine, .Chapter5 (play5), .Chapter6 (play6), .Gallery (every rigged creature in every pose), TrapSearch
```

Conventions worth knowing:

- Positions are `Vector2` on the ground plane: X east, Y south (3D Z). `Entity.Pos3` gives the 3D point. `C(x, y)` in map files is the centre of tile x,y.
- Dungeons are grids of room cells 16 by 12 tiles (`Map.RoomW`, `Map.RoomH`). A big room (`RoomBuilder.BigRoom`, listed in `Map.BigRooms`) joins several cells into one room named by its top-left cell: `RoomOf`, `RoomRect` and `CurrentRoom` work in rooms, `Map.CellOf` in cells, and the camera scrolls across a big room with Pip. The Sunken Ruin's entrance hall (1,3) is two cells wide; the Windmill Spire's mill floor (1,2) is two cells wide; Ember Keep's Cinder Pit (2,2) is two cells tall and fought in two waves (`Fight` carries straight on into the second). A dungeon can have floors (`Map.Floors`, blocks of cells the same size; the first holds the boss room): `Stairs` join them and `Map.Drops` mark holes that land Pip on the floor below, both through `PlayScene.MoveWithin`, which moves Pip without reloading the map. The Glacier Temple's Undercroft (B1) is `Frostpeak.Below` cells east of the temple. Enemies can't leave their room.
- Collision is `GameWorld.BoxBlocked` / `GameWorld.Move` (axis-separated, sub-stepped). Bats fly over holes; ground enemies use `SteerMove` to get round things.
- Overworld trees and boulders are scattered with `Hash(x, y, seed)`, not the shared random sequence. The scatter skips paths, special areas and enemy spawn tiles.
- Audio is synthesised at 44.1 kHz (`Core/Audio.cs`). Music tracks are rendered in stereo on a background thread at start-up, through a low-pass filter and reverb; Sam asked for a warm, soothing sound rather than a bright one, so keep new music and sounds soft. `PlayMusic` fades between tracks, except the boss themes and fanfare, which cut in at once. A new track must be added to `Audio.Tracks`.
- Entities play sounds with `PlaySound(name)`, which pans and fades them by their place on screen; `Audio.Play(name)` without a position plays in the middle (Pip, tunes, menus).
- Player-facing text uses action tokens such as `{Sword}`, `{Item}` and `{Swap}`; `Input.Expand` swaps in the key or button bound to that action on the device last used. Never hard-code a key name in game text.
- Settings (volumes, rumble, key and button bindings) are in `settings.json`, and the save in `save1.json`, both in `%APPDATA%\PipAndTheSunkenRuin`. `SaveData.Write` writes safely (temporary file, swap, `save1.json.bak` backup that `Read` falls back to) and returns false on failure; `PlayScene.AutoSave` saves on a new area, dungeon room, item and on leaving.
- The HUD keeps to the corners (hearts top left, item slots top right, counters bottom left, dungeon map bottom right) and fades a block when Pip or an enemy is under it. It is hidden while the pause menu, the Controls screen or the pack is open.
- Creatures built from moving parts use `Rig` (Core/Rig.cs): a `RigModel` of part meshes built in place in model space, each with a pivot and a parent, and a per-creature `Rig` whose target pose is set each frame (turn, shift and scale per part) from the creature's state and eased towards. Each one implements `IPosable` (pose names and a `GalleryPose` that holds it still) and is listed in `GalleryModels` (TestScripts.Gallery.cs), so the `gallery` script shows every pose.

## Where things stand

- Sam has play-tested the whole game, chapters one to six with all the side content, and it works well with little to report (2026-12-14). The next big piece of work is planned in docs/expansion-plan.md. Chapter six is being built in six steps (design agreed 2026-12-10): 1 story opening, grey lands, the vault's shell and seasons (done); 2 the four wings' puzzle rooms (done: the Bloom Gallery, Forge Gallery, Windloft and Frozen Cistern); 3 their new guardians (Thornroot in spring with the bow and feather, Slagwyrm in summer with bombs, Old Hollowhat in autumn with the fan and hookshot, Rimefang in winter with the shield on ice) (done, in Entities/Guardians.cs); 4 the middle rooms' season puzzles, the Turning Room's Big Key puzzle and the Sleeping Orchard's Heart Piece at (3,1) (done: summer dries the pools, the Turning Room and the orchard; the Heart Piece makes 21, so the last one leaves a quarter heart over); 5 Corvin, Seasonbound, in the Turning Core (four-season phase, a tide phase, the stones break free; he is redeemed, not killed) (done: he seals the crystal on his side, turning the year with the other breaks his ward; batted-back water orbs in the flooded tide phase; `Vault.RedeemedFlag` set once he's a crow; `HomeFlag` is left for step six); 6 the last ending, music, colour coming back (done: `PlayScene.FinishChapter(6)` after his apology sets `chapter6_done`, `Vault.HomeFlag` and `Cleared`; the EndingScene starts grey and lowers `Map.GreyAmount` in steps; new tracks `seasonbound` and `finale`; afterwards the stones ring the village well and Corvin sweeps the square). Chapter six is complete.
- Recent work, newest first: Cinder Peak grown south (the lower camp with Flint, Cobble and Rubble the moles, rock crawlers on the rig that curl and roll and end belly up off the shield, a second wall or the hookshot, Dagny's mine with ridden carts and a points lever, Rubble's cave-in errand (bombs, chapter three), the hot pool's islet (Flippers) and the ash nook (Gale Fan) with two shells moved there under their old ids; the trap search rides the carts; the `mine` script), Frostpeak Pass grown east (Hoarfrost Lodge with Juniper, Old Fennel, Birch and Flurry the snow hares, the hot springs, snow wolves hunting in pairs on Rimefang's rig, Flurry's errand, the cable car freed by the Gale Fan up to the Upper Slopes with the Floe Tarn (jump) and the cornice (fan); two shells moved there under their old ids; the `lodge` script), Phase 2 begun with Whisperwind Meadow grown east and south (Bramble Farm with Burdock, Marigold and Tansy the badgers, the field moles on the rig and Burdock's errand, the windmill the Gale Fan turns, the mill race up to a pool under the hill; the copse; the Old Orchard behind a warp; the pond and deep-pond Heart Pieces and three shells moved out to them under their old ids; the `farm` script), the menus restyled (a shared frame and page in Core/UiFrames.cs, the pack's pages as tabs, key caps, meters, a large shaded heart on the Pieces of Heart page; the HUD hidden under menus), step 1b of the expansion plan: the rig (Core/Rig.cs), the `gallery` script, Rimefang rebuilt as a wolf (trot, crouch before the lunge, lunge, skid on a miss, dazed, flinch, dying), Snapjaw (legs paddling, head drawn into the shell before a charge, jaw snapping, legs waving on its back) and Gulper (back legs kicking out on the leap, throat puffing while winded, blinking eyes, squash and stretch), chapter six steps two to six (wing galleries, guardians, season puzzles, Corvin Seasonbound, the last ending), chapter six step one (Corvin steals the stones after the chapter-five ending; outdoor maps greyed while `Vault.ColourGone`, with living things and pickups kept in colour; the stair in the Sunken Ruin's entrance hall; the Vault of Seasons' fourteen rooms with per-room themes (`Map.RoomThemes`), season crystals cycling the recovered seasons, season tiles (pools, trellises with the new `Tile.Vines`, lava channels) and the three one-way gates; wings and the Turning Core are placeholders for now; SaveData moves a finished chapter-five save on to chapter six), chapter five (the flood, the Flippers and swimming, swim secrets, the Mirewood Sanctum with its tide crystals, Snapjaw and Dredgemaw, the Tidestone and the last ending; SaveData moves a finished chapter-four save on to chapter five), thirty glimmer shells (Shells.cs places them after a map is built; Marlo the tortoise in Reedholm rewards 10, 20 and 30: a second tonic bottle, the Hearty Charm, the Golden Shell), the Long Swap trading chain (Quests.Trades, SaveData.TradeStep; ends with Rowan's Guard Charm), Healing Tonics counted (SaveData.Tonics), five small caves with a charm each (Caves.cs; the pack's Charms page; worn charms change drops, roll, spin charge, falls and gem pickup), Mossbrook Vale (the south road, Reedholm, the Rootwood Burrow, the Jump Feather, Gulper, Hazel's moonpetal, jump secrets in the older maps), rebuilt cracked walls and boulders, the Ember Blade, the parallel test runner, splitting PlayScene and TestScripts into partial-class files, tests starting from an empty save folder, boss banners placed clear of Pip, autosave with safe save files, positional sound effects, the `audio` test script, stereo music, music fades, and a warmer, softer sound overall. `git log` has the details.

## Files and git

- The repo stores text files with CRLF line endings (`.gitattributes`: `* text=auto eol=crlf`). Keep edited files CRLF (for example `unix2dos -q <file>`). Shell scripts (`*.sh`) are the exception: they stay LF so Git Bash can run them. Shell tools like perl and sed need `\r?\n` in multi-line patterns on these files.
- There is no Python on this machine; use the shell, perl or C#.
- Work on `main`. Commit messages: a short summary line, then a few bullet points on what changed and why.
- Update the README when a change adds or alters something a player or tester would notice (controls, menus, test scripts).
