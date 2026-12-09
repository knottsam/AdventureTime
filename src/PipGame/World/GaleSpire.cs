using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

public static partial class Gale
{
    // ================================================================== the Windmill Spire
    private static readonly (int cx, int cy)[] SpireRooms =
    {
        (0, 3), (1, 3), (2, 3),
        (0, 2), (1, 2), (2, 2),
        (0, 1), (1, 1), (2, 1),
        (1, 0),
    };

    public static MapDef Spire()
    {
        var m = new Map("windspire", 48, 48, Tile.Void)
        {
            IsDungeon = true,
            WindTheme = true,
            Sky = new Color(120, 176, 226),
            Ambient = new Color(255, 250, 240),
            Music = "windspire",
            DisplayName = "The Windmill Spire",
        };
        var def = new MapDef { Map = m };
        Vector2 O(int cx, int cy) => new(cx * Map.RoomW, cy * Map.RoomH);
        Vector2 L(int cx, int cy, float lx, float ly) => O(cx, cy) + new Vector2(lx, ly);
        Vector2 LT(int cx, int cy, int lx, int ly) => O(cx, cy) + new Vector2(lx + 0.5f, ly + 0.5f);
        void T(int cx, int cy, int lx, int ly, Tile t) => m[cx * Map.RoomW + lx, cy * Map.RoomH + ly] = t;
        void Fill(int cx, int cy, int x0, int y0, int x1, int y1, Tile t)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                T(cx, cy, x, y, t);
        }
        void Add(Entity e) => def.Entities.Add(e);
        void Gear(int cx, int cy, float lx, float ly, float rot = 0) =>
            m.AddProp(Models.Gear, Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(L(cx, cy, lx, ly).X, 0.02f, L(cx, cy, lx, ly).Y), null, true);
        void OpenNS(int cx, int cyTop)
        {
            Fill(cx, cyTop, 7, 11, 8, 11, Tile.Floor);
            Fill(cx, cyTop + 1, 7, 0, 8, 0, Tile.Floor);
        }
        void OpenEW(int cxLeft, int cy)
        {
            Fill(cxLeft, cy, 15, 5, 15, 6, Tile.Floor);
            Fill(cxLeft + 1, cy, 0, 5, 0, 6, Tile.Floor);
        }
        bool RoomClear(GameWorld w, int cx, int cy)
        {
            var r = new Point(cx, cy);
            foreach (var e in w.All<Enemy>())
                if (e.CountsForClear && w.Map.RoomOf(e.Pos) == r) return false;
            return true;
        }

        foreach (var (cx, cy) in SpireRooms)
        {
            Fill(cx, cy, 0, 0, 15, 11, Tile.Wall);
            Fill(cx, cy, 0, 11, 15, 11, Tile.WallLow);
            Fill(cx, cy, 1, 1, 14, 10, Tile.Floor);
        }

        // ---------------- (1,3) entrance: open to the sky on both sides
        OpenEW(0, 3); OpenEW(1, 3); OpenNS(1, 2);
        Fill(1, 3, 7, 11, 8, 11, Tile.Floor);
        m.Warps.Add(new Warp { Area = new Rectangle(16 + 7, 36 + 11, 2, 1), TargetMap = "galeisles", TargetPos = SpireExitPos, TargetFacing = 0 });
        Fill(1, 3, 2, 2, 4, 8, Tile.Sky);
        Fill(1, 3, 11, 2, 13, 8, Tile.Sky);
        Add(new Slime(LT(1, 3, 6, 4)) { Sky = true });
        Add(new Slime(LT(1, 3, 9, 6)) { Sky = true });
        Add(new Breakable(LT(1, 3, 1, 10), true));
        Add(new Breakable(LT(1, 3, 14, 10), true));
        Add(new SignPost(LT(1, 3, 6, 9), "Carved over the door:\n\"The wind built this mill. Let it carry you, and it will.\""));
        Gear(1, 3, 3.5f, 10f, 0.2f);
        Gear(1, 3, 12.5f, 10f, 0.7f);

