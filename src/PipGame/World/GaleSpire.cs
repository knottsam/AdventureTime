using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

public static partial class Gale
{
    // ================================================================== the Windmill Spire
    public static MapDef Spire()
    {
        var m = new Map("windspire", 96, 48, Tile.Void) // grew east from 48 wide for the loft (SpireLoft)
        {
            IsDungeon = true,
            WindTheme = true,
            Sky = new Color(120, 176, 226),
            Ambient = new Color(255, 250, 240),
            Music = "windspire",
            DisplayName = "The Windmill Spire",
        };
        var d = new RoomBuilder(m, RoomBuilder.StandardRooms.Concat(SpireLoft.UpperCells).Concat(SpireLoft.Cells).ToArray());
        var def = d.Def;

        // ---------------- (1,3) entrance: open to the sky on both sides
        d.OpenEW(0, 3); d.OpenEW(1, 3); d.OpenNS(1, 2);
        d.Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "galeisles", TargetPos = SpireExitPos, TargetFacing = 0 });
        d.Fill(1, 3, 2, 2, 4, 8, Tile.Sky);
        d.Fill(1, 3, 11, 2, 13, 8, Tile.Sky);
        d.Add(new Slime(d.LT(1, 3, 6, 4)) { Sky = true });
        d.Add(new Slime(d.LT(1, 3, 9, 6)) { Sky = true });
        d.Add(new Breakable(d.LT(1, 3, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 3, 14, 10), true));
        d.Add(new SignPost(d.LT(1, 3, 6, 9), "Carved over the door:\n\"The wind built this mill. Let it carry you, and it will.\""));
        d.Gear(1, 3, 3.5f, 10f, 0.2f);
        d.Gear(1, 3, 12.5f, 10f, 0.7f);

        // ---------------- (0,3) the windy bridge -> small key
        d.Fill(0, 3, 4, 1, 11, 10, Tile.Sky);
        d.Fill(0, 3, 4, 5, 11, 6, Tile.Bridge);
        d.Add(new WindVent(d.LT(0, 3, 6, 1), 0, 0f) { Length = 9.5f });
        d.Add(new WindVent(d.LT(0, 3, 9, 1), 0, 1.9f) { Length = 9.5f });
        d.Add(new Chest("w_keyA", d.LT(0, 3, 2, 5), ItemKind.Key));
        d.Add(new Bat(d.LT(0, 3, 2, 2)) { Sky = true });
        d.Add(new Breakable(d.LT(0, 3, 1, 10), true));
        d.Add(new SignPost(d.LT(0, 3, 13, 8), "The bellows breathe in, then out.\nRaise your shield and lean into the wind."));

        // ---------------- (2,3) the sky folk's hall -> the Gale Fan
        var fanChest = new Chest("w_fan", d.LT(2, 3, 7, 5) + new Vector2(0.5f, 0), ItemKind.GaleFan, true, true);
        d.Add(fanChest);
        d.Fill(2, 3, 1, 1, 3, 2, Tile.Sky);
        d.Fill(2, 3, 12, 9, 14, 10, Tile.Sky);
        d.Add(new Goblin(d.LT(2, 3, 4, 7)) { Sky = true });
        d.Add(new Goblin(d.LT(2, 3, 11, 3)) { Sky = true });
        d.Add(new Slime(d.LT(2, 3, 10, 8)) { Sky = true });
        d.Add(new Archer(d.LT(2, 3, 13, 5)) { Sky = true });
        d.Add(new Door(DoorKind.Shutter, "w_hallW", d.L(2, 3, 0.5f, 6), true) { OpenCondition = w => d.RoomClear(w, 2, 3) || w.Save.Has("reveal:w_fan"), StartsOpen = true });
        d.Add(new Trigger(d.LT(2, 3, 2, 4), "reveal:w_fan", w => d.RoomClear(w, 2, 3) && w.CurrentRoom == new Point(2, 3), w => fanChest.Reveal()));
        d.Gear(2, 3, 2.5f, 9.5f);

        // ---------------- (1,2)+(2,2) the mill floor: one hall two screens wide. At its west end the hub, where a
        // pinwheel on a sky island works the north gate; at its east end a block to blow across the chasm.
        // Great gears turn where a wall once split it.
        d.BigRoom(1, 2, 2, 1);
        d.OpenEW(0, 2); d.OpenNS(1, 1);
        d.Fill(1, 2, 15, 1, 15, 1, Tile.Wall); d.Fill(2, 2, 0, 1, 0, 1, Tile.Wall);
        d.Fill(1, 2, 15, 10, 15, 10, Tile.Wall); d.Fill(2, 2, 0, 10, 0, 10, Tile.Wall);
        d.Gear(2, 2, 0, 3.5f, 0.2f);
        d.Gear(2, 2, 0, 8.5f, 0.9f);
        d.Fill(1, 2, 5, 3, 10, 8, Tile.Sky);
        d.Fill(1, 2, 7, 5, 8, 6, Tile.Floor);
        d.Add(new Pinwheel("w_hub", d.L(1, 2, 8, 6)) { OnSpin = w => w.App.Audio.Play("door") });
        d.Add(new Door(DoorKind.Shutter, "w_hubN", d.L(1, 2, 8, 0.5f), false) { OpenCondition = w => w.Save.Has("pinwheel:w_hub"), StartsOpen = false });
        d.Add(new Door(DoorKind.Locked, "w_lockA", d.L(1, 2, 0.5f, 6), true));
        d.Add(new Archer(d.LT(1, 2, 13, 2)) { Sky = true });
        d.Add(new Slime(d.LT(1, 2, 3, 9)) { Sky = true });
        d.Add(new Breakable(d.LT(1, 2, 1, 1), true));
        d.Add(new Breakable(d.LT(1, 2, 14, 10), true));
        d.Add(new SignPost(d.LT(1, 2, 10, 10), "The gate winch is out on that island,\nwhere no one can walk. Only the wind can reach it now."));

        // ---------------- (0,2) the timed bridge -> small key
        d.Fill(0, 2, 3, 1, 12, 10, Tile.Sky);
        d.Fill(0, 2, 1, 1, 2, 10, Tile.Floor);
        var span = (x0: 3, x1: 12, y0: 5, y1: 6);
        void SetSpan(GameWorld w, bool down)
        {
            var o = d.O(0, 2);
            for (int y = span.y0; y <= span.y1; y++)
            for (int x = span.x0; x <= span.x1; x++)
                w.Map[(int)o.X + x, (int)o.Y + y] = down ? Tile.Bridge : Tile.Sky;
            w.RebuildStatic();
            w.App.Audio.Play(down ? "secret" : "shut");
            for (int x = span.x0; x <= span.x1; x += 2) w.Poof(new Vector3(o.X + x + 0.5f, 0.1f, o.Y + 6f));
        }
        Pinwheel pinE = null, pinW = null;
        bool AnySpinning() => (pinE?.Spinning ?? false) || (pinW?.Spinning ?? false);
        pinE = new Pinwheel("w_spanE", d.LT(0, 2, 13, 3)) { Sticky = false, RunFor = 7f, OnSpin = w => { if (!(pinW?.Spinning ?? false)) SetSpan(w, true); }, OnStop = w => { if (!AnySpinning()) SetSpan(w, false); } };
        pinW = new Pinwheel("w_spanW", d.LT(0, 2, 2, 8)) { Sticky = false, RunFor = 7f, OnSpin = w => { if (!(pinE?.Spinning ?? false)) SetSpan(w, true); }, OnStop = w => { if (!AnySpinning()) SetSpan(w, false); } };
        d.Add(pinE);
        d.Add(pinW);
        d.Add(new Chest("w_keyB", d.LT(0, 2, 1, 3), ItemKind.Key));
        d.Add(new Bat(d.LT(0, 2, 7, 3)) { Sky = true });
        d.Add(new Bat(d.LT(0, 2, 9, 8)) { Sky = true });

        // the mill floor's east end: blow the block across the chasm onto the switch
        d.Fill(2, 2, 5, 1, 9, 10, Tile.Sky);
        var block = new PushBlock(d.LT(2, 2, 10, 5));
        d.Add(block);
        var gemChest = new Chest("w_gems", d.LT(2, 2, 13, 8), ItemKind.GemHoard, false, true);
        d.Add(gemChest);
        void SpanEast(GameWorld w, bool instant)
        {
            var o = d.O(2, 2);
            for (int x = 5; x <= 9; x++) w.Map[(int)o.X + x, (int)o.Y + 8] = Tile.Bridge;
            w.RebuildStatic();
            if (!instant)
            {
                w.App.Audio.Play("secret");
                for (int x = 5; x <= 9; x++) w.Poof(new Vector3(o.X + x + 0.5f, 0.1f, o.Y + 8.5f));
            }
        }
        var sw = new FloorSwitch("w_sw", d.LT(2, 2, 12, 5)) { BlockOnly = true, OnPress = w => { SpanEast(w, false); gemChest.Reveal(); } };
        d.Add(sw);
        d.Add(new Goblin(d.LT(2, 2, 3, 3)) { Sky = true });
        d.Add(new Slime(d.LT(2, 2, 2, 8)) { Sky = true });
        d.Add(new SignPost(d.LT(2, 2, 3, 6) + new Vector2(0, 0.3f), "Across the gap: a block, and a switch beyond it.\nToo far to push by hand."));

        // ---------------- (1,1) antechamber: bellows that push toward the drops
        d.OpenEW(0, 1); d.OpenEW(1, 1); d.OpenNS(1, 0);
        d.Fill(1, 1, 2, 2, 4, 3, Tile.Sky);
        d.Fill(1, 1, 11, 2, 13, 3, Tile.Sky);
        d.Add(new WindVent(d.LT(1, 1, 3, 10), MathHelper.Pi, 0f) { Length = 8f });
        d.Add(new WindVent(d.LT(1, 1, 12, 10), MathHelper.Pi, 1.9f) { Length = 8f });
        d.Add(new Goblin(d.LT(1, 1, 6, 6)) { Sky = true });
        d.Add(new Goblin(d.LT(1, 1, 10, 7)) { Sky = true });
        d.Add(new Archer(d.LT(1, 1, 8, 3)) { Sky = true });
        d.Add(new Breakable(d.LT(1, 1, 1, 10), true));
        d.Add(new Breakable(d.LT(1, 1, 14, 10), true, ItemKind.Heart));
        d.Add(new Door(DoorKind.Locked, "w_lockB", d.L(1, 1, 15.5f, 6), true));
        d.Add(new Door(DoorKind.Boss, "w_boss", d.L(1, 1, 8, 0.5f), false));
        d.Gear(1, 1, 5.5f, 9f, 0.4f);
        d.Gear(1, 1, 10.5f, 9f, 1.1f);

        // ---------------- (0,1) the leaf store -> heart container; north, the door to the windward gallery (SpireLoft)
        var heartChest = new Chest("w_heart", d.LT(0, 1, 3, 2), ItemKind.HeartContainer, false, true);
        d.Add(heartChest);
        var leafSw = new FloorSwitch("w_leafsw", d.LT(0, 1, 11, 8)) { OnPress = w => heartChest.Reveal() };
        d.Add(leafSw);
        foreach (var (lx, ly) in new[] { (11, 8), (4, 8), (8, 4), (12, 3), (6, 7), (9, 9) })
            d.Add(new LeafPile(d.LT(0, 1, lx, ly), null, $"w_leaves{lx}_{ly}"));
        d.Fill(0, 1, 1, 5, 2, 6, Tile.Sky);
        d.Add(new Bat(d.LT(0, 1, 6, 3)) { Sky = true });
        d.Add(new Bat(d.LT(0, 1, 10, 6)) { Sky = true });
        d.Add(new Slime(d.LT(0, 1, 4, 5)) { Sky = true });
        d.Add(new SignPost(d.LT(0, 1, 13, 9), "The miller's store room.\nHe swept the leaves over something, and then forgot what."));

        // ---------------- (2,1) twin pinwheels -> big key
        var bigKey = new Chest("w_bigkey", d.LT(2, 1, 7, 8) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        d.Add(bigKey);
        d.Fill(2, 1, 1, 1, 4, 4, Tile.Sky);
        d.Fill(2, 1, 11, 1, 14, 4, Tile.Sky);
        d.Fill(2, 1, 2, 2, 2, 2, Tile.Floor);
        d.Fill(2, 1, 13, 2, 13, 2, Tile.Floor);
        var twinA = new Pinwheel("w_twinA", d.LT(2, 1, 2, 2)) { Sticky = false, RunFor = 4f };
        var twinB = new Pinwheel("w_twinB", d.LT(2, 1, 13, 2)) { Sticky = false, RunFor = 4f };
        d.Add(twinA);
        d.Add(twinB);
        d.Add(new Trigger(d.LT(2, 1, 8, 6), "reveal:w_bigkey", w => twinA.Spinning && twinB.Spinning, w => bigKey.Reveal()));
        d.Add(new Goblin(d.LT(2, 1, 5, 7)) { Sky = true });
        d.Add(new Bat(d.LT(2, 1, 10, 7)) { Sky = true });
        d.Add(new SignPost(d.LT(2, 1, 8, 10), "Two sails, one wheel.\nThey must turn together."));

        // ---------------- (1,0) Stormwing's loft
        d.Fill(1, 0, 3, 2, 12, 9, Tile.Carpet);
        d.Fill(1, 0, 1, 1, 2, 3, Tile.Sky);
        d.Fill(1, 0, 13, 1, 14, 3, Tile.Sky);
        d.Fill(1, 0, 1, 4, 1, 8, Tile.Sky);
        d.Fill(1, 0, 14, 4, 14, 8, Tile.Sky);
        d.Gear(1, 0, 3.5f, 9.5f, 0.3f);
        d.Gear(1, 0, 12.5f, 9.5f, 0.9f);
        var storm = new Stormwing(d.L(1, 0, 8, 3.6f));
        d.Add(storm);
        foreach (var (px, py) in new[] { (2, 10), (13, 10) }) d.Add(new Breakable(d.LT(1, 0, px, py), true, ItemKind.Heart));
        var restoreLair = d.BossLair(storm, "stormwing_defeated", "w_bossS", "The Tempest Owl", "windspire",
            ItemKind.Galestone, "galestone", d.L(1, 0, 3.5f, 8.5f), "storm_heart", "Stormwing", new[]
            {
                "HOO. Another little thief, come to steal my wind.",
                "First the crow stirred the seasons into a tangle, and now the ground-folk send a fox. NO MORE.",
                "The Galestone stays with me, where the storm can guard it for ever!",
            });

        SpireLoft.Build(d, m);

        def.OnLoad = w =>
        {
            restoreLair(w);
            SpireLoft.OnLoad(w);
            if (w.Save.Has("switch:w_sw"))
            {
                block.Pos = sw.Pos;
                block.Locked = true;
                SpanEast(w, true);
            }
            var start = block.Pos;
            w.RoomEntered += room =>
            {
                if (room == new Point(1, 2) && !w.Save.Has("switch:w_sw")) block.Pos = start;
            };
        };
        return def;
    }
}
