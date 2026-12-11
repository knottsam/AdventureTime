using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>Chapter one scripts: smoke, tour (every area), play (the whole chapter) and action (combat moves and Gravelmaw).</summary>
public static partial class TestScripts
{
    private static List<Step> Smoke()
    {
        var s = new List<Step> { Check(a => !SaveData.Exists(), "a test run starts with no save (even re-run into the same folder)"), Wait(30), Shot("title") };
        s.AddRange(StartNewGame());
        s.Add(Shot("village_start"));
        return s;
    }

    private static List<Step> Tour()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            // walk to the elder and get the sword
            PathTo(new Vector2(10.5f, 36.8f), 900, 0.15f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Shot("elder_talk"),
            // turn the elder's pages until he hands over the sword (SkipDialogue would skip the item text too)
            AdvanceUntil(a => P(a).State == Player.St.Hold, 900, "item get text"),
            Wait(20),
            Shot("sword_get"),
            SkipDialogue(),
            Check(a => a.Save.HasSword, "has sword"),
            // brambles
            WalkTo(new Vector2(20.5f, 35.5f)),
            WalkTo(new Vector2(23.0f, 31.0f)),
            WalkTo(new Vector2(23.0f, 30.6f)),
            Move(new Vector2(0, -1), 3),
            Press(Btn.Sword), Wait(6),
            Shot("sword_swing"),
            Wait(20),
            Teleport(24.0f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Teleport(22.4f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Teleport(25.4f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Wait(10),
            Check(a => a.Save.Has("brambles_cut"), "brambles cut"),
            Shot("brambles_cut"),
            WalkTo(new Vector2(23.9f, 26f)),
            Shot("meadow_south"),
            Teleport(24f, 18f),
            Wait(60),
            Shot("meadow_mid"),
            Teleport(36f, 19.5f),
            Wait(30),
            Shot("meadow_east"),
            Teleport(8.5f, 24.5f),
            Wait(30),
            Shot("pond"),
            Teleport(24.5f, 13.5f),
            Wait(40),
            Shot("ruin_approach"),
            Teleport(24.5f, 5.0f),
            Wait(40),
            Shot("ruin_arch"),
            WalkTo(new Vector2(24.5f, 2.5f), 120, 0.1f),
            Until(a => W(a).Map.IsDungeon, 120, "enter dungeon"),
            Wait(40),
            Shot("dungeon_entrance"),
            Room(2, 3), Wait(50), Shot("room_2_3_block"),
            Room(0, 3), Wait(50), Shot("room_0_3_locked"),
            Room(0, 2, 8, 7), Wait(90), Shot("room_0_2_bow"),
            Room(1, 2), Wait(50), Shot("room_1_2_bridge"),
            Room(2, 2), Wait(50), Shot("room_2_2_archers"),
            Room(1, 1), Wait(50), Shot("room_1_1_ante"),
            Room(0, 1), Wait(50), Shot("room_0_1_heart"),
            Room(2, 1), Wait(50), Shot("room_2_1_eyes"),
            Do(a => { a.Save.HasBow = true; a.Save.Arrows = 20; }),
            Room(1, 0, 8, 10), Wait(30), Shot("boss_room"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 400, "boss wakes"),
            Wait(20),
            Shot("boss_awake"),
        });
        return s;
    }

    /// <summary>Fights Gravelmaw properly: arrow to the open eye, then sword on the toppled core.</summary>
    private sealed class BossStep : Step
    {
        public int Timeout = 60 * 150;
        private int _shots;
        private bool _logged;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Save.Hp = Math.Max(a.Save.Hp, 4);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            var g = w.All<Golem>().FirstOrDefault();
            if (g == null || g.Defeated || g.State == Golem.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Gravelmaw defeated after {f} frames, {_shots} arrows fired");
                _logged = true;
                return g == null || g.Defeated;
            }
            if (f >= Timeout)
            {
                t.Fail($"Boss not defeated in time (hp {g.Hp}, state {g.State})");
                return true;
            }
            var to = g.Pos - p.Pos;
            float dist = to.Length();
            switch (g.State)
            {
                case Golem.S.EyeOpen:
                {
                    // step in front of the eye and shoot
                    var front = g.Pos + g.FacingDir * 4.5f;
                    if (Vector2.Distance(p.Pos, front) > 1.5f && dist < 3.5f)
                        a.Input.ScriptMove = Vector2.Normalize(p.Pos - g.Pos);
                    else a.Input.ScriptMove = Vector2.Zero;
                    if (p.State == Player.St.Normal && f % 12 == 0 && a.Save.Arrows > 0)
                    {
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = true;
                        _shots++;
                    }
                    break;
                }
                case Golem.S.Stunned:
                {
                    var spot = g.Pos + g.FacingDir * 1.9f;
                    if (Vector2.Distance(p.Pos, spot) > 0.5f) a.Input.ScriptMove = Vector2.Normalize(spot - p.Pos);
                    else
                    {
                        a.Input.ScriptMove = Vector2.Zero;
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2;
                    }
                    break;
                }
                default:
                {
                    // keep away from the slam: stay ~4.5 units in front of it
                    var desired = g.Pos + (dist > 0.01f ? -to / dist : Vector2.UnitY) * 4.6f;
                    var room = w.Map.RoomRect(w.CurrentRoom);
                    desired.X = MathHelper.Clamp(desired.X, room.Left + 2.5f, room.Right - 2.5f);
                    desired.Y = MathHelper.Clamp(desired.Y, room.Top + 2.5f, room.Bottom - 2.5f);
                    var d = desired - p.Pos;
                    if (d.Length() > 0.4f) a.Input.ScriptMove = Vector2.Normalize(d);
                    else a.Input.ScriptMove = Vector2.Zero;
                    // pick up arrows if low
                    if (a.Save.Arrows < 3)
                    {
                        var pick = w.All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Arrows);
                        if (pick != null) a.Input.ScriptMove = Vector2.Normalize(pick.Pos - p.Pos + new Vector2(0.001f, 0));
                        else
                        {
                            var pot = w.All<Breakable>().FirstOrDefault();
                            if (pot != null)
                            {
                                var pd = pot.Pos - p.Pos;
                                if (pd.Length() < 1.2f) { p.Facing = Entity.AngleOf(pd); a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2; }
                                else a.Input.ScriptMove = Vector2.Normalize(pd);
                            }
                        }
                    }
                    break;
                }
            }
            return false;
        }
    }

    private static List<Step> Playthrough()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Note("== Village: get the sword"),
            Teleport(10.5f, 36.8f, North),
            Press(Btn.Interact),
            Wait(10),
            AdvanceUntil(a => a.Play.World.Player.State == Player.St.Hold, 900, "sword item text"),
            Wait(30),
            Shot("p_sword"),
            SkipDialogue(),
            Check(a => a.Save.HasSword && a.Save.HasShield, "sword and shield"),

            Note("== Cut the brambles"),
            Teleport(22.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Teleport(23.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Teleport(24.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Teleport(25.5f, 30.8f, North), Press(Btn.Sword), Wait(25),
            Wait(5),
            Check(a => a.Save.Has("brambles_cut"), "brambles cleared"),

            Note("== Walk north through the meadow"),
            Heal(),
            WalkTo(new Vector2(23.9f, 20f), 900, 0.4f),
            Heal(),
            WalkTo(new Vector2(24.1f, 12.5f), 900, 0.4f),
            Heal(),
            WalkTo(new Vector2(24.5f, 5f), 900, 0.4f),
            Shot("p_ruin"),
            WalkTo(new Vector2(24.5f, 2.5f), 300, 0.1f),
            Until(a => W(a).Map.IsDungeon, 120, "entered the Sunken Ruin"),
            Wait(30),
            Shot("p_dungeon"),

            Note("== Entrance hall"),
            Fight(),
            Note("== East room: push block puzzle"),
            PathTo(G(1, 3, 13.5f, 6f), 600, 0.2f),
            PathTo(G(2, 3, 2.5f, 6f), 600, 0.2f),
            Wait(10),
            Fight(),
            PathTo(G(2, 3, 3.5f, 5.5f), 600, 0.1f),
            PathTo(G(2, 3, 4.6f, 5.5f), 300, 0.08f),
            Push(new Vector2(1, 0), 6),
            Shot("p_push_east"),
            PathTo(G(2, 3, 10.5f, 6.5f), 400, 0.1f),
            PathTo(G(2, 3, 11.5f, 6.6f), 400, 0.08f),
            Push(new Vector2(0, -1), 3),
            Wait(30),
            Check(a => a.Save.Has("switch:d_swA"), "block on switch"),
            Shot("p_switch_pressed"),
            // open it by hand to catch Pip holding the key up
            PathTo(G(2, 3, 7.5f, 9.6f), 600, 0.12f), Face(North), Press(Btn.Interact), Wait(40),
            Shot("p_key_held"),
            SkipDialogue(), Wait(5),
            Check(a => a.Save.Keys("dungeon") == 1, "got small key A"),

            Note("== West hall + locked door"),
            PathTo(G(2, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(0, 3, 8f, 1.7f), 600, 0.1f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_lockA"), "locked door A opened"),
            Check(a => a.Save.Keys("dungeon") == 0, "key used"),

            Note("== Bow room"),
            PathTo(G(0, 3, 8f, 0.8f), 300, 0.2f),
            PathTo(G(0, 2, 8f, 9f), 300, 0.2f),
            Wait(30),
            Check(a => W(a).All<Door>().Any(d => d.Id == "d_bowS" && !d.Open), "shutters closed behind"),
            Shot("p_bow_room_shut"),
            Fight(),
            Wait(30),
            Check(a => a.Save.Has("reveal:d_bow"), "bow chest revealed"),
            OpenChest(G(0, 2, 8f, 6.6f), North),
            Check(a => a.Save.HasBow && a.Save.Arrows == 20, "got the bow"),

            Note("== Bridge room: shoot the eye"),
            PathTo(G(0, 2, 14f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 3f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(1, 2, 4.5f, 7.5f), 400, 0.1f),
            Shoot(North),
            Check(a => a.Save.Has("eye:d_eyeBridge"), "bridge eye shut"),
            Check(a => W(a).Map[16 + 7, 24 + 3] == Tile.Floor, "bridge raised"),
            Shot("p_bridge"),

            Note("== Archer gallery"),
            PathTo(G(1, 2, 13.5f, 6f), 600, 0.3f),
            PathTo(G(2, 2, 3f, 6f), 600, 0.3f),
            Fight(),
            Wait(20),
            OpenChest(G(2, 2, 7.5f, 9.6f), North),
            Check(a => a.Save.Keys("dungeon") == 1, "got small key B"),

            Note("== Cross the bridge to the antechamber"),
            PathTo(G(2, 2, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 6f), 600, 0.2f),
            PathTo(G(1, 2, 8f, 1.5f), 600, 0.2f),
            PathTo(G(1, 1, 8f, 9f), 600, 0.3f),
            Fight(),
            Note("== Locked door B -> twin eyes"),
            PathTo(G(1, 1, 14.3f, 6f), 600, 0.1f),
            Face(East),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 2f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(2, 1, 3.5f, 6.5f), 600, 0.08f),
            Shoot(North),
            PathTo(G(2, 1, 12.5f, 6.5f), 600, 0.08f),
            Shoot(North),
            Wait(20),
            Check(a => a.Save.Has("reveal:d_bigkey"), "big key chest revealed"),
            Shot("p_twin_eyes"),
            PathTo(G(2, 1, 8f, 7.7f), 600, 0.12f), Face(North), Press(Btn.Interact), Wait(40),
            Shot("p_bigkey_held"),
            SkipDialogue(), Wait(5),
            Check(a => a.Save.HasBigKey("dungeon"), "got the big key"),

            Note("== Heart room push puzzle"),
            PathTo(G(2, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 13f, 6f), 600, 0.3f),
            Fight(),
            // the fight can shove the block; a player would leave and re-enter to reset it
            Do(a => { foreach (var b in W(a).All<PushBlock>().Where(b => !b.Locked && W(a).Map.RoomOf(b.Pos) == new Point(0, 1))) b.Pos = G(0, 1, 7.5f, 6.5f); }),
            PathTo(G(0, 1, 9f, 5.5f), 600, 0.1f),
            PathTo(G(0, 1, 8.45f, 6.5f), 600, 0.08f),
            PushTo(new Vector2(-1, 0), G(0, 1, 3.5f, 6.5f)),
            PathTo(G(0, 1, 4.5f, 7.5f), 600, 0.1f),
            PathTo(G(0, 1, 3.5f, 7.45f), 600, 0.08f),
            Push(new Vector2(0, -1), 3),
            Wait(30),
            Check(a => a.Save.Has("switch:d_swB"), "heart room switch"),
            OpenChest(G(0, 1, 11.5f, 4.6f), North),
            Check(a => a.Save.MaxHp == 8, "heart container: 4 hearts"),

            Note("== Boss"),
            PathTo(G(0, 1, 14f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.7f), 600, 0.1f),
            Face(North),
            Press(Btn.Interact),
            Wait(30),
            Check(a => a.Save.Has("door:d_boss"), "boss door opened"),
            Do(a => a.Save.Arrows = Math.Max(a.Save.Arrows, 12)),
            PathTo(G(1, 0, 8f, 10f), 600, 0.3f),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 300, "boss wakes"),
            Shot("p_boss_start"),
            new BossStep(),
            Wait(30),
            Shot("p_boss_down"),
            Check(a => a.Save.Has("boss_defeated"), "boss defeated"),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.HeartContainer)) P(a).Pos = pk.Pos + new Vector2(0, 1.2f); }),
            Wait(80),
            Move(new Vector2(0, -1), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 10, 600, "boss heart container"),
            Check(a => a.Save.MaxHp == 10, "boss heart: 5 hearts"),
            Shot("p_after_heart"),
            Do(a => { var st = W(a).All<Pickup>().First(k => k.Kind == ItemKind.Sunstone); P(a).Pos = st.Pos + new Vector2(0, MathF.Min(1.6f, 10.6f - st.Pos.Y)); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue, 60, "sunstone text"),
            Wait(30),
            Shot("p_sunstone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "ending"),
            Wait(60 * 16),
            Shot("p_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter two begins"),
            Wait(40),
            Shot("p_chapter2_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 2 && SaveData.Read()?.Has("chapter1_done") == true, "chapter two saved"),
        });
        return s;
    }

    private static List<Step> Action()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Do(a => { a.Save.HasSword = a.Save.HasShield = a.Save.HasBow = true; a.Save.Arrows = 20; a.Save.Set("brambles_cut"); }),
            Teleport(24f, 18f, North),
            Wait(30),
            new HoldStep(Btn.Shield, 20), Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = true), Wait(1), Shot("a_shield"), Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = false),
            Press(Btn.Roll), Wait(8), Shot("a_roll"), Wait(20),
            Face(East), Press(Btn.Item), Wait(10), Shot("a_bow"), Wait(14), Shot("a_arrow_flight"), Wait(30),
            new HoldStep(Btn.Sword, 70), Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = true), Wait(1), Shot("a_charged"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Sword] = false), Wait(8),
            Check(a => P(a).State == Player.St.Spin, "spin attack after charging"),
            Shot("a_spin"), Wait(30),
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)),
            Wait(80),
            Move(new Vector2(0, -1), 120),
            Until(a => W(a).RoomTransition > 0, 200, "room transition"),
            Wait(12),
            Shot("a_transition"),
            Wait(60),
            // a pickup under the minimap fades it, like Pip or an enemy would
            Drawn(30),
            Check(a => a.Play.HudAlpha(3) > 0.9f, "the minimap shows when nothing is under it"),
            Do(a => { var r = W(a).CurrentRoom; W(a).Add(new Pickup(ItemKind.GemGreen, new Vector2(r.X * Map.RoomW + 14.5f, r.Y * Map.RoomH + 10.6f))); }),
            Drawn(40),
            Check(a => a.Play.HudAlpha(3) < 0.5f, "a gem under the minimap fades it"),
            Do(a => { foreach (var g in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.GemGreen)) g.Dead = true; }),
            Room(1, 0, 8, 10),
            Do(a => a.Save.Hp = 20),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 400, "boss wakes"),
            Until(a => a.Play.BannerShowing, 60, "the boss's name banner shows"),
            Do(a => P(a).Pos = G(1, 0, 8, 8.6f)), // just inside the door, where Pip usually is when it wakes
            Drawn(30),
            Shot("a_boss_banner"),
            Check(a => a.Play.BannerArea is { } b && !b.Intersects(a.Play.PlayerOnScreen), "the boss banner doesn't cover Pip"),
            Check(a => !a.Play.BossNameShown, "the boss's name isn't shown twice while the banner is up"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.SlamWindup), 600, "boss winds up"),
            Wait(10), Shot("a_boss_windup"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.EyeOpen), 300, "eye opens"),
            Wait(5), Shot("a_boss_eye"),
            Do(a => { var g = W(a).All<Golem>().First(); P(a).Pos = g.Pos + g.FacingDir * 4f; P(a).Facing = Entity.AngleOf(-g.FacingDir); }),
            Press(Btn.Item),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Stunned), 120, "boss toppled"),
            Wait(30), Shot("a_boss_stunned"),
        });
        return s;
    }

    private sealed class HoldStep : Step
    {
        private readonly Btn _b;
        private readonly int _n;
        public HoldStep(Btn b, int n) { _b = b; _n = n; }
        public override bool Run(TestRunner t, int f)
        {
            t.App.Input.ScriptButtons[(int)_b] = f < _n;
            return f >= _n;
        }
    }
}