        // ---------------- (0,3) the windy bridge -> small key
        Fill(0, 3, 4, 1, 11, 10, Tile.Sky);
        Fill(0, 3, 4, 5, 11, 6, Tile.Bridge);
        Add(new WindVent(LT(0, 3, 6, 1), 0, 0f) { Length = 9.5f });
        Add(new WindVent(LT(0, 3, 9, 1), 0, 1.9f) { Length = 9.5f });
        Add(new Chest("w_keyA", LT(0, 3, 2, 5), ItemKind.Key));
        Add(new Bat(LT(0, 3, 2, 2)) { Sky = true });
        Add(new Breakable(LT(0, 3, 1, 10), true));
        Add(new SignPost(LT(0, 3, 13, 8), "The bellows breathe in, then out.\nRaise your shield and lean into the wind."));

        // ---------------- (2,3) the sky folk's hall -> the Gale Fan
        var fanChest = new Chest("w_fan", LT(2, 3, 7, 5) + new Vector2(0.5f, 0), ItemKind.GaleFan, true, true);
        Add(fanChest);
        Fill(2, 3, 1, 1, 3, 2, Tile.Sky);
        Fill(2, 3, 12, 9, 14, 10, Tile.Sky);
        Add(new Goblin(LT(2, 3, 4, 7)) { Sky = true });
        Add(new Goblin(LT(2, 3, 11, 3)) { Sky = true });
        Add(new Slime(LT(2, 3, 10, 8)) { Sky = true });
        Add(new Archer(LT(2, 3, 13, 5)) { Sky = true });
        Add(new Door(DoorKind.Shutter, "w_hallW", L(2, 3, 0.5f, 6), true) { OpenCondition = w => RoomClear(w, 2, 3) || w.Save.Has("reveal:w_fan"), StartsOpen = true });
        Add(new Trigger(LT(2, 3, 2, 4), "reveal:w_fan", w => RoomClear(w, 2, 3) && w.CurrentRoom == new Point(2, 3), w => fanChest.Reveal()));
        Gear(2, 3, 2.5f, 9.5f);

        // ---------------- (1,2) the hub: a pinwheel on a sky island works the north gate
        OpenEW(0, 2); OpenEW(1, 2); OpenNS(1, 1);
        Fill(1, 2, 5, 3, 10, 8, Tile.Sky);
        Fill(1, 2, 7, 5, 8, 6, Tile.Floor);
        Add(new Pinwheel("w_hub", L(1, 2, 8, 6)) { OnSpin = w => w.App.Audio.Play("door") });
        Add(new Door(DoorKind.Shutter, "w_hubN", L(1, 2, 8, 0.5f), false) { OpenCondition = w => w.Save.Has("pinwheel:w_hub"), StartsOpen = false });
        Add(new Door(DoorKind.Locked, "w_lockA", L(1, 2, 0.5f, 6), true));
        Add(new Archer(LT(1, 2, 13, 2)) { Sky = true });
        Add(new Slime(LT(1, 2, 3, 9)) { Sky = true });
        Add(new Breakable(LT(1, 2, 1, 1), true));
        Add(new Breakable(LT(1, 2, 14, 10), true));
        Add(new SignPost(LT(1, 2, 10, 10), "The gate winch is out on that island,\nwhere no one can walk. Only the wind can reach it now."));

        // ---------------- (0,2) the timed bridge -> small key
        Fill(0, 2, 3, 1, 12, 10, Tile.Sky);
        Fill(0, 2, 1, 1, 2, 10, Tile.Floor);
        var span = (x0: 3, x1: 12, y0: 5, y1: 6);
        void SetSpan(GameWorld w, bool down)
        {
            var o = O(0, 2);
            for (int y = span.y0; y <= span.y1; y++)
            for (int x = span.x0; x <= span.x1; x++)
                w.Map[(int)o.X + x, (int)o.Y + y] = down ? Tile.Bridge : Tile.Sky;
            w.RebuildStatic();
            w.App.Audio.Play(down ? "secret" : "shut");
            for (int x = span.x0; x <= span.x1; x += 2) w.Poof(new Vector3(o.X + x + 0.5f, 0.1f, o.Y + 6f));
        }
        Pinwheel pinE = null, pinW = null;
        bool AnySpinning() => (pinE?.Spinning ?? false) || (pinW?.Spinning ?? false);
        pinE = new Pinwheel("w_spanE", LT(0, 2, 13, 3)) { Sticky = false, RunFor = 7f, OnSpin = w => { if (!(pinW?.Spinning ?? false)) SetSpan(w, true); }, OnStop = w => { if (!AnySpinning()) SetSpan(w, false); } };
        pinW = new Pinwheel("w_spanW", LT(0, 2, 2, 8)) { Sticky = false, RunFor = 7f, OnSpin = w => { if (!(pinE?.Spinning ?? false)) SetSpan(w, true); }, OnStop = w => { if (!AnySpinning()) SetSpan(w, false); } };
        Add(pinE);
        Add(pinW);
        Add(new Chest("w_keyB", LT(0, 2, 1, 3), ItemKind.Key));
        Add(new Bat(LT(0, 2, 7, 3)) { Sky = true });
        Add(new Bat(LT(0, 2, 9, 8)) { Sky = true });

