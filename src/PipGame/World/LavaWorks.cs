using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Ember Keep's lava works (Phase 3): a basement of five rooms, the keep grown east only (48 to 96 wide), so nothing on
/// the first floor moved. A stair goes down from the hub; another climbs from the cooling works into the entrance hall,
/// its lid lifting only from below.
///
/// Cooling valves, turned with the sword, drain the whole basement's lava or flood it back. Drained, the lava basins
/// cool to a crust that can be walked; flooded, slabs of pumice float up in the lava shafts and bridge them. So some
/// ways open only when it's low and some only when it's high, both at once across the floor.
///
///   (B+1,2) the valve hall, under the hub: a valve, the stair up; a shaft east to the lair, a basin south to the works
///   (B+0,2) the crust gallery: a valve on an island between a basin and a shaft, and the dungeon map beyond
///   (B+2,2) Cinderjaw's lair: a basin round which the magma salamander swims; a valve to strand it. Prize: the compass
///   (B+1,3) the cooling works, under the entrance: the stair up into the entrance hall
///   (B+1,1) the slag store: a ledge of gems behind a basin
/// </summary>
public static class LavaWorks
{
    public const int Below = 3;
    public const string LowFlag = "keep:low", StairFlag = "e_works_open", SalamanderFlag = "salamander_defeated";
    public static readonly Point Hall = new(Below + 1, 2), Gallery = new(Below + 0, 2), Lair = new(Below + 2, 2), Works = new(Below + 1, 3), Store = new(Below + 1, 1);
    public static readonly (int cx, int cy)[] Cells = { (Below + 1, 2), (Below + 0, 2), (Below + 2, 2), (Below + 1, 3), (Below + 1, 1) };

    public static bool Low(SaveData s) => s.Has(LowFlag);

    /// <summary>Basins (lava high, crust low) and shafts (pumice high, pit low), filled as the map is built.</summary>
    private static readonly List<Point> Basins = new(), Shafts = new();

    /// <summary>Drains or floods the whole basement at once.</summary>
    public static void SetLow(GameWorld w, bool low, bool instant = false)
    {
        bool changed = Low(w.Save) != low;
        if (low) w.Save.Set(LowFlag); else w.Save.Flags.Remove(LowFlag);
        if (w.Map.Name != "emberkeep") return;
        Apply(w.Map, low);
        w.RebuildStatic();
        if (instant || !changed) return;
        w.App.Audio.Play(low ? "tide" : "burn");
        w.Shake(0.3f);
        // the lava coming back takes whatever walks on the crust
        if (!low)
            foreach (var e in w.All<Enemy>())
                if (!e.Dead && !e.Flies && e is not IBoss && w.TileAt(e.Pos) == Tile.Lava)
                {
                    e.Dead = true;
                    w.Burst(new Vector3(e.Pos.X, 0.3f, e.Pos.Y), Pal.Flame, 12, 3f, 0.12f, true);
                }
    }

    private static void Apply(Map m, bool low)
    {
        foreach (var t in Basins) m[t.X, t.Y] = low ? Tile.Crust : Tile.Lava;
        foreach (var t in Shafts) m[t.X, t.Y] = low ? Tile.Pit : Tile.Pumice;
    }

    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        m.Floors.Add(new Map.Floor { Name = "1F", Cells = new Rectangle(0, 0, 3, 4) });
        m.Floors.Add(new Map.Floor { Name = "B1", Cells = new Rectangle(Below, 0, 3, 4) });
        Basins.Clear();
        Shafts.Clear();
        void Basin(Point room, int x0, int y0, int x1, int y1)
        {
            d.Fill(room.X, room.Y, x0, y0, x1, y1, Tile.Lava);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Basins.Add(new Point(room.X * Map.RoomW + x, room.Y * Map.RoomH + y));
            // (anything laid over the basin later, such as an island, is dropped from the list at the end)
        }
        void Shaft(Point room, int x0, int y0, int x1, int y1)
        {
            d.Fill(room.X, room.Y, x0, y0, x1, y1, Tile.Pumice);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Shafts.Add(new Point(room.X * Map.RoomW + x, room.Y * Map.RoomH + y));
        }

        // ---------------- 1F: the stair down in the hub, and the sealed stair up into the entrance hall
        d.Add(new Stairs(d.LT(1, 2, 3, 1), true, d.L(Hall.X, Hall.Y, 3.5f, 2.6f), 0));
        d.Add(new Stairs(d.LT(1, 3, 14, 1), true, d.L(Works.X, Works.Y, 14.5f, 2.6f), 0) { IsOpen = w => w.Save.Has(StairFlag) });

        // ---------------- (B+1,2) the valve hall, under the hub
        d.OpenEW(Gallery.X, Gallery.Y); d.OpenEW(Hall.X, Hall.Y); d.OpenNS(Hall.X, Hall.Y); d.OpenNS(Store.X, Store.Y);
        d.Add(new Stairs(d.LT(Hall.X, Hall.Y, 3, 1), false, d.L(1, 2, 3.5f, 2.6f), 0));
        Shaft(Hall, 11, 1, 13, 10);
        Basin(Hall, 1, 8, 10, 10);
        d.Add(new LavaValve("e_valveA", d.LT(Hall.X, Hall.Y, 6, 3)));
        d.Add(new SignPost(d.LT(Hall.X, Hall.Y, 9, 2), "Stamped on an iron plate:\n\"THE COOLING. Turn to drain, turn again to fill. Drained, the basins may be walked. Filled, the floats ride high in the shafts.\""));
        d.Add(new Fire(d.LT(Hall.X, Hall.Y, 1, 1), true));
        d.Add(new Slime(d.LT(Hall.X, Hall.Y, 7, 6)) { Fire = true });
        d.Add(new Breakable(d.LT(Hall.X, Hall.Y, 14, 10), true));

