# Pip and the Sunken Ruin

A small Zelda-style action-adventure in 2.5D, built with **MonoGame** and **C#**.

The ground under Bramblewick Village has been rumbling for three nights, and the flowers of Whisperwind Meadow are wilting. Pip the fox takes up Elder Rowan's old sword and heads for the Sunken Ruin, where the stone guardian Gravelmaw sits on the Sunstone.

In **chapter two**, a bitter frost creeps down from Frostpeak. The Sunstone melts the ice sealing the east trail, and Pip climbs to the Glacier Temple to face Shiverclaw and claim the Snowheart.

Once chapter one is over, the ford on the south road goes down, and Pip can explore **Mossbrook Vale**, its reed village and the Rootwood Burrow, where an old toad keeps the burrowers' Jump Feather.

In **chapter three**, an earthquake opens the west trail to Cinder Peak, where the crow sorcerer **Corvin Ashfeather**, the one who woke the guardians in the first place, waits in Ember Keep for the Emberstone.

In **chapter four**, autumn never comes. The old songs speak of a fourth stone, and a whirlwind by the village well carries Pip up to the **Gale Isles** above the clouds, where the storm owl **Stormwing** guards the Galestone at the top of the Windmill Spire.

In **chapter five**, the rain that follows floods Mossbrook Vale. With a pair of otter's flippers, Pip swims out to the **Mirewood Sanctum**, where the tide rises and falls at a crystal's touch and the great eel **Dredgemaw** coils round the Tidestone.

In the **final chapter**, on the night of the first Festival of Five Stones, Corvin swoops back and steals all five. The colour drains out of every land, and Pip follows him down through the Sunken Ruin into the **Vault of Seasons**, where the year itself is kept.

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

| The Gale Isles | The Windmill Spire | Stormwing |
|---|---|---|
| ![Gale Isles](docs/galeisles.png) | ![Windmill Spire](docs/windspire.png) | ![Stormwing](docs/stormwing.png) |

Every 3D model, the cel-shading, the pixel font, the HUD icons, the music and the sound effects are generated in code at start-up. There are no asset files and no content pipeline step.

## Running the game

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (a newer SDK works too).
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
| Use item (bow / hookshot / bombs / Gale Fan) | K | Y |
| Swap item | Q | RB |
| Spin attack | Hold J / Space after a swing, then release | Hold X, release |
| Roll (invulnerable) | L or Left Shift | B |
| Jump (once Pip has the Jump Feather) | O | RT |
| Raise shield (hold) | I or Left Ctrl | LT / LB |
| Talk / read / open | E or Enter | A |
| Pause menu | Esc or P | Start |
| Items & controls | Tab | Back |
| Fullscreen | F11 / Alt+Enter | |

These are the defaults. **Pause > Controls** changes any of them: pick an action, then press the new key or button (Esc or Start cancels). A key another action was using moves over, and the two swap if that one is left with none. Moving, Enter / A to confirm, and Esc / B to back out always work, so the menus can be reached whatever the bindings. The game's hints and prompts show whichever keys or buttons are bound, for the keyboard or the gamepad, whichever was used last. A settings file from before the Jump button gains it on RT, taken from the shield, which keeps LT and LB.

Facing an NPC, chest or door and pressing the sword button also talks to it or opens it. Signs are read only with the talk button, so swinging near one doesn't open it.

The HUD keeps to the corners: hearts in one row at the top left, the sword and item slots at the top right, gems, arrows, bombs, the tonic and dungeon keys at the bottom left, and the dungeon map at the bottom right. Any of them fades when Pip, an enemy or a pickup is underneath it. Area and boss name banners place themselves where they don't cover Pip.

## What's in the game

- **Bramblewick Village**: four villagers (Elder Rowan, Mira the shopkeeper, Tobbin the fisher frog and Wren the kid), each with hints that change as you progress. Mira sells a **Healing Tonic** (40 gems, carry one, or two once Marlo gives you a spare bottle): if Pip would fall, it's drunk automatically and refills four hearts. She sells arrows too, once you have a bow.
- **Whisperwind Meadow**: slimes, spear goblins, an archer, an armoured beetle, cuttable bushes and a hidden clearing in the east woods.
- **Bramble Farm**, east of the village through the woods: Burdock the badger farmer, Marigold and their youngest, Tansy, a barn and a windmill whose sails have stuck. **Moles** have taken over the turnip field: each one tunnels unseen (only a moving ridge of earth shows), comes up a little way from Pip, throws a clod of dirt and ducks back down. The sword only reaches one while it's up; a bomb on its tunnel brings it up dazed. Burdock asks Pip to clear them. The mill race runs out of the farm pond and under the hill, and Tansy is sure there's a pool in there.
- **The Old Orchard**, through the woods north-west of the meadow past Foxglove Cave: rows of old apple trees and a brook too wide to jump, with something in a nook on the far side.
- **The copse** south-west of the village, off the road to Mossbrook, with a chest in its clearing.
- **The Sunken Ruin**: a dungeon of nine rooms and a four-room wing with a room-locked camera and:
  - a great hall two screens wide at the entrance, where the camera scrolls with Pip
  - push-block and floor-switch puzzles
  - small keys and locked doors
  - shutter doors that seal until a room is cleared
  - a chasm crossed by shooting a stone eye to raise a bridge
  - a timed pair of eye switches
  - the **Bow**, a **Heart Container** and the **Big Key**
  - **the sunlit wing**, a side route through a door at the great hall's east end: four dark rooms where shades lurk that a blade passes straight through. Shoot a **sun shutter** high in a north wall with an arrow and a shaft of sunlight pours in: the shades melt and a walkway of sun-glass shows across the pit. The dim hall has one shutter; the twin windows need both open at once (the **dungeon map**); in the mirror room two bronze mirrors, turned with the sword, carry the light to a sun crystal that opens the lair; and there the **Stone Hound** turns every blow until it is lured through a pool of sunlight and sets solid as a statue, open to the sword, before shaking free and charging (the **compass**). A room once lit stays lit. With the hound beaten, the bar on the mirror room's west door lifts, a way back into the big-key room.
- **Gravelmaw**: a two-phase boss. After each ground slam, its chest eye opens. Hit the eye with an arrow to topple it, then strike its core with the sword. At half health it speeds up, hurls rocks and calls in slimes.
### Chapter two: Frostpeak