        // ---------------- (2,2) blow the block across the chasm onto the switch
        Fill(2, 2, 5, 1, 9, 10, Tile.Sky);
        var block = new PushBlock(LT(2, 2, 10, 5));
        Add(block);
        var gemChest = new Chest("w_gems", LT(2, 2, 13, 8), ItemKind.GemHoard, false, true);
        Add(gemChest);
        void SpanEast(GameWorld w, bool instant)
        {
            var o = O(2, 2);
            for (int x = 5; x <= 9; x++) w.Map[(int)o.X + x, (int)o.Y + 8] = Tile.Bridge;
            w.RebuildStatic();
            if (!instant)
            {
                w.App.Audio.Play("secret");
                for (int x = 5; x <= 9; x++) w.Poof(new Vector3(o.X + x + 0.5f, 0.1f, o.Y + 8.5f));
            }
        }
        var sw = new FloorSwitch("w_sw", LT(2, 2, 12, 5)) { BlockOnly = true, OnPress = w => { SpanEast(w, false); gemChest.Reveal(); } };
        Add(sw);
        Add(new Goblin(LT(2, 2, 3, 3)) { Sky = true });
        Add(new Slime(LT(2, 2, 2, 8)) { Sky = true });
        Add(new SignPost(LT(2, 2, 3, 6) + new Vector2(0, 0.3f), "Across the gap: a block, and a switch beyond it.\nToo far to push by hand."));

        // ---------------- (1,1) antechamber: bellows that push toward the drops
        OpenEW(0, 1); OpenEW(1, 1); OpenNS(1, 0);
        Fill(1, 1, 2, 2, 4, 3, Tile.Sky);
        Fill(1, 1, 11, 2, 13, 3, Tile.Sky);
        Add(new WindVent(LT(1, 1, 3, 10), MathHelper.Pi, 0f) { Length = 8f });
        Add(new WindVent(LT(1, 1, 12, 10), MathHelper.Pi, 1.9f) { Length = 8f });
        Add(new Goblin(LT(1, 1, 6, 6)) { Sky = true });
        Add(new Goblin(LT(1, 1, 10, 7)) { Sky = true });
        Add(new Archer(LT(1, 1, 8, 3)) { Sky = true });
        Add(new Breakable(LT(1, 1, 1, 10), true));
        Add(new Breakable(LT(1, 1, 14, 10), true, ItemKind.Heart));
        Add(new Door(DoorKind.Locked, "w_lockB", L(1, 1, 15.5f, 6), true));
        Add(new Door(DoorKind.Boss, "w_boss", L(1, 1, 8, 0.5f), false));
        Gear(1, 1, 5.5f, 9f, 0.4f);
        Gear(1, 1, 10.5f, 9f, 1.1f);

        // ---------------- (0,1) the leaf store -> heart container
        var heartChest = new Chest("w_heart", LT(0, 1, 3, 2), ItemKind.HeartContainer, false, true);
        Add(heartChest);
        var leafSw = new FloorSwitch("w_leafsw", LT(0, 1, 11, 8)) { OnPress = w => heartChest.Reveal() };
        Add(leafSw);
        foreach (var (lx, ly) in new[] { (11, 8), (4, 8), (8, 4), (12, 3), (6, 7), (9, 9) })
            Add(new LeafPile(LT(0, 1, lx, ly), null, $"w_leaves{lx}_{ly}"));
        Fill(0, 1, 1, 5, 2, 6, Tile.Sky);
        Add(new Bat(LT(0, 1, 6, 3)) { Sky = true });
        Add(new Bat(LT(0, 1, 10, 6)) { Sky = true });
        Add(new Slime(LT(0, 1, 4, 5)) { Sky = true });
        Add(new SignPost(LT(0, 1, 13, 9), "The miller's store room.\nHe swept the leaves over something, and then forgot what."));