        // ---------------- (B+0,2) the crust gallery: a valve on an island; the map beyond the shaft
        Basin(Gallery, 5, 1, 12, 10);
        d.Fill(Gallery.X, Gallery.Y, 5, 4, 6, 7, Tile.Floor);  // the island
        Shaft(Gallery, 3, 1, 4, 10);
        d.Add(new LavaValve("e_valveB", d.LT(Gallery.X, Gallery.Y, 6, 4)));
        d.Add(new Chest("e_map", d.LT(Gallery.X, Gallery.Y, 1, 2), ItemKind.DungeonMap));
        d.Add(new Bat(d.LT(Gallery.X, Gallery.Y, 9, 3)) { Fire = true });
        d.Add(new Bat(d.LT(Gallery.X, Gallery.Y, 10, 8)) { Fire = true });
        d.Add(new Breakable(d.LT(Gallery.X, Gallery.Y, 14, 1), true, ItemKind.Arrows));

        // ---------------- (B+1,1) the slag store: gems on a ledge behind a basin
        Basin(Store, 1, 2, 14, 6);
        d.Add(new Chest("e_store", d.LT(Store.X, Store.Y, 8, 1), ItemKind.GemRed));
        d.Add(new Goblin(d.LT(Store.X, Store.Y, 4, 8)) { Fire = true });
        d.Add(new Breakable(d.LT(Store.X, Store.Y, 1, 10), true));
        d.Add(new Breakable(d.LT(Store.X, Store.Y, 14, 10), true, ItemKind.Bombs));

        // ---------------- (B+1,3) the cooling works: the stair up into the entrance hall
        d.Fill(Works.X, Works.Y, 3, 3, 4, 9, Tile.Lava);
        d.Fill(Works.X, Works.Y, 11, 3, 12, 9, Tile.Lava);
        d.Add(new Stairs(d.LT(Works.X, Works.Y, 14, 1), false, d.L(1, 3, 14.5f, 2.6f), 0) { OnUse = w => w.Save.Set(StairFlag) });
        d.Add(new Slime(d.LT(Works.X, Works.Y, 7, 5)) { Fire = true });
        d.Add(new Slime(d.LT(Works.X, Works.Y, 9, 8)) { Fire = true });
        d.Add(new Fire(d.LT(Works.X, Works.Y, 1, 1), true));
        d.Add(new Breakable(d.LT(Works.X, Works.Y, 1, 10), true));
        d.Add(new Breakable(d.LT(Works.X, Works.Y, 14, 10), true, ItemKind.Heart));

        // ---------------- (B+2,2) Cinderjaw's lair: a rim of floor round a basin
        Basin(Lair, 3, 3, 12, 8);
        var pool = new Rectangle(Lair.X * Map.RoomW + 3, Lair.Y * Map.RoomH + 3, 10, 6);
        var sal = new MagmaSalamander(d.L(Lair.X, Lair.Y, 8, 6), pool);
        d.Add(sal);
        d.Add(new LavaValve("e_valveC", d.LT(Lair.X, Lair.Y, 1, 3)));
        var compass = new Chest("e_compass", d.LT(Lair.X, Lair.Y, 14, 6), ItemKind.Compass, false, true);
        d.Add(compass);
        d.Add(new Fire(d.LT(Lair.X, Lair.Y, 1, 10), true));
        d.Add(new Fire(d.LT(Lair.X, Lair.Y, 14, 1), true));
        d.Add(new Breakable(d.LT(Lair.X, Lair.Y, 14, 10), true, ItemKind.Heart));
        d.Add(new Door(DoorKind.Shutter, "e_lairW", d.L(Lair.X, Lair.Y, 0.5f, 6), true)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(SalamanderFlag) || !sal.Awake,
        });
        sal.OnAwake = w =>
        {
            w.App.Play.Banner(sal.BossName, "The Magma Salamander", true);
            w.App.Audio.PlayMusic("boss");
        };
        sal.OnDefeated = w =>
        {
            w.Save.Set(SalamanderFlag);
            compass.Reveal();
            w.App.Audio.PlayMusic("emberkeep");
            w.App.Audio.Play("secret");
        };
        // only what is still lava or pumice once the rooms are laid out rises and falls
        Basins.RemoveAll(t => m[t.X, t.Y] != Tile.Lava);
        Shafts.RemoveAll(t => m[t.X, t.Y] != Tile.Pumice);
        d.Add(new Trigger(d.L(Lair.X, Lair.Y, 8, 6), null,
            w => w.CurrentRoom == Lair && !w.Save.Has(SalamanderFlag) && !sal.Awake && w.Player.Pos.X > Lair.X * Map.RoomW + 1.2f,
            w => sal.Wake()));
    }

    /// <summary>The lava as it was left, and the salamander gone if beaten.</summary>
    public static void OnLoad(GameWorld w)
    {
        Apply(w.Map, Low(w.Save));
        w.RebuildStatic();
        if (w.Save.Has(SalamanderFlag)) foreach (var s in w.All<MagmaSalamander>()) s.Dead = true;
    }
}
