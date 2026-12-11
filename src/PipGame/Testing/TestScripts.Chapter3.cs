using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>Chapter three scripts: tour3 (Cinder Peak and Ember Keep) and play3 (the whole chapter, Corvin included).</summary>
public static partial class TestScripts
{
    private static Point? _treeTile;

    private static List<Step> Tour3()
    {
        _treeTile = null;
        return new List<Step>
        {
            Wait(45),
            Chapter3Start("overworld", new Vector2(6f, 25.9f), West),
            Wait(40), Shot("t3_west_trail"),
            Do(a => a.Play.WarpTo("cinder", Cinder.EntryPos, West)), Wait(80), Shot("t3_cinder_entry"),
            Teleport(36f, 29.5f, North), Wait(40), Shot("t3_camp"),
            Teleport(30.5f, 23f, North), Wait(40), Shot("t3_bridge"),
            Teleport(14f, 26.5f, West), Wait(40), Shot("t3_lava_island"),
            // hooking in from the north shore lands Pip in the island's top-left tile: it must not be a trap
            Teleport(9.5f, 22.4f, South), Wait(10),
            Hook(South),
            Check(a => P(a).Pos.Y > 24.9f && P(a).Pos.Y < 27f, "hooked onto the lava island"),
            PathTo(new Vector2(12.5f, 25.5f), 300, 0.1f),
            Hook(East),
            Check(a => P(a).Pos.X > 15.5f, "hooked back off the lava island"),
            // a goblin chasing Pip with a charred tree straight in its way must walk round it
            Do(a =>
            {
                var m = W(a).Map;
                bool Clear(int x, int y) => !m.SolidAt(x, y) && !Map.IsHole(m[x, y]);
                for (int y = 12; y < m.H - 4 && _treeTile == null; y++)
                for (int x = 3; x < m.W - 3 && _treeTile == null; x++)
                {
                    if (m[x, y] != Tile.Tree) continue;
                    bool ok = true;
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if ((dx != 0 || dy != 0) && !Clear(x + dx, y + dy)) ok = false;
                    if (ok) _treeTile = new Point(x, y);
                }
                var t = _treeTile.Value;
                foreach (var e in W(a).All<Enemy>()) e.Dead = true;
                P(a).Pos = new Vector2(t.X + 0.5f, t.Y - 1.6f);
                P(a).Facing = South;
                a.Save.Hp = a.Save.MaxHp;
                W(a).Add(new Goblin(new Vector2(t.X + 0.5f, t.Y + 1.5f)) { Fire = true, Facing = MathHelper.Pi });
            }),
            Until(a => W(a).All<Goblin>().Any(g => g.Pos.Y < _treeTile.Value.Y + 0.5f || Vector2.Distance(g.Pos, P(a).Pos) < 1.9f), 360, "goblin walked round the tree"),
            Shot("t3_goblin_round_tree"),
            // bomb pots before the Bomb Bag give ordinary drops, never bombs Pip can't use
            Do(a => { for (int i = 0; i < 30; i++) Pickup.DropRandom(W(a), P(a).Pos + new Vector2(0, 1.5f), ItemKind.Bombs, 1f); }),
            Check(a => !a.Save.HasBombs && !W(a).All<Pickup>().Any(k => k.Kind == ItemKind.Bombs), "no bomb drops before the Bomb Bag"),
            Teleport(21.5f, 5.5f, North), Wait(40), Shot("t3_keep_gate"),
            Do(a => a.Play.WarpTo("emberkeep", Cinder.KeepEntryPos, North)), Wait(90), Shot("t3_keep_entrance"),
            Room(0, 3, 13, 6), Wait(50), Shot("t3_room_0_3_firebars"),
            Room(2, 3, 2, 6), Wait(50), Shot("t3_room_2_3_gauntlet"),
            Room(1, 2), Wait(50), Shot("t3_room_1_2_hub"),
            Room(0, 2, 13.5f, 5.5f), Wait(50), Shot("t3_room_0_2_lava"),
            Room(1, 1), Wait(50), Shot("t3_room_1_1_ante"),
            Room(0, 1, 13, 7), Wait(50), Shot("t3_room_0_1_eye"),
            Room(2, 1, 2, 6), Wait(50), Shot("t3_room_2_1_bigkey"),
            Do(a => { a.Save.HasBombs = true; a.Save.Bombs = 10; }),
            Room(1, 0, 8, 10), Wait(30), Shot("t3_throne"),
            Until(a => a.Play.HasDialogue, 300, "corvin speaks"), Wait(60), Shot("t3_corvin_speech"), SkipDialogue(),
            Until(a => W(a).All<Corvin>().Any(g => g.State == Corvin.S.Cast), 600, "corvin casts"),
            Wait(30), Shot("t3_corvin_cast"),
        };
    }

