using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The Rootwood Burrow's lower floor (Phase 3): the old burrowers' waterworks, under the eastern half of the burrow.
/// A hole in the root gallery's floor drops Pip into it unhurt, and a stair climbs back to the entrance hall (sealed
/// from above till it's climbed). An optional side route: the main way to the feather and Gulper is unchanged, and the
/// burrow grew east only (48 to 96 wide), so no older room moved.
///
/// Sluice wheels, struck with the sword, send the spring's water through the floor or shut it off. Watered, the root
/// hearts swell and grow bridges of root over the holes, but their roots also choke two doorways shut; dry, the
/// bridges wither and the doorways clear. The floor has two states, like the Sanctum's tide.
///
///   (5,0) the landing, under the root gallery: a sluice, a stair up; root bridge west, a choked doorway south
///   (4,0) the taproot hall: a root bridge out to an island and the dungeon map
///   (4,1) Grubbletooth's lair: a sluice; root snares that grow up while watered catch the great mole. Prize: the compass
///   (5,1) the cistern, between the lair and the landing: gems; a ledge whose root bridge grows only while the
///         doorways in are choked, so it takes the Jump Feather over the gap: a gem hoard
/// </summary>
public static class BurrowDeep
{
    public const int Below = 3;
    public const string WaterFlag = "burrow:water", StairFlag = "burrow:stair", MoleFlag = "mole_defeated";

    /// <summary>The cells of the lower floor.</summary>
    public static readonly (int cx, int cy)[] Cells = { (Below + 1, 0), (Below + 2, 0), (Below + 1, 1), (Below + 2, 1) };

