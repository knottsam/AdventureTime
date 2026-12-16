using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>The vault's seasons, in the order the year turns. Grey is the vault with no stone to drive it.</summary>
public enum Season { Grey, Spring, Summer, Autumn, Winter }

/// <summary>
/// Chapter six's dungeon: the Vault of Seasons, under the Sunken Ruin, where Corvin has hidden the
/// five stones. Each of the four wings holds one season stone, and each is locked in its own season.
/// The middle of the vault has season crystals: strike one and the vault turns to the next season
/// among the stones Pip has taken back. The season changes the season tiles in the middle rooms:
///   pools freeze to ice in winter; vine trellises grow over their pits in spring; lava channels
///   crust over in winter.
/// The wings open in the order of the year, each by the season before it, and stay open once they have:
/// spring grows the vine bridge to the summer wing, summer melts the ice before the autumn wing, and
/// autumn's wind turns the great sails that open the winter wing. In each wing a puzzle gallery, solved
/// with the items that wing calls for, guards the gate to its stone. Sixteen rooms:
///
///   (1,0) the quiet room  (2,0) the Turning Core
///    (the whole Old Song,     | Big Key door
///     off-centre door)       |
///   (1,1) Turning Room --- (2,1) Threshold ~~lava~~ (3,1) Sleeping Orchard
///    Big Key, sealed until    |                     Heart Piece
///    all four stones are home |
///   (0,2) spring -- (1,2) Bloom Gallery -- (2,2) Dial Hall ~~vines~~ (3,2) Forge Gallery -- (4,2) summer
///                                             |
///   (0,3) winter -- (1,3) Frozen Cistern =sails= (2,3) Stair Hall =ice= (3,3) Windloft -- (4,3) autumn
///                                             |
///                                    (2,4) the Ruin Stair (entrance)
/// </summary>
public static class Vault
{
    public static readonly Vector2 EntryPos = new(2 * Map.RoomW + 8f, 4 * Map.RoomH + 9.6f);
    public static readonly Vector2 BossCheckpointPos = new(2 * Map.RoomW + 8f, 1 * Map.RoomH + 2.6f);

    /// <summary>Set when Corvin takes the stones (the start of chapter six); the lands stay grey until they're home.</summary>
    public const string StolenFlag = "stones_stolen";
    /// <summary>Set once Corvin is beaten and the stones are home again.</summary>
    public const string HomeFlag = "stones_home";

    public static bool ColourGone(SaveData s) => s.Has(StolenFlag) && !s.Has(HomeFlag);

    /// <summary>The four season stones as the vault keeps them: the season each drives, the room it waits in and its pickup id.</summary>
    public static readonly (Season season, ItemKind kind, string id, string name, int cx, int cy)[] Stones =
    {
        (Season.Spring, ItemKind.Sunstone, "v_sunstone", "Sunstone", 0, 2),
        (Season.Summer, ItemKind.Emberstone, "v_emberstone", "Emberstone", 4, 2),
        (Season.Autumn, ItemKind.Galestone, "v_galestone", "Galestone", 4, 3),
        (Season.Winter, ItemKind.Snowheart, "v_snowheart", "Snowheart", 0, 3),
    };

    public static bool Recovered(SaveData s, Season season) => Stones.Any(st => st.season == season && s.Has("got:" + st.id));
    public static int RecoveredCount(SaveData s) => Stones.Count(st => s.Has("got:" + st.id));
    public static bool AllRecovered(SaveData s) => RecoveredCount(s) == Stones.Length;

    public static Season Current(SaveData s)
    {
        foreach (Season season in Enum.GetValues<Season>())
            if (season != Season.Grey && s.Has(Flag(season))) return season;
        return Season.Grey;
    }

    private static string Flag(Season season) => "vseason:" + season.ToString().ToLowerInvariant();

    /// <summary>The season a crystal turns the vault to: the next one in the year that Pip has the stone for.</summary>
    public static Season Next(SaveData s)
    {
        var cur = Current(s);
        for (int i = 1; i <= 4; i++)
        {
            var season = (Season)(((int)cur + i - 1) % 4 + 1);
            if (Recovered(s, season)) return season;
        }
        return Season.Grey;
    }

    public static Color Colour(Season season) => season switch
    {
        Season.Spring => new Color(150, 226, 120),
        Season.Summer => new Color(255, 196, 70),
        Season.Autumn => new Color(232, 118, 62),
        Season.Winter => new Color(170, 220, 255),
        _ => new Color(150, 146, 160),
    };

    /// <summary>The gate each season opens for good, and the flag that remembers it.</summary>
    private static string GateFlag(Season season) => season switch
    {
        Season.Spring => "vgate:summer",  // the vine bridge to the summer wing
        Season.Summer => "vgate:autumn",  // the ice before the autumn wing
        Season.Autumn => "vgate:winter",  // the great sails before the winter wing
        _ => null,
    };