    /// <summary>Fights Corvin: bat his fireballs back, bomb his shield, sword him while he's down.</summary>
    private sealed class CorvinStep : Step
    {
        public int Timeout = 60 * 240;
        private bool _logged;
        private int _reflects, _bombs;
        private int _retreat;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var c = w.All<Corvin>().FirstOrDefault();
            if (c == null || c.Defeated || c.State == Corvin.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Corvin defeated after {f} frames: {_reflects} swings at fireballs, {_bombs} bombs");
                _logged = true;
                return c == null || c.Defeated;
            }
            if (f >= Timeout) { t.Fail($"Corvin not defeated in time (hp {c.Hp}, state {c.State}, shield {c.Shielded})"); return true; }
            a.Save.Hp = Math.Max(a.Save.Hp, 6);
            a.Save.Equipped = "bombs";
            if (a.Save.Bombs < 2) a.Save.Bombs = 5; // the bomb spring would refill these; don't wait for it in the test
            var room = w.Map.RoomRect(w.CurrentRoom);
            Vector2 Clamp(Vector2 v) => new(MathHelper.Clamp(v.X, room.Left + 2f, room.Right - 2f), MathHelper.Clamp(v.Y, room.Top + 2.2f, room.Bottom - 2.2f));
            var to = c.Pos - p.Pos;
            float dist = to.Length();

