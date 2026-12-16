using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The farm script: Whisperwind Meadow grown to the east and south. Bramble Farm (the badgers, the moles
/// and Burdock's errand, the windmill's shell, the pool under the hill), the copse, the Old Orchard and its
/// heart piece across the brook, and the map page keeping what an older save had seen of the smaller meadow.
/// </summary>
public static partial class TestScripts
{
    private static IEnumerable<FieldMole> FieldMoles(PipApp a) => W(a).All<FieldMole>().Where(m => m.Field == Farm.TurnipField);

    /// <summary>Stands in the turnip field and swipes at each mole as it comes up, until the field is clear.</summary>
    private static Step WhackMoles(int timeout) => new WhackMolesStep { Timeout = timeout };

    private sealed class WhackMolesStep : Step
    {
        public int Timeout;
        public bool Strayed; // a mole was ever seen outside its field

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var p = P(a);
            a.Save.Hp = a.Save.MaxHp;
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            var moles = FieldMoles(a).ToList();
            foreach (var m in moles)
                if (!Farm.TurnipField.Contains((int)MathF.Floor(m.Pos.X), (int)MathF.Floor(m.Pos.Y)) && !Strayed)
                {
                    Strayed = true;
                    t.Fail($"a mole left its field: {m.Pos}");
                }
            if (moles.Count == 0) { a.Input.ScriptMove = Vector2.Zero; t.Log($"ok: the field is clear after {f} frames"); return true; }
            if (f >= Timeout)
            {
                t.Fail($"Could not clear the turnip field: {string.Join(", ", moles.Select(m => $"{m.State} at {m.Pos} hp {m.Hp}"))}");
                a.Input.ScriptMove = Vector2.Zero;
                return true;
            }
            if (a.Play.HasDialogue) { a.Input.ScriptMove = Vector2.Zero; a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            var up = moles.Where(m => m.Surfaced).OrderBy(m => Vector2.Distance(m.Pos, p.Pos)).FirstOrDefault();
            if (up == null)
            {
                // nothing to hit: amble about the middle of the field so they come up
                var home = new Vector2(Farm.TurnipField.Center.X + MathF.Sin(f * 0.01f) * 3, Farm.TurnipField.Center.Y - 0.5f);
                var d = home - p.Pos;
                a.Input.ScriptMove = d.Length() > 0.3f ? Vector2.Normalize(d) * 0.6f : Vector2.Zero;
                return false;
            }
            var to = up.Pos - p.Pos;
            float dist = to.Length();
            if (dist < 1.4f)
            {
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(to);
                a.Input.ScriptButtons[(int)Btn.Sword] = f % 12 < 2;
            }
            else a.Input.ScriptMove = Vector2.Normalize(to);
            return false;
        }
    }

    /// <summary>
    /// Every tile Pip can walk to from a spot with no items but the sword: round water, trees and
    /// rock, and stopped by an ice wall or a cracked boulder. For checking the new ground opens no
    /// way round a barrier the story puts in Pip's path.
    /// </summary>
    private static HashSet<Point> WalkReach(GameWorld w, Vector2 from)
    {
        var m = w.Map;
        var wall = new HashSet<Point>();
        foreach (var e in w.Entities.Where(e => !e.Dead && e is IceBarrier or CrackedWall))
        {
            var h = e.CollHalf;
            for (int y = (int)MathF.Floor(e.Pos.Y - h.Y); y <= (int)MathF.Floor(e.Pos.Y + h.Y - 0.01f); y++)
                for (int x = (int)MathF.Floor(e.Pos.X - h.X); x <= (int)MathF.Floor(e.Pos.X + h.X - 0.01f); x++)
                    wall.Add(new Point(x, y));
        }
        var start = new Point((int)from.X, (int)from.Y);
        var seen = new HashSet<Point> { start };
        var q = new Queue<Point>();
        q.Enqueue(start);
        while (q.Count > 0)
        {
            var p = q.Dequeue();
            foreach (var d in new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) })
            {
                var n = new Point(p.X + d.X, p.Y + d.Y);
                if (n.X < 0 || n.Y < 0 || n.X >= m.W || n.Y >= m.H || seen.Contains(n) || wall.Contains(n)) continue;
                var t = m[n.X, n.Y];
                if (Map.IsSolid(t) || Map.IsHole(t)) continue;
                seen.Add(n);
                q.Enqueue(n);
            }
        }
        return seen;
    }

    private static bool Reaches(HashSet<Point> reach, GameWorld w, string target) =>
        w.Map.Warps.Where(x => x.TargetMap == target).Any(x => Enumerable.Range(x.Area.X, x.Area.Width).Any(px => Enumerable.Range(x.Area.Y, x.Area.Height).Any(py => reach.Contains(new Point(px, py)))));

    private static List<Step> FarmTour()
    {
        FieldMole held = null;
        int gems = 0;
        return new List<Step>
        {
            Wait(30),
            // ---------------- the new ground opens no way round chapter one's barriers
            Note("== no way round the ice wall, the west rockfall or the flooded ford"),
            Do(a =>
            {
                a.Save = new SaveData { HasSword = true, HasShield = true, MaxHp = 6, Hp = 6, Chapter = 1 };
                a.Scene = a.Play;
                a.Play.Begin("overworld", Maps.NewGameStart, North, false);
            }),
            Wait(30),
            Check(a =>
            {
                var reach = WalkReach(W(a), Maps.NewGameStart);
                bool frost = Reaches(reach, W(a), "frostpeak"), moss = Reaches(reach, W(a), "mossbrook"), cinder = Reaches(reach, W(a), "cinder");
                Console.WriteLine($"[farm] chapter one on foot: {reach.Count} tiles, Frostpeak {frost}, Mossbrook {moss}, Cinder Peak {cinder}, the farm {reach.Contains(new Point(56, 33))}, the orchard {Reaches(reach, W(a), "orchard")}");
                return !frost && !moss && !cinder && reach.Contains(new Point(56, 33)) && Reaches(reach, W(a), "orchard");
            }, "in chapter one the farm and orchard can be walked to, but not Frostpeak past the ice, Cinder Peak past the rockfall or Mossbrook past the ford"),
            Teleport(4.5f, 26f, -MathHelper.PiOver2),
            Wait(20),
            Shot("f_west_rockfall"),
            Chapter3Start("overworld", Maps.NewGameStart, North),
            Wait(30),
            Check(a => W(a).Map.W == Maps.MeadowW && W(a).Map.H == Maps.MeadowH, "the meadow has grown to 68 by 56"),
            Check(a => W(a).Map.Warps.Any(w => w.TargetMap == "frostpeak" && w.Area.X == 47)
                && W(a).Map.Warps.Any(w => w.TargetMap == "mossbrook" && w.Area.Y == Maps.MeadowH - 1)
                && W(a).Map.Warps.Any(w => w.TargetMap == "orchard"), "the Frostpeak trail ends where it always did, the Mossbrook road runs to the new south edge, and a trail leads to the orchard"),

            // ---------------- an older save's map page keeps what it saw of the smaller meadow
            Note("== the map page after the meadow grew"),
            Do(a =>
            {
                var old = new char[12 * 11];
                Array.Fill(old, '0');
                old[3 * 12 + 2] = '1';  // block (2,3)
                old[10 * 12 + 11] = '1'; // block (11,10), the old south-east corner
                a.Save.Explored["overworld"] = new string(old);
            }),
            Check(a =>
            {
                int bw = (Maps.MeadowW + 3) / 4;
                return a.Save.IsExplored("overworld", 2, 3, bw) && a.Save.IsExplored("overworld", 11, 10, bw) && !a.Save.IsExplored("overworld", 3, 2, bw)
                    && !a.Save.IsExplored("overworld", 12, 10, bw) && a.Save.Explored["overworld"].Length % bw == 0;
            }, "blocks seen in the old meadow keep their places on the bigger map"),
            Wait(10),
            Check(a => a.Save.IsExplored("overworld", (int)(Maps.NewGameStart.X / 4), (int)(Maps.NewGameStart.Y / 4), (Maps.MeadowW + 3) / 4)
                && a.Save.Explored["overworld"].Length == ((Maps.MeadowW + 3) / 4) * ((Maps.MeadowH + 3) / 4), "and the page fills in over the whole new meadow"),

            // ---------------- the farm, and the badgers
            Note("== Bramble Farm"),
            Teleport(56.5f, 33.5f, South), Wait(60),
            Shot("f_farm"),
            Check(a => W(a).All<Npc>().Count(n => n.Name is "Burdock" or "Marigold" or "Tansy") == 3, "the three badgers are at home"),
            TalkTo("Marigold", a => !a.Play.HasDialogue, "Marigold says hello"),
            Teleport(52.5f, 30.8f, North), Wait(20), Shot("f_yard"),

            // ---------------- the moles
            Note("== the moles"),
            Check(a => FieldMoles(a).Count() == 4 && FieldMoles(a).All(m => m.Underground), "four moles, all down in their tunnels"),
            Do(a => { held = FieldMoles(a).First(); }),
            Check(a => !held.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = held.Pos + new Vector2(1, 0) }) && held.Hp == 2, "the sword can't reach a mole underground"),
            Do(a => Bomb.Blast(W(a), held.Pos, null)),
            Check(a => held.State == FieldMole.S.Dazed && held.Surfaced && held.Hp == 2, "a blast on its tunnel brings it up dazed and unhurt"),
            Do(a => { P(a).Pos = held.Pos + new Vector2(0, -1.0f); P(a).Facing = South; P(a).StopMomentum(); }),
            Wait(25), Shot("f_mole_dazed"),
            Press(Btn.Sword), Wait(20),
            Check(a => held.Hp == 1, "and then the sword lands"),
            Do(a => { P(a).Pos = new Vector2(38.5f, 44.6f); P(a).Facing = South; P(a).StopMomentum(); }),
            Until(a => held.Underground, 300, "the struck mole ducks back down"),
            Wait(240),
            Check(a => FieldMoles(a).All(m => m.Underground) && !W(a).All<EnemyShot>().Any(), "moles leave Pip alone on the track outside their fence"),

            TalkTo("Burdock", a => a.Save.Has(Farm.MolesStart) && !a.Play.HasDialogue, "Burdock asks Pip to clear the moles"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "Moles in the Turnips" && !q.Done), "the errand is in the quest log"),
            PathTo(new Vector2(37.9f, 48.6f), 400, 0.3f),
            KeepHeroAlive(true),
            Until(a => W(a).All<EnemyShot>().Any(s => s.K == EnemyShot.Kind.Clod), 600, "a mole comes up and throws a clod"),
            Do(a => { var m = FieldMoles(a).FirstOrDefault(x => x.Surfaced); if (m != null) Console.WriteLine($"[farm] a mole up at {m.Pos}, {Vector2.Distance(m.Pos, P(a).Pos):0.0} from Pip"); }),
            Shot("f_mole_throws"),
            WhackMoles(5400),
            KeepHeroAlive(false),
            Until(a => a.Save.Has(Farm.MolesCleared), 120, "the field counts as clear"),
            Until(a => P(a).State == Player.St.Normal && !W(a).All<EnemyShot>().Any(), 180, "Pip on his feet, no clods in the air"),
            Do(a => gems = a.Save.Gems),
            TalkTo("Burdock", a => a.Save.Has(Farm.MolesDone) && !a.Play.HasDialogue, "Burdock's reward"),
            Check(a => a.Save.Gems == Math.Min(999, gems + 50) && Quests.Log(a.Save).Any(q => q.Title == "Moles in the Turnips" && q.Done), "fifty gems, and the errand is done"),
            Do(a => a.Play.WarpTo("overworld", new Vector2(38.5f, 44.6f), South)), Wait(70),
            Check(a => !FieldMoles(a).Any(), "the moles stay gone"),

            // ---------------- the windmill (Gale Fan) and the pool under the hill (Flippers)
            Note("== the windmill and the mill race"),
            Do(a => { a.Save.HasFan = true; a.Save.HasFlippers = true; }),
            Teleport(62.5f, 40.8f, North), Wait(30),
            Check(a => !W(a).All<Pickup>().Any(p => p.Id == "shell_ow_gap"), "no shell by the mill while its sails are stuck"),
            Equip("fan"), Face(North), Press(Btn.Item), Wait(40),
            Check(a => a.Save.Has("pinwheel:ow_mill") && (W(a).All<Pickup>().Any(p => p.Id == "shell_ow_gap") || a.Save.Has("got:shell_ow_gap")), "a gust turns the windmill and a shell drops out"),
            Shot("f_mill"),
            PathTo(Farm.MillShellPos, 200, 0.2f),
            Until(a => a.Save.Has("got:shell_ow_gap"), 120, "picked up the windmill's shell"),
            PathTo(new Vector2(Farm.PoolIslet.X + 0.5f, Farm.PoolIslet.Y + 0.5f), 2000, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:hp_deeppond") && !a.Play.HasDialogue, 300, "swam up the mill race to the heart piece under the hill"),
            Shot("f_pool"),

            // ---------------- the copse
            Note("== the copse"),
            Do(a => a.Play.WarpTo("overworld", new Vector2(27f, 47.5f), West)), Wait(70),
            PathTo(new Vector2(6.5f, 48.5f), 900, 0.3f),
            Check(a => W(a).All<Chest>().Any(c => c.Id == "ow_copse"), "a chest in the copse clearing"),
            Shot("f_copse"),

            // ---------------- the Old Orchard
            Note("== the Old Orchard"),
            Teleport(4.5f, 3.9f, West), Wait(10),
            Until(a => { a.Input.ScriptMove = new Vector2(-1, 0); return W(a).Map.Name == "orchard"; }, 300, "the trail leads into the orchard"),
            Do(a => a.Input.ScriptMove = Vector2.Zero), Wait(70),
            Check(a => W(a).Map.DisplayName == "The Old Orchard" && Vector2.Distance(P(a).Pos, Farm.OrchardEntryPos) < 1f, "in the Old Orchard"),
            Shot("f_orchard"),
            Press(Btn.Inventory), Wait(10),
            Until(a => { if (a.Play.OpenPackPage != "map") a.Input.ScriptButtons[(int)Btn.Right] = !a.Input.ScriptButtons[(int)Btn.Right]; return a.Play.OpenPackPage == "map"; }, 120, "the map page"),
            Check(a => a.Play.MapPageLand().Name == "overworld" && a.Play.MapPagePip(a.Play.MapPageLand()) is { } p && p.X < 2 && p.Y < 6, "the map page shows the meadow, with Pip at the orchard trail"),
            Drawn(2), Shot("f_map_page"),
            Press(Btn.Inventory), Wait(10),
            Teleport(19.5f, 8.6f, North), Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 4.6f, "hooked across the brook"),
            PathTo(new Vector2(21.5f, 3.5f), 200, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:hp_pond") && !a.Play.HasDialogue, 400, "the orchard's heart piece"),
            PathTo(new Vector2(22.5f, 3.4f), 200, 0.1f),
            HookTo(South, a => P(a).Pos.Y > 7.5f, "hooked back over the brook"),
            Shot("f_brook"),
            Teleport(Farm.OrchardW - 3.5f, 12.9f, East), Wait(10),
            Until(a => { a.Input.ScriptMove = new Vector2(1, 0); return W(a).Map.Name == "overworld"; }, 300, "back out to the meadow"),
            Do(a => a.Input.ScriptMove = Vector2.Zero), Wait(70),
            Check(a => Vector2.Distance(P(a).Pos, Maps.OrchardTrailPos) < 1f, "back at the meadow end of the trail"),
        };
    }
}