    public static bool GateOpen(SaveData s, Season wing) => s.Has("vgate:" + wing.ToString().ToLowerInvariant());

    // ------------------------------------------------------------ the season tiles (cx, cy, x0, y0, x1, y1)
    /// <summary>Pools: water, dried to silt in summer and frozen to ice in winter.</summary>
    public static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] Pools =
    {
        (2, 2, 1, 1, 3, 3),
        (1, 1, 7, 1, 9, 3),  // the Turning Room's pool, with the cage's switch at the bottom
        (2, 0, 1, 9, 2, 10),  // the Turning Core's south corners
        (2, 0, 13, 9, 14, 10),
    };

    /// <summary>Trellises: a pit, with a vine bridge across it in spring.</summary>
    public static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] Trellises =
    {
        (2, 2, 2, 10, 4, 10),
        (1, 1, 10, 1, 11, 10), // across the Turning Room: too wide to jump
    };

    /// <summary>Lava channels: lava, crusted over enough to walk on in winter.</summary>
    public static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] LavaChannels =
    {
        (2, 1, 11, 1, 13, 10), // the Threshold's channel, between it and the Sleeping Orchard
        (1, 1, 5, 1, 6, 10),   // the Turning Room's moat round the Big Key's cage
        (1, 1, 1, 1, 4, 2),
        (1, 1, 1, 9, 4, 10),
    };

    /// <summary>The vine bridge over the chasm to the summer wing: grows the first time spring comes, and stays.</summary>
    public static readonly (int cx, int cy, int x0, int y0, int x1, int y1) SummerBridge = (2, 2, 11, 5, 13, 6);

    private static void Each((int cx, int cy, int x0, int y0, int x1, int y1) r, Action<int, int> f)
    {
        for (int y = r.y0; y <= r.y1; y++)
        for (int x = r.x0; x <= r.x1; x++)
            f(r.cx * Map.RoomW + x, r.cy * Map.RoomH + y);
    }

    private static void Apply(Map m, SaveData s)
    {
        var season = Current(s);
        foreach (var r in Pools) Each(r, (x, y) => m[x, y] = season switch { Season.Winter => Tile.Ice, Season.Summer => Tile.Silt, _ => Tile.Water });
        foreach (var r in Trellises) Each(r, (x, y) => m[x, y] = season == Season.Spring ? Tile.Vines : Tile.Pit);
        foreach (var r in LavaChannels) Each(r, (x, y) => m[x, y] = season == Season.Winter ? Tile.Ash : Tile.Lava);
        Each(SummerBridge, (x, y) => m[x, y] = GateOpen(s, Season.Summer) ? Tile.Vines : Tile.Pit);
    }

    /// <summary>Turns the vault to a season: every season tile changes at once, and the gate this season opens opens for good.</summary>
    public static void SetSeason(GameWorld w, Season season, bool instant = false)
    {
        var s = w.Save;
        bool changed = Current(s) != season;
        foreach (Season other in Enum.GetValues<Season>())
            if (other != Season.Grey) s.Flags.Remove(Flag(other));
        if (season != Season.Grey) s.Set(Flag(season));
        var gate = GateFlag(season);
        bool opened = gate != null && !s.Has(gate);
        if (gate != null) s.Set(gate);
        if (w.Map.Name != "vault") return;
        Apply(w.Map, s);
        w.RebuildStatic();
        if (changed) foreach (var t in w.All<OrchardTree>()) t.SeasonTurned(season, w.CurrentRoom == w.Map.RoomOf(t.Pos));
        if (instant || !changed && !opened) return;
        w.App.Audio.Play(opened ? "secret" : "clear");
        w.Shake(0.25f);
        w.App.Play.Toast(season switch
        {
            Season.Spring => opened ? "Spring returns to the vault. Far off, something green is growing..." : "Spring returns to the vault.",
            Season.Summer => opened ? "Summer warms the vault. Far off, ice is dripping..." : "Summer warms the vault.",
            Season.Autumn => opened ? "An autumn wind sighs through the vault. Far off, great sails creak and turn..." : "An autumn wind sighs through the vault.",
            Season.Winter => "Winter settles over the vault.",
            _ => "The vault falls grey and still.",
        });
        // anything walking where the floor has just turned to water or opened up is lost
        foreach (var e in w.All<Enemy>())
        {
            if (e.Dead || e is Bat || e is IBoss) continue;
            var t = w.TileAt(e.Pos);
            if (t != Tile.Water && !Map.IsHole(t)) continue;
            e.Dead = true;
            w.Burst(new Vector3(e.Pos.X, 0.1f, e.Pos.Y), Colour(season), 12, 2.5f, 0.1f);
        }
    }

    /// <summary>The way out: back up into the Sunken Ruin's entrance hall, just south of the stair.</summary>
    public static Vector2 ExitPos => Maps.RuinStairExit;

    public static MapDef Build()
    {
        var rooms = new[] { (2, 4), (2, 3), (1, 3), (0, 3), (3, 3), (4, 3), (2, 2), (1, 2), (0, 2), (3, 2), (4, 2), (2, 1), (1, 1), (2, 0), (3, 1), (1, 0) };
        var m = new Map("vault", 80, 60, Tile.Void)
        {
            IsDungeon = true,
            SwimDungeon = true,
            VaultTheme = true,
            Sky = new Color(22, 18, 30),
            Ambient = new Color(236, 230, 246),
            Music = "dungeon",
            DisplayName = "The Vault of Seasons",
        };
        // each wing in its own season's colours
        foreach (var (cx, cy, theme) in new[] { (1, 2, "mire"), (0, 2, "mire"), (3, 2, "fire"), (4, 2, "fire"), (3, 3, "wind"), (4, 3, "wind"), (1, 3, "ice"), (0, 3, "ice"), (3, 1, "mire") })
            m.RoomThemes[new Point(cx, cy)] = theme;
        var d = new RoomBuilder(m, rooms);
        var def = d.Def;
        foreach (var r in Pools) d.Fill(r.cx, r.cy, r.x0, r.y0, r.x1, r.y1, Tile.Water);
        foreach (var r in LavaChannels) d.Fill(r.cx, r.cy, r.x0, r.y0, r.x1, r.y1, Tile.Lava);

        // ---------------- (2,4) the Ruin Stair: the way in
        d.OpenNS(2, 3);
        d.Fill(2, 4, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(2 * Map.RoomW + 7, 4 * Map.RoomH + 11, 2, 1), TargetMap = "dungeon", TargetPos = ExitPos, TargetFacing = 0 });
        d.Fill(2, 4, 7, 1, 8, 10, Tile.Carpet);
        d.Add(new Fire(d.LT(2, 4, 3, 2), true));
        d.Add(new Fire(d.LT(2, 4, 12, 2), true));
        d.T(2, 4, 4, 6, Tile.Wall); d.T(2, 4, 11, 6, Tile.Wall);
        d.Add(new Slime(d.LT(2, 4, 4, 3)));
        d.Add(new Slime(d.LT(2, 4, 11, 4)));
        d.Add(new Breakable(d.LT(2, 4, 1, 10), true));
        d.Add(new Breakable(d.LT(2, 4, 14, 10), true, ItemKind.Heart));
        d.Add(new SignPost(d.LT(2, 4, 5, 9), "Carved deep in the stone:\n\"Here the year is kept. Spring, summer, autumn, winter, and the tide that turns them.\""));

        // ---------------- (2,3) the Stair Hall: the first crystal, and the gates to the autumn and winter wings
        d.OpenEW(1, 3); d.OpenEW(2, 3); d.OpenNS(2, 2);
        d.Add(new SeasonCrystal(d.LT(2, 3, 11, 3)));
        d.Add(new Door(DoorKind.Shutter, "v_wintergate", d.L(2, 3, 0.5f, 6), true)
        {
            StartsOpen = false,
            OpenCondition = w => GateOpen(w.Save, Season.Winter),
        });
        d.Add(new SeasonSails(d.L(2, 3, 2.5f, 3.2f)));
        d.Add(new VaultIce(d.L(2, 3, 15.5f, 6)));
        d.T(2, 3, 4, 8, Tile.Wall); d.T(2, 3, 11, 8, Tile.Wall);
        d.Add(new Goblin(d.LT(2, 3, 5, 5)));
        d.Add(new Goblin(d.LT(2, 3, 10, 7)));
        d.Add(new Breakable(d.LT(2, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(2, 3, 14, 10), true));
        d.Add(new SignPost(d.LT(2, 3, 2, 8), "WEST: the great sails hang still. Only an autumn wind could turn them."));
        d.Add(new SignPost(d.LT(2, 3, 13, 8), "EAST: a wall of old ice. Only summer could melt it."));

        // ---------------- (2,2) the Dial Hall: the season dial, a pool, a trellis, and the chasm to the summer wing
        d.OpenEW(1, 2); d.OpenEW(2, 2); d.OpenNS(2, 1);
        d.Fill(2, 2, 11, 1, 13, 10, Tile.Pit);
        var dial = d.L(2, 2, 6, 6);
        m.AddProp(Models.SeasonDial, Matrix.CreateTranslation(dial.X, 0.002f, dial.Y), null, false);
        d.Add(new SeasonCrystal(dial));
        d.Add(new SeasonSockets(dial));
        // a gem ledge in the south-west corner, over a pit only spring's vines cross
        d.Fill(2, 2, 1, 7, 4, 10, Tile.Pit);
        d.Fill(2, 2, 1, 9, 1, 10, Tile.Floor);
        d.Add(new Chest("v_ledge", d.LT(2, 2, 1, 9), ItemKind.GemHoard));
        d.Add(new Breakable(d.LT(2, 2, 14, 1), true));
        d.Add(new Breakable(d.LT(2, 2, 14, 10), true, ItemKind.Arrows));
        d.Add(new SignPost(d.LT(2, 2, 9, 9), "THE DIAL HALL\nFour sockets, four seasons. Strike the crystal to turn the year."));

        // ---------------- the spring wing: (1,2) the Bloom Gallery, (0,2) the Sunstone
        // Bow and feather. Two pits, each one jump wide, split the gallery in three, and an eye watches
        // from the north wall at each end. A shut eye opens again after a few seconds: shut the far one,
        // jump both pits and shut the near one before it wakes, and the gate to the Sunstone opens.
        d.OpenEW(0, 2);
        d.Fill(1, 2, 10, 1, 10, 10, Tile.Pit);
        d.Fill(1, 2, 5, 1, 5, 10, Tile.Pit);
        EyeSwitch eyeE = null, eyeW = null;
        void BloomShut(GameWorld w)
        {
            if (!eyeE.Shut || !eyeW.Shut) return;
            foreach (var f in new[] { BloomFlag, "eye:" + eyeE.Id, "eye:" + eyeW.Id }) w.Save.Set(f);
            w.App.Audio.Play("secret");
        }
        eyeE = new EyeSwitch("v_bloomE", d.L(1, 2, 12.5f, 1.4f), 0) { ReopenAfter = EyeTime, Solved = w => w.Save.Has(BloomFlag), OnShut = BloomShut };
        eyeW = new EyeSwitch("v_bloomW", d.L(1, 2, 2.5f, 1.4f), 0) { ReopenAfter = EyeTime, Solved = w => w.Save.Has(BloomFlag), OnShut = BloomShut };
        d.Add(eyeE);
        d.Add(eyeW);
        d.Add(WingGate("v_bloomgate", d.L(1, 2, 0.5f, 6), w => w.Save.Has(BloomFlag)));
        foreach (var (lx, ly) in new[] { (13, 10), (1, 10), (7, 10) }) d.Add(new Breakable(d.LT(1, 2, lx, ly), false));
        d.Add(new Breakable(d.LT(1, 2, 8, 1), true, ItemKind.Arrows));
        d.Add(new Slime(d.LT(1, 2, 12, 8)));
        d.Add(new Slime(d.LT(1, 2, 3, 8)));
        d.Add(new Goblin(d.LT(1, 2, 7, 7)));
        d.Add(new SignPost(d.LT(1, 2, 14, 8), "THE BLOOM GALLERY\nTwo eyes keep watch here, and neither sleeps for long."));
        var lairs = new List<Action<GameWorld>> { Altar(d, 0, 2, new Thornroot(DaisPos(0, 2)), "Root of the Spring Wing") };

        // ---------------- the summer wing: (3,2) the Forge Gallery, (4,2) the Emberstone
        // Bombs. Two alcoves behind cracked walls along the north side, each with a floor switch;
        // press both and the gate to the Emberstone opens. A fire bar sweeps the south of the hall.
        d.OpenEW(3, 2);
        d.Fill(3, 2, 1, 3, 14, 3, Tile.Wall);
        d.Fill(3, 2, 8, 1, 8, 2, Tile.Wall);
        foreach (var (id, lx, sx) in new[] { ("v_forgeW", 3, 2), ("v_forgeE", 11, 13) })
        {
            d.Fill(3, 2, lx, 3, lx + 1, 3, Tile.Floor);
            d.Add(new CrackedWall(id, d.L(3, 2, lx + 1, 3.5f), false));
            d.Add(new FloorSwitch(id, d.LT(3, 2, sx, 1)));
        }
        d.Add(WingGate("v_forgegate", d.L(3, 2, 15.5f, 6), w => w.Save.Has("switch:v_forgeW") && w.Save.Has("switch:v_forgeE")));
        d.Add(new FireBar(d.LT(3, 2, 8, 8), 4, 1.4f));
        d.Add(new Slime(d.LT(3, 2, 3, 7)) { Fire = true });
        d.Add(new Slime(d.LT(3, 2, 12, 8)) { Fire = true });
        d.Add(new Goblin(d.LT(3, 2, 10, 5)) { Fire = true });
        d.Add(new Fire(d.LT(3, 2, 1, 10), true));
        d.Add(new Fire(d.LT(3, 2, 14, 10), true));
        d.Add(new Breakable(d.LT(3, 2, 1, 4), true, ItemKind.Bombs));
        d.Add(new SignPost(d.LT(3, 2, 2, 8), "THE FORGE GALLERY\nThe old forge-keepers walled up their bellows. Cracked walls never did keep much in."));
        lairs.Add(Altar(d, 4, 2, new Slagwyrm(d.L(4, 2, 8, 4)), "Worm of the Summer Forge"));

        // ---------------- the autumn wing: (3,3) the Windloft, (4,3) the Galestone
        // Fan and hookshot. A chasm too wide to jump splits the loft, with a hook post on each side.
        // A pinwheel stands on a ledge in the chasm at each end, each walled off from one side: blow
        // the west one from the west, hook across and blow the east one from the east while the
        // first still turns, and the gate to the Galestone opens.
        d.OpenEW(3, 3);
        d.Fill(3, 3, 5, 1, 9, 10, Tile.Pit);
        d.T(3, 3, 6, 2, Tile.Floor); d.T(3, 3, 7, 2, Tile.Wall);
        d.T(3, 3, 8, 9, Tile.Floor); d.T(3, 3, 7, 9, Tile.Wall);
        Pinwheel pinW = null, pinE = null;
        void LoftSpin(GameWorld w)
        {
            if (!pinW.Spinning || !pinE.Spinning || w.Save.Has(LoftFlag)) return;
            w.Save.Set(LoftFlag);
            pinW.Sticky = pinE.Sticky = true;
            w.App.Audio.Play("secret");
        }
        pinW = new Pinwheel("v_loftW", d.LT(3, 3, 6, 2)) { Sticky = false, RunFor = EyeTime, OnSpin = LoftSpin };
        pinE = new Pinwheel("v_loftE", d.LT(3, 3, 8, 9)) { Sticky = false, RunFor = EyeTime, OnSpin = LoftSpin };
        d.Add(pinW);
        d.Add(pinE);
        d.Add(new HookPost(d.LT(3, 3, 3, 5)));
        d.Add(new HookPost(d.LT(3, 3, 11, 6)));
        d.Add(WingGate("v_loftgate", d.L(3, 3, 15.5f, 6), w => w.Save.Has(LoftFlag)));
        d.Add(new Slime(d.LT(3, 3, 2, 8)) { Sky = true });
        d.Add(new Slime(d.LT(3, 3, 13, 9)) { Sky = true });
        d.Add(new Goblin(d.LT(3, 3, 12, 3)) { Sky = true });
        d.Add(new SignPost(d.LT(3, 3, 1, 8), "THE WINDLOFT\nWhen both wheels turn together, the loft remembers the wind."));
        lairs.Add(Altar(d, 4, 3, new Hollowhat(d.L(4, 3, 8, 4)), "Keeper of the Autumn Loft"));

        // ---------------- the winter wing: (1,3) the Frozen Cistern, (0,3) the Snowheart
        // A push block on ice: it glides until something stops it. North from the south edge it stops
        // against one pillar, then west from the east edge against the other, right on the switch.
        // Two ice turrets watch the floor round the ice, for the shield.
        d.OpenEW(0, 3);
        d.Fill(1, 3, 4, 3, 10, 8, Tile.Ice);
        d.T(1, 3, 10, 4, Tile.Wall);
        d.T(1, 3, 6, 5, Tile.Wall);
        d.Add(new PushBlock(d.LT(1, 3, 10, 8)));
        d.Add(new FloorSwitch("v_cistern", d.LT(1, 3, 7, 5)) { BlockOnly = true });
        d.Add(WingGate("v_cisterngate", d.L(1, 3, 0.5f, 6), w => w.Save.Has("switch:v_cistern")));
        d.Add(new Turret(d.LT(1, 3, 2, 9)));
        d.Add(new Turret(d.LT(1, 3, 13, 2)));
        d.Add(new Slime(d.LT(1, 3, 3, 2), frost: true));
        d.Add(new Slime(d.LT(1, 3, 12, 9), frost: true));
        d.Add(new Bat(d.LT(1, 3, 8, 6)));
        d.Add(new SignPost(d.LT(1, 3, 14, 8), "THE FROZEN CISTERN\nWhat slides on the ice keeps sliding, till something stands in its way."));
        d.Fill(0, 3, 3, 2, 12, 8, Tile.Ice);
        lairs.Add(Altar(d, 0, 3, new Rimefang(d.L(0, 3, 8, 4)), "Wolf of the Winter Cistern"));

        // ---------------- (2,1) the Threshold: the great door, the sealed Turning Room, a lava channel
        d.OpenEW(1, 1); d.OpenEW(2, 1); d.OpenNS(2, 0);
        d.Add(new SeasonCrystal(d.LT(2, 1, 4, 8)));
        d.Add(new Door(DoorKind.Shutter, "v_turnseal", d.L(2, 1, 0.5f, 6), true)
        {
            StartsOpen = false,
            OpenCondition = w => AllRecovered(w.Save),
        });
        d.Add(new Door(DoorKind.Boss, "v_boss", d.L(2, 1, 8, 0.5f), false));
        d.Add(new Chest("v_lava", d.LT(2, 1, 14, 9), ItemKind.GemHoard));
        d.Add(new Goblin(d.LT(2, 1, 5, 4)));
        d.Add(new Goblin(d.LT(2, 1, 8, 8)));
        d.Add(new Fire(d.LT(2, 1, 6, 1), true));
        d.Add(new Fire(d.LT(2, 1, 9, 1), true));
        d.Add(new SignPost(d.LT(2, 1, 2, 2), "WEST: the Turning Room, sealed with four empty sockets.\nNORTH: the Turning Core.\nEAST: the Sleeping Orchard, past the fire."));

        // ---------------- (1,1) the Turning Room: the Big Key, and a year to turn for it
        // A pit too wide to jump splits the room; only spring's vines cross it. On the far side the Big
        // Key waits in a cage ringed by lava (crusted only in winter), and the cage opens to a switch at
        // the bottom of a pool (dry only in summer). The room's crystal stays on the near side, so from
        // the far side Pip turns the year by shooting it across the pit. A hook post on the near side
        // is always a way back.
        d.Fill(1, 1, 1, 3, 4, 3, Tile.Wall);
        d.Fill(1, 1, 1, 8, 4, 8, Tile.Wall);
        d.T(1, 1, 4, 4, Tile.Wall); d.T(1, 1, 4, 7, Tile.Wall);
        d.Add(new Door(DoorKind.Shutter, "v_cage", d.L(1, 1, 4.5f, 6), true)
        {
            StartsOpen = false,
            OpenCondition = w => w.Save.Has("switch:" + TurnSwitch),
        });
        d.Add(new FloorSwitch(TurnSwitch, d.LT(1, 1, 8, 2)) { IceCovers = true });
        d.Add(new Chest("v_bigkey", d.LT(1, 1, 2, 5), ItemKind.BigKey, true));
        d.Add(new SeasonCrystal(d.LT(1, 1, 13, 8)));
        d.Add(new HookPost(d.LT(1, 1, 13, 4)));
        d.Add(new Breakable(d.LT(1, 1, 7, 10), true, ItemKind.Arrows));
        d.Add(new Breakable(d.LT(1, 1, 9, 10), true, ItemKind.Arrows));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true, ItemKind.Heart));
        d.Add(new Fire(d.LT(1, 1, 2, 4), true));
        d.Add(new SignPost(d.LT(1, 1, 14, 2), "THE TURNING ROOM\nSpring to cross, summer to dry, winter to walk on fire. The year must turn for the key."));
        BuildMemoryRoom(d);

        // ---------------- (3,1) the Sleeping Orchard: a Heart Piece for a whole year watched
        // Past the Threshold's lava, so first reached in winter. The great tree sleeps; it wakes only
        // if Pip stays to watch spring, summer and autumn come one after another, and then lets its
        // fruit fall: a Heart Piece.
        d.Add(new OrchardTree(d.L(3, 1, 8, 4.5f), true));
        foreach (var (lx, ly) in new[] { (3, 2), (12, 2), (3, 8), (12, 8) }) d.Add(new OrchardTree(d.LT(3, 1, lx, ly), false));
        d.Add(new SeasonCrystal(d.LT(3, 1, 8, 9)));
        d.Add(new SignPost(d.LT(3, 1, 2, 9), "THE SLEEPING ORCHARD\nThe old tree sleeps through the turning year, unless someone stays to watch it all: spring, summer, autumn."));
        foreach (var (lx, ly) in new[] { (1, 1), (14, 1) }) d.Add(new Breakable(d.LT(3, 1, lx, ly), false));
        // ---------------- (2,0) the Turning Core: Corvin, Seasonbound
        // Five empty sockets along the north wall, a season crystal at each side, small pools in the
        // south corners. Corvin waits above; he wakes once Pip is well into the room and shuts the door.
        var corvin = new CorvinSeasonbound(d.L(2, 0, 8, 4.5f));
        var sockets = new[] { d.L(2, 0, 4, 1.7f), d.L(2, 0, 6, 1.5f), d.L(2, 0, 8, 1.4f), d.L(2, 0, 10, 1.5f), d.L(2, 0, 12, 1.7f) };
        corvin.SocketPos = sockets;
        d.Add(corvin);
        d.Add(new CoreSockets(sockets, w => w.Save.Has(RedeemedFlag) || corvin.StonesHome));
        d.Add(new SeasonCrystal(d.LT(2, 0, 2, 6)) { Locked = w => corvin.Seals(0) });
        d.Add(new SeasonCrystal(d.LT(2, 0, 13, 6)) { Locked = w => corvin.Seals(1) });
        d.Add(new Fire(d.LT(2, 0, 2, 1), true));
        d.Add(new Fire(d.LT(2, 0, 13, 1), true));
        d.Add(new Door(DoorKind.Shutter, "v_coreS", d.L(2, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(RedeemedFlag) || !corvin.Awake,
        });
        var flooded = new List<(int x, int y, Tile t)>();
        corvin.Flood = (w, on) =>
        {
            int ox = 2 * Map.RoomW, oy = 0;
            var isl = CorvinSeasonbound.Island;
            if (on)
            {
                flooded.Clear();
                for (int y = 1; y <= Map.RoomH - 2; y++)
                for (int x = 1; x <= Map.RoomW - 2; x++)
                {
                    if (x >= isl.x0 && x <= isl.x1 && y >= isl.y0 && y <= isl.y1) continue;
                    var t = w.Map[ox + x, oy + y];
                    if (t == Tile.Wall) continue;
                    flooded.Add((ox + x, oy + y, t));
                    w.Map[ox + x, oy + y] = Tile.Water;
                    if ((x + y) % 3 == 0) w.Burst(new Vector3(ox + x + 0.5f, 0.1f, oy + y + 0.5f), new Color(140, 200, 250), 3, 2, 0.1f);
                }
            }
            else
            {
                foreach (var (x, y, t) in flooded) w.Map[x, y] = t;
                flooded.Clear();
            }
            w.RebuildStatic();
        };
        corvin.OnAwake = w =>
        {
            w.App.Play.Banner(corvin.BossName, "Thief of the Five Stones", true);
        };
        corvin.OnDefeated = w =>
        {
            w.Save.Set(RedeemedFlag);
            w.Add(new SorryCrow(corvin.Pos));
            w.App.Play.Say("Corvin", new[]
            {
                "...They won't stay. The stones. They never wanted to be mine.",
                "I only wanted the seasons to come when I called them. Nothing ever came when I called.",
                "I'm sorry, little fox. For the grey, and the cold, and the fire. For all of it.",
            }, () => w.App.Play.Say("", new[]
            {
                "Pip lifts the five stones out of their sockets, one by one. They're warm, and humming, and very glad to be going home.",
                "Corvin hops along behind, all the way up the long stair, not saying a word.",
            }, () => w.App.Play.FinishChapter(6)));
        };
        var core = new Point(2, 0);
        d.Add(new Trigger(d.L(2, 0, 8, 6), null,
            w => w.CurrentRoom == core && !w.Save.Has(RedeemedFlag) && !corvin.Awake && w.Player.Pos.Y < 9.2f,
            w => w.App.Play.Say("Corvin", new[]
            {
                "Little fox. You followed me all the way down.",
                "Four seasons you stole back from me... but in this vault the year still turns at MY word. And the Tidestone I kept for myself.",
                "Come, then. Let's see you weather every season at once!",
            }, () => corvin.Wake())));

        def.OnLoad = w =>
        {
            w.Save.Set("visited_vault");
            foreach (var restore in lairs) restore(w);
            if (w.Save.Has(RedeemedFlag))
            {
                corvin.Dead = true;
                w.Add(new SorryCrow(SorryPos));
            }
            if (w.Save.Has(OrchardFlag) && !w.Save.Has("got:hp_orchard")) w.Add(new Pickup(ItemKind.HeartPiece, OrchardFruitPos, "hp_orchard"));
            SetSeason(w, Current(w.Save), true);
        };
        return def;
    }

    /// <summary>The quiet room the whole Old Song opens, north of the Turning Room (see <see cref="Story"/>).</summary>
    public static readonly Point MemoryRoom = new(1, 0);

    /// <summary>
    /// (1,0) the quiet room: a bare tree and an empty nest, and the memory of a young crow calling for the
    /// seasons. Its door is off-centre in the Turning Room's north wall (the room's pool fills the middle),
    /// on the near side of the pit, and opens once Pip knows every verse of the Old Song.
    /// </summary>
    private static void BuildMemoryRoom(RoomBuilder d)
    {
        d.Fill(1, 0, 12, 11, 13, 11, Tile.Floor);
        d.Fill(1, 1, 12, 0, 13, 0, Tile.Floor);
        d.Add(new Door(DoorKind.Shutter, "v_memory", d.L(1, 1, 13, 0.5f), false)
        {
            StartsOpen = false,
            OpenCondition = w => Story.AllFound(w.Save),
        });
        d.Fill(1, 0, 5, 2, 10, 7, Tile.Carpet);
        d.Add(new CrowMemory(d.L(1, 0, 7.4f, 4.6f)));
        d.Add(new Fire(d.LT(1, 0, 2, 1), true));
        d.Add(new Fire(d.LT(1, 0, 13, 1), true));
    }

    /// <summary>Set once Corvin is beaten in the Turning Core, the stones are free and he's an ordinary crow again.</summary>
    public const string RedeemedFlag = "corvin_redeemed";
    /// <summary>Where the little crow sits once he's beaten, coming back to the vault later.</summary>
    public static Vector2 SorryPos => new(2 * Map.RoomW + 8, 0 * Map.RoomH + 3.4f);

    /// <summary>The switch at the bottom of the Turning Room's pool that opens the Big Key's cage.</summary>
    public const string TurnSwitch = "v_turnpool";
    /// <summary>Set when the Sleeping Orchard's great tree lets its fruit fall; the Heart Piece is "hp_orchard".</summary>
    public const string OrchardFlag = "orchard_fruit";
    public static Vector2 OrchardFruitPos => new(3 * Map.RoomW + 8, 1 * Map.RoomH + 6.6f);

    /// <summary>Set once each wing's gallery puzzle is solved (the forge and cistern use their switches' own flags).</summary>
    public const string BloomFlag = "v_bloom_solved", LoftFlag = "v_loft_solved";
    /// <summary>How long a shut eye stays shut, and a pinwheel turns, before the pair must be done again.</summary>
    public const float EyeTime = 9f;

    /// <summary>The shutter between a wing's gallery and its stone room: shut until the gallery's puzzle is solved, then open for good.</summary>
    private static Door WingGate(string id, Vector2 pos, Func<GameWorld, bool> solved) =>
        new(DoorKind.Shutter, id, pos, true) { StartsOpen = false, OpenCondition = solved };

    /// <summary>The flag set when a wing's guardian is beaten.</summary>
    public static string GuardianFlag(Season season) => season switch
    {
        Season.Spring => "thornroot_defeated",
        Season.Summer => "slagwyrm_defeated",
        Season.Autumn => "hollowhat_defeated",
        _ => "rimefang_defeated",
    };

    /// <summary>Where a wing's season stone rests once its guardian is beaten: on the dais in the middle of the room.</summary>
    public static Vector2 DaisPos(int cx, int cy) => new(cx * Map.RoomW + 8, cy * Map.RoomH + 6);

    /// <summary>
    /// A wing's last room: a dais in the middle and the wing's guardian, who wakes once Pip is well
    /// into the room and shuts the way back until it's beaten. Its stone then appears on the dais.
    /// Returns what OnLoad does to put a beaten guardian's room back as it was left.
    /// </summary>
    private static Action<GameWorld> Altar(RoomBuilder d, int cx, int cy, Guardian guardian, string subtitle)
    {
        var st = Stones.First(s => s.cx == cx && s.cy == cy);
        var flag = GuardianFlag(st.season);
        var p = DaisPos(cx, cy);
        bool west = cx == 0; // the west wings' stone rooms open to the east, and the east wings' to the west
        d.M.AddProp(Models.StoneDais, Matrix.CreateTranslation(p.X, 0, p.Y));
        foreach (var (lx, ly) in new[] { (1, 1), (14, 1) }) d.Add(new Breakable(d.LT(cx, cy, lx, ly), true, ItemKind.Heart));
        d.Add(new Fire(d.LT(cx, cy, 4, 2), true));
        d.Add(new Fire(d.LT(cx, cy, 11, 2), true));
        d.Add(guardian);
        d.Add(new Door(DoorKind.Shutter, "v_lair" + cx + cy, d.L(cx, cy, west ? 15.5f : 0.5f, 6), true)
        {
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(flag) || !guardian.Awake,
        });
        guardian.OnAwake = w =>
        {
            w.App.Play.Banner(guardian.BossName, subtitle, true);
            w.App.Audio.PlayMusic("boss");
        };
        guardian.OnDefeated = w =>
        {
            w.Save.Set(flag);
            w.Add(new Pickup(st.kind, p, st.id));
            w.App.Audio.PlayMusic("dungeon");
            w.App.Audio.Play("secret");
        };
        var room = new Point(cx, cy);
        d.Add(new Trigger(p, null,
            w => w.CurrentRoom == room && !w.Save.Has(flag) && w.RoomTransition <= 0 && MathF.Abs(w.Player.Pos.X - p.X) < 4.5f,
            w => guardian.Wake()));
        return w =>
        {
            if (!w.Save.Has(flag)) return;
            guardian.Dead = true;
            if (!w.Save.Has("got:" + st.id)) w.Add(new Pickup(st.kind, p, st.id));
        };
    }
}
