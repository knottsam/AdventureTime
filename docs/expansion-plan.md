# Expansion plan: a bigger, deeper Pip

A plan for making the game longer and richer: bigger lands with more in them, more complex dungeons, a stronger story thread, and more to do between and after the chapters. Phases 0 to 3, step 1b, a restyle of the menus (2026-12-15), Foxglove Cave, the story thread of Phase 4 and the completion tracker (2026-12-16) are done; the rest of Phases 4 to 6 is not built yet, apart from the part of Phase 5 already done. "Where the expansion stands" below says what is next. Each phase is meant to be finished, tested and play-tested before the next starts, and each can be dropped or reordered.

## Where the game stood before the expansion

This is the game as it was on 2026-12-14, before Phase 2. The list of what was thin is what the phases set out to fix.

| | Before Phase 2 |
|---|---|
| Overworlds | five lands, 44–48 × 40–44 tiles each. The screen shows about 19 × 11 tiles, so each land is about ten screens. |
| Dungeons | Sunken Ruin 9 rooms, Rootwood Burrow 5, Glacier Temple 9 plus the Undercroft, Ember Keep 9, Windmill Spire 9, Mirewood Sanctum 11, Vault of Seasons 15 |
| Caves | five, two rooms each, one charm each |
| Items | sword, shield, bow, hookshot, bombs, Gale Fan, Jump Feather, Flippers, tonics, charms |
| Foes | about a dozen kinds, mostly recoloured per land (slime, goblin, archer, beetle, bat, turret, crab, pike, hawk), plus 7 bosses, a mini-boss and 4 guardians |
| Side content | 10 quests, the Long Swap, 21 Heart Pieces, 30 glimmer shells, 7 charms |
| NPCs | Bramblewick 4, Reedholm 4, one hermit in each other land (Pell, Dagny, Bryn) |

Chapter six was built to Sam's choices of 2026-12-10, which stand: four new guardians for the Vault's wings rather than echoes of old bosses; a classic linear order, the wings in a fixed sequence with each recovered stone opening the next; Corvin redeemed, left an ordinary crow sweeping Bramblewick's square, not killed; and the overworld grey while the stones are gone.

What works well, and should be kept: every item has uses in every later land (jump and swim secrets), the Sanctum's tide and the Vault's seasons are good dungeon-wide mechanics, and every chapter changes the villagers' lines.

What is thin:

1. **The lands are corridors.** Each land is one route to its dungeon with a few side pockets. There is little to find off the path, and only one NPC outside the two villages.
2. **The dungeons are mostly linear.** In the 9-room dungeons each room holds one puzzle and the key route rarely doubles back. Only the Sanctum (tide) and the Vault (seasons) have state that changes the whole dungeon, and only the Sanctum has a mini-boss.
3. **The story is told in endings and village lines.** Corvin appears from chapter three. His motive ("Nothing ever came when I called") arrives only in the last scene, with nothing earlier to set it up.
4. **There is little to do apart from fighting and puzzles.** There are no mini-games, nowhere to spend gems after the shop and the Ember Blade, and nothing to do after the game but walk round.
5. **Some bosses barely move.** Rimefang, Snapjaw and Gulper were each drawn as one rigid mesh that only bobbed, squashed or tilted, and Rimefang, meant to be a great white wolf, read as a polar bear; step 1b rebuilt all three on a rig (done). Old Hollowhat was rebuilt on the rig too (2026-12-16); Slagwyrm and Dredgemaw are still stiff. Gravelmaw, Shiverclaw, Corvin and Stormwing are built from separate parts that move, so they hold up better.

## Where the expansion stands (2026-12-16)

