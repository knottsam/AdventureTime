using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The Mirewood Sanctum's sunken wing (Phase 3): four rooms in the sanctum's empty north-east cells, so nothing moved and
/// the map is still 64 by 48. The way in is a drowned archway north of the eel pool, flooded to its roof at high tide
/// and clear only at low.
///
/// The wing has floodgates. Open, its water follows the tide like the rest of the sanctum. Struck shut with the sword,
/// at a floodgate wheel by the archway or in the wing, it keeps the water it had whatever the tide does, so the wing can
/// stay deep while the tide is out (the only way to get in and swim it) or stay dry while it's in.
///
///   (3,1) the floodgate hall, through the archway: a pool, a wheel
///   (2,1) the deep gallery: a shaft only swum while the wing is deep, to the ledge with the dungeon map
///   (3,0) Siltclaw's pool: the giant crayfish, too quick in deep water, beaten on the silt; a wheel to drain it
///   (2,0) the larder behind it: the compass
/// </summary>
public static class SunkenWing
{
    public const string SealFlag = "sanct:sealed", HeldFlag = "sanct:held_high", CrayfishFlag = "crayfish_defeated";
    public static readonly Point Hall = new(3, 1), Gallery = new(2, 1), Den = new(3, 0), Larder = new(2, 0);
    public static readonly (int cx, int cy)[] Cells = { (3, 1), (2, 1), (3, 0), (2, 0) };

    /// <summary>The wing's floodgates are shut.</summary>
    public static bool Sealed(SaveData s) => s.Has(SealFlag);
    /// <summary>The wing's water is deep: held so behind shut floodgates, or the tide is in.</summary>
    public static bool High(SaveData s) => Sealed(s) ? s.Has(HeldFlag) : !s.Has(Sanctum.LowFlag);

    private static readonly List<Point> Basins = new(), Shafts = new(), Arch = new();

    /// <summary>Shuts the wing's floodgates on the water it has, or opens them so it follows the tide again.</summary>
    public static void SetSealed(GameWorld w, bool shut)
    {
        bool wasHigh = High(w.Save);
        if (shut)
        {
            w.Save.Set(SealFlag);
            if (wasHigh) w.Save.Set(HeldFlag); else w.Save.Flags.Remove(HeldFlag);
        }
        else
        {
            w.Save.Flags.Remove(SealFlag);
            w.Save.Flags.Remove(HeldFlag);
        }
        if (w.Map.Name != "sanctum") return;
        Apply(w.Map, w.Save);
        w.RebuildStatic();
        bool high = High(w.Save);
        w.App.Audio.Play(high != wasHigh ? "tide" : "latch");
        if (high == wasHigh) return;
        w.Shake(0.3f);
        // the water pouring back in sweeps away whatever walks on the wing's silt
        if (high)
            foreach (var e in w.All<Enemy>())
            {
                if (e.Dead || e is Pike or Bat or IBoss || w.TileAt(e.Pos) != Tile.Water) continue;
                e.Dead = true;
                w.Burst(new Vector3(e.Pos.X, 0.1f, e.Pos.Y), new Color(170, 220, 240), 12, 2.5f, 0.1f);
            }
    }

