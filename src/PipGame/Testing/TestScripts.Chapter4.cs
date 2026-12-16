using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>Chapter four scripts: gale (the sky road and the Gale Fan on the isles) and play4 (the Windmill Spire and Stormwing).</summary>
public static partial class TestScripts
{
    /// <summary>A row on the Landing Isle with at least four clear tiles running east to the sky; returns the first sky tile.</summary>
    private static Point EdgeEast(PipApp a)
    {
        var m = W(a).Map;
        for (int y = 33; y <= 39; y++)
        {
            int x = 26;
            while (x < m.W - 1 && m[x, y] != Tile.Sky) x++;
            bool clear = true;
            for (int k = 1; k <= 4; k++) clear &= m[x - k, y] is Tile.Grass or Tile.Path;
            if (clear) return new Point(x, y);
        }
        return new Point(31, 36);
    }


    private static List<Step> GaleTour()
    {
        int hp = 0, gems = 0;
        return new List<Step>
        {
            Wait(45),
            // ride the updraught by the meadow pond up to the isles
            Chapter4Start("overworld", Maps.SkyRoadLanding, North),
            Wait(40), Shot("g_updraught"),
            Move(new Vector2(0, -1), 60),
            Until(a => W(a).Map.Name == "galeisles", 200, "reach the Gale Isles"),
            Wait(60), Shot("g_landing"),
            Check(a => a.Save.Has("visited_isles"), "isles visited"),
            Talk(new Vector2(20.5f, 36.6f), North), Wait(40), Shot("g_bryn"), SkipDialogue(),
            Teleport(24.5f, 23f, North), Wait(40), Shot("g_harvest"),
            Teleport(9f, 23f, West), Wait(40), Shot("g_west"),
            Teleport(40.5f, 23.5f, North), Wait(40), Shot("g_east"),
            Teleport(24.5f, 9.5f, North), Wait(40), Shot("g_spire"),

            // the Gale Fan
            Do(a => { a.Save.HasFan = true; a.Save.Equipped = "fan"; }),
            Teleport(24.5f, 34.5f, North), Wait(10),
            Do(a => { foreach (var e in W(a).All<Enemy>()) if (Vector2.Distance(e.Pos, P(a).Pos) < 9) e.Dead = true; }),
            Do(a => W(a).Add(new Goblin(new Vector2(24.5f, 32.2f)) { Sky = true, Facing = 0 })),
            Wait(10),
            Check(a => W(a).All<Goblin>().Any(g => g.Shielded && Vector2.Distance(g.Pos, P(a).Pos) < 4), "sky goblin carries a kite shield"),
            Face(North), Press(Btn.Item), Wait(8), Shot("g_gust"), Wait(20),
            Check(a => W(a).All<Goblin>().Where(g => Vector2.Distance(g.Pos, P(a).Pos) < 8).All(g => !g.Shielded), "gust tears the shield away"),
            Do(a => { foreach (var g in W(a).All<Goblin>()) if (Vector2.Distance(g.Pos, P(a).Pos) < 8) g.Dead = true; }),

            // blow a slime off the edge of the Landing Isle
            Do(a =>
            {
                var e = EdgeEast(a);
                P(a).Pos = new Vector2(e.X - 3.2f, e.Y + 0.5f);
                P(a).Facing = East;
                W(a).Add(new Slime(new Vector2(e.X - 1.4f, e.Y + 0.5f)) { Sky = true });
            }),
            Wait(4),
            Gust(East),
            Until(a => !W(a).All<Slime>().Any(s => Vector2.Distance(s.Pos, P(a).Pos) < 5), 180, "slime blown off the edge"),
            Shot("g_slime_gone"),

            // and Pip can fall too
            Do(a => { hp = a.Save.Hp; var e = EdgeEast(a); P(a).Pos = new Vector2(e.X - 1.5f, e.Y + 0.5f); P(a).Facing = East; }),
            Move(new Vector2(1, 0), 60), Wait(90), Shot("g_fall"),
            Check(a => a.Save.Hp < hp && W(a).Map.Name == "galeisles" && W(a).Map[(int)P(a).Pos.X, (int)P(a).Pos.Y] != Tile.Sky, "falling off costs a heart and lands Pip back on the isle"),

            // the West Isle pinwheel lowers the islet bridge
            Teleport(7.5f, 26.5f, East), Wait(10), Heal(),
            Check(a => !a.Save.Has("pinwheel:gi_islet") && W(a).Map[7, 29] == Tile.Sky, "islet bridge starts raised"),
            Gust(East), Wait(30),
            Check(a => a.Save.Has("pinwheel:gi_islet") && W(a).Map[7, 29] == Tile.Bridge, "pinwheel lowers the islet bridge"),
            Shot("g_pinwheel_bridge"),
            Do(a => gems = a.Save.Gems),
            WalkTo(new Vector2(7.5f, 32.3f), 300, 0.2f),
            OpenChest(new Vector2(7.5f, 32.4f), South),
            SkipDialogue(),
            Check(a => a.Save.HeartPieces == 1, "islet treasure: a heart piece"),

            // a leaf pile hides a gem
            Do(a => { var m = W(a).Map; var pile = new Point(4, 23); foreach (var d in new[] { new Point(1, 0), new Point(0, 1), new Point(-1, 0), new Point(0, -1) }) if (m[pile.X + d.X, pile.Y + d.Y] is Tile.Grass or Tile.Path && m[pile.X + 2 * d.X, pile.Y + 2 * d.Y] is Tile.Grass or Tile.Path) { P(a).Pos = new Vector2(pile.X + 2 * d.X + 0.5f, pile.Y + 2 * d.Y + 0.5f); P(a).Facing = Entity.AngleOf(new Vector2(-d.X, -d.Y)); break; } }), Wait(5),
            Do(a => { foreach (var e in W(a).All<Enemy>()) if (Vector2.Distance(e.Pos, P(a).Pos) < 8) e.Dead = true; }),
            Press(Btn.Item), Wait(40),
            Check(a => !W(a).All<LeafPile>().Any(l => Vector2.Distance(l.Pos, new Vector2(4.5f, 23.5f)) < 0.5f), "leaf pile blown away"),
            Check(a => W(a).All<Pickup>().Any(p => Vector2.Distance(p.Pos, new Vector2(4.5f, 23.5f)) < 2f), "leaves hid something"),
            Shot("g_leaves"),

            // ride back down
            Teleport(24.5f, 37.6f, South), Wait(5),
            Move(new Vector2(0, 1), 60),
            Until(a => W(a).Map.Name == "overworld", 200, "back down to the meadow"),
            Wait(40), Shot("g_back_down"),
        };
    }