Done and committed: Phases 0 and 1, step 1b (the rig and gallery), the menus restyled, Phase 2 (the meadow, Frostpeak, Cinder Peak, the Gale Isles and Mossbrook's Mirewood), Phase 3 (a new wing, a mechanic with two states, a mini-boss on the rig and a map and compass in all six older dungeons), Foxglove Cave grown (the first of the five small caves) and step 2, the story thread. All 40 test scripts pass (`tools/run-tests.sh`), and the latest work is pushed to `main`.

| Dungeon | Rooms now | New wing | Mechanic | Mini-boss | Script |
|---|---|---|---|---|---|
| Sunken Ruin | 13 | sunlit east wing | sun shutters | the Stone Hound | `wing` |
| Rootwood Burrow | 9 | lower floor (B1) | sluice wheels, root bridges | Grubbletooth | `roots` |
| Glacier Temple | 14 | meltwater halls in the Undercroft | braziers thaw, crystals freeze | Rimecoil | `thaw` |
| Ember Keep | 15 | lava works (B1) | cooling valves | Cinderjaw | `lava` |
| Windmill Spire | 14 | the loft (2F) | wind vanes | Windhover | `loft` |
| Mirewood Sanctum | 15 | sunken wing | floodgates against the tide | Siltclaw | `drowned` |
| Vault of Seasons | 16 | the quiet room (the Old Song) | seasons | four guardians | `play6` |

**Not yet play-tested** (Sam's design choices for each are in the paragraphs below):

- The Gale Isles as grown in Phase 2, and the Mirewood. (Sam has played the grown meadow, and most of the grown Frostpeak and Cinder Peak, by 2026-12-16.)
- All six Phase 3 dungeon wings, and the first-floor leftovers: the burrow's cistern ledge, the frozen moat, the slag sluice and the windward gallery.
- Foxglove Cave's four rooms and Gravelback the cave snail. The other four caves wait on this play-test.
- The story thread: the twelve song stones (are the outdoor ones too hidden or too easy?), the Old Song pack page, the Vault's quiet room and its scene, and the crows (do they read clearly at their size?).

Smaller things also done since Phase 3 (2026-12-15 and 16): music for Bramble Farm and Hoarfrost Lodge (`Map.MusicAreas`); a safeguard that frees Pip when boxed in and logs it to `stuck.log`; a revealed chest no longer pushes Pip into a wall; a shortcut back from the ruin's wing; the Jump Feather on a button of its own (O, RT); the mine rails curving round their corners; a check that the Heart Pieces add up to 21 (`collect`); and a fix so that O and RT really jump (the input code had left the Jump action out, and `menus` now checks that every action's default key presses it). The completion tracker: a Progress page in the pack and a percentage on the title screen (`World/Completion.cs`, checked in `collect`).

**Next, in order:**

1. **Play-test** everything in the list above, and fix what turns up (reproduce each bug in a test first).
2. **The other four small caves** (Icicle Grotto, the Smoke Hole, Gust Hollow and Glowworm Grotto), grown like Foxglove: a two-by-two loop, one small key, a new rigged guardian each (see Foxglove Cave under Phase 3 for the full recipe). Start only after Sam has played Foxglove.
3. **The rest of step 4 of the suggested order:** fishing (the completion tracker is done). Then step 6 (chapter interludes and villager arcs), step 7 and step 8.
4. **Phase 5's remaining animation** (Slagwyrm, Dredgemaw, ordinary foes; Old Hollowhat is done) at any point as a change of pace.

## Phase 0: play-test what exists (done)

Done on 2026-12-14: Sam has played the whole game, and it works well with little to report. Phase 1 can start without bug fixing first.

## Phase 1: groundwork for bigger lands (done, 2026-12-14)

These are engine changes with no new content. Bigger maps need them first.

1. **Draw only nearby overworld scenery.** `Map.BuildStatic` builds an overworld as a single batch that is drawn whole every frame. Split it into chunks (16 × 12 tiles, like dungeon rooms) keyed by position, and draw only the chunks near the camera. `StaticBatch.Chunk.Key` and `DrawStatic`'s visibility test already support this. Measure frame time on today's largest map before and after.
2. **An overworld map page in the pack.** It shows the current land, fills in as Pip explores (like the dungeon minimap), and marks villages, dungeons, caves, found Heart Pieces and quest targets. Bigger lands need this, or players get lost.
3. **Fast travel: Pell's owl perches.** One perch per land, lit when Pip first reaches it. At a lit perch, Old Pell's owls carry Pip to any other lit perch. Pell is an owl hermit, so this fits the story, and it unlocks in chapter two, when the trips start getting long. (Alternative: Bryn's kites, after chapter four.)
4. **One random sequence per map.** `GameWorld.Rng` is one sequence for the whole game, so removing a tree in the meadow can change a fight in Ember Keep. Reseed it on each map load from a fixed seed and the map's name. Every play script will need one round of repair after this change. Afterwards, adding content to one land stops breaking scripts in the others. Do this before the big map edits, not after.
5. **Linked sub-areas.** Some new regions work better as separate small maps behind a warp, like the caves, than as a bigger main map: a hidden valley, a mine, an island. This needs only `Warp`. The `world` script now checks every door in every map lands Pip on open ground, clear of solid things and other doors (Mossbrook both flooded and dry). A helper that builds both ends of a door from one entry waits for Phase 2's first new area, where it will have something to build.
6. **Test cost.** `traps` and `spawns` search every map, and their time grows with map area. Check the run time after each land grows. Keep the full run under about a minute (eight at a time).

**Tests:** a `world` script (perch travel between every pair of lit perches, the map page fills in and its markers are right, draw-chunk culling hides far scenery), plus every existing script passing after the reseed.

## Phase 2: bigger lands

Grow each land by about half to double its area (for example the meadow from 48 × 44 to about 72 × 60), or add one or two linked sub-areas. Each land gets:

- **a new region** with its own look, off the main route
- **a small settlement or camp** with two or three NPCs, so the lands feel lived in
- **a new foe**, not a recolour
- **secrets for later items**, so every land is worth revisiting with every item, as jump and swim secrets already are
- **some of the existing Heart Pieces and glimmer shells moved out into the new regions**: the totals stay at 21 pieces and 30 shells, spread more thinly over more ground

Ideas per land (Sam agreed these on 2026-12-14; the details of each are still to be agreed as each land is built, as chapter six was):

| Land | New region | People | New foe | Later-item secrets |
|---|---|---|---|---|
| Whisperwind Meadow | **Bramble Farm** to the south-east (built, 2026-12-14): fields, a windmill, a scarecrow; **the Old Orchard** to the north-west | the farmer badger family | **burrowing moles** that pop up and throw dirt (bomb the holes, or hit them as they surface) | fan the farm's windmill, hook across the orchard brook, swim under the mill race |
| Frostpeak Pass | **the Upper Slopes** above the frozen lake, with a cable car worked by a pinwheel | a hot-spring lodge run by a family of snow hares | **snow wolves** that hunt in pairs and circle | a fan-blown snow cornice, a jump route over ice floes |
| Cinder Peak | **Dagny's mine**, grown from a shaft into a three-room mine with mine carts | the mole miners' camp (Dagny's crew) | **rock crawlers**, armoured like beetles, that roll at Pip | swim the hot pools, fan the ash clouds away to find paths |
| Gale Isles | **two more islands**: a lighthouse isle and a cloud-whale's back | **Aerie**, Bryn's village of kite-makers | **storm sprites** that ride the wind and can only be hit after a gust | a feather jump between islands, swimming in a rain lake |
| Mossbrook Vale | **the Mirewood** east of the marsh, a drowned forest | Reedholm grows: a ferry stop and a fisher's hut | **marsh lights** that lure Pip into deep water | dive spots, hook across the canopy, bomb root walls |

**Tests:** each grown land gets its tour updated, a check that every new Heart Piece and shell is reachable with only the items it lists (extend `collect`), and `JumpSecrets` / `SwimSecrets` updated.

**The meadow (built, 2026-12-14).** Sam has played it and it works well, so the same recipe goes on to the other lands: grow the map east or south only, so nothing already there moves; put special places on small maps of their own behind a warp; one new foe on the rig; a family or camp with one errand; moved items under their old ids; and a check on foot that no story barrier can be walked round. Sam chose: grow the main map east and south only (48 by 44 to 68 by 56), so nothing already there moved; the Old Orchard as a small map of its own behind a warp through the north-west woods; moles that tunnel, surface, throw a clod and duck, struck only when up and flushed out by a bomb, in the turnip field only; the badger family (Burdock, Marigold, Tansy) with one errand, clearing the moles, for 50 gems. The pond island's heart piece moved across the orchard brook (hookshot), the deep pond's under the hill at the end of the mill race (Flippers), and three meadow shells to the orchard, behind the barn and into the windmill (Gale Fan), all under their old ids so an old save counts nothing twice. Also a copse south-west of the village with a gem chest. The old meadow's edge stays as a belt of woods between it and the new ground. The farm has its own track since 2026-12-15 (`Map.MusicAreas`). Not done yet: the Sunken Ruin's east wing (Phase 3), which the suggested order pairs with the meadow.

**Frostpeak (built, 2026-12-14, not yet play-tested).** Sam chose the same recipe again: grow east only (44 by 40 to 68 by 40), keeping the old east edge as a belt of woods with one way through; Hoarfrost Lodge and its hot springs there, with Juniper, Old Fennel, Birch and Flurry the snow hares; the cable car's wind wheel frozen until the Gale Fan comes, so the lodge opens in chapter two and the Upper Slopes reward a return; the Upper Slopes as a small map of their own (the Floe Tarn crossed with the Jump Feather, the cornice blown out of a gully with the fan, room left east of the station for Phase 3's ice slide); snow wolves on the rig (Rimefang's build, smaller and grey, sharing its poses) hunting in pairs that circle on opposite sides and take turns, one feinting while the other springs; and Flurry, the lost leveret, led home through the wolves' woods, hiding whenever a wolf comes near. Two shells moved up to the slopes under their old ids. The lodge has its own track since 2026-12-15.

**Cinder Peak (built, 2026-12-14, not yet play-tested).** Sam chose: grow south only (44 by 40 to 44 by 56), the old south rim kept with one gap for the path down; the lower camp there, with Dagny's crew (Flint the foreman, Cobble the cook) and Rubble her nephew; the mine as a small map of its own, three rooms behind a headframe at the camp, with mine carts Pip rides on rails over drops and lava and a points lever struck with the sword or an arrow; rock crawlers on the rig, armoured, that curl and roll straight at Pip, bounce off one wall, and end on their backs off the shield, a second wall or the hookshot; and Rubble trapped behind a cave-in at the bottom (bombs, so a chapter-three errand, Dagny's reward). The hot pool's islet (the Flippers) and the ash nook (the Gale Fan) each hold a shell moved down under its old id. Not done: the mine-cart run of Phase 3 (a timed ride), which can reuse these carts and rails.

**The Gale Isles (built, 2026-12-14, not yet play-tested).** Sam chose: grow east only (48 by 44 to 68 by 44); Aerie, the kite-makers' village (Tamsin and Wick), over a bridge from East Isle, and the lighthouse isle north of it, both open in chapter four; storm sprites on the rig whose whirl of wind turns every blade until a gust of the Gale Fan strips it, and which blow Pip towards the drop near an edge; and Morrow the heron's errand to relight the lighthouse: one lens piece on a rock a hop off the point (the Jump Feather), one on the islet in the rain lake (the Flippers), and one on the cloud-whale's back behind a bank of cloud (the Gale Fan). The whale comes to Aerie's dock once two pieces are fitted and stays for good; its back is a small map of its own. Two shells moved out to the new ground under their old ids. That finishes Phase 2. Not done: the whale as a ride between isles, and Bryn's kite race of Phase 3.

**Mossbrook Vale's Mirewood (built, 2026-12-16, not yet play-tested).** Sam chose: the Mirewood is a map of its own (44 by 30), reached by Ottilie's punt from a new ferry stop on the brook at Reedholm, beside the hut of Fen the kingfisher, an old fisher; Mossbrook itself did not grow. It opens in chapter two, with parts that wait for later items. Marsh lights, on the rig, drift over the water and float out to beckon when Pip is near it, tugging him towards the deep; held at the edge for a moment without the Flippers he goes in (a little hurt), and the light flits off. The shield braces against the tug; bright, nothing touches them, but a gust or an arrow snuffs one for the sword. They glide over deep water, which stops every other foe (`Enemy.SkimsWater`). Fen's errand is to relight the three ferry lanterns: one on an isle of hook posts, one in a hollow walled in by a boulder (bombs), one on an islet in the open water (the Flippers), and the lights keep away from a lit lantern. The reward is the Heart Piece that sat in Mossbrook's marsh, moved to Fen (the marsh now holds a red gem; an older save that took it gets gems). A shell moved to the Mirewood under its old id. That finishes Phase 2's table. Not done: dive spots.

## Phase 3: more complex dungeons (done, 2026-12-15, not yet play-tested)

Prefer **adding to** the existing dungeons over rebuilding them. The play scripts walk through every room, so a rebuilt room means a rewritten script, while new wings leave the old route alone.

**The Sunken Ruin's sunlit wing (built, 2026-12-15, not yet play-tested).** Sam chose: a door at the great hall's east end, open in chapter one, into an optional wing of four rooms in a new column east (the ruin grew from 48 to 64 wide, so no older room moved and the play scripts are untouched); sun shutters shot open with arrows, whose light melts the shades (which a blade passes through in the dark) and shows walkways of sun-glass across the pits, with one room needing both of its windows open at once and one carrying the light by two mirrors turned with the sword onto a sun crystal; the Stone Hound as the mini-boss, on the wolf rig, its hide turning every blow until it is lured through a pool of sunlight and sets solid; and the map and compass as the wing's prizes, the start of the map-and-compass idea below (the minimap hides unseen rooms in a dungeon with a map until it is found; the compass marks unopened chests and the boss room). A room once lit stays lit. That makes the ruin 13 rooms. Since added: a shortcut back, the mirror room's west door into the big-key room (2,1), its bar lifted from the wing side once the hound is beaten (Sam chose it over a stair out of the lair; a player who does the wing early can reach the big key before the second small key, which changes the order but can't trap anyone).

**The Rootwood Burrow's lower floor (built, 2026-12-15, not yet play-tested).** Sam chose: a new hole in the root gallery that drops Pip unhurt into a lower burrow (like the Glacier Temple's chasm), with a stair back up to the entrance hall, sealed from above until it is climbed; an optional side route, so the main way to the feather and Gulper is unchanged (the burrow grew east only, from 48 to 96 wide, and is now two floors, 1F and B1). Sluice wheels struck with the sword water the whole floor or dry it, two states like the Sanctum's tide: watered, root bridges grow over the holes and roots choke two doorways; dry, the bridges wither and the doorways clear. The mini-boss is Grubbletooth, a great mole on the field mole's rig, who tunnels under Pip and bursts up where he stood, and can only be struck when he bursts up through a grown snare of root. The prizes are the map (out over a root bridge) and the compass (behind the mole). That makes the burrow 9 rooms. Since added: a second use of the feather, a ledge in the cistern behind a one-tile gap whose root bridge grows only while both ways into the cistern are choked, with a gem hoard on it.

**The Glacier Temple's meltwater halls (built, 2026-12-15, not yet play-tested).** Sam chose: grow the Undercroft with caverns south of the drop cavern, so nothing on the first floor moved (two were enough to reach the target of 14 rooms); thaw and freeze per room, with cold braziers lit by a burning arrow (an arrow flown through a torch catches fire, for any torch in the game), the Ember Blade or a blast, and frost crystals struck with the sword to refreeze; thawed, the ice floors melt to water, frozen falls (`Tile.Icefall`) open and blocks of ice float as rafts that drift until the water ends; the mini-boss is Rimecoil, an ice serpent on a new rig that swims under its thawed pool, rears across from Pip and breathes a path of ice to its resting head, which is when to strike; the map is on a ledge reached by raft (the block slid into place while frozen), the compass behind the serpent. Since added: the thaw on the first floor, the frozen moat in the crystal turrets' room (2,3), an island ringed by a frozen fall, reached by a raft and left by freezing it into the ring from the island.

**Ember Keep's lava works (built, 2026-12-15, not yet play-tested).** Sam chose: a basement grown east (the keep went from 48 to 96 wide and is now two floors, 1F and B1), with a stair down from the hub and a stair up into the entrance hall, sealed from above until it is climbed, so nothing on the first floor moved and the play scripts are untouched; cooling valves struck with the sword that drain the whole basement or flood it back, two states like the burrow's water: drained, the lava basins cool to a crust that can be walked and the shafts empty to a drop; flooded, the basins burn and slabs of pumice float up to bridge the shafts. The mini-boss is Cinderjaw, a magma salamander on a new rig that swims its pool out of reach and surfaces to spit fire; drained, it is stranded on the crust and can be struck twice before it roars and floods the works again. The prizes are the map (in the crust gallery, reached over the crust and then a pumice bridge) and the compass (behind the salamander). That makes the keep 14 rooms. Since added: lava that rises and falls on the first floor, the slag sluice, a new room in the empty cell (0,0) north of the heart room with a level of its own and a valve an arrow turns; that makes the keep 15 rooms.

**The Windmill Spire's loft (built, 2026-12-15, not yet play-tested).** Sam chose: a top floor grown east (the spire went from 48 to 96 wide and is now two floors, 1F and 2F), with a stair up from the mill floor's east end (so it comes after the block puzzle) and a stair down into the entrance hall, barred from below until it is come down, so nothing on the first floor moved and play4's route is untouched; the wind vane, floor-wide: a gust from the Gale Fan across any vane swings the whole loft's wind east or west, every bellows up there swinging with it, and gaps the wind runs along are held up by it (`Tile.Windway`), east-wind gaps in an east wind and west-wind ones in a west. Every part of the floor a wind can strand Pip in has a vane of its own. The mini-boss is Windhover, a great kestrel on a new rig that hangs on the wind out of reach and stoops on Pip; swinging the wind while it's aloft throws it into the far wall, dazed for two blows. The prizes are the map (on a ledge across the crosswind hall, an east-wind gap and then a west-wind one) and the compass (behind the kestrel). That makes the spire 13 rooms. Since added: the wind on the first floor, the windward gallery, a new room in the empty cell (0,0) north of the leaf store with a wind of its own (`SpireLoft.GalleryFlag`) and a vane in each of its four parts: east over the low gap to the east ledge, swung west there, over the high gap to the north landing, swung east there, over to the west ledge and a gem hoard. A gust carries over a chasm to a vane on the far side, so the way back swings the wind at the west ledge's vane from the landing. That makes the spire 14 rooms.

**The Mirewood Sanctum's sunken wing (built, 2026-12-15, not yet play-tested).** Sam chose: four rooms in the sanctum's empty north-east cells, so the map stayed 64 by 48 and nothing moved (play5's route is untouched), entered through a drowned archway north of the eel pool that is flooded to its roof at high tide (`Tile.Drowned`) and clear at low; floodgates for the wing played against the tide: open, the wing's water follows the tide; struck shut at a wheel by the archway or in the wing, it keeps the water it has, so the wing can be held deep while the tide is out (the only way in to swim its shaft) or dry while it's in. The mini-boss is Siltclaw, a giant crayfish on a new rig that darts untouchable through its deep pool; drained, it plods on the silt, its raised claws turning every blow, and a lunge caught on the shield leaves it reeling for two blows. The prizes are the map (across the deep gallery's shaft) and the compass (in the larder behind the crayfish). Building it showed that the sanctum's boss room was being worked out as the middle of its four-wide top row; `Map.BossAt` now keeps it at Dredgemaw's pool. That makes the sanctum 15 rooms. That finishes Phase 3.

### Ideas to use across dungeons

- **A dungeon-wide mechanic for every dungeon**, like the Sanctum's tide and the Vault's seasons. It is the most effective way to make a dungeon feel deep: the same room has to be solved two ways. Ideas:
  - *Sunken Ruin*: **sunlight shutters**. Opening one lights a set of rooms, where hidden walkways show and shadow foes melt.
  - *Glacier Temple*: **thaw and freeze**. Braziers melt the ice floors to water and turn ice blocks into floating rafts; crystals refreeze them.
  - *Ember Keep*: **lava level**. Cooling valves lower the lava so lower walkways appear; opening them again floods it back.
  - *Windmill Spire*: **the wind vane**. Turning the great vane changes which way every bellows in the spire blows.
  - *Rootwood Burrow*: **roots that grow**. Watering a root-heart grows root bridges and closes other paths.
- **A mini-boss in each dungeon**, guarding the dungeon's item, as Snapjaw does in the Sanctum.
- **Loops and shortcuts**: one-way doors that open from the far side, ladders kicked down, a block pushed through a doorway into the next room, and switches in one room that open things in another. The player should look at the map and plan a route.
- **Map and compass chests**, Zelda-style: the dungeon map item shows every room at once (otherwise the minimap fills in as now), and the compass marks the chests and the boss. This gives two more things to find in every dungeon.
- **A second floor or a basement** in more dungeons, now that `Map.Floors`, `Stairs` and `Drops` exist.
- **Each dungeon's item used three or four times** after it is found, with one use that is a surprise.

### Room count targets

| Dungeon | Now | Target | How |
|---|---|---|---|
| Sunken Ruin | 9 (13 with the wing, done) | 12–13 | a sunlit east wing with the shutter mechanic, and a mini-boss (a stone hound) |
| Rootwood Burrow | 5 (9 with the lower floor, done) | 9 | a lower burrow through the floor holes, root-growth puzzles, and a mini-boss before the feather |
| Glacier Temple | 9 + Undercroft (14 with the meltwater halls, done) | 14 | thaw and freeze across both floors |
| Ember Keep | 9 (15 with the lava works and the slag sluice, done) | 14 | a lava-level basement |
| Windmill Spire | 9 (14 with the loft and the windward gallery, done) | 13 | a top floor above the mill and the wind vane |
| Mirewood Sanctum | 11 (15 with the sunken wing, done) | 13 | a sunken wing reached only at low tide |
| Vault of Seasons | 15 (16 with the quiet room, done) | 15 | already the biggest. Add only what the lore needs (Phase 4): the quiet room the Old Song opens |

The **caves** can grow from two rooms to four or five, each with a small guardian before its charm. That makes them true mini-dungeons, a fair trade for a charm.

**Foxglove Cave (built, 2026-12-16, not yet play-tested).** Sam chose: one cave first, played before the other four follow the same recipe; a new small creature on the rig for each guardian, beaten with that cave's item and added to the gallery; four rooms in a two-by-two loop, the first room and the way in unchanged, with a shortcut back to the entrance once the charm is won; and one small key per cave, found in a side spot, opening the door to the guardian and kept on its own key ring, apart from the dungeons' keys. Foxglove's loop: the way in, bombed through to the goblins' hall (its south shutter lifts once it's cleared), the rubble hall (a shelf of rock across it, a cracked boulder in its one gap, the key beyond), a locked door west into the hollow of Gravelback, the great cave snail: a blade on its head shuts it in its stony shell, a blast while it's out only makes it flinch inside, and a bomb against the closed shell cracks it and leaves it dazed for two blows; three cracks beat it, and half beaten it spits slime. The charm's chest appears where the snail fell, and a shutter in the first room's south wall lifts for the way back. An older save keeps its charm and its opened chest. **Next:** the other four caves, once Sam has played this one.

**Tests:** each grown dungeon's play script continues through the new wing, `traps` covers every mechanic state (as it does for the Sanctum's water levels), and `bigrooms` / `floors` cover any new big rooms or floors.

## Phase 4: story (partly done: the story thread)

### The thread through the game

1. **Corvin from chapter one (done).** A crow watches from a pillar by the ruin's arch as Pip arrives (the arch's top is above the camera's reach), and a black feather lies by Gravelmaw's dais after the fight. In chapter two, Pell mentions a crow asking him about the old songs. When Corvin appears in chapter three, the player has met him already. After it, a feather in Stormwing's loft (chapter four) and a crow over the flood, with a word from Ottilie (chapter five), show he is still about.
2. **The Old Song, in verses (done).** One carved verse in every dungeon and in some hidden places outdoors (about twelve in all), collected into a new pack page. Together they tell how the five stones were set in the Vault to keep the year, and how a young crow who called for the seasons again and again was never answered. That sets up his last line ("Nothing ever came when I called"). Finding all the verses opens one last room in the Vault, north of the Turning Room: a quiet scene, the memory of the young crow calling from a bare tree, with no prize (Sam's choice).
3. **Villagers who change.** Give each Bramblewick villager a small arc across the six chapters, not just new lines. For example, Wren goes from wanting to come along, to helping (the flower quest), to standing guard at the festival. Mira's shop grows. Tobbin teaches Pip to fish (Phase 6).

### Between the chapters

At present each chapter begins as soon as the last one ends. Add a short **interlude** at each chapter start: a scene in the village (a feast, the festival being built, the rain starting) and one new errand that leads to the next land. This gives the story some breathing space.

### After the ending

The save carries on after the credits, so give it things to do:

- **a completion tracker** on the title screen's save summary and in the pack: hearts, shells, verses, quests, charms, as a percentage (done, 2026-12-16: the pack's Progress page, by land, with maps and compasses too; fishing's finds will need adding to it)
- **the Year's Trial** in the Vault: the four guardians and the old bosses fought again, one after another, with a reward at the end
- Corvin, as a sweeper, with a post-game errand of his own: he wants to apologise to every land's people, and Pip helps him

## Phase 5: boss and creature animation (partly done: step 1b)

Every model is built in code from spheres, boxes and pyramids, and animated by moving whole meshes in `Draw`. The bosses that look best (Gravelmaw's arms and head, Shiverclaw's legs and claws, the birds' wings) are the ones split into parts. The plan is to give every boss that treatment, using a small shared helper so it doesn't have to be hand-written each time.

1. **A small rig helper** (done: `Core/Rig.cs`; poses turn, shift and scale each part): a model made of named parts, each with a pivot point and a parent (body → head → jaw, body → leg → paw). A pose sets each part's rotation, and poses blend over a few frames, so a boss eases from walking into its wind-up instead of snapping. This stays simple transform maths on the meshes, with no change to the renderer.
2. **Poses for every state that matters in a fight:** idle (breathing), walk or run cycle, **wind-up** (the telegraph that tells Pip what's coming), attack, hurt, dazed, death. Clear wind-ups are a gameplay matter as well as a looks one: they're how a player learns a boss.
3. **Bosses, worst first:**

| Boss | Now | Rework |
|---|---|---|
| **Rimefang** (done) | one mesh; reads as a bear | rebuild as a wolf: leaner, longer body, longer legs, a long snout, tall ears, a big bushy tail. Four legs in a trot cycle, a low crouch with the tail stiff before the lunge, a skid on the ice when it misses, its head shaking when dazed on the shield |
| **Snapjaw** (done) | one mesh, separate flipped mesh | legs paddling as it walks, the head pulling back into the shell before a charge, legs waving when flipped, the jaw snapping |
| **Gulper** (done) | body and tongue; squash and stretch | back legs that fold and kick out on the leap, a throat that puffs while he's winded, eyes that blink |
| **Old Hollowhat** (done) | body and hat; hops | straw arms swinging, a scurrying run after its hat, a startled pose when the hat blows off; built with two stick legs for the run and an acorn held up past the brim as the tell before a volley |
| **Slagwyrm, Dredgemaw** | segments | a jaw that opens to spit or swallow, segments that ripple in a wave instead of following the head stiffly |
| **Gravelmaw, Shiverclaw, Corvin, Stormwing, Thornroot** | already in parts | smaller touches: wind-ups and hurt poses, blending between states |

4. **Ordinary foes next**, the most common first: slime squash, goblin and archer arm swings, the beetle's legs. New foes from Phase 2 are built on the rig from the start.
5. **A model gallery for review** (done, the `gallery` script): a `gallery` test script that puts each boss in each pose in turn and saves a screenshot, so a change can be checked by eye without fighting through the dungeon. It doubles as a test that every pose draws without errors.

None of this changes how a fight plays, so the play scripts shouldn't change, except where a boss's timing changes to fit a clearer wind-up. That should be a deliberate choice, made with the play scripts updated.

## Phase 6: more to do

### Mini-games, one per land

| Land | Mini-game | Reward |
|---|---|---|
| Bramblewick | **fishing** with Tobbin: cast, wait, strike in time; a fish log with sizes | a Heart Piece for the biggest fish, gems |
| Frostpeak | **the ice slide**: a timed run down the Upper Slopes | a glimmer shell, then a charm for a record time |
| Cinder Peak | **the mine-cart run** in Dagny's mine | gems, a Heart Piece |
| Gale Isles | **Bryn's kite race**: fly a kite through rings with the Gale Fan's wind | a Heart Piece (alongside her runaway kite) |
| Mossbrook | **the reed archery range** at Reedholm | a bigger quiver |

### Things to spend gems on

- **Mira's shop grows** each chapter: a third tonic bottle, a stronger tonic, bait for fishing.
- **Dagny forges a shield upgrade**: the **Mirror Shield**, which throws magic shots back. That gives the later bosses a second way to be fought.
- **A charm bracelet** (a quest reward) to wear two charms at once.

### More quests

Aim for two quests per land, so about twenty in all. A good pattern is a quest that crosses lands, like the Long Swap, and one that needs the new mini-games or regions. The new settlements in Phase 2 give the quests their characters.

## Suggested order

| Step | What | Size |
|---|---|---|
| 0 | Play-test chapters four to six (done) | Sam |
| 1 | Groundwork: draw chunks, map page, owl perches, per-map random sequence (done) | medium |
| 1b | Rig helper, model gallery, Rimefang rebuilt as a wolf; then Snapjaw and Gulper (done, 2026-12-14) | medium |
| 1c | The menus restyled: a shared frame, the pack's pages as tabs, key caps, meters, and a proper heart on the Pieces of Heart page (done, 2026-12-14) | small |
| 2 | Story thread: Corvin glimpses, the Old Song verses (in the existing maps first) (done, 2026-12-16) | small–medium |
| 3 | Phase 2's lands grown and Phase 3's six dungeon wings, each with a mechanic, a mini-boss and a map and compass (done, 2026-12-15; to be play-tested next) | large |
| 4 | Fishing and the completion tracker (the tracker done, 2026-12-16) | medium |
| 5 | One land and its dungeon at a time (done in step 3, with Mossbrook's Mirewood after it) | large each |
| 6 | Chapter interludes, villager arcs | medium |
| 7 | Mirror Shield, charm bracelet, the remaining mini-games | medium |
| 8 | Post-game: the Year's Trial, Corvin's apology errand | medium |

Step 1b is done. The rest of Phase 5 (Slagwyrm, Dredgemaw, the smaller touches and the ordinary foes) depends on nothing else, so it can come between bigger steps as a change of pace.

Step 3 tried the whole recipe on the meadow first; Sam played it and it worked, so the other lands and the dungeons followed. Step 2 is done too, and so is step 4's completion tracker. The next step is to play-test them all, then the other four caves and fishing.

## Things to keep in mind

- **Sam's recorded choices stand.** Where this plan says "Sam chose", build to it and don't ask again. Agree the details of each new piece with Sam before building it.
- **Old saves must still load.** New regions and quests are found by flags that default to off. A cleared save should be able to go and find everything new without replaying a chapter. When a map grows, add its old size to `Maps.FormerSizes` so the map page keeps an older save's explored blocks.
- **No story barrier can be walked round.** Check each new one on foot, or with a test.
- **The music and sound stay warm and soft.** Each new region may want its own track (add it to `Audio.Tracks`).
- **No hard-coded key names** in new text: use the action tokens.
- **Keep the HUD in the corners.** The map page and the completion tracker belong in the pack, not on screen.
- **Use the shared menu look** (`Core/UiFrames.cs`: `Frame`, `Tabs`, `Heading`, `Slot`, `KeyCaps`, `Bar` and so on) for new menu screens; a new pack page is a new tab.
- **Build new creatures on the rig** (`Core/Rig.cs`) and add them to the `gallery` script.
- **Update the README** as each piece lands, and CLAUDE.md's "Where things stand".

## Questions for Sam

1. Bigger main maps, linked sub-areas behind warps, or a mix? **Answered: both.** Also agreed on 2026-12-14: the meadow first, the ideas per land, one new foe per land, and the Heart Piece and shell counts kept as they are. (A mix is suggested: grow each land by about half, and put special places like the mine or the drowned forest behind warps.)
2. Rebuild the existing dungeons' rooms, or only add wings? **Answered: add wings.** Every dungeon in Phase 3 grew a wing and kept its old rooms, so the play scripts and what had been play-tested stayed as they were.
3. Which mini-games appeal? Fishing is the natural first one.
4. Should the Old Song verses unlock anything in the Vault, and how much of Corvin's past should they tell? **Answered (2026-12-16):** a quiet scene, no prize; his past told plainly in the last few verses.
5. Is a post-game (the Year's Trial) wanted, or should the game end at the credits with exploration only?
6. Which other bosses or foes look wrong or stiff in play? The animation list above comes from reading the code, so play-testing will turn up more.
