using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>Chapter two scripts: tour2 (Frostpeak and the Glacier Temple) and play2 (the whole chapter, Shiverclaw included).</summary>
public static partial class TestScripts
{
    private static List<Step> Tour2()
    {
        var s = new List<Step>
        {
            Wait(45),
            Chapter2Start("overworld", new Vector2(43.3f, 19.9f), East),
            Wait(40),
            Shot("t2_ice_barrier"),
            Teleport(9.9f, 36.8f, North), Press(Btn.Interact), Wait(40), Shot("t2_elder_chapter2"), SkipDialogue(),
            Do(a => a.Save.Set("ice_melted")),
            Do(a => a.Play.WarpTo("frostpeak", Frostpeak.EntryPos, East)), Wait(70), Shot("t2_frostpeak_entry"),
            Teleport(12f, 31.8f, North), Wait(40), Shot("t2_camp"),
            Teleport(24f, 27.8f, North), Wait(40), Shot("t2_lake"),
            Teleport(8.5f, 16.5f, North), Wait(40), Shot("t2_crevasse"),
            Teleport(22.5f, 5.5f, North), Wait(40), Shot("t2_summit"),
            Do(a => a.Play.WarpTo("icetemple", Frostpeak.TempleEntryPos, North)), Wait(90), Shot("t2_temple_entrance"),
            Room(0, 3), Wait(50), Shot("t2_room_0_3_slide"),
            Room(2, 3), Wait(50), Shot("t2_room_2_3_turrets"),
            Room(1, 2), Wait(50), Shot("t2_room_1_2_chasm"),
            Room(2, 2, 2, 6), Wait(50), Shot("t2_room_2_2_rink"),
            Room(1, 1), Wait(50), Shot("t2_room_1_1_ante"),
            Room(0, 1, 12, 6), Wait(50), Shot("t2_room_0_1_island"),
            Room(2, 1, 2, 6), Wait(50), Shot("t2_room_2_1_bigkey"),
            Room(1, 0, 8, 10), Wait(30), Shot("t2_boss_room"),
            Do(a => a.Save.Hp = 20),
            Until(a => W(a).All<Crab>().Any(g => g.State == Crab.S.Scuttle), 400, "crab wakes"),
            Wait(30), Shot("t2_crab_awake"),
            // every leg reaches out on its own side (the left ones were once unmirrored and hid inside the shell),
            // and when flipped the two sides kick up as mirror images
            Check(a =>
            {
                var c = W(a).All<Crab>().First();
                var tip = new Vector3(0.62f, -0.38f, 0);
                for (int i = 0; i < 3; i++)
                {
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var p = Vector3.Transform(tip, c.LegMatrix(i, sx, false));
                        if (p.X * sx < 0.95f) return false;
                    }
                    Vector3 l = Vector3.Transform(tip, c.LegMatrix(i, -1, true)), r = Vector3.Transform(tip, c.LegMatrix(i, 1, true));
                    if (MathF.Abs(l.X + r.X) > 0.01f || MathF.Abs(l.Y - r.Y) > 0.01f || l.Y < 0) return false;
                }
                return true;
            }, "the crab's legs show on both sides"),
            Until(a => W(a).All<Crab>().Any(g => g.State == Crab.S.Rear), 900, "crab rears"),
            Wait(20), Shot("t2_crab_rear"),
        };
        return s;
    }

    /// <summary>Fights Shiverclaw: hookshot the ring when it rears, then sword its belly.</summary>
    private sealed class CrabStep : Step
    {
        public int Timeout = 60 * 180;
        private int _hooks;
        private bool _logged;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Save.Hp = Math.Max(a.Save.Hp, 6);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Item] = false;
            if (a.Play.HasDialogue) { a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var c = w.All<Crab>().FirstOrDefault();
            if (c == null || c.Defeated || c.State == Crab.S.Dying)
            {
                a.Input.ScriptMove = Vector2.Zero;
                if (!_logged) t.Log($"Shiverclaw defeated after {f} frames, {_hooks} hookshots");
                _logged = true;
                return c == null || c.Defeated;
            }
            if (f >= Timeout) { t.Fail($"Shiverclaw not defeated in time (hp {c.Hp}, state {c.State})"); return true; }
            var to = c.Pos - p.Pos;
            float dist = to.Length();
            var room = w.Map.RoomRect(w.CurrentRoom);
            Vector2 Clamp(Vector2 v) => new(MathHelper.Clamp(v.X, room.Left + 2f, room.Right - 2f), MathHelper.Clamp(v.Y, room.Top + 2f, room.Bottom - 2.2f));
            switch (c.State)
            {
                case Crab.S.Rear:
                {
                    var front = Clamp(c.Pos + c.FacingDir * 4.2f);
                    if (Vector2.Distance(p.Pos, front) > 1.2f && dist > 6.5f) a.Input.ScriptMove = Vector2.Normalize(front - p.Pos);
                    else a.Input.ScriptMove = Vector2.Zero;
                    if (p.State == Player.St.Normal && f % 10 == 0 && dist < 7.4f)
                    {
                        p.Facing = Entity.AngleOf(to);
                        a.Input.ScriptButtons[(int)Btn.Item] = true;
                        _hooks++;
                    }
                    break;
                }
                case Crab.S.Flipped:
                {
                    var spot = c.Pos + Vector2.Normalize(p.Pos - c.Pos + new Vector2(0.001f, 0)) * 1.9f;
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
                    var desired = Clamp(c.Pos + (dist > 0.01f ? -to / dist : Vector2.UnitY) * 4.5f);
                    var d = desired - p.Pos;
                    a.Input.ScriptMove = d.Length() > 0.4f ? Vector2.Normalize(d) : Vector2.Zero;
                    break;
                }
            }
            return false;
        }
    }

    private static List<Step> Playthrough2()
    {
        var s = new List<Step>
        {
            Wait(45),
            Chapter2Start("overworld", Maps.NewGameStart, North),
            KeepHeroAlive(true),
            Note("== Elder sends Pip east"),
            Teleport(10.5f, 36.8f, North), Press(Btn.Interact), Wait(10), SkipDialogue(),
            Note("== Melt the ice wall"),
            Teleport(43.6f, 19.9f, East),
            WalkTo(new Vector2(44.6f, 19.9f), 100, 0.1f),
            Press(Btn.Interact), Wait(10), SkipDialogue(),
            Until(a => a.Save.Has("ice_melted"), 400, "ice melted"),
            Shot("q_melted"),
            WalkTo(new Vector2(Maps.MeadowW - 0.4f, 19.9f), 900, 0.2f),
            Until(a => W(a).Map.Name == "frostpeak", 120, "arrived at Frostpeak"),
            Wait(40),
            Shot("q_frostpeak"),
            Note("== Climb to the temple"),
            Heal(), PathTo(new Vector2(14.5f, 28.5f), 900, 0.4f),
            Heal(), PathTo(new Vector2(36.5f, 26.5f), 1400, 0.4f),
            Heal(), PathTo(new Vector2(36.5f, 11f), 1400, 0.4f),
            Heal(), PathTo(new Vector2(32.5f, 6.5f), 900, 0.4f),
            Heal(), PathTo(new Vector2(22.5f, 4f), 900, 0.3f),
            Shot("q_summit"),
            WalkTo(new Vector2(22.5f, 2.5f), 200, 0.1f),
            Until(a => W(a).Map.Name == "icetemple", 120, "entered the Glacier Temple"),
            Wait(40),
            Shot("q_temple"),

            Note("== Entrance"),
            Fight(),
            Note("== West: slide the block"),
            PathTo(G(1, 3, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 3, 13.5f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(0, 3, 1.5f, 7.5f), 600, 0.15f),
            Teleport(G(0, 3, 2.55f, 7.5f).X, G(0, 3, 2.55f, 7.5f).Y, East),
            Push(new Vector2(1, 0), 1),
            Wait(40),
            Note("block slid east along the ice"),
            Teleport(G(0, 3, 11.5f, 8.6f).X, G(0, 3, 11.5f, 8.6f).Y, North),
            Push(new Vector2(0, -1), 1),
            Wait(40),
            Check(a => a.Save.Has("switch:i_swA"), "block slid onto the switch"),
            Shot("q_slide_done"),
            OpenChest(G(0, 3, 6.5f, 5.6f), North),
            Check(a => a.Save.Keys("icetemple") == 1, "small key A"),

            Note("== Chasm hall: locked door west"),
            PathTo(G(0, 3, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 3, 8f, 1f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 8f), 600, 0.3f),
            Fight(),
            PathTo(G(1, 2, 1.6f, 6f), 600, 0.1f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:i_lockA"), "locked door A opened"),
            Note("== Hookshot room"),
            PathTo(G(1, 2, 0.3f, 6f), 300, 0.3f),
            PathTo(G(0, 2, 12f, 6f), 300, 0.3f),
            Wait(20),
            Fight(),
            Wait(30),
            OpenChest(G(0, 2, 8f, 6.6f), North),
            Check(a => a.Save.HasHookshot && a.Save.ActiveItem == "hookshot", "got the hookshot"),
            Shot("q_hookshot"),

            Note("== Ice rink: the stair down"),
            PathTo(G(0, 2, 14.5f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 8f, 6f), 600, 0.3f),
            PathTo(G(1, 2, 14.5f, 6f), 600, 0.3f),
            PathTo(G(2, 2, 2f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(2, 2, 2f, 6f), 600, 0.3f),
            PathTo(G(2, 2, 12.5f, 2.6f), 900, 0.15f),
            WalkTo(G(2, 2, 12.5f, 1.5f), 120, 0.3f),
            Until(a => W(a).CurrentRoom == new Point(Frostpeak.Below + 2, 2) && !a.Play.Fading && P(a).State == Player.St.Normal, 240, "down into the Undercroft"),
            Shot("q_undercroft"),

            Note("== The Undercroft: small key B"),
            Fight(),
            PathTo(G(Frostpeak.Below + 2, 2, 1f, 6f), 600, 0.3f),
            PathTo(G(Frostpeak.Below + 1, 2, 8f, 6f), 600, 0.3f),
            Fight(),
            PathTo(G(Frostpeak.Below + 1, 2, 1f, 6f), 600, 0.3f),
            PathTo(G(Frostpeak.Below, 2, 10.5f, 6.5f), 600, 0.1f),
            // the bats would catch the chain mid-flight over the chasm
            Do(a => { foreach (var b in W(a).All<Bat>().Where(b => W(a).InCurrentRoom(b.Pos))) b.Dead = true; foreach (var pk in W(a).All<Pickup>().Where(k => k.Life >= 0)) pk.Dead = true; }),
            Hook(West),
            Check(a => P(a).Pos.X < G(Frostpeak.Below, 2, 6f, 0).X, "hooked across the gallery"),
            OpenChest(G(Frostpeak.Below, 2, 2.5f, 9.6f), North),
            Check(a => a.Save.Keys("icetemple") == 1, "small key B"),
            PathTo(G(Frostpeak.Below, 2, 3.5f, 2.6f), 600, 0.15f),
            WalkTo(G(Frostpeak.Below, 2, 3.5f, 1.5f), 120, 0.3f),
            Until(a => W(a).CurrentRoom == new Point(0, 2) && !a.Play.Fading && P(a).State == Player.St.Normal, 240, "up into the hookshot room"),

            Note("== Hookshot across the chasm"),
            PathTo(G(0, 2, 14.5f, 6f), 900, 0.3f),
            PathTo(G(1, 2, 5.5f, 6.5f), 900, 0.1f),
            Hook(North),
            Check(a => P(a).Pos.Y < G(1, 2, 0, 3f).Y, "pulled across the chasm"),
            Shot("q_pulled"),
            PathTo(G(1, 2, 8f, 0.5f), 400, 0.3f),
            PathTo(G(1, 1, 8f, 9f), 400, 0.3f),
            Fight(),

            Note("== Island heart container"),
            PathTo(G(1, 1, 1.5f, 6f), 600, 0.3f),
            PathTo(G(0, 1, 11.5f, 5.5f), 600, 0.08f),
            Fight(), // the ice bats would otherwise catch the chain mid-flight
            PathTo(G(0, 1, 11.5f, 5.5f), 600, 0.08f),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Life >= 0)) pk.Dead = true; }), // a dropped gem in the way would be reeled in instead
            Hook(West),
            Check(a => P(a).Pos.X < G(0, 1, 6f, 0).X, "pulled onto the island"),
            Fight(),
            OpenChest(G(0, 1, 2.5f, 5.6f), North),
            Check(a => a.Save.MaxHp == 12, "heart container: 6 hearts"),
            PathTo(G(0, 1, 5.5f, 6.5f), 400, 0.08f),
            Hook(East),
            Check(a => P(a).Pos.X > G(0, 1, 10.5f, 0).X, "pulled back from the island"),

            Note("== Big key"),
            PathTo(G(0, 1, 14.5f, 6f), 400, 0.3f),
            PathTo(G(1, 1, 14.4f, 6f), 600, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:i_lockB"), "locked door B opened"),
            PathTo(G(2, 1, 1.5f, 6f), 400, 0.3f),
            Fight(),
            PathTo(G(2, 1, 3f, 3.5f), 600, 0.2f),
            Teleport(G(2, 1, 3.55f, 3.5f).X, G(2, 1, 3.55f, 3.5f).Y, East),
            Push(new Vector2(1, 0), 1),
            Wait(40),
            Teleport(G(2, 1, 10.5f, 2.45f).X, G(2, 1, 10.5f, 2.45f).Y, South),
            Push(new Vector2(0, 1), 1),
            Wait(40),
            Check(a => a.Save.Has("switch:i_swB"), "big key switch"),
            OpenChest(G(2, 1, 5f, 8.6f), North),
            Check(a => a.Save.HasBigKey("icetemple"), "got the big key"),

            Note("== Shiverclaw"),
            PathTo(G(2, 1, 1f, 6f), 600, 0.3f),
            PathTo(G(1, 1, 8f, 1.7f), 600, 0.1f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:i_boss"), "boss door opened"),
            PathTo(G(1, 0, 8f, 10f), 600, 0.3f),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => W(a).All<Crab>().Any(g => g.State == Crab.S.Scuttle), 300, "crab wakes"),
            Shot("q_crab"),
            new CrabStep(),
            Wait(30),
            Shot("q_crab_down"),
            Check(a => a.Save.Has("crab_defeated"), "Shiverclaw defeated"),
            Do(a => { foreach (var pk in W(a).All<Pickup>().Where(k => k.Kind == ItemKind.HeartContainer)) P(a).Pos = pk.Pos + new Vector2(-1.2f, 0); }),
            Wait(90),
            Move(new Vector2(1, 0), 30),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == 14, 600, "crab heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Snowheart); if (st != null) P(a).Pos = st.Pos + new Vector2(0, MathF.Min(1.6f, 10.6f - st.Pos.Y)); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "snowheart text"),
            Wait(30),
            Shot("q_snowheart"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "chapter two ending"),
            Wait(60 * 16),
            Shot("q_chapter2_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter three begins"),
            Wait(40),
            Shot("q_chapter3_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 3 && SaveData.Read()?.Has("chapter2_done") == true, "chapter three saved"),
        };
        return s;
    }
}