    /// <summary>Root bridges (grown while watered) and root walls (grown while watered), as cell and inclusive local tiles.</summary>
    private static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] Bridges =
    {
        (Below + 2, 0, 1, 5, 4, 6),   // the landing's west bridge, to the taproot hall
        (Below + 1, 0, 4, 3, 6, 3),   // out to the map's island
        (Below + 2, 1, 4, 9, 4, 9),   // the cistern ledge's, which grows only while both ways in are choked
    };
    private static readonly (int cx, int cy, int x0, int y0, int x1, int y1)[] Chokes =
    {
        (Below + 2, 0, 7, 11, 8, 11), // the landing's south doorway
        (Below + 1, 1, 15, 5, 15, 6), // the lair's east doorway
    };

    public static bool Watered(SaveData s) => s.Has(WaterFlag);

    /// <summary>Opens or shuts the spring: every bridge and choke on the floor grows or withers at once.</summary>
    public static void SetWatered(GameWorld w, bool on, bool instant = false)
    {
        bool changed = Watered(w.Save) != on;
        if (on) w.Save.Set(WaterFlag); else w.Save.Flags.Remove(WaterFlag);
        if (w.Map.Name != "burrow") return;
        Apply(w.Map, on);
        w.RebuildStatic();
        if (instant || !changed) return;
        w.App.Audio.Play(on ? "tide" : "rumble");
        w.Shake(0.25f);
        // a doorway choked shut while Pip stood in it puts him out on the nearest open floor
        var p = w.Player;
        if (w.BoxBlocked(p.Pos, p.Radius, p, ignoreEntities: true))
        {
            for (float reach = 0.5f; reach < 3.5f; reach += 0.5f)
            {
                var free = Enumerable.Range(0, 8).Select(i => p.Pos + new Vector2(MathF.Cos(i * MathF.PI / 4), MathF.Sin(i * MathF.PI / 4)) * reach)
                    .FirstOrDefault(at => !w.BoxBlocked(at, p.Radius, p, ignoreEntities: true) && !Map.IsHole(w.TileAt(at)));
                if (free == Vector2.Zero) continue;
                p.Pos = free;
                break;
            }
        }
        // roots growing up under a foe swallow it
        if (!on) return;
        foreach (var e in w.All<Enemy>())
            if (!e.Dead && e is not IBoss && w.TileAt(e.Pos) == Tile.RootWall)
            {
                e.Dead = true;
                w.Poof(new Vector3(e.Pos.X, 0.4f, e.Pos.Y));
            }
    }

    private static void Apply(Map m, bool on)
    {
        foreach (var (cx, cy, x0, y0, x1, y1) in Bridges)
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                m[cx * Map.RoomW + x, cy * Map.RoomH + y] = on ? Tile.Roots : Tile.Pit;
        foreach (var (cx, cy, x0, y0, x1, y1) in Chokes)
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                m[cx * Map.RoomW + x, cy * Map.RoomH + y] = on ? Tile.RootWall : Tile.Floor;
    }

    /// <summary>Builds the lower floor into the burrow (whose RoomBuilder already holds its cells).</summary>
    public static void Build(RoomBuilder d, Map m)
    {
        m.MapChest = true;
        m.Floors.Add(new Map.Floor { Name = "1F", Cells = new Rectangle(0, 0, 3, 2) });
        m.Floors.Add(new Map.Floor { Name = "B1", Cells = new Rectangle(Below, 0, 3, 2) });
        const int L = Below + 1, R = Below + 2;

        // ---------------- 1F: the hole in the root gallery, and the stair in the entrance hall
        d.Fill(2, 0, 11, 9, 12, 10, Tile.Pit);
        m.Drops.Add(new Map.Drop { Area = new Rectangle(2 * Map.RoomW + 11, 0 * Map.RoomH + 9, 2, 2), Offset = new Vector2(Below * Map.RoomW, 0) });
        d.Add(new SignPost(d.LT(2, 0, 10, 10), "The floor's given way here. A cold draught comes up out of the hole, and somewhere far below, water trickles."));
        d.Add(new Stairs(d.LT(1, 1, 12, 1), true, d.L(R, 0, 12.5f, 2.6f), 0) { IsOpen = w => w.Save.Has(StairFlag) });

        // ---------------- (R,0) the landing, under the root gallery
        d.OpenEW(L, 0); d.OpenNS(R, 0);
        foreach (var b in Bridges) d.Fill(b.cx, b.cy, b.x0, b.y0, b.x1, b.y1, Tile.Pit);
        d.Fill(R, 0, 1, 1, 4, 10, Tile.Pit);
        d.Add(new Stairs(d.LT(R, 0, 12, 1), false, d.L(1, 1, 12.5f, 2.6f), 0) { OnUse = w => w.Save.Set(StairFlag) });
        d.Add(new SluiceWheel("b_sluiceA", d.LT(R, 0, 14, 4), MathHelper.PiOver2 * -1));
        d.Add(new RootHeart(d.LT(R, 0, 6, 2)));
        d.Add(new SignPost(d.LT(R, 0, 9, 8), "Carved on a beam:\n\"Turn the wheel to send the spring through. Watered roots bridge the holes, but they grow where they please.\""));
        d.Add(new Breakable(d.LT(R, 0, 14, 10), true));
        d.Add(new Slime(d.LT(R, 0, 8, 5)));

        // ---------------- (L,0) the taproot hall: out over the roots to the map
        d.OpenNS(L, 0);
        d.Fill(L, 0, 1, 1, 6, 7, Tile.Pit);
        d.Fill(L, 0, 2, 2, 3, 3, Tile.Floor);           // the island
        d.Add(new Chest("b_map", d.LT(L, 0, 2, 2), ItemKind.DungeonMap));
        d.Add(new RootHeart(d.LT(L, 0, 9, 2)));
        d.Add(new Bat(d.LT(L, 0, 4, 9)));
        d.Add(new Beetle(d.LT(L, 0, 11, 7)));
        d.Add(new Breakable(d.LT(L, 0, 14, 1), true));
        d.Add(new Breakable(d.LT(L, 0, 1, 10), true));

        // ---------------- (R,1) the cistern, between the lair and the landing
        d.OpenEW(L, 1);
        d.Fill(R, 1, 6, 4, 9, 7, Tile.Water);
        // a ledge behind a moat of one tile: its root bridge only grows while the doorways in are choked, so dry it takes
        // the Jump Feather (the Bridges entry puts the gap back on load)
        d.Fill(R, 1, 1, 7, 4, 7, Tile.Pit);
        d.Fill(R, 1, 4, 8, 4, 10, Tile.Pit);
        d.Add(new Chest("b_ledge", d.LT(R, 1, 2, 8), ItemKind.GemHoard));
        d.Add(new RootHeart(d.LT(R, 1, 6, 10)));
        d.Add(new Chest("b_cistern", d.LT(R, 1, 13, 2), ItemKind.GemRed));
        d.Add(new Slime(d.LT(R, 1, 3, 3)));
        d.Add(new Slime(d.LT(R, 1, 12, 8)));
        d.Add(new Breakable(d.LT(R, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(R, 1, 14, 10), true));
        d.Add(new Breakable(d.LT(R, 1, 14, 1), true));

        // ---------------- (L,1) Grubbletooth's lair: snares of root; the compass
        var mole = new GreatMole(d.L(L, 1, 8, 6));
        d.Add(mole);
        foreach (var (lx, ly) in new[] { (4, 4), (11, 4), (4, 8), (11, 8) }) d.Add(new RootSnare(d.LT(L, 1, lx, ly)));
        d.Add(new SluiceWheel("b_sluiceB", d.LT(L, 1, 1, 1), MathHelper.PiOver2));
        d.Add(new RootHeart(d.LT(L, 1, 14, 1)));
        var compass = new Chest("b_compass", d.LT(L, 1, 8, 6), ItemKind.Compass, false, true);
        d.Add(compass);
        foreach (var (lx, ly) in new[] { (1, 10), (14, 10) }) d.Add(new Breakable(d.LT(L, 1, lx, ly), true));
        bool Shut(GameWorld w) => !w.Save.Has(MoleFlag) && mole.Awake;
        d.Add(new Door(DoorKind.Shutter, "b_lairN", d.L(L, 1, 8, 0.5f), false) { Low = true, StartsOpen = true, OpenCondition = w => !Shut(w) });
        d.Add(new Door(DoorKind.Shutter, "b_lairE", d.L(L, 1, 15.5f, 6), true) { Low = true, StartsOpen = true, OpenCondition = w => !Shut(w) });
        mole.OnAwake = w =>
        {
            w.App.Play.Banner(mole.BossName, "The Burrow's Great Mole", true);
            w.App.Audio.PlayMusic("boss");
        };
        mole.OnDefeated = w =>
        {
            w.Save.Set(MoleFlag);
            compass.Reveal();
            w.App.Audio.PlayMusic("burrow");
            w.App.Audio.Play("secret");
        };
        d.Add(new Trigger(d.L(L, 1, 8, 6), null,
            w => w.CurrentRoom == new Point(L, 1) && !w.Save.Has(MoleFlag) && !mole.Awake && Vector2.Distance(w.Player.Pos, mole.Pos) < 4.5f,
            w => w.App.Play.Say("Grubbletooth", new[]
            {
                "HRRMF. Footsteps. Little light footsteps, on MY roof.",
                "The wee ones up top run from a fox. I'm not so wee. Let's see you dance, then!",
            }, () => mole.Wake())));
    }

    /// <summary>The lower floor's part of the burrow's OnLoad: the water as it was left, and the mole gone if beaten.</summary>
    public static void OnLoad(GameWorld w)
    {
        Apply(w.Map, Watered(w.Save));
        w.RebuildStatic();
        if (w.Save.Has(MoleFlag)) foreach (var mole in w.All<GreatMole>()) mole.Dead = true;
    }
}