- **The east trail**: a wall of ice in the meadow's east woods. Once you have the Sunstone, examine it to melt it.
- **Frostpeak Pass**: a snowy mountain with a slippery frozen lake, ice bats, frost slimes, frost goblins and archers, and Old Pell the owl hermit at his camp. A hookshot-only ledge over a crevasse hides a purse of gems.
- **Hoarfrost Lodge**, through the woods east of the pass: a family of snow hares and their hot springs (Old Fennel soaks in one with a towel on his head). **Snow wolves** hunt the woods in pairs: they circle Pip on opposite sides, and while one darts in snarling, the other crouches and springs. A blow on the one about to spring throws them both off their stride, and a spring met by the shield leaves the wolf sprawled and dazed. Juniper's youngest, Flurry, is lost out there; once found she hops along behind Pip, and hides in the snow whenever a wolf comes near.
- **The Upper Slopes**: Birch's cable car runs up to them, but its wind wheel froze the winter the temple woke, and only a real gale will free it. Up top: the Floe Tarn, and a gully in the ridge choked with snow.
- **The Glacier Temple**: a dungeon of two floors, built around ice and the new item:
  - floors of slippery ice, and push blocks that glide until something stops them
  - crystal turrets that fire ice shards along rows and columns
  - the **Hookshot**: it pulls you to wooden posts across chasms, dazes and drags in small foes, grabs far-off pickups and flips beetles
  - a chasm hall, an island you can only reach by hookshot (with a **Heart Container**), an ice rink with pits, and a sliding-block puzzle for the **Big Key**
  - **the Undercroft**, a floor below the temple: a stair down from the ice rink, a chasm hall whose chasm drops Pip unhurt into the snow below, a small key across a hookshot gallery, and a stair up into the hookshot room whose stone lid only lifts from below. The dungeon map shows the floor Pip is on.
  - **the meltwater halls**, two caverns south of the Undercroft's drop cavern, where fire and frost change the room. Shoot an arrow through a lit torch and it flies on burning: a burning arrow (or the Ember Blade, or a blast) lights a **cold brazier**, and its room thaws: the ice floors melt to water, a frozen fall opens, and a block of ice floats up as a raft. Climb aboard from the bank and it drifts away from you until the water ends; with a wall ahead you wait aboard and push off another way. Strike the room's **frost crystal** with the sword to freeze it all again, the raft setting fast as a block where it floats. Slide the block into place while the hall is frozen, then thaw it and ride round to the ledge with the **dungeon map**. In the lair, thawing the pool wakes **Rimecoil**, the ice serpent: it swims under the water, rears up across the pool from Pip and breathes frost, a shard at him and a path of ice across the water, then rests its great head at the end of the path. Walk out and strike it, twice before it tears free and dives; the path thaws behind it, and anyone still on it goes in (the **compass**).
  - **the frozen moat**, on the first floor, in the crystal turrets' room east of the entrance: an island ringed by a frozen fall holds a gem hoard. Slide the block of ice down the channel beside it while it's frozen, light the brazier by the door with an arrow flown down through the torch, and ride the raft to the island. The way back is the frost crystal on the island: the raft sets fast in the ring where the fall was, and pushed out of the way it leaves a gap to walk through.
- **Shiverclaw**: a giant frost crab. Its crystal shell turns swords and arrows. When it rears up, hookshot the iron ring under its shell to flip it, then strike its belly. At half health it scuttles faster, sprays more shards and shakes icicles from the ceiling.
- Press **Q / RB** to swap between the bow and the hookshot. Each dungeon keeps its own small keys and Big Key.

### Mossbrook Vale (from chapter two)