        // ---------------- (2,1) twin pinwheels -> big key
        var bigKey = new Chest("w_bigkey", LT(2, 1, 7, 8) + new Vector2(0.5f, 0), ItemKind.BigKey, true, true);
        Add(bigKey);
        Fill(2, 1, 1, 1, 4, 4, Tile.Sky);
        Fill(2, 1, 11, 1, 14, 4, Tile.Sky);
        Fill(2, 1, 2, 2, 2, 2, Tile.Floor);
        Fill(2, 1, 13, 2, 13, 2, Tile.Floor);
        var twinA = new Pinwheel("w_twinA", LT(2, 1, 2, 2)) { Sticky = false, RunFor = 4f };
        var twinB = new Pinwheel("w_twinB", LT(2, 1, 13, 2)) { Sticky = false, RunFor = 4f };
        Add(twinA);
        Add(twinB);
        Add(new Trigger(LT(2, 1, 8, 6), "reveal:w_bigkey", w => twinA.Spinning && twinB.Spinning, w => bigKey.Reveal()));
        Add(new Goblin(LT(2, 1, 5, 7)) { Sky = true });
        Add(new Bat(LT(2, 1, 10, 7)) { Sky = true });
        Add(new SignPost(LT(2, 1, 8, 10), "Two sails, one wheel.\nThey must turn together."));

        // ---------------- (1,0) Stormwing's loft
        Fill(1, 0, 3, 2, 12, 9, Tile.Carpet);
        Fill(1, 0, 1, 1, 2, 3, Tile.Sky);
        Fill(1, 0, 13, 1, 14, 3, Tile.Sky);
        Fill(1, 0, 1, 4, 1, 8, Tile.Sky);
        Fill(1, 0, 14, 4, 14, 8, Tile.Sky);
        Gear(1, 0, 3.5f, 9.5f, 0.3f);
        Gear(1, 0, 12.5f, 9.5f, 0.9f);
        var storm = new Stormwing(L(1, 0, 8, 3.6f));
        Add(storm);
        foreach (var (px, py) in new[] { (2, 10), (13, 10) }) Add(new Breakable(LT(1, 0, px, py), true, ItemKind.Heart));
        Add(new Door(DoorKind.Shutter, "w_bossS", L(1, 0, 8, 11.5f), false)
        {
            Low = true,
            StartsOpen = true,
            OpenCondition = w => w.Save.Has("stormwing_defeated") || !storm.Awake,
        });
        storm.OnDefeated = w =>
        {
            w.Save.Set("stormwing_defeated");
            w.Add(new Pickup(ItemKind.HeartContainer, L(1, 0, 3.5f, 8.5f), "storm_heart"));
            w.Add(new Pickup(ItemKind.Galestone, storm.Pos, "galestone"));
            w.App.Audio.PlayMusic("windspire");
            w.App.Audio.Play("secret");
        };
        storm.OnAwake = w => w.App.Play.Banner("STORMWING", "The Tempest Owl", true);
        Add(new Trigger(L(1, 0, 8, 6), null, w => w.CurrentRoom == new Point(1, 0) && !w.Save.Has("stormwing_defeated") && w.Player.Pos.Y < 9.2f, w =>
        {
            w.App.Play.Say("Stormwing", new[]
            {
                "HOO. Another little thief, come to steal my wind.",
                "First the crow stirred the seasons into a tangle, and now the ground-folk send a fox. NO MORE.",
                "The Galestone stays with me, where the storm can guard it for ever!",
            }, () => storm.Wake());
        }));

        def.OnLoad = w =>
        {
            if (w.Save.Has("stormwing_defeated"))
            {
                storm.Dead = true;
                if (!w.Save.Has("got:galestone")) w.Add(new Pickup(ItemKind.Galestone, storm.Pos, "galestone"));
                if (!w.Save.Has("got:storm_heart")) w.Add(new Pickup(ItemKind.HeartContainer, L(1, 0, 3.5f, 8.5f), "storm_heart"));
            }
            if (w.Save.Has("switch:w_sw"))
            {
                block.Pos = sw.Pos;
                block.Locked = true;
                SpanEast(w, true);
            }
            var start = block.Pos;
            w.RoomEntered += room =>
            {
                if (room == new Point(2, 2) && !w.Save.Has("switch:w_sw")) block.Pos = start;
            };
        };
        return def;
    }
}