            // 1) a fireball coming our way: face it and swing
            var ball = w.All<EnemyShot>().Where(s => s.Reflectable && !s.Reflected && s.Owner == c).OrderBy(s => Vector2.Distance(s.Pos, p.Pos)).FirstOrDefault();
            if (ball != null && Vector2.Distance(ball.Pos, p.Pos) < 2.0f && p.State == Player.St.Normal)
            {
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(ball.Pos - p.Pos);
                a.Input.ScriptButtons[(int)Btn.Sword] = true;
                _reflects++;
                return false;
            }
            if (_retreat > 0)
            {
                _retreat--;
                var away = Clamp(p.Pos - Vector2.Normalize(to + new Vector2(0.001f, 0)) * 3f);
                a.Input.ScriptMove = Vector2.Normalize(away - p.Pos + new Vector2(0.001f, 0));
                return false;
            }
            switch (c.State)
            {
                case Corvin.S.Stunned:
                {
                    var spot = c.Pos + Vector2.Normalize(p.Pos - c.Pos + new Vector2(0.001f, 0)) * 1.1f;
                    if (Vector2.Distance(p.Pos, spot) > 0.4f) a.Input.ScriptMove = Vector2.Normalize(spot - p.Pos);
                    else { a.Input.ScriptMove = Vector2.Zero; p.Facing = Entity.AngleOf(to); a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2; }
                    break;
                }
                case Corvin.S.Chant when c.Shielded:
                {
                    // dash in under the shield orbs' gaps, drop a bomb, run
                    if (dist > 1.6f) a.Input.ScriptMove = Vector2.Normalize(to);
                    else if (p.State == Player.St.Normal && !w.All<Bomb>().Any())
                    {
                        a.Input.ScriptMove = Vector2.Zero;
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = true;
                        _bombs++;
                        _retreat = 50;
                    }
                    break;
                }
                default:
                {
                    var desired = Clamp(c.Pos + (dist > 0.01f ? -to / dist : Vector2.UnitY) * 4.5f);
                    var d = desired - p.Pos;
                    a.Input.ScriptMove = d.Length() > 0.4f ? Vector2.Normalize(d) : Vector2.Zero;
                    break;
                }
            }
            return false;
        }
    }

    private static List<Step> Playthrough3()
    {
        var s = new List<Step>
        {
            Wait(45),
            Chapter3Start("overworld", Maps.NewGameStart, North),
            KeepHeroAlive(true),
            Note("== Elder points west"),
            Teleport(10.5f, 36.8f, North), Press(Btn.Interact), Wait(10), SkipDialogue(),
            Note("== West trail to Cinder Peak"),
            Teleport(6f, 25.9f, West),
            Wait(10),
            Check(a => !W(a).All<CrackedWall>().Any(c => c.Pos.X < 5), "rockfall cleared by the quake"),
            WalkTo(new Vector2(0.3f, 25.9f), 300, 0.2f),
            Until(a => W(a).Map.Name == "cinder", 120, "arrived at Cinder Peak"),
            Wait(40),
            Shot("r_cinder"),
            Note("== Climb to Ember Keep"),
            PathTo(new Vector2(30.5f, 23f), 1400, 0.4f),
            PathTo(new Vector2(30.5f, 10.5f), 1400, 0.4f),
            PathTo(new Vector2(21.5f, 6f), 1400, 0.4f),
            PathTo(new Vector2(21.5f, 3.6f), 600, 0.2f),
            WalkTo(new Vector2(21.5f, 2.5f), 200, 0.1f),
            Until(a => W(a).Map.Name == "emberkeep", 120, "entered Ember Keep"),
            Wait(40),
            Shot("r_keep"),

            Note("== Entrance"),
            Fight(),
            Note("== Fire bars: small key A"),
            PathTo(G(1, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13.5f, 6f), 600, 0.3f),
            Fight(),
            OpenChest(G(0, 3, 12.5f, 3.6f), North),
            Check(a => a.Save.Keys("emberkeep") == 1, "small key A"),
            Note("== Gauntlet: bombs"),
            PathTo(G(0, 3, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 14.5f, 6f), 900, 0.3f),
            PathTo(G(2, 3, 2.5f, 6f), 600, 0.3f),
            Wait(20),
            Fight(3600), // both of the Cinder Pit's waves: the second comes the moment the first falls
            Until(a => a.Save.Has("reveal:e_bombs"), 120, "the Bomb Bag's chest appears"),
            Wait(30),
            OpenChest(G(2, 3, 8f, 6.6f), North),
            Check(a => a.Save.HasBombs && a.Save.Bombs == 10 && a.Save.ActiveItem == "bombs", "got the bombs"),
            Shot("r_bombs"),

            Note("== Hub: blast the cracked wall"),
            PathTo(G(2, 3, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 3f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 8f), 600, 0.3f),
            Fight(),
            PathTo(G(1, 2, 8f, 2.0f), 600, 0.1f),
            Shot("r_cracked_wall"),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:e_crackN"), "cracked wall blown open"),
            Shot("r_blasted"),
            Note("== Locked door A -> lava lake"),
            PathTo(G(1, 2, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:e_lockA"), "locked door A opened"),
            PathTo(G(1, 2, 0.3f, 5.5f), 300, 0.3f),
            PathTo(G(0, 2, 13.5f, 5.5f), 300, 0.08f),
            // the scripted route can't dodge: a fire bat knocking Pip off a stepping stone mid-route
            // sends Pip back to the door, so the bats are cleared first (this room tests the hook route)
            Do(a => { foreach (var b in W(a).All<Bat>().Where(b => W(a).InCurrentRoom(b.Pos))) b.Dead = true; }),
            Equip("hookshot"),
            HookTo(West, a => P(a).Pos.X < G(0, 2, 9.5f, 0).X, "hooked onto the stepping stone"),
            PathTo(G(0, 2, 6.5f, 6.5f), 300, 0.08f),
            HookTo(West, a => P(a).Pos.X < G(0, 2, 3f, 0).X, "hooked onto the island"),
            OpenChest(G(0, 2, 1.5f, 4.6f), North),
            Check(a => a.Save.Keys("emberkeep") == 1, "small key B"),
            PathTo(G(0, 2, 2.5f, 5.5f), 300, 0.08f),
            HookTo(East, a => P(a).Pos.X > G(0, 2, 5.5f, 0).X, "hooked back to the stepping stone"),
            PathTo(G(0, 2, 8.5f, 7.5f), 300, 0.08f),
            HookTo(East, a => P(a).Pos.X > G(0, 2, 12.5f, 0).X, "back across the lava"),

            Note("== Antechamber"),
            PathTo(G(0, 2, 14.5f, 5.5f), 300, 0.3f),
            PathTo(G(1, 2, 8f, 1f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 9f), 600, 0.3f),
            Fight(),
            Note("== Blast the west wall -> eye switch"),
            PathTo(G(1, 1, 2.0f, 6f), 600, 0.1f),
            Shot("r_cracked_wall_west"),
            BombAt(West, new Vector2(1, 0)),
            Check(a => a.Save.Has("crack:e_crackW"), "west wall blown open"),
            PathTo(G(1, 1, 1f, 6f), 300, 0.3f),
            PathTo(G(0, 1, 13f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(0, 1, 11.5f, 6.5f), 300, 0.08f),
            Equip("bow"),
            Shoot(North),
            Check(a => a.Save.Has("eye:e_eye"), "eye shut: lava bridge"),
            OpenChest(G(0, 1, 3.5f, 2.6f), North),
            Check(a => a.Save.MaxHp == 16, "heart container: 8 hearts"),

            Note("== Locked door B -> big key"),
            PathTo(G(0, 1, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 14.4f, 6f), 600, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:e_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 1.5f, 6f), 300, 0.3f),
            Fight(),
            PathTo(G(2, 1, 3.5f, 7.5f), 600, 0.1f),
            PathTo(G(2, 1, 3.55f, 7.5f), 200, 0.05f),
            Push(new Vector2(1, 0), 6),
            PathTo(G(2, 1, 10.5f, 8.5f), 600, 0.1f),
            PathTo(G(2, 1, 10.5f, 8.45f), 200, 0.05f),
            Push(new Vector2(0, -1), 4),
            Wait(30),
            Check(a => a.Save.Has("switch:e_sw"), "big key switch"),
            OpenChest(G(2, 1, 5f, 4.6f), North),
            Check(a => a.Save.HasBigKey("emberkeep"), "got the big key"),

            Note("== Corvin Ashfeather"),
            PathTo(G(2, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.7f), 600, 0.1f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:e_boss"), "boss door opened"),
            PathTo(G(1, 0, 8f, 10f), 600, 0.3f),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => a.Play.HasDialogue || W(a).All<Corvin>().Any(g => g.Awake), 200, "Corvin speaks"),
            SkipDialogue(),
            Until(a => W(a).All<Corvin>().Any(g => g.State == Corvin.S.Float), 300, "Corvin attacks"),
            KeepHeroAlive(false),
            Do(a => a.Save.Hp = a.Save.MaxHp),
            new CorvinStep(),
            KeepHeroAlive(true),
            Wait(30),
            Shot("r_corvin_down"),
            Check(a => a.Save.Has("corvin_defeated"), "Corvin defeated"),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.HeartContainer)) P(a).Pos = pk.Pos + new Vector2(-1.2f, 0); }),
            Wait(90),
            Move(new Vector2(1, 0), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 18, 600, "Corvin's heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Emberstone); if (st != null) P(a).Pos = st.Pos + new Vector2(0, MathF.Min(1.6f, 10.6f - st.Pos.Y)); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "emberstone text"),
            Wait(30),
            Shot("r_emberstone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "chapter three ending"),
            Wait(60 * 16),
            Shot("r_chapter3_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter four begins"),
            Wait(40),
            Shot("r_chapter4_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 4 && SaveData.Read()?.Has("chapter3_done") == true, "chapter four saved"),
        };
        return s;
    }
}