- **The south road**: the ford south of Bramblewick floods every spring, and it goes down once chapter one is over. The road leads to Mossbrook Vale, a river valley with a brook crossed by a boardwalk.
- **Reedholm**: a reed-thatched village with Ottilie the otter (she runs the ferry), Hazel the hedgehog herbalist, Pim the young beaver, who knows a few secrets once you can jump, and Marlo the old tortoise, who collects glimmer shells.
- **The marsh**: stepping stones out to a little islet, too far apart to walk. A frog could manage it.
- **The ferry stop**: a jetty on the brook by Reedholm, with Ottilie's punt and the hut of **Fen** the kingfisher, an old fisher. Ask at the punt and Ottilie poles Pip down the brook to the Mirewood; a punt at its landing brings Pip back.
- **The Mirewood**: a drowned wood of willows and old stumps standing in deep water, its islands joined by boardwalks. Its three ferry lanterns have gone dark, and Fen asks Pip to light them again: one on an isle reached only by the hookshot's posts, one in a hollow walled in by a boulder (bombs), and one on an islet out in the open water (the Flippers). The hook isle also holds a gem hoard, and a glimmer shell waits on a tuft a jump off the boardwalk.
- **Marsh lights**: soft wisps that drift over the Mirewood's water. When Pip comes near the deep water one floats out over it and beckons, tugging him gently towards it; stand at the very edge too long without the Flippers and in he goes (back to the bank, a little hurt) and the light flits off pleased with itself. Raise the shield to brace against the tug. While it glows nothing touches it, but a gust from the Gale Fan or an arrow snuffs it, and while it flickers low the sword can strike. They keep away from a lit lantern.
- **The Rootwood Burrow**: a cave dungeon of nine rooms on two floors under the vale's cliff, with holes in the floor where it has fallen in:
  - a goblins' den that seals until it's cleared, guarding the **Jump Feather**, which Pip wears rather than holds, so it has a button of its own (Jump) and never takes the item slot: Pip hops over a one-tile gap (straight or diagonally), or straight up when standing still. Use it on the stepping stones, over ditches and pits, and to get past things on the ground. Water won't hold him: a jump into it is a splash, a little damage and back to the bank.
  - a sunken gallery crossed root to root for the small key, and a root gallery with two ditches and a gem hoard
  - **the lower burrow**, a side route: a hole in the root gallery's floor drops Pip unhurt into the old burrowers' waterworks, with a stair back up to the entrance hall (sealed from above until it's climbed). Strike a **sluice wheel** with the sword to send the spring through the floor: the root hearts swell, root bridges grow over the holes, but roots also choke two doorways shut; strike a wheel again and they wither. A root bridge leads out to the **dungeon map**. In the lair beyond, **Grubbletooth**, the burrow's great mole, tunnels after Pip (a ridge of earth shows where), the ground shakes, and he bursts up where Pip stood. No blade touches him in the earth or out in the open, but lure him up through a snare of grown root and he's caught fast for a few blows (the **compass**). The snares only grow while the floor is watered. In the cistern, a ledge holds a gem hoard behind a narrow gap; its root bridge only grows while both ways into the cistern are choked, so it takes the **Jump Feather**.
- **Gulper**: the burrow's grumpy old toad. He leaps at Pip (watch his shadow) and lands with a thump that sends a ripple of earth rolling across the floor. The shield is no help: jump as the ripple reaches you. After each landing he's winded with his tongue out, and that's when to strike. At half health two slimes join in and he leaps twice in a row. Beating him gives a **Heart Container**.
- **Jump secrets**: the feather opens up a few spots in the older lands too: a rock in the middle of Bramblewick's pond, a snowy patch ringed by a crack in the ice below Frostpeak's frozen lake, a rock in a ring of lava on Cinder Peak, a little rock off the Gale Isles' landing, and the floes of the Floe Tarn on Frostpeak's Upper Slopes, and a rock off the point of the Gale Isles' lighthouse isle. Pim has tips.

### Chapter three: Cinder Peak

- **The west trail**: past the meadow's pond. A rockfall blocks it until the chapter-three earthquake shakes it loose.
- **Cinder Peak**: a volcano slope of ash and lava rivers, with fire vents, fire slimes, imps, fire bats and a magma beetle. Dagny the mole miner camps near the trail. Optional extras: a lava island reached with the hookshot, a boulder you can bomb open to find a hidden cave, and Dagny's caved-in mine shaft south of her camp, where the ember ore lies.
- **The lower camp**, down a path south of Dagny's camp: her crew of moles (Flint the foreman, Cobble the cook) work her mine from a headframe over the shaft. **Rock crawlers** roam the ash: armoured all over, they turn the sword, then curl into a ball and roll straight at Pip, bouncing off the first wall they meet. Catch a roll on the shield, or let the ball hit a second wall, and the crawler ends on its back with its soft belly up; the hookshot flips one over too, and a bomb hurts one anyway. The camp also has a hot pool with an islet in the middle, and a nook in the rocks whose only gap is choked with settled ash.
- **Dagny's Mine**: three rooms below the headframe. Climb into a **mine cart** to ride it along its rails, over drops and lava, to the end of the line. Strike a **points lever** with the sword or an arrow to change where a junction sends the cart; an arrow painted on the junction shows the way. At the bottom, Dagny's nephew Rubble is trapped behind a cave-in.
- **Ember Keep**: the third dungeon, nine rooms. It has:
  - lava that burns (fall in and it costs two hearts)
  - rotating fire bars, flame vents and fire turrets
  - the **Cinder Pit**, an arena two screens tall split by a lava moat: its doors shut behind Pip, a second wave bursts in when the first falls, and the **Bombs** wait for whoever beats both
  - the **Bombs**: blast cracked walls and boulders, destroy turrets and magma beetles. Bombs set each other off, and they hurt Pip too.
  - puzzles that need every item: hookshot across a lava lake, shoot an eye with the bow to raise a bridge, bomb through cracked walls, push a block past a fire bar for the **Big Key**, plus a **Heart Container**
  - **the lava works**, a basement of five rooms below the keep: a stair down from the hub, and a stair up from the cooling works into the entrance hall whose stone lid only lifts from below. Strike a **cooling valve** with the sword to drain the whole floor's lava, and again to flood it back. Drained, the lava basins cool to a crust that can be walked, but the shafts empty to a drop; flooded, the basins burn again and slabs of pumice float up in the shafts to bridge them. Cross the crust gallery to a valve on an island, then flood it to bridge the shaft to the **dungeon map**; a ledge of gems in the slag store and the stair up wait across drained basins. In the lair, **Cinderjaw** the magma salamander swims the pool out of reach, surfacing to spit fire: drain the lava with the lair's valve and it is stranded on the crust, open to the sword, twice before it roars and bursts the cooling and the lava floods back (the **compass**).
  - **the slag sluice**, on the first floor, through a door north of the heart room that the eye switch's lava bridge leads to: a basin of lava and then a shaft lie between the door and a gem hoard, under a lava level of the room's own. Drain it with the valve by the door and walk the crust to the middle; from there the old valve, stiff with slag, turns to an arrow, so a shot floods it again and the pumice floats up to carry Pip on. Draining or flooding it never touches the basement.
- **Corvin Ashfeather**: the crow sorcerer. He floats out of reach and hurls great fireballs: swing your sword to hit them back, and when one strikes him he drops to the floor for you to attack. At half health he wraps himself in orbiting flames and calls fire bats. Plant a bomb under him while he's chanting to break the shield. Arrows interrupt his spells, and the hookshot can drag him down when he isn't shielded. He hits back sometimes, so be ready to return the fireball twice.
- Mira now sells bombs too (5 for 20 gems). Bombs and arrows drop from pots and enemies when you're running low.

### Chapter four: the Gale Isles

- **The sky road**: after the Emberstone, a whirlwind touches down by the village well. Step into it to ride up above the clouds (and back down again).
- **The Gale Isles**: five autumn islands joined by rope bridges, with Bryn the hare and her kites. Mind the edges: stepping off costs a heart. Cloud slimes, sky goblins with kite shields, archers and hawks live here. Optional extras: leaf piles hiding gems, a pinwheel that lowers a bridge to a treasure islet, and hook posts out to a little islet in the north-east (each islet holds a Heart Piece).
- **Aerie**, over a bridge east of East Isle: the kite-makers' village, with Tamsin and her son Wick. **Storm sprites** haunt the new isles: each rides a whirl of wind that turns the sword, arrows and the hookshot. A gust from the Gale Fan tears the whirl away and leaves the sprite dizzy and open for a few seconds. They swoop at Pip, and when he stands near an edge they puff up and blow him towards the drop (the shield holds him steadier).
- **The lighthouse isle**, north of Aerie: Morrow the heron keeps the light, dark since the storm smashed its lens. A rain lake that has rained on for a hundred years, and a rock a hop off the east point. Once two pieces of the lens are back, the lamp glows enough for the **cloud-whale** to find Aerie's dock again; walk down the gangway onto its back.
- **The Windmill Spire**: the fourth dungeon, nine rooms open to the sky. It has:
  - gaps in the floor straight down to the clouds
  - the **mill floor**, a hall two screens wide where great gears turn: the hub's pinwheel island at its west end, a block to blow across the chasm at its east
  - stone bellows that blow Pip towards the drop (raise the shield to brace against them)
  - the **Gale Fan**: its gust shoves small foes (right off a ledge, if one's nearby), tears the kite shields off goblins, blows enemy shots away, scatters leaf piles, rolls bombs, pushes blocks from a distance and spins pinwheels
  - pinwheel-worked gates and bridges (some only stay down for a few seconds), a push block blown across a chasm onto a switch, a switch hidden under a leaf pile for the **Heart Container**, and twin pinwheels that must turn together for the **Big Key**
  - **the loft**, a top floor of four rooms: a stair climbs from the mill floor's east end, and a stair down from the gantry comes out in the entrance hall, whose hatch is bolted from above until someone comes down it. Up here the wind blows east or west, the whole floor at once. Blow a gust from the Gale Fan across a **wind vane** and the wind swings to blow the gust's way; its pennant streams the way the wind blows, and every bellows in the loft swings round with it. Where the wind runs hard along a gap it holds Pip up on a bridge of packed cloud, but only while it blows that gap's way, so some ways open in an east wind and some in a west. In the crosswind hall, an east wind carries Pip to an island with a vane, and a west wind on to the ledge with the **dungeon map**. In the eyrie, **Windhover** the great kestrel hangs over the open sky, out of reach, facing into the wind, and stoops on Pip. Swing the wind round with the eyrie's vane while it's in the air and the wind throws it tumbling into the far wall, where it lies dazed for two blows before it takes off again (the **compass**).
  - **the windward gallery**, on the first floor, through a door north of the leaf store: chasms too wide to jump split it into a west ledge, the strip from the door with a landing north of it across a gap, and an east ledge, and its wind, its own and never the loft's, holds up a different gap in each direction. Swing it at the vanes to work across the room and back for a gem hoard. A gust carries over a chasm, so a vane on the far side can be swung from afar.
- **Stormwing**: the fourth boss, a great storm owl that hovers inside a cyclone, which turns aside swords and arrows. It throws volleys of feather darts. Blow the cyclone apart with the Gale Fan and Stormwing drops to the floor, dazed, for you to strike. At half health it calls hawks, its cyclone takes two quick gusts to break, and it beats up gales that push Pip towards the open sky. Your gusts are useless against its gale, so brace with the shield and wait for it to end.
- **Back home**: the storm sheds leaf drifts all over the meadow (blow them about for gems), and every villager has something to say about the weather. Once the Galestone is safe, autumn finally reaches Whisperwind Meadow, and then the rain comes.

### Chapter five: the flooded vale

- **The flood**: the autumn rain doesn't stop. The brook bursts into Mossbrook Vale's marsh and drowns its east bank, and an old stone sanctum rises out of the water. Everyone in Reedholm and Bramblewick has something to say about it.
- **The Flippers**: Ottilie gives Pip her spare pair. With them he swims in deep water anywhere outdoors (no sword, shield or items while swimming; climb out to fight). Two Heart Pieces sit on islets only a swimmer reaches: one in the pool under the hill at Bramble Farm (swim up the mill race), and one in Frostpeak's warm spring. A red gem waits in the reeds out in Mossbrook's marsh, and the Mirewood's last ferry lantern stands on an islet in its open water. A glimmer shell sits on the islet in Cinder Peak's hot pool too. And a piece of the lighthouse lens lies on the islet in the Gale Isles' rain lake.
- **The Mirewood Sanctum**: the fifth dungeon, eleven rooms of mossy stone. Strike a **tide crystal** (sword, arrow, hookshot or bomb) and the water all through the sanctum falls, or rises again. Low water drains the basins to silt, so Pip can walk their floors, press the switches hidden underneath and reach the cracked sluice wall; but the deep shafts become pits. High water lets him swim the shafts to islands. Pike lurk in the water and leap at Pip (strand them by draining it), and mud crabs scuttle sideways along the shore.
- **Snapjaw**: the mini-boss, an old snapping turtle that charges in straight lines. Step aside and let it hit a wall (or bomb it) and it flips on its back, open to the sword. It guards the second small key.
- **The sunken wing**: four rooms north of the eel pool, through a drowned archway that is flooded to its roof at high tide and clear only at low. The wing has **floodgates**: open, its water follows the tide like the rest of the sanctum; strike a floodgate wheel with the sword to shut them, and the wing keeps the water it has whatever the tide does. Shut them on a deep wing, then let the tide out, and the archway clears while the wing stays deep enough to swim its shaft to the ledge with the **dungeon map**. In its pool lives **Siltclaw**, the giant crayfish: in deep water it darts about too fast to catch. Open the gates to drain it and it plods across the silt with its great claws raised, which turn every blow, then draws them back and lunges. Catch the lunge on the shield and it reels back with its soft tail open, for two blows (the **compass**, in the larder behind it).
- **Dredgemaw**: the final boss, a great eel that circles its deep pool, spits stones and lunges at Pip on the bank. No blade can reach it while it swims: strike a crystal to drain the pool and it's stranded on the silt for a few seconds. The two crystals stand on the pool's edge, within reach of its lunge, and take turns: the one that last drained the pool stays dark until the other has, so Pip must cross the room each time. Two hits and it heaves itself up and calls the water back; at half health it swims faster and brings pike with the tide. It guards the **Tidestone**, the fifth stone.

### Chapter six: the Vault of Seasons (the final chapter, being built)

- **The stolen stones**: after the Tidestone, Bramblewick holds the Festival of Five Stones, and that night Corvin takes every one. Until they're home, every land outdoors is drained to grey (Pip, the villagers, foes and pickups keep their colour; dungeons and caves are untouched). Every villager has something to say about it, and the pack shows which stones are back.
- **The way down**: a stair has opened in the floor of the Sunken Ruin's entrance hall.
- **The Vault of Seasons**: fifteen rooms. Corvin has hidden the four season stones in its four wings, each wing in its own season's style. Taking a stone back lets Pip call on its season: strike a **season crystal** (sword, arrow, hookshot or bomb) and the middle of the vault turns to the next season Pip has the stone for. In spring, vines grow over the trellis pits; in summer, the pools dry to silt; in winter, the pools freeze and the lava crusts over enough to walk on.
- **The wings open in the order of the year**, each by the season before it, and stay open once they have: spring grows a vine bridge over the Dial Hall's chasm to the summer wing, summer melts the ice before the autumn wing, and autumn's wind turns the great sails that open the winter wing. With all four stones home, the Turning Room's seal opens on the Big Key, and the great door leads to the Turning Core.
- **Each wing has a puzzle gallery** before its stone, using the items that wing calls for: the Bloom Gallery (bow and Jump Feather: two eyes at either end of a room split by pits, shut together before the first wakes), the Forge Gallery (bombs: two walled-up alcoves, each with a switch), the Windloft (Gale Fan and hookshot: two pinwheels on ledges in a chasm, each reachable from one side only, turning together) and the Frozen Cistern (a push block gliding on ice, stopped by pillars onto a switch, under the eye of two ice turrets).
- **Each stone is guarded**, and the way back shuts until the guardian is beaten; the stone then appears on its dais. **Thornroot** (spring) slams rings through the floor to jump with the feather, then opens its heart to the bow. **Slagwyrm** (summer) burrows and rears up spitting fire; it swallows a bomb left in front of it, and the blast cracks its hide for the sword. **Old Hollowhat** (autumn) is armoured by its great hat until the fan blows it off; hook it as it scurries after the hat, then strike. **Rimefang** (winter) lunges across the ice; meet the lunge with the shield to daze it.
- **The Turning Room's Big Key** needs the year turned in order: spring's vines to cross a wide pit, then (shooting the room's crystal back across the pit) summer to dry a pool for the switch that opens the key's cage, and winter to crust the lava round it. A hook post is always a way back.
- **The Sleeping Orchard**, past the Threshold's lava (so reached in winter), holds a Heart Piece: its great tree wakes only for someone who stays to watch spring, summer and autumn come one after another, and then lets its fruit fall.
- **Corvin, Seasonbound** waits in the Turning Core, where five empty sockets line the north wall. He takes hold of the vault's season as a ward, seals the season crystal on his side of the room, and attacks in that season's way (spring rings to jump, summer fire, autumn feathers, winter icicles). Strike the other crystal, with the sword or an arrow, and the year turns out from under him: the ward breaks, he falls for a couple of strikes, then takes the new season and guards the other side. At half health he raises the Tidestone and floods the room round a middle island, throwing water orbs: bat one back to knock him down onto the island. Beaten, he can't hold the stones: all five break free and settle in their sockets, and Corvin shrinks to an ordinary crow, sorry at last.
- **The last ending**: Pip carries the five stones home, and the ending begins in a grey Bramblewick that floods back into colour before the final words and THE END. The saved game is marked Cleared and carries on afterwards in colour, with the five stones on show round the village well and Corvin, a small crow with a broom, sweeping the square (he has a word or two for Pip).

### Small caves and charms

Each of the five lands hides a small cave with a **charm** at the back. Getting in takes an item, and so does the inside:

| Cave | Where | Way in | Charm |
|---|---|---|---|
| Foxglove Cave | the meadow's west woods, by the ruin hollow | bomb the cracked boulder; inside, four rooms in a loop: bomb through to the goblins' hall, bomb the rubble for the small key, and beat Gravelback (below) | **Clover Charm**: foes and pots drop hearts and gems more often |
| Icicle Grotto | Frostpeak, above Pell's ledge | hookshot to the ledge; hookshot over a chasm inside | **Swift Charm**: Pip rolls further |
| The Smoke Hole | Cinder Peak's north cliff | jump the lava moat; jump pillar to pillar inside | **Whirl Charm**: a spin attack charges in half the time |
| Gust Hollow | a rock on the Gale Isles' East Isle | blow the leaf drift off the mouth; spin a pinwheel to open the gate | **Cloud Charm**: falling into a pit or water doesn't hurt (lava still does) |
| Glowworm Grotto | an island in a pond in north-east Mossbrook Vale | hookshot to the island; shoot the stone eye to open the gate | **Lodestone Charm**: loose gems fly to Pip |

**Gravelback**, the great cave snail with foxgloves on its back, guards Foxglove Cave's charm. A blade on its head only sends it into its stony shell, and nothing harms the shell; a bomb that goes off against the closed shell cracks it and leaves the snail lolling out, dazed, for two blows. Three cracks beat it. Half beaten, it spits globs of slime. Once it's beaten, a shutter lifts on a shortcut back to the first room.

Pip wears one charm at a time. The first one found is worn at once; to change, open the pack and turn to the **Charms** page (Left / Right), choose with Up / Down and press Talk (or Confirm) to wear it or take it off.

Two more charms are rewards: the **Hearty Charm** (hearts you pick up heal twice as much) from Marlo for twenty glimmer shells, and the **Guard Charm** (the shield also blocks blows from the sides) from Elder Rowan at the end of the Long Swap.

### Glimmer shells

Thirty **glimmer shells** are hidden across every land: off the beaten track, under bushes, pots, leaf piles and snowdrifts, and on rocks and islands only the hookshot or the Jump Feather reaches. One is stuck in the works of Bramble Farm's windmill until a strong enough gust turns its sails. Picking one up shows how many you have at the bottom of the screen, without stopping play. Marlo in Reedholm rewards you at ten (a **spare bottle**, so you can carry two Healing Tonics), twenty (the **Hearty Charm**) and thirty (the **Golden Shell**: every gem is worth double). The pack's items page shows your count.

### Side quests and Heart Pieces

Talk to everyone: villagers ask favours as the story goes on. Open the pack (Tab / Back) and press Left/Right to move between its tabs: a **map** of the land you are in, the **side quest log** and your Heart Pieces, your charms once you have one, and a page listing every control as it's bound now.

| Quest | From | Available | Reward |
|---|---|---|---|
| Tobbin's Lucky Lure | Tobbin (village pond) | once you have the sword | Heart Piece |
| Moles in the Turnips | Burdock (Bramble Farm) | once you have the sword | 50 gems |
| The Lost Leveret | Juniper (Hoarfrost Lodge, Frostpeak) | chapter two | 50 gems, and a warm by her stove whenever Pip is hurt |
| A Flower in the Snow | Wren | chapter two | Heart Piece |
| Pell's Lost Purse | Old Pell (Frostpeak) | needs the hookshot | Heart Piece |
| Dagny's Pickaxe | Dagny (Cinder Peak) | needs the hookshot | Heart Piece |
| Rubble's Cave-in | Flint (the lower camp, Cinder Peak) | chapter three; needs bombs | 50 gems, from Dagny |
| Mira's Fire Opal | Mira (shop) | chapter three, needs bombs | Big Quiver (50 arrows) and Big Bomb Bag (30 bombs) |
| Dagny's Ember Blade | Dagny (Cinder Peak) | needs bombs; bring her the ember ore and 100 gems | the **Ember Blade**: one more damage a hit to every foe but the bosses |
| Hazel's Moonpetal | Hazel (Reedholm, Mossbrook Vale) | chapter two, needs the Jump Feather | Heart Piece |
| The Ferry Lanterns | Fen (Reedholm's ferry stop) | chapter two; the three lanterns need the hookshot, bombs and the Flippers | Heart Piece |
| Marlo's Glimmer Shells | Marlo (Reedholm) | chapter two | spare tonic bottle, Hearty Charm, Golden Shell |
| The Long Swap | Tobbin, once his lure is home | a trade round all five lands: Tobbin, Wren, Old Pell, Dagny, Bryn, Ottilie, Hazel, Elder Rowan | the **Guard Charm** |
| Bryn's Runaway Kite | Bryn (Gale Isles) | chapter four, needs the Gale Fan | Heart Piece |
| The Lighthouse Lens | Morrow (the lighthouse, Gale Isles) | chapter four; the three pieces need the Jump Feather, the Flippers and the Gale Fan | 50 gems, and the lamp lit for good |

There are **20 Heart Pieces** in all: seven from quests and thirteen hidden in the world (one needs bombs, three need the hookshot, three need the Jump Feather, two need the Flippers, one is out on Frostpeak's frozen lake, one is under a snowdrift only a strong wind can shift, one waits on the Gale Isles' pinwheel islet, and one is under the water in the Mirewood Sanctum). Every four pieces make a new heart.

![Quest log](docs/quests.png)

### Menus and saving

- Title screen, pause menu (save, music volume, controls, return to entrance, quit), inventory and controls screen, game over and continue, chapter endings that lead into the next chapter, and a final ending.
- One save slot, stored at `%APPDATA%\PipAndTheSunkenRuin\save1.json` on Windows. The title screen shows a summary of it (chapter, hearts, gems, play time). The game also saves itself on entering a new area or dungeon room, after getting an item, and on quitting to the title or closing the window. Saves are written safely, and the one before is kept as `save1.json.bak`, which loads instead if the save is ever damaged.
- Pause menu settings: music volume, sound volume, controller rumble and key and button bindings, saved to `settings.json` next to the save. The menus share one look: a wooden frame round a parchment page, the pack's pages as tabs along the top, and each key or button drawn as a key cap.
- Return to entrance: if Pip is ever stuck, the pause menu reloads the current area at its entrance (press twice to confirm), keeping all progress.
- In dungeons, a minimap in the bottom-right corner fills in as you explore. The boss room is marked once you have its Big Key. A dungeon that hides a **dungeon map** (so far the Sunken Ruin) shows only the rooms you have been in until you find it, then every room; its **compass** marks every chest not yet opened, and the boss room.
- Outdoors, the pack's **map page** shows the land you are in, filling in as you explore, with the doors into dungeons and caves and the roads on to other lands marked once you have seen them, and how much of the land you have explored. Underground, it shows the land above, with Pip at the door he went in by.
- **Owl perches**: Old Pell keeps owls on a perch in each land, near where you arrive. Stop at one to mark it found; once Pell has told you about his owls (the first time you talk to him on Frostpeak), any perch you have found will fly you to any other. Found perches show on the map page.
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
- The Gale Fan's gust only travels about six tiles, and only one can be out at a time. Stand back from a ledge and gust foes towards it.
- When the wind is blowing you towards an edge, hold the shield: Pip braces and barely moves.
- A running jump carries Pip about a tile and three-quarters: start it right at the edge. While he's in the air, ground foes can't touch him.

## How it's built

```
src/PipGame/
  Core/       renderer (CPU cel-shading + inverted-hull outlines), mesh builder, procedural models,
              pixel font, HUD icons, input, synthesised audio, save data
  World/      tile maps, the overworld and dungeon layouts, villagers, the world/camera/collision
  Entities/   the hero, enemies, the bosses, props, wind, pickups and projectiles
  Scenes/     title, play (HUD, dialogue, menus) and ending
  Testing/    a scripted test runner that plays the game and saves screenshots
```

- **No shaders to compile.** Lighting is quantised into three cel-shade bands on the CPU and written into vertex colours, so the stock `BasicEffect` is enough. Outlines use the inverted-hull trick: the back faces of a slightly inflated copy of each mesh, drawn in dark ink. Static scenery is pre-lit into vertex buffers, one per dungeon room.
- **No audio files.** Sound effects come from oscillators and filtered noise. Sounds from enemies, bosses, props and pickups pan by where they are on screen and fade towards and past its edges; Pip's own sounds, tunes and interface sounds stay in the middle. Twenty music tracks (the title, a theme for each land and dungeon, a folk tune for Bramble Farm and a fireside waltz for Hoarfrost Lodge, five boss themes and the last ending's tune, which brings back the title melody) and a victory fanfare are rendered at start-up, in the background, by a small step sequencer: a soft flute lead for exploring and a warm filtered pulse for battles, a round bass, a music-box arpeggio and brushed drums, in stereo, through a low-pass filter and a small room reverb. Changes of track fade, including walking into and out of the farm and the lodge. To hear them on their own, `--dump-audio <folder>` writes every sound and track to WAV files, prints each one's level, brightness and (for music) stereo width, and exits.

### Automated play-testing

The game can drive itself from a script, with virtual input at a fixed 60 fps, and save screenshots. This is how it was tested during development:

```
dotnet build src/PipGame -c Release
dotnet src/PipGame/bin/Release/net10.0/PipAndTheSunkenRuin.dll --test play --out screenshots
```

Scripts: `smoke` (title and start), `quests` and `quests4` (every side quest and Heart Piece, the Ember Blade's extra damage; the meadow's autumn after chapter four), `tour`, `tour2` and `tour3` (a visit to every area in each chapter), `menus` (pause, save, remapping controls, return to entrance, shop, game over, continue, the Healing Tonic), `dialogue` (turning pages, closing, answering), `checkpoint` (respawning by the boss door; the frost and fire foes' tricks), `action` (shield, roll, bow, room transition, boss phases), `gale` (the sky road and every use of the Gale Fan on the isles), `spawns` (no enemy in any map starts inside a tree, rock, wall or hole; nothing solid blocks a doorway), `traps` (no map has a spot Pip can reach but not leave, with puzzles unsolved and solved; with the Jump Feather, the older maps open up nothing but their jump secrets; with the Flippers, nothing but their swim secrets, and the Sanctum has no traps at either water level), `vale` (the south road, Reedholm, the whole Rootwood Burrow with the Jump Feather, Gulper, the marsh stones and Hazel's moonpetal, and every jump secret in the older lands), `caves` (into every small cave with the item it needs, each charm found; Foxglove Cave's four rooms: the goblins' hall opening once cleared, the rubble bombed for the cave's own small key, the locked door, Gravelback shut in its shell by a blade and only flinching at a blast while out, a bomb on the closed shell cracking it for two blows, twice more round as a player would with a spit of slime, the charm, the shortcut back and all of it after a reload; the charms page, and what each charm does), `collect` (all thirty glimmer shells can be reached and none sits on anything else; shells picked up from a bush, a stepping stone, leaves and the hookshot island; Marlo's three rewards and what each does; the whole Long Swap and the Guard Charm), `saving` (autosaves on a new area, a dungeon room and an item; quitting and closing keep progress; a damaged save loads the backup; a failed save says so), `audio` (every sound and track: none silent or clipping, loops join without a click, the stereo balanced; then live playback: each map plays its music, the farm and the lodge play theirs and hold on a little past their edge, battle themes cut in, fades finish, sounds pan by their place on screen), `bigrooms` (the Sunken Ruin's great hall is one room two screens wide: the camera scrolls with Pip and stops at its walls, enemies chase across it, its doorways still slide, and the dungeon map shows it as one room; then Ember Keep's Cinder Pit, two screens tall: its doors shut, the second wave comes only when the first falls, the doors open and the chests appear only when the second falls, and the camera scrolls north across the moat; and the Windmill Spire's mill floor, where both of its Gale Fan puzzles work in one room and an unsolved block resets when Pip comes back), `world` (the owl perches: found before and after meeting Pell, the question, staying and flying; every door in every map lands Pip on open ground, flooded or dry; the map page fills in as Pip explores, shows the land above from underground, and fills in whole for an old save whose dungeon Pip has been in; overworld scenery is built in chunks and only the ones in view are drawn; each map starts its own random sequence as it loads; Pip left inside a wall comes free on the next step and it is noted in `stuck.log`, and a chest appearing under Pip moves Pip just clear of it), `floors` (the Glacier Temple's two floors: the chasm drops Pip unhurt into the Undercroft, the stairs move Pip without reloading the map so nothing done is undone, the hook gallery's key, the sealed stair that opens from below, an ordinary pit down there still hurts, and the trap search reaches every cavern), `farm` (the meadow grown to the east and south: on foot in chapter one the farm and orchard can be reached but there is no way round the ice wall or the flooded ford; the Mossbrook road runs to the new south edge, and the map page keeps what an older save saw of the smaller meadow; Bramble Farm's badgers; the moles: out of reach underground, leaving passers-by on the track alone, flushed out dazed by a blast, struck when up, throwing clods, never leaving their field; Burdock's errand and its reward; the windmill turned by the Gale Fan and its shell; the swim up the mill race to the pool under the hill; the copse; the Old Orchard, its brook crossed with the hookshot both ways, and the map page showing the meadow from there), `lodge` (Frostpeak grown to the east: on foot in chapter two the lodge and the woods can be reached but not the cable car, the warm spring's rock, the crack or Pell's ledge, and the map page keeps what an older save saw of the smaller pass; the snow hares; the wolves: a pair circling on opposite sides, one feinting while the other crouches, a blow on the crouching one breaking their rhythm, a spring met by the shield, the one left hunting alone; Flurry found, following, hiding from a wolf and led home, Juniper's reward and her stove; the Gale Fan freeing the cable car; the Upper Slopes and the map page from there; a pair of wolves fought for real; the Floe Tarn crossed with the Jump Feather; the cornice blown out of the gully; back down), `mine` (Cinder Peak grown to the south: on foot in chapter three the lower camp and the shaft can be reached but not the hot pool's islet, the ash nook, the lava ring or the pickaxe island, and the map page keeps what an older save saw of the smaller peak; Dagny's crew; the rock crawlers: the sword glancing off, a curl and a roll met by the shield, the belly open to the sword, the hookshot flipping one, a roll off one wall into another; the mine: a cart over the drop, the points lever sending the cart to one ledge and then the other, a cart off a branch always taking the trunk, the cart over the lava lake, the cave-in bombed and Rubble freed, carts home after a reload; Dagny's reward; the ash blown out of the nook with the Gale Fan and a swim to the hot pool's islet), `aerie` (the Gale Isles grown to the east: on foot in chapter four Aerie, the lighthouse and the dock can be reached but not the rock, the rain lake's islet or the whale's gangway, and the map page keeps what an older save saw of the narrower isles; the kite-makers; the storm sprites: the whirl turning the sword, a gust tearing it away, the sword on a dizzy sprite, a blast towards the edge; Morrow's errand: a hop to the rock, a swim to the islet, two pieces fitted and the whale moored at the dock, its back, the cloud blown out of the barnacles for the last piece, the lamp lit and the reward; the two shells moved out here), `wing` (the Sunken Ruin's sunlit wing: on foot only the dim hall can be reached, dark rooms drawn dim, a blade passing through a shade in the dark, a shutter shot open, the light pouring in, the shades melting and the sun-glass walkway; one twin window alone not enough, both together and the map; the mirrors turned with the sword and the beam carried to the sun crystal; the stone hound's hide turning the blade, set in stone by the light, struck and beaten, and the compass; the boss room marked on the little map; all of it still solved after a reload), `roots` (the Rootwood Burrow's lower floor: the hole drops Pip unhurt onto the second floor; the sluice wheel growing and withering the root bridges and the choked doorways; over a root bridge for the map; Grubbletooth untouchable in the earth and in the open, caught when he bursts up into a grown snare, two blows a snag, beaten for the compass; the floor dried, the Jump Feather over the gap to the cistern ledge (its bridge growing only while both ways in are choked, and out of reach without the feather), and the way out by the cistern and the stair, which unseals the stair down in the entrance hall; the water as it was left after a reload, and no traps watered or dry), `thaw` (the Glacier Temple's meltwater halls: a cold arrow lighting nothing, the block slid to the pier, a burning arrow through the torch thawing the hall, the fall opening and the block floating as a raft, the slime on the ice going under; the raft ridden to the wall, waited on, pushed off through the fall to the ledge and the map, and back; the frost crystal freezing it all and the raft setting as a block; the serpent woken by the lair's thaw, out of reach while swimming and reared, its breath freezing a path, two blows on its resting head, the path thawing under Pip; beaten for the compass; on the first floor, the frozen moat: the island out of reach even with the feather, the block slid down the channel, an arrow down through the torch thawing it, the raft to the island and its gem hoard, the island's crystal setting the raft fast in the ring and the block pushed out to walk back; the rooms as they were left after a reload, and no traps thawed or frozen), `lava` (Ember Keep's lava works: the keep grown east and the stair down from the hub; the lava high, pumice floating in the shaft, and what can and can't be reached; a valve draining it to crust; over the crust to the gallery's island and flooded to bridge the shaft to the map; the store's ledge and the works' stair up, which unseals the stair down in the entrance hall; Cinderjaw out of reach in the lava, spitting fire, stranded when it's drained, two blows and then the flood, beaten for the compass; on the first floor, the slag sluice: drained with the sword, crossed on the crust, flooded by an arrow at its stiff valve from the middle strip, on over the pumice to a gem hoard and back, the basement's lava never stirring; the lava as it was left after a reload, and no traps high or low), `loft` (the Windmill Spire's loft: the spire grown east and the stair up from the mill floor; an east wind holding up one gap and not the other, and what can and can't be reached; the great vane swinging the wind west, every bellows swinging with it, and a gust the way the wind already blows changing nothing; over the east gap to the island, its vane swung west, over the west gap to the ledge and the map; the gantry's stair down, which unbars the stair up in the entrance hall; Windhover out of reach on the wind, stooping, thrown into the wall when the wind swings, two blows while it's dazed, beaten for the compass; on the first floor, the windward gallery with a wind of its own: east to the east ledge, swung west there, over the high gap to the landing, swung east there, over to the west ledge and its gem hoard, and back by a gust carried over the chasm to the west ledge's vane, the loft's wind never stirring; the wind as it was left after a reload, and no traps in either wind) and none in the gallery in either of its own), `drowned` (the Mirewood Sanctum's sunken wing: the archway flooded to its roof at high tide; at low tide it clears and the open wing drains with the tide, its gallery shaft a drop; the tide in again, the gates shut on a deep wing at the wheel by the archway, the tide out, and the wing still deep with the archway clear; a swim to the map; Siltclaw out of reach in its deep pool, the wheel draining it, the claws turning the blade, a lunge caught on the shield and two blows while it reels, beaten for the compass; the gates and water as they were left after a reload, and no traps in any mix of tide and gates), `mirewood` (Reedholm's ferry stop: Fen's errand begun, Ottilie's punt down to the Mirewood and what can be reached on foot; the marsh lights: the sword passing through a bright one, a lure at the water's edge and Pip in the water, the shield braced against the tug, an arrow snuffing one for two blows, a gust snuffing one that then glows again; the hook isle and its hoard, the hollow bombed open, a swim to the islet, the lights keeping away from a lit lantern, the hop to the shell; the punt home and Fen's Heart Piece, and gems instead for an older save that already took the marsh's Heart Piece), `gallery` (each rigged creature (Rimefang, Snapjaw, Gulper, the field mole, the snow wolf, the rock crawler, the storm sprite, the shade, the stone hound, the great mole, the ice serpent, the magma salamander, the great kestrel, the giant crayfish, the marsh light and the great cave snail) held in each of its poses from the side and the front with a close camera and a screenshot of each, for checking models by eye), `play`, `play2`, `play3`, `play4`, `play5` and `play6`.

- `play` runs chapter one from new game: it gets the sword, cuts the brambles, solves every puzzle in the Sunken Ruin, beats Gravelmaw with arrows and the sword, and goes through the chapter-one ending into chapter two.
- `play2` runs chapter two: it melts the ice wall, climbs Frostpeak, solves the ice-block puzzles, gets the hookshot, hooks across every chasm, beats Shiverclaw with the hookshot and sword, and goes through the chapter-two ending into chapter three.
- `play3` runs chapter three: it crosses Cinder Peak, gets the bombs, blasts the cracked walls, hooks across the lava lake, raises the lava bridge with the bow, beats Corvin by returning his fireballs and bombing his shield, and goes through the chapter-three ending into chapter four.
- `play4` runs chapter four: it enters the Windmill Spire, crosses the windy bridge, gets the Gale Fan, works every pinwheel, blows the block across the chasm, finds the switch under the leaves, beats Stormwing by gusting its cyclone away, and goes through the chapter-four ending into chapter five.
- `play5` runs chapter five: Ottilie's Flippers, the flooded marsh and the swim secrets, then the whole Mirewood Sanctum: both switch basins, the shaft hall, the eel pool, Snapjaw, the sluice wall, the Big Key, and Dredgemaw stranded by the falling water from both crystals in turn, through the chapter-five ending into chapter six.
- `play6` runs chapter six: the grey lands, the stair down from the Sunken Ruin, the cold crystals, the four wing galleries (an eye that wakes again if left alone), the four guardians each beaten the way it's meant to be, the Sleeping Orchard's Heart Piece, the Turning Room's puzzle, the four season stones in the order of the year with each season opening the next wing, the season tiles, the Turning Room's seal, the Big Key and the great door, the season kept through a save, then back down to Corvin Seasonbound, beaten the way he's meant to be (the year turned on him, his water orbs batted home) with the stones freed and the flood drained, the last ending (the save marked Cleared, the colour coming back), and the meadow afterwards in colour with Corvin sweeping the square clear of the sky road; and no traps in the vault at any season.

The process exits with code 1 if any check fails. Scripts run with `--mute` for no sound, or `--silent` for real playback at zero volume; the `audio` script always plays silently. Any script fails if the game asks for a music track that doesn't exist.

To run them all at once, eight at a time (about 20 seconds, against about 75 one after another), use `tools/run-tests.sh` from Git Bash. It builds into a separate folder (so it works while the game is open), runs the slowest scripts first, and prints one summary with the first failures of any script that failed. `tools/run-tests.sh play menus` runs just those; `-j 4` runs at most four at once; `--no-build` skips the build; `--silent` plays real audio at zero volume. Each script's screenshots and output go to `%TEMP%\pip-tests`.
