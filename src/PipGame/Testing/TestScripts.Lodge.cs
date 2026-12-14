using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The lodge script: Frostpeak Pass grown to the east. Hoarfrost Lodge and the snow hares, the snow wolves
/// hunting in pairs (circling on opposite sides, a feint and a lunge, the shield, a blow that breaks their
/// rhythm, the one left hunting alone), Flurry the leveret led home (hiding from a wolf on the way), the
/// cable car freed by the Gale Fan, and the Upper Slopes: the Floe Tarn crossed with the Jump Feather and
/// the cornice blown out of the gully. Also no way on foot to anything that needs an item.
/// </summary>
public static partial class TestScripts
{
    private static IEnumerable<SnowWolf> Wolves(PipApp a) => W(a).All<SnowWolf>().Where(x => !x.Dead);
    private static Leveret Flurry(PipApp a) => W(a).All<Leveret>().FirstOrDefault();

    /// <summary>Every tile Pip can walk to with no items (as <see cref="WalkReach"/>), also stopped by the cable car's bar.</summary>
    private static HashSet<Point> FrostReach(GameWorld w, Vector2 from)
    {
        var bars = w.All<CableCar>().Where(c => c.Solid).Select(c => new Point((int)c.Pos.X, (int)c.Pos.Y)).ToHashSet();
        var all = WalkReach(w, from);
        if (bars.Count == 0) return all;
        // walk again, this time not through the bar
        var m = w.Map;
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
                if (!all.Contains(n) || seen.Contains(n) || bars.Contains(n)) continue;
                seen.Add(n);
                q.Enqueue(n);
            }
        }
        return seen;
    }

    /// <summary>Fights the snow wolves near Pip: shield up to a wolf that crouches to spring, the sword on one that's sprawled or close.</summary>
    private sealed class WolfFightStep : Step
    {
        public int Timeout = 3600;
        public float Within = 14;
        public int Blocks;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var p = P(a);
            a.Save.Hp = a.Save.MaxHp;
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Shield] = false;
            var wolves = Wolves(a).Where(x => Vector2.Distance(x.Pos, p.Pos) < Within).ToList();
            if (wolves.Count == 0) { a.Input.ScriptMove = Vector2.Zero; t.Log($"ok: the wolves are beaten after {f} frames ({Blocks} lunge(s) met by the shield)"); return true; }
            if (f >= Timeout)
            {
                t.Fail($"Could not beat the wolves: {string.Join(", ", wolves.Select(x => $"{x.State} at {x.Pos} hp {x.Hp}"))}");
                a.Input.ScriptMove = Vector2.Zero;
                return true;
            }
            if (a.Play.HasDialogue) { a.Input.ScriptMove = Vector2.Zero; a.Input.ScriptButtons[(int)Btn.Confirm] = f % 4 < 2; return false; }
            Blocks = W(a).All<SnowWolf>().Sum(x => x.Blocks);
            var springing = wolves.FirstOrDefault(x => x.State is SnowWolf.S.Crouch or SnowWolf.S.Lunge && Vector2.Distance(x.Pos, p.Pos) < 6);
            if (springing != null && p.State == Player.St.Normal)
            {
                // meet the spring with the shield
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(springing.Pos - p.Pos);
                a.Input.ScriptButtons[(int)Btn.Shield] = true;
                return false;
            }
            var target = wolves.OrderBy(x => x.State == SnowWolf.S.Dazed ? 0 : 1).ThenBy(x => Vector2.Distance(x.Pos, p.Pos)).First();
            var to = target.Pos - p.Pos;
            float dist = to.Length();
            if (dist < 1.3f)
            {
                a.Input.ScriptMove = Vector2.Zero;
                p.Facing = Entity.AngleOf(to);
                a.Input.ScriptButtons[(int)Btn.Sword] = f % 16 < 2;
            }
            else a.Input.ScriptMove = Vector2.Normalize(to);
            return false;
        }
    }

    private static List<Step> LodgeTour()
    {
        SnowWolf lead = null, other = null;
        float widest = 0;
        bool feintWithCrouch = false;
        int gems = 0;
        var fight = new WolfFightStep();
        return new List<Step>
        {
            Wait(30),
            Chapter2Start("frostpeak", Frostpeak.EntryPos, East),
            Wait(40),
            Check(a => W(a).Map.W == Lodge.FrostW && W(a).Map.H == Lodge.FrostH, "Frostpeak Pass has grown to 68 by 40"),
            Check(a => W(a).Map.Warps.Any(w => w.TargetMap == "overworld" && w.Area.X == 0 && w.Area.Y == 28) && W(a).Map.Warps.Any(w => w.TargetMap == "upperslopes"),
                "the way back to the meadow is where it always was, and the cable car leads to the Upper Slopes"),

            // ---------------- nothing new on foot but the lodge's own ground
            Note("== on foot in chapter two"),
            Check(a =>
            {
                var reach = FrostReach(W(a), Frostpeak.EntryPos);
                bool lodge = reach.Contains(new Point(52, 24)), woods = reach.Contains(new Point(63, 34)), wheel = reach.Contains(new Point(57, 18));
                bool car = reach.Contains(Lodge.CarTile), spring = reach.Contains(new Point(28, 17)), crack = reach.Contains(new Point(29, 33)), ledge = reach.Contains(new Point(5, 10));
                Console.WriteLine($"[lodge] on foot: {reach.Count} tiles; lodge {lodge}, the wolves' woods {woods}, the wind wheel {wheel}; the car {car}, the spring rock {spring}, the crack {crack}, Pell's ledge {ledge}");
                return lodge && woods && wheel && !car && !spring && !crack && !ledge;
            }, "the lodge, the woods and the wind wheel are a walk away; the car, the warm spring's rock, the crack and Pell's ledge are not"),
            Do(a =>
            {
                // an older save saw the smaller pass: 11 blocks by 10, the old south-east corner seen
                var old = new char[11 * 10];
                Array.Fill(old, '0');
                old[9 * 11 + 10] = '1';
                a.Save.Explored["frostpeak"] = new string(old);
            }),
            Check(a =>
            {
                int bw = (Lodge.FrostW + 3) / 4;
                return a.Save.IsExplored("frostpeak", 10, 9, bw) && !a.Save.IsExplored("frostpeak", 11, 9, bw) && a.Save.Explored["frostpeak"].Length % bw == 0;
            }, "the map page keeps what an older save had seen of the smaller pass"),

            // ---------------- Hoarfrost Lodge
            Note("== Hoarfrost Lodge"),
            Teleport(52.5f, 25.6f, North), Wait(40),
            Shot("l_lodge"),
            Check(a => W(a).All<Npc>().Count(n => n.Name is "Juniper" or "Old Fennel" or "Birch") == 3 && Flurry(a)?.State == Leveret.S.Lost, "Juniper, Old Fennel and Birch are here, and Flurry is lost"),
            TalkTo("Juniper", a => a.Save.Has(Lodge.LeveretStart) && !a.Play.HasDialogue, "Juniper asks Pip to find Flurry"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Lost Leveret" && !q.Done), "the errand is in the quest log"),
            TalkTo("Old Fennel", a => !a.Play.HasDialogue, "Old Fennel in the hot spring"),
            Teleport(57.5f, 26.4f, North), Wait(10), Shot("l_springs"),

            // ---------------- the cable car, barred while its wheel is frozen
            Note("== the cable car, stuck"),
            Teleport(60.5f, 17.5f, North), Wait(20),
            TalkTo("Birch", a => !a.Play.HasDialogue, "Birch at the station"),
            Teleport(60.5f, 16.5f, North), Wait(5),
            Do(a => a.Input.ScriptMove = new Vector2(0, -1)), Wait(60), Do(a => a.Input.ScriptMove = Vector2.Zero),
            Check(a => W(a).Map.Name == "frostpeak" && P(a).Pos.Y > Lodge.StationMouth.Y + 0.5f, "the bar keeps Pip off the platform"),
            Shot("l_station_stuck"),

            // ---------------- the wolves: a hunting pair
            Note("== the snow wolves"),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => e is not SnowWolf).ToList()) e.Dead = true; }),
            Check(a => Wolves(a).Count() == 2 && Wolves(a).All(x => x.Partner != null && x.State == SnowWolf.S.Roam), "a pair of wolves roams the woods"),
            Teleport(57.5f, 30.5f, South), Wait(10),
            KeepHeroAlive(true),
            Do(a => a.Input.ScriptMove = new Vector2(0.4f, 1)), Wait(30), Do(a => a.Input.ScriptMove = Vector2.Zero),
            Until(a => Wolves(a).All(x => x.State != SnowWolf.S.Roam), 400, "both wolves have seen Pip"),
            Until(a =>
            {
                var ws = Wolves(a).ToList();
                if (ws.Count == 2)
                {
                    var d0 = ws[0].Pos - P(a).Pos; var d1 = ws[1].Pos - P(a).Pos;
                    if (d0.LengthSquared() > 1 && d1.LengthSquared() > 1)
                        widest = MathF.Max(widest, MathF.Acos(MathHelper.Clamp(Vector2.Dot(Vector2.Normalize(d0), Vector2.Normalize(d1)), -1, 1)));
                    if (ws.Any(x => x.State == SnowWolf.S.Feint) && ws.Any(x => x.State == SnowWolf.S.Crouch)) feintWithCrouch = true;
                }
                return feintWithCrouch && widest > 2.4f;
            }, 900, "the pair circle Pip on opposite sides, and one feints while the other crouches to spring"),
            Do(a => Console.WriteLine($"[lodge] widest angle between the wolves round Pip: {MathHelper.ToDegrees(widest):0} degrees")),
            Shot("l_wolves_round"),
            Until(a => Wolves(a).Any(x => x.State == SnowWolf.S.Crouch), 600, "a wolf crouches to spring"),
            Shot("l_wolf_crouch"),
            Do(a =>
            {
                lead = Wolves(a).First(x => x.State == SnowWolf.S.Crouch);
                other = Wolves(a).First(x => x != lead);
                lead.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = lead.Pos + new Vector2(0, -1) });
            }),
            Wait(2),
            Check(a => lead.State == SnowWolf.S.Regroup && other.State == SnowWolf.S.Regroup, "a blow on the crouching wolf throws both off their stride"),
            Until(a => Wolves(a).Any(x => x.State == SnowWolf.S.Crouch), 900, "they come round again"),
            Do(a =>
            {
                var w = Wolves(a).First(x => x.State == SnowWolf.S.Crouch);
                P(a).Facing = Entity.AngleOf(w.Pos - P(a).Pos);
                a.Input.ScriptButtons[(int)Btn.Shield] = true;
                lead = w;
            }),
            Until(a => lead.State != SnowWolf.S.Crouch && lead.State != SnowWolf.S.Lunge, 200, "the lunge ends"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = false),
            Check(a => lead.Blocks == 1 && lead.State == SnowWolf.S.Dazed, "a lunge met by the shield leaves the wolf sprawled and dazed"),
            Drawn(2), Shot("l_wolf_dazed"),
            Do(a => { other = Wolves(a).First(x => x != lead); lead.TakeHit(new Hit { Damage = 99, Kind = HitKind.Sword, From = lead.Pos + new Vector2(0, -1) }); }),
            Check(a => lead.Dead && other.Partner == null && other.Lead, "with its partner gone, the other wolf hunts alone"),
            Until(a => other.State == SnowWolf.S.Lunge || other.Dead, 900, "the lone wolf springs, with no feint"),
            Do(a => { other.Dead = true; }),
            KeepHeroAlive(false),

            // ---------------- Flurry: found, followed, hiding from a wolf, home
            Note("== Flurry"),
            Do(a => P(a).Pos = Lodge.FlurryLostPos + new Vector2(-1, 0)), Wait(5),
            Do(a => { P(a).Facing = East; P(a).StopMomentum(); }),
            Shot("l_flurry_lost"),
            Press(Btn.Interact), Wait(10),
            AdvanceUntil(a => Flurry(a).State == Leveret.S.Follow && !a.Play.HasDialogue, 600, "Flurry follows Pip"),
            PathTo(new Vector2(57.5f, 31.5f), 900, 0.4f),
            Check(a => Vector2.Distance(Flurry(a).Pos, P(a).Pos) < 3.5f, "she keeps up along the trail"),
            Shot("l_flurry_follows"),
            Do(a => W(a).Add(new SnowWolf(Flurry(a).Pos + new Vector2(3.5f, 0)))),
            Wait(10),
            Check(a => Flurry(a).State == Leveret.S.Hide, "a wolf comes near: she hides in the snow"),
            Drawn(2), Shot("l_flurry_hides"),
            Do(a => { foreach (var x in W(a).All<SnowWolf>()) x.Dead = true; }),
            Wait(10),
            Check(a => Flurry(a).State == Leveret.S.Follow, "it's gone: she comes on again"),
            PathTo(new Vector2(52.5f, 25.0f), 1200, 0.4f),
            Until(a => a.Save.Has(Lodge.LeveretHome), 300, "Flurry is home"),
            Until(a => Vector2.Distance(Flurry(a).Pos, Lodge.FlurryHomePos) < 0.2f, 300, "and hops to her place by the door"),
            Drawn(2), Shot("l_flurry_home"),
            Do(a => gems = a.Save.Gems),
            TalkTo("Juniper", a => a.Save.Has(Lodge.LeveretDone) && !a.Play.HasDialogue, "Juniper's thanks"),
            Check(a => a.Save.Gems == Math.Min(999, gems + 50) && Quests.Log(a.Save).Any(q => q.Title == "The Lost Leveret" && q.Done), "fifty gems, and the errand is done"),
            Until(a => P(a).State == Player.St.Normal && !a.Play.HasDialogue, 200, "done holding up the gems"),
            Until(a => !a.Play.TalkBlocked(W(a).All<Npc>().First(n => n.Name == "Juniper")), 200, "a moment after the last talk"),
            Do(a => a.Save.Hp = 2),
            TalkTo("Juniper", a => !a.Play.HasDialogue, "a warm by the stove"),
            Check(a => a.Save.Hp == a.Save.MaxHp, "Juniper's stove heals Pip to full"),
            Do(a => a.Play.WarpTo("frostpeak", new Vector2(52.5f, 25.6f), North)), Wait(80),
            Check(a => Flurry(a)?.State == Leveret.S.Home && Vector2.Distance(Flurry(a).Pos, Lodge.FlurryHomePos) < 0.2f, "she's still home after a reload"),

            // ---------------- the Gale Fan frees the wheel, and the car comes down
            Note("== the cable car"),
            Do(a => { a.Save.HasFan = true; a.Save.HasFeather = true; a.Save.Set("got:galestone"); }),
            Teleport(57.5f, 19.4f, North), Wait(20),
            Equip("fan"), Face(North), Press(Btn.Item), Wait(30),
            Check(a => a.Save.Has(CableCar.Flag), "a gust frees the frozen wheel"),
            Wait(40), Shot("l_car_coming"),
            Until(a => W(a).All<CableCar>().All(c => c.Arrived && !c.Solid), 400, "the car glides down into the station and the bar lifts"),
            Shot("l_car_down"),
            PathTo(new Vector2(60.5f, 15.2f), 300, 0.2f),
            WalkInto(new Vector2(0, -1), a => W(a).Map.Name == "upperslopes", 300, "aboard the car, up to the Upper Slopes"),
            Wait(70),
            Check(a => Vector2.Distance(P(a).Pos, Lodge.SlopesArrival) < 0.8f && W(a).Map.DisplayName == "The Upper Slopes", "on the Upper Slopes"),
            Shot("l_slopes"),
            Press(Btn.Inventory), Wait(10),
            Until(a => { if (a.Play.OpenPackPage != "map") a.Input.ScriptButtons[(int)Btn.Right] = !a.Input.ScriptButtons[(int)Btn.Right]; return a.Play.OpenPackPage == "map"; }, 120, "the map page"),
            Check(a => a.Play.MapPageLand().Name == "frostpeak" && a.Play.MapPagePip(a.Play.MapPageLand()) is { } p && p.X > 59 && p.X < 62 && p.Y < 15, "the map page shows the pass, with Pip at the cable car"),
            Drawn(2), Shot("l_map_page"),
            Press(Btn.Inventory), Wait(10),

            // ---------------- the wolves up here, then the tarn and the gully
            Note("== the Upper Slopes"),
            Check(a => Wolves(a).Count() == 2, "another pair of wolves"),
            Teleport(24.5f, 17.5f, North), Wait(10),
            KeepHeroAlive(true),
            fight,
            KeepHeroAlive(false),
            Do(a => { foreach (var e in W(a).All<Enemy>().ToList()) e.Dead = true; }),
            Note("== the Floe Tarn"),
            Teleport(15.5f, 11.6f, West), Wait(10),
            Hop(new Vector2(-1, 0), "l_floe_hop"),
            Check(a => W(a).TileAt(P(a).Pos) == Tile.Ice, "onto the first floe"),
            Teleport(12.6f, 11.6f, West), Wait(10),
            Hop(new Vector2(-1, 0)),
            Teleport(9.5f, 11.4f, North), Wait(10),
            Hop(new Vector2(0, -1)),
            Teleport(9.4f, 8.5f, West), Wait(10),
            Hop(new Vector2(-1, 0)),
            Check(a => Lodge.TarnIsland.Contains((int)P(a).Pos.X, (int)P(a).Pos.Y), "over the floes to the island"),
            PathTo(new Vector2(6.5f, 8.5f), 200, 0.2f),
            Until(a => a.Save.Has("got:shell_fp_ledge"), 120, "the shell on the island"),
            Shot("l_tarn"),
            Note("== the cornice"),
            Teleport(32.5f, 13.4f, North), Wait(10),
            Shot("l_cornice"),
            Equip("fan"), Face(North), Press(Btn.Item), Wait(40),
            Check(a => a.Save.Has("leaves:fp_cornice"), "a gust blows the cornice out of the gully"),
            PathTo(new Vector2(32.5f, 5.5f), 400, 0.2f),
            Until(a => a.Save.Has("got:shell_fp_corner"), 120, "the shell in the hollow"),
            Shot("l_hollow"),
            Note("== back down"),
            PathTo(new Vector2(20.5f, 5.7f), 900, 0.2f),
            WalkInto(new Vector2(0, -1), a => W(a).Map.Name == "frostpeak", 300, "aboard the car, down to the lodge"),
            Wait(70),
            Check(a => Vector2.Distance(P(a).Pos, Lodge.StationExitPos) < 0.8f, "back at the bottom station"),
            Shot("l_back_down"),
        };
    }
}
