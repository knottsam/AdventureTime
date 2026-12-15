using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Chapter five's dungeon: the Mirewood Sanctum, risen out of the flooded marsh east of Reedholm.
/// Its water rises and falls all at once: strike any tide crystal and every basin drains to silt and
/// every deep shaft empties to a pit, or the other way round. High water lets Pip swim the shafts;
/// low water uncovers floor switches and the cracked sluice wall. Eleven rooms:
///
///            (1,0) Dredgemaw
///   (0,1) Big Key  ---K2--- (1,1) antechamber
///     | cracked wall
///   (0,2) sluice ---K1--- (1,2) hub --- (2,2) Snapjaw          (3,2) eel pool
///                           |                                      |
///   (0,3) crystal room -- (1,3) entrance -- (2,3) shaft hall -- (3,3) switch basin
/// </summary>
public static class Sanctum
{
    public static readonly Vector2 EntryPos = new(1 * Map.RoomW + 8f, 3 * Map.RoomH + 10.2f);
    public const string LowFlag = "tide:low";

    /// <summary>Basins: water when the tide is high, wet silt when it's low. (cx, cy, x0, y0, x1, y1)</summary>
    public static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] Basins =
    {
        (1, 3, 3, 3, 12, 8),
        (0, 3, 5, 2, 10, 9),
        (3, 3, 4, 3, 11, 8),
        (1, 2, 4, 3, 11, 8),
        (0, 2, 1, 1, 14, 4),
        (1, 0, 4, 3, 11, 8),
    };

    /// <summary>Shafts: deep water when the tide is high, an open pit when it's low.</summary>
    public static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] Shafts =
    {
        (2, 3, 4, 1, 11, 10),
        (3, 2, 4, 2, 11, 9),
        (0, 1, 5, 2, 10, 7),
    };

    public static bool TideLow(GameWorld w) => w.Save.Has(LowFlag);

    /// <summary>Raises or lowers the water everywhere in the sanctum.</summary>
    public static void SetTide(GameWorld w, bool low, bool instant = false)
    {
        bool changed = TideLow(w) != low;
        if (low) w.Save.Set(LowFlag); else w.Save.Flags.Remove(LowFlag);
        if (w.Map.Name != "sanctum") return;
        Apply(w.Map, low);
        SunkenWing.Apply(w.Map, w.Save);
        w.RebuildStatic();
        if (instant || !changed) return;
        w.App.Audio.Play("tide");
        w.Shake(0.35f);
        if (low) return;
        // the rising water sweeps away anything that walks on the basin floor
        foreach (var e in w.All<Enemy>())
        {
            if (e.Dead || e is Pike or Bat or IBoss) continue;
            if (w.TileAt(e.Pos) != Tile.Water) continue;
            e.Dead = true;
            w.Burst(new Vector3(e.Pos.X, 0.1f, e.Pos.Y), new Color(170, 220, 240), 12, 2.5f, 0.1f);
        }
    }

    private static void Apply(Map m, bool low)
    {
        foreach (var (cx, cy, x0, y0, x1, y1) in Basins)
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int tx = cx * Map.RoomW + x, ty = cy * Map.RoomH + y;
                if (m[tx, ty] is Tile.Water or Tile.Silt) m[tx, ty] = low ? Tile.Silt : Tile.Water;
            }
        foreach (var (cx, cy, x0, y0, x1, y1) in Shafts)
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int tx = cx * Map.RoomW + x, ty = cy * Map.RoomH + y;
                if (m[tx, ty] is Tile.Water or Tile.Pit) m[tx, ty] = low ? Tile.Pit : Tile.Water;
            }
    }

    public static MapDef Build()
    {
        var rooms = new[] { (0, 3), (1, 3), (2, 3), (3, 3), (0, 2), (1, 2), (2, 2), (3, 2), (0, 1), (1, 1), (1, 0) }.Concat(SunkenWing.Cells).ToArray();
        var m = new Map("sanctum", 64, 48, Tile.Void)
        {
            IsDungeon = true,
            SwimDungeon = true,
            MireTheme = true,
            Sky = new Color(40, 56, 52),
            Ambient = new Color(236, 250, 240),
            Music = "sanctum",
            DisplayName = "The Mirewood Sanctum",
        };
        var d = new RoomBuilder(m, rooms);
        var def = d.Def;
        foreach (var (cx, cy, x0, y0, x1, y1) in Basins) d.Fill(cx, cy, x0, y0, x1, y1, Tile.Water);
        foreach (var (cx, cy, x0, y0, x1, y1) in Shafts) d.Fill(cx, cy, x0, y0, x1, y1, Tile.Water);
        var crystals = new List<TideCrystal>();
        TideCrystal Crystal(int cx, int cy, int lx, int ly)
        {
            var c = new TideCrystal(d.LT(cx, cy, lx, ly));
            crystals.Add(c);
            d.Add(c);
            return c;
        }

        // ---------------- (1,3) the entrance: a flooded court
        d.OpenEW(0, 3); d.OpenEW(1, 3); d.OpenNS(1, 2);
        d.Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "mossbrook", TargetPos = Mossbrook.SanctumExitPos, TargetFacing = 0 });
        d.Add(new Pike(d.LT(1, 3, 5, 5)));
        d.Add(new Breakable(d.LT(1, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 3, 14, 10), true));
        d.Add(new Breakable(d.LT(1, 3, 14, 1), true, ItemKind.Heart));
        d.Add(new SignPost(d.LT(1, 3, 5, 10), "Carved over the door:\n\"Strike the crystal and the tide obeys.\nHigh water to swim, low water to walk.\""));

        // ---------------- (0,3) the first crystal -> small key
        Crystal(0, 3, 12, 3);
        var keyA = new Chest("s_keyA", d.LT(0, 3, 2, 5), ItemKind.Key, false, true);
        d.Add(keyA);
        d.Add(new FloorSwitch("s_swA", d.LT(0, 3, 8, 6)) { OnPress = w => keyA.Reveal() });
        d.Add(new Pike(d.LT(0, 3, 6, 3)));
        d.Add(new MudCrab(d.LT(0, 3, 3, 8)));
        d.Add(new Breakable(d.LT(0, 3, 1, 1), true));
        d.Add(new SignPost(d.LT(0, 3, 13, 8), "Something glints on the basin floor,\nfar below the water."));

        // ---------------- (2,3) the shaft hall: swim across
        d.OpenEW(2, 3);
        Crystal(2, 3, 2, 2);
        d.Add(new Pike(d.LT(2, 3, 6, 3)));
        d.Add(new Pike(d.LT(2, 3, 9, 8)));
        d.Add(new Breakable(d.LT(2, 3, 13, 1), true));
        d.Add(new Breakable(d.LT(2, 3, 13, 10), true));

        // ---------------- (3,3) the switch basin -> a heart piece
        d.OpenNS(3, 2);
        Crystal(3, 3, 13, 9);
        var heartChest = new Chest("s_heart", d.LT(3, 3, 2, 2), ItemKind.HeartPiece, false, true);
        d.Add(heartChest);
        d.Add(new FloorSwitch("s_swB", d.LT(3, 3, 8, 6)) { OnPress = w => heartChest.Reveal() });
        d.Add(new MudCrab(d.LT(3, 3, 3, 9)));
        d.Add(new MudCrab(d.LT(3, 3, 12, 2)));
        d.Add(new Pike(d.LT(3, 3, 6, 4)));

        // ---------------- (3,2) the eel pool -> gems on the island
        d.Fill(3, 2, 7, 5, 8, 6, Tile.Floor);
        d.Add(new Chest("s_gems", d.LT(3, 2, 7, 5) + new Vector2(0.5f, 0.5f), ItemKind.GemHoard));
        d.Add(new Pike(d.LT(3, 2, 5, 3)));
        d.Add(new Pike(d.LT(3, 2, 10, 4)));
        d.Add(new Pike(d.LT(3, 2, 6, 8)));
        d.Add(new Breakable(d.LT(3, 2, 1, 10), true));
        d.Add(new Breakable(d.LT(3, 2, 14, 10), true, ItemKind.Heart));

        // ---------------- (1,2) the hub: a crystal on an island
        d.OpenEW(0, 2); d.OpenEW(1, 2);
        d.Fill(1, 2, 7, 5, 8, 6, Tile.Floor);
        Crystal(1, 2, 7, 5);
        d.Add(new Door(DoorKind.Locked, "s_lockA", d.L(1, 2, 0.5f, 6), true));
        d.Add(new MudCrab(d.LT(1, 2, 3, 9)));
        d.Add(new MudCrab(d.LT(1, 2, 12, 2)));
        d.Add(new Breakable(d.LT(1, 2, 1, 1), true));
        d.Add(new Breakable(d.LT(1, 2, 14, 10), true));

        // ---------------- (2,2) Snapjaw's den -> the second key
        var keyB = new Chest("s_keyB", d.LT(2, 2, 8, 5), ItemKind.Key, false, true);
        d.Add(keyB);
        var snap = new Snapjaw(d.L(2, 2, 10, 5));
        d.Add(snap);
        d.Add(new Door(DoorKind.Shutter, "s_snapW", d.L(2, 2, 0.5f, 6), true)
        {
            StartsOpen = true,
            OpenCondition = w => w.Save.Has("snapjaw_defeated") || !snap.Awake,
        });
        snap.OnAwake = w =>
        {
            w.App.Play.Banner(snap.BossName, "The Sanctum's Old Snapper", true);
            w.App.Audio.PlayMusic("boss");
        };
        snap.OnDefeated = w =>
        {
            w.Save.Set("snapjaw_defeated");
            keyB.Reveal();
            w.App.Audio.PlayMusic("sanctum");
        };
        d.Add(new Trigger(d.L(2, 2, 4, 6), null,
            w => w.CurrentRoom == new Point(2, 2) && !w.Save.Has("snapjaw_defeated") && w.Player.Pos.X > 2 * Map.RoomW + 3.5f,
            w => snap.Wake()));
        foreach (var (lx, ly) in new[] { (4, 3), (11, 3), (4, 8), (11, 8) }) d.T(2, 2, lx, ly, Tile.Wall);

        // ---------------- (0,2) the sluice: drain it to reach the cracked wall
        d.OpenNS(0, 1);
        Crystal(0, 2, 2, 8);
        d.Add(new CrackedWall("s_sluice", d.L(0, 2, 8, 0.5f), false));
        d.Add(new MudCrab(d.LT(0, 2, 6, 8)));
        d.Add(new MudCrab(d.LT(0, 2, 11, 7)));
        d.Add(new Pike(d.LT(0, 2, 4, 2)));
        d.Add(new Breakable(d.LT(0, 2, 1, 10), true, ItemKind.Bombs));
        d.Add(new Breakable(d.LT(0, 2, 14, 10), true));
        d.Add(new SignPost(d.LT(0, 2, 13, 8), "THE SLUICE\nWhen the water is down, the old wall shows its cracks."));

        // ---------------- (0,1) the Big Key on its island
        d.OpenEW(0, 1);
        d.Fill(0, 1, 7, 4, 8, 6, Tile.Floor);
        Crystal(0, 1, 2, 9);
        d.Add(new Chest("s_bigkey", d.LT(0, 1, 7, 4) + new Vector2(0.5f, 0.5f), ItemKind.BigKey, true));
        d.Add(new Pike(d.LT(0, 1, 5, 3)));
        d.Add(new Pike(d.LT(0, 1, 10, 6)));
        d.Add(new MudCrab(d.LT(0, 1, 12, 9)));
        d.Add(new Breakable(d.LT(0, 1, 1, 1), true));
        d.Add(new Breakable(d.LT(0, 1, 14, 1), true, ItemKind.Heart));

        // ---------------- (1,1) the antechamber
        d.OpenNS(1, 0);
        d.Add(new Door(DoorKind.Locked, "s_lockB", d.L(1, 1, 0.5f, 6), true));
        d.Add(new Door(DoorKind.Boss, "s_boss", d.L(1, 1, 8, 0.5f), false));
        d.Add(new Breakable(d.LT(1, 1, 1, 10), true, ItemKind.Heart));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true, ItemKind.Arrows));
        d.Add(new Breakable(d.LT(1, 1, 14, 1), true));
        d.Add(new SignPost(d.LT(1, 1, 4, 2), "Beyond: the deep pool.\nWhat lives there cannot be struck while it swims."));

        // ---------------- (1,0) Dredgemaw's pool
        var eel = new Dredgemaw(d.L(1, 0, 8, 6), new Vector2(2.6f, 1.7f));
        d.Add(eel);
        // the two crystals stand right on the pool's edge, in the eel's reach, and take turns: one that
        // has just drained the pool won't answer until the other has, so Pip has to cross the room each time
        TideCrystal spent = null;
        foreach (var (lx, ly) in new[] { (3, 5), (12, 6) })
        {
            var c = Crystal(1, 0, lx, ly);
            c.Locked = w => eel.Stranded || c == spent && !w.Save.Has("dredgemaw_defeated");
            c.OnDrain = w => spent = c;
        }
        foreach (var (px, py) in new[] { (1, 1), (14, 1) }) d.Add(new Breakable(d.LT(1, 0, px, py), true, ItemKind.Heart));
        var restoreLair = d.BossLair(eel, "dredgemaw_defeated", "s_bossS", "The Eel of the Deep Pool", "sanctum",
            ItemKind.Tidestone, "tidestone", d.L(1, 0, 3.5f, 9.5f), "dredge_heart", "Dredgemaw", new[]
            {
                "Sssso. A little dry thing, paddling in my pool.",
                "The brook brought me a stone, and the stone brought me the flood. Every drop of this marsh answers to me now.",
                "Come closer, fox. The water is deep, and I am very, very hungry.",
            });
        var banner = eel.OnAwake;
        eel.OnAwake = w =>
        {
            spent = null;
            SetTide(w, false);
            banner(w);
            w.App.Audio.PlayMusic("dredgemaw");
        };
        var reward = eel.OnDefeated;
        eel.OnDefeated = w =>
        {
            SetTide(w, true);
            reward(w);
        };

        SunkenWing.Build(d, m);

        def.OnLoad = w =>
        {
            w.Save.Set("visited_sanctum");
            restoreLair(w);
            if (w.Save.Has("snapjaw_defeated")) snap.Dead = true;
            SetTide(w, TideLow(w), true);
            SunkenWing.OnLoad(w);
        };
        return def;
    }
}