    /// <summary>Fights Stormwing: gust its cyclone away from a safe distance, then sword it while it's grounded.</summary>
    private sealed class StormwingStep : Step
    {
        public int Timeout = 60 * 240;
        private bool _logged;
        private int _gusts, _swings;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var s = w.All<Stormwing>().FirstOrDefault();
            if (s == null || s.Defeated || s.State == Stormwing.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Stormwing defeated after {f} frames: {_gusts} gusts, {_swings} swings");
                _logged = true;
                return s == null || s.Defeated;
            }
            if (f >= Timeout) { t.Fail($"Stormwing not defeated in time (hp {s.Hp}, state {s.State}, cyclone {s.Cycloned})"); return true; }
            a.Save.Hp = Math.Max(a.Save.Hp, 6);
            a.Save.Equipped = "fan";
            var room = w.Map.RoomRect(w.CurrentRoom);
            Vector2 Clamp(Vector2 v) => new(MathHelper.Clamp(v.X, room.Left + 2.8f, room.Right - 2.8f), MathHelper.Clamp(v.Y, room.Top + 2.2f, room.Bottom - 2.2f));
            var to = s.Pos - p.Pos;
            float dist = to.Length();
            var dir = dist > 0.01f ? to / dist : Vector2.UnitY;
            Vector2 goal;
            if (s.State == Stormwing.S.Stunned)
            {
                goal = s.Pos - dir * 1.3f;
                if (dist < 2.0f)
                {
                    a.Input.ScriptMove = Vector2.Zero;
                    p.Facing = Entity.AngleOf(to);
                    if (f % 14 < 2) { a.Input.ScriptButtons[(int)Btn.Sword] = true; if (f % 14 == 0) _swings++; }
                    return false;
                }
            }
            else if (!s.Awake || s.State == Stormwing.S.Descend) goal = new Vector2(room.Center.X, room.Top + 7.5f);
            else
            {
                goal = Clamp(s.Pos - dir * 4f);
                if (s.Cycloned && dist < 5.6f && dist > 2.4f && p.State == Player.St.Normal && !w.All<Gust>().Any() && f % 10 == 0)
                {
                    a.Input.ScriptMove = Vector2.Zero;
                    p.Facing = Entity.AngleOf(to);
                    a.Input.ScriptButtons[(int)Btn.Item] = true;
                    _gusts++;
                    return false;
                }
            }
            var d = goal - p.Pos;
            var mv = d.LengthSquared() > 0.04f ? Vector2.Normalize(d) : Vector2.Zero;
            if (Map.IsHole(w.TileAt(p.Pos + mv * 0.7f))) mv = Vector2.Zero;
            a.Input.ScriptMove = mv;
            return false;
        }
    }

    private static List<Step> Playthrough4()
    {
        int gems = 0, maxHp = 0;
        return new List<Step>
        {
            Wait(45),
            Chapter4Start("galeisles", Gale.SpireExitPos, North),
            KeepHeroAlive(true),
            Do(a => a.Save.Set("visited_isles")),
            Note("== Into the Windmill Spire"),
            WalkTo(new Vector2(24.5f, 5.3f), 300, 0.2f),
            Until(a => W(a).Map.Name == "windspire", 120, "entered the Windmill Spire"),
            Wait(40),
            Shot("s_entrance"),
            Fight(),

            Note("== Windy bridge: small key A"),
            PathTo(G(1, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13.5f, 5.3f), 600, 0.2f),
            Wait(20), Shot("s_windy_bridge"),
            WalkTo(G(0, 3, 3.6f, 5.3f), 600, 0.25f),
            Check(a => W(a).CurrentRoom == new Point(0, 3), "crossed the windy bridge"),
            OpenChest(G(0, 3, 3.6f, 5.5f), West),
            Check(a => a.Save.Keys("windspire") == 1, "small key A"),
            WalkTo(G(0, 3, 13.5f, 5.3f), 600, 0.25f),

            Note("== The sky folk's hall: the Gale Fan"),
            PathTo(G(0, 3, 14.5f, 6f), 300, 0.3f),
            PathTo(G(1, 3, 14.5f, 6f), 900, 0.3f),
            PathTo(G(2, 3, 2.5f, 6f), 600, 0.3f),
            Wait(20),
            Fight(3600),
            Wait(30),
            OpenChest(G(2, 3, 8f, 6.6f), North),
            Check(a => a.Save.HasFan && a.Save.ActiveItem == "fan", "got the Gale Fan"),
            Shot("s_fan"),

            Note("== Hub: gust the gate pinwheel"),
            PathTo(G(2, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 3f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 9.6f), 600, 0.15f),
            Fight(),
            PathTo(G(1, 2, 8f, 9.6f), 600, 0.1f),
            Equip("fan"),
            Gust(North), Wait(30),
            Check(a => a.Save.Has("pinwheel:w_hub"), "hub pinwheel spinning"),
            Shot("s_hub"),

            Note("== Locked door A -> the timed bridge"),
            PathTo(G(1, 2, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:w_lockA"), "locked door A opened"),
            PathTo(G(1, 2, 0.3f, 5.5f), 300, 0.3f),
            PathTo(G(0, 2, 13.5f, 5.2f), 300, 0.1f),
            Do(a => { foreach (var b in W(a).All<Bat>().Where(b => W(a).InCurrentRoom(b.Pos))) b.Dead = true; }), // (a bat can knock Pip off the narrow bridge as it winds up, as the spire's random sequence falls)
            Gust(North), Wait(10),
            Check(a => W(a).TileAt(G(0, 2, 8.5f, 5.5f)) == Tile.Bridge, "pinwheel lowers the bridge"),
            Shot("s_timed_bridge"),
            WalkTo(G(0, 2, 2.5f, 5.5f), 400, 0.2f),
            OpenChest(G(0, 2, 1.5f, 4.6f), North),
            Check(a => a.Save.Keys("windspire") == 1, "small key B"),
            Until(a => W(a).TileAt(G(0, 2, 8.5f, 5.5f)) == Tile.Sky, 600, "the bridge winds back up"),
            PathTo(G(0, 2, 2.5f, 7.0f), 300, 0.1f),
            Gust(South), Wait(10),
            Check(a => W(a).TileAt(G(0, 2, 8.5f, 5.5f)) == Tile.Bridge, "west pinwheel lowers it again"),
            WalkTo(G(0, 2, 13.5f, 5.5f), 400, 0.2f),

            Note("== East room: blow the block across"),
            PathTo(G(0, 2, 14.5f, 5.5f), 300, 0.3f),
            PathTo(G(1, 2, 14.5f, 6f), 900, 0.3f),
            PathTo(G(2, 2, 2.5f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(2, 2, 4.4f, 5.5f), 600, 0.08f),
            Gust(East), Wait(40),
            Gust(East), Wait(40),
            Check(a => a.Save.Has("switch:w_sw"), "block blown onto the switch"),
            Shot("s_block_switch"),
            Do(a => gems = a.Save.Gems),
            PathTo(G(2, 2, 12.4f, 8.5f), 600, 0.12f),
            OpenChest(G(2, 2, 12.4f, 8.5f), East),
            Check(a => a.Save.Gems > gems, "gem hoard across the chasm"),

            Note("== Antechamber"),
            PathTo(G(2, 2, 1f, 6f), 900, 0.3f),
            PathTo(G(1, 2, 8f, 1f), 900, 0.3f),
            PathTo(G(1, 1, 8f, 9f), 600, 0.3f),
            Fight(),
            Shot("s_antechamber"),

            Note("== Leaf store: heart container"),
            PathTo(G(1, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 13.5f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(0, 1, 11.5f, 6.6f), 600, 0.08f),
            Gust(South), Wait(10),
            WalkTo(G(0, 1, 11.5f, 8.5f), 200, 0.15f),
            Check(a => a.Save.Has("switch:w_leafsw"), "switch under the leaves"),
            Do(a => maxHp = a.Save.MaxHp),
            OpenChest(G(0, 1, 3.5f, 3.6f), North),
            Check(a => a.Save.MaxHp == maxHp + 2, "heart container"),

            Note("== Locked door B -> twin pinwheels"),
            PathTo(G(0, 1, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 14.4f, 6f), 600, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:w_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 1.5f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(2, 1, 7.5f, 2.5f), 600, 0.08f),
            Gust(West), Gust(East), Wait(20),
            Check(a => a.Save.Has("reveal:w_bigkey"), "both sails turning together"),
            OpenChest(G(2, 1, 8f, 9.6f), North),
            Check(a => a.Save.HasBigKey("windspire"), "got the big key"),

            Note("== Boss door"),
            PathTo(G(2, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.6f), 900, 0.1f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:w_boss"), "boss door opened"),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Shot("s_loft"),
            Until(a => a.Play.HasDialogue || W(a).All<Stormwing>().Any(s => s.Awake), 300, "Stormwing speaks"), Wait(20), Shot("s_stormwing_speech"), SkipDialogue(),
            Until(a => W(a).All<Stormwing>().Any(s => s.State == Stormwing.S.Hover), 600, "Stormwing takes to the air"),
            Wait(60), Shot("s_stormwing"),
            Note("== Stormwing"),
            new StormwingStep(),
            Wait(20), Shot("s_stormwing_down"),
            Check(a => a.Save.Has("stormwing_defeated"), "Stormwing defeated"),
            Do(a => maxHp = a.Save.MaxHp),
            Until(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.HeartContainer), 120, "heart container appears"),
            // the Galestone falls wherever Stormwing did: walk round it, so the heart comes first
            Do(a => { foreach (var k in W(a).All<Pickup>()) if (k.Kind == ItemKind.Galestone) k.Solid = true; }),
            PathTo(G(1, 0, 3.5f, 9.4f), 600, 0.2f),
            Do(a => { foreach (var k in W(a).All<Pickup>()) if (k.Kind == ItemKind.Galestone) k.Solid = false; }),
            Move(new Vector2(0, -1), 20),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == maxHp + 2, 600, "Stormwing's heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Galestone); if (st != null) P(a).Pos = st.Pos + new Vector2(0, 1.4f); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "galestone text"),
            Wait(30),
            Shot("s_galestone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "chapter four ending"),
            Wait(60 * 16),
            Shot("s_chapter4_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter five begins"),
            Wait(40),
            Shot("s_chapter5_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 5 && !a.Save.Cleared && SaveData.Read()?.Has("chapter4_done") == true, "chapter five saved"),
        };
    }
}