    /// <summary>Sets the wing's water and the archway from the save: called whenever the tide turns or the gates move.</summary>
    public static void Apply(Map m, SaveData s)
    {
        bool high = High(s);
        foreach (var t in Basins) m[t.X, t.Y] = high ? Tile.Water : Tile.Silt;
        foreach (var t in Shafts) m[t.X, t.Y] = high ? Tile.Water : Tile.Pit;
        bool tideLow = s.Has(Sanctum.LowFlag);
        foreach (var t in Arch) m[t.X, t.Y] = tideLow ? Tile.Silt : Tile.Drowned;
    }

    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        m.BossAt = new Point(1, 0); // Dredgemaw's pool, not the middle of the four-wide top row
        Basins.Clear();
        Shafts.Clear();
        Arch.Clear();
        void Fill(List<Point> list, Point room, int x0, int y0, int x1, int y1, Tile t)
        {
            d.Fill(room.X, room.Y, x0, y0, x1, y1, t);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) list.Add(new Point(room.X * Map.RoomW + x, room.Y * Map.RoomH + y));
        }

        // ---------------- the drowned archway, north out of the eel pool, and the floodgate wheel beside it
        d.OpenNS(Hall.X, Hall.Y);
        Fill(Arch, Hall, 7, 11, 8, 11, Tile.Drowned);
        Fill(Arch, new Point(3, 2), 7, 0, 8, 0, Tile.Drowned);
        d.Add(new Floodgate("s_gateA", d.LT(3, 2, 14, 1)));
        d.Add(new SignPost(d.LT(3, 2, 1, 1), "A drowned archway, and a floodgate wheel:\n\"The wing keeps its own water while its gates are shut, whatever the tide does.\""));

        // ---------------- (3,1) the floodgate hall
        d.OpenEW(Gallery.X, Gallery.Y); d.OpenNS(Den.X, Den.Y);
        Fill(Basins, Hall, 3, 3, 12, 8, Tile.Water);
        d.Add(new Floodgate("s_gateB", d.LT(Hall.X, Hall.Y, 13, 1)));
        d.Add(new Pike(d.LT(Hall.X, Hall.Y, 6, 5)));
        d.Add(new MudCrab(d.LT(Hall.X, Hall.Y, 2, 2)));
        d.Add(new Breakable(d.LT(Hall.X, Hall.Y, 1, 10), true));
        d.Add(new Breakable(d.LT(Hall.X, Hall.Y, 14, 10), true, ItemKind.Heart));

        // ---------------- (2,1) the deep gallery: a shaft swum while the wing is deep, to the map's ledge
        Fill(Shafts, Gallery, 3, 1, 12, 10, Tile.Water);
        d.Add(new Chest("s_map", d.LT(Gallery.X, Gallery.Y, 1, 3), ItemKind.DungeonMap));
        d.Add(new Pike(d.LT(Gallery.X, Gallery.Y, 8, 4)));
        d.Add(new Breakable(d.LT(Gallery.X, Gallery.Y, 1, 10), true, ItemKind.Arrows));
        d.Add(new Breakable(d.LT(Gallery.X, Gallery.Y, 14, 1), true));
        d.Add(new SignPost(d.LT(Gallery.X, Gallery.Y, 14, 9), "The shaft is deep when the wing is.\nAt low water it's only a drop."));

        // ---------------- (3,0) Siltclaw's pool
        d.OpenEW(Larder.X, Larder.Y);
        Fill(Basins, Den, 3, 2, 12, 9, Tile.Water);
        var pool = new Rectangle(Den.X * Map.RoomW + 3, Den.Y * Map.RoomH + 2, 10, 8);
        var cray = new Crayfish(d.L(Den.X, Den.Y, 8, 5.5f), pool);
        d.Add(cray);
        d.Add(new Floodgate("s_gateC", d.LT(Den.X, Den.Y, 13, 1)));
        d.Add(new Breakable(d.LT(Den.X, Den.Y, 1, 1), true, ItemKind.Heart));
        d.Add(new Breakable(d.LT(Den.X, Den.Y, 1, 10), true, ItemKind.Heart));
        d.Add(new Door(DoorKind.Shutter, "s_denS", d.L(Den.X, Den.Y, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has(CrayfishFlag) || !cray.Awake,
        });
        d.Add(new Door(DoorKind.Shutter, "s_denW", d.L(Den.X, Den.Y, 0.5f, 6), true)
        {
            StartsOpen = false,
            OpenCondition = w => w.Save.Has(CrayfishFlag),
        });
        cray.OnAwake = w =>
        {
            w.App.Play.Banner(cray.BossName, "The Giant Crayfish", true);
            w.App.Audio.PlayMusic("boss");
        };
        cray.OnDefeated = w =>
        {
            w.Save.Set(CrayfishFlag);
            w.App.Audio.PlayMusic("sanctum");
            w.App.Audio.Play("secret");
        };
        d.Add(new Trigger(d.L(Den.X, Den.Y, 8, 6), null,
            w => w.CurrentRoom == Den && !w.Save.Has(CrayfishFlag) && !cray.Awake && w.Player.Pos.Y < Den.Y * Map.RoomH + 9.6f,
            w => cray.Wake()));

        // ---------------- (2,0) the larder: the compass
        Fill(Basins, Larder, 4, 3, 9, 8, Tile.Water);
        d.Add(new Chest("s_compass", d.LT(Larder.X, Larder.Y, 12, 2), ItemKind.Compass));
        d.Add(new MudCrab(d.LT(Larder.X, Larder.Y, 2, 9)));
        d.Add(new MudCrab(d.LT(Larder.X, Larder.Y, 12, 9)));
        d.Add(new Breakable(d.LT(Larder.X, Larder.Y, 1, 1), true));
        d.Add(new Breakable(d.LT(Larder.X, Larder.Y, 14, 10), true, ItemKind.Bombs));
        d.Add(new SignPost(d.LT(Larder.X, Larder.Y, 2, 5), "Shells, picked clean and stacked by the hundred.\nSomething here eats very well."));
    }

    /// <summary>The wing's water as it was left, and the crayfish gone if beaten.</summary>
    public static void OnLoad(GameWorld w)
    {
        Apply(w.Map, w.Save);
        w.RebuildStatic();
        if (w.Save.Has(CrayfishFlag)) foreach (var c in w.All<Crayfish>()) c.Dead = true;
    }
}
