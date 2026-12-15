using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The mine script: Cinder Peak grown to the south. The lower camp and Dagny's crew, the rock crawlers (their
/// armour turns the sword; a roll met by the shield, a second wall or the hookshot leaves one on its back),
/// Dagny's mine (the carts, the points lever, the lava lake), Rubble freed from the cave-in with a bomb and
/// Dagny's thanks, and the two shells moved down here: the ash nook (the Gale Fan) and the hot pool's islet
/// (the Flippers). Also no way on foot to anything that needs an item.
/// </summary>
public static partial class TestScripts
{
    private static RockCrawler Crawler(PipApp a) => W(a).All<RockCrawler>().Where(c => !c.Dead).OrderBy(c => Vector2.Distance(c.Pos, P(a).Pos)).FirstOrDefault();
    private static MineCart Cart(PipApp a) => W(a).All<MineCart>().Where(c => W(a).Map.RoomOf(c.Pos) == W(a).CurrentRoom).FirstOrDefault();

    /// <summary>Stands Pip a distance from something, on a clear straight line to it, facing it.</summary>
    private static Step StandOff(Func<PipApp, Entity> of, float dist) => Do(a =>
    {
        var w = W(a);
        var e = of(a);
        foreach (var d in new[] { new Vector2(0, -1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1) })
        {
            var at = e.Pos + d * dist;
            bool clear = true;
            for (float k = 0; k <= dist; k += 0.25f)
            {
                var t = w.TileAt(e.Pos + d * k);
                if (Map.IsSolid(t) || Map.IsHole(t)) clear = false;
            }
            if (!clear || w.BoxBlocked(at, 0.3f, P(a))) continue;
            P(a).Pos = at;
            P(a).Facing = Entity.AngleOf(-d);
            P(a).StopMomentum();
            return;
        }
        Console.WriteLine($"[mine] no clear spot {dist} from {e.Pos}");
    });

    /// <summary>Climbs into the cart in this room from beside it and rides it to the end of the line.</summary>
    private static Step Ride(Func<PipApp, bool> arrived, string what) => new Lambda2(new Step[]
    {
        Do(a =>
        {
            var w = W(a);
            var cart = Cart(a);
            foreach (var d in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, -1) })
            {
                var at = cart.Pos + d * 0.95f;
                var t = w.TileAt(at);
                if (Map.IsSolid(t) || Map.IsHole(t) || w.BoxBlocked(at, 0.3f, P(a))) continue;
                P(a).Pos = at;
                P(a).Facing = Entity.AngleOf(-d);
                P(a).StopMomentum();
                return;
            }
        }),
        Wait(4),
        Press(Btn.Interact),
        Until(a => P(a).State == Player.St.Ride, 30, "Pip climbs into the cart"),
        Until(a => P(a).State == Player.St.Normal, 600, "the cart reaches the end of the line"),
        Wait(10),
        Check(arrived, what),
    });

    private static List<Step> MineTour()
    {
        RockCrawler cr = null;
        int gems = 0;
        PointsLever lever = null;
        bool At(PipApp a, int cx, int x0, int y0, int x1, int y1) { var p = P(a).Pos; int x = (int)MathF.Floor(p.X) - cx * Map.RoomW, y = (int)MathF.Floor(p.Y); return x >= x0 && x <= x1 && y >= y0 && y <= y1; }
        return new List<Step>
        {
            Wait(30),
            Chapter3Start("cinder", Cinder.EntryPos, West),
            Wait(40),
            Check(a => W(a).Map.W == Mine.CinderW && W(a).Map.H == Mine.CinderH, "Cinder Peak has grown to 44 by 56"),
            Check(a => W(a).Map.Warps.Any(w => w.TargetMap == "overworld") && W(a).Map.Warps.Any(w => w.TargetMap == "emberkeep") && W(a).Map.Warps.Any(w => w.TargetMap == "mine"),
                "the ways to the meadow and the keep are where they were, and the headframe leads into the mine"),

            // ---------------- nothing new on foot but the lower camp's own ground
            Note("== on foot in chapter three"),
            Check(a =>
            {
                var w = W(a);
                var reach = WalkReach(w, Cinder.EntryPos);
                bool camp = reach.Contains(new Point(36, 46)), shaft = reach.Contains(Mine.Shaft), crawlers = reach.Contains(new Point(20, 48));
                bool islet = reach.Contains(Mine.Islet), ring = reach.Contains(new Point(24, 33)), pick = reach.Contains(new Point(11, 25));
                // the nook, with its gap choked
                w.Map[Mine.NookGap.X, Mine.NookGap.Y] = Tile.Boulder;
                bool nook = WalkReach(w, Cinder.EntryPos).Contains(new Point(39, 51));
                w.Map[Mine.NookGap.X, Mine.NookGap.Y] = Tile.Ash;
                Console.WriteLine($"[mine] on foot: {reach.Count} tiles; the camp {camp}, the shaft {shaft}, the crawlers' ground {crawlers}; the islet {islet}, the nook {nook}, the lava ring {ring}, the pickaxe island {pick}");
                return camp && shaft && crawlers && !islet && !nook && !ring && !pick;
            }, "the lower camp, the shaft and the crawlers' ground are a walk away; the islet, the ash nook, the lava ring and the pickaxe island are not"),
            Check(a => W(a).All<LeafPile>().Any(l => l.Ash && l.Id == Mine.AshId), "settled ash chokes the nook's gap"),
            Do(a =>
            {
                // an older save saw the smaller peak: 11 blocks by 10, the old south-east corner seen
                var old = new char[11 * 10];
                Array.Fill(old, '0');
                old[9 * 11 + 10] = '1';
                a.Save.Explored["cinder"] = new string(old);
            }),
            Check(a =>
            {
                int bw = (Mine.CinderW + 3) / 4;
                return a.Save.IsExplored("cinder", 10, 9, bw) && !a.Save.IsExplored("cinder", 10, 10, bw) && a.Save.Explored["cinder"].Length % bw == 0;
            }, "the map page keeps what an older save had seen of the smaller peak"),

            // ---------------- the lower camp
            Note("== the lower camp"),
            Teleport(30.5f, 42.5f, South), Wait(40),
            Shot("m_path_down"),
            Check(a => W(a).All<Npc>().Count(n => n.Name is "Flint" or "Cobble") == 2 && !W(a).All<Npc>().Any(n => n.Name == "Rubble"), "Flint and Cobble are here; Rubble isn't"),
            TalkTo("Flint", a => a.Save.Has(Mine.RubbleStart) && !a.Play.HasDialogue, "Flint tells of Rubble and the cave-in"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "Rubble's Cave-in" && !q.Done), "the errand is in the quest log"),
            TalkTo("Cobble", a => !a.Play.HasDialogue, "Cobble at the cook fire"),
            Teleport(28.5f, 46.5f, North), Wait(10), Shot("m_camp"),

            // ---------------- the rock crawlers
            Note("== rock crawlers"),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => e is not RockCrawler).ToList()) e.Dead = true; }),
            Do(a => cr = W(a).All<RockCrawler>().OrderBy(c => Vector2.Distance(c.Pos, new Vector2(20.5f, 49.5f))).First()),
            KeepHeroAlive(true),
            Check(a => { int hp = cr.Hp; cr.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = cr.Pos + new Vector2(0, -1), Source = P(a) }); return cr.Hp == hp && cr.State == RockCrawler.S.Walk; }, "the sword glances off a crawler's plates"),
            StandOff(a => cr, 4.2f), Wait(2),
            Until(a => cr.State == RockCrawler.S.Curl, 600, "the crawler curls up to roll"),
            Drawn(2), Shot("m_crawler_curl"),
            Do(a => { P(a).Facing = Entity.AngleOf(cr.Pos - P(a).Pos); a.Input.ScriptButtons[(int)Btn.Shield] = true; }),
            Until(a => cr.State == RockCrawler.S.Roll, 60, "and rolls"),
            Drawn(1), Shot("m_crawler_roll"),
            Until(a => cr.State is not (RockCrawler.S.Roll or RockCrawler.S.Curl), 200, "the roll ends"),
            Do(a => a.Input.ScriptButtons[(int)Btn.Shield] = false),
            Check(a => cr.Blocked == 1 && cr.OnItsBack, "a roll met by the shield leaves it on its back"),
            Drawn(2), Shot("m_crawler_back"),
            Do(a => { var p = P(a); var d = p.Pos - cr.Pos; d = d.LengthSquared() > 0.01f ? Vector2.Normalize(d) : new Vector2(0, -1); p.Pos = cr.Pos + d * 0.95f; p.Facing = Entity.AngleOf(-d); }),
            Press(Btn.Sword), Wait(20),
            Check(a => cr.Hp < 3, "belly up, the sword hurts it"),
            Do(a => cr = W(a).All<RockCrawler>().Where(c => c != cr).OrderBy(c => Vector2.Distance(c.Pos, new Vector2(28.5f, 51.5f))).First()),
            Do(a => { a.Save.Equipped = "hookshot"; }),
            StandOff(a => cr, 3.2f), Wait(2),
            Do(a => P(a).Facing = Entity.AngleOf(cr.Pos - P(a).Pos)),
            Press(Btn.Item),
            Until(a => cr.Hooked == 1 || cr.State == RockCrawler.S.Roll, 60, "the hookshot reaches the crawler"),
            Check(a => cr.Hooked == 1 && cr.OnItsBack, "the hookshot flips a crawler over"),
            Until(a => cr.State == RockCrawler.S.Walk, 400, "it rights itself after a while"),
            Do(a => { foreach (var c in W(a).All<RockCrawler>()) c.Dead = true; }),
            KeepHeroAlive(false),

            // ---------------- into the mine
            Note("== Dagny's mine"),
            Teleport(25.5f, 44.4f, North), Wait(20),
            Shot("m_headframe"),
            WalkInto(new Vector2(0, -1), a => W(a).Map.Name == "mine", 300, "down the shaft into the mine"),
            Wait(70),
            Check(a => W(a).Map.DisplayName == "Dagny's Mine" && W(a).Map.Rails.Count > 30 && W(a).All<MineCart>().Count() == 3, "in Dagny's mine: three carts on their lines"),
            Check(a =>
            {
                // every tile where the line turns has a curve, not two half rails crossing; the points have a curve
                // from the trunk into the side branch, and straight rails on through
                var m = W(a).Map;
                var at = m.Props.ToLookup(pr => new Point((int)MathF.Floor(pr.World.Translation.X), (int)MathF.Floor(pr.World.Translation.Z)));
                var junction = W(a).All<PointsLever>().Single().Junction;
                int corners = 0;
                foreach (var p in m.Rails)
                {
                    var n = MineCart.Neighbours(m, p).ToList();
                    bool turn = n.Count == 2 && n[0].X != n[1].X && n[0].Y != n[1].Y;
                    if (!turn) continue;
                    corners++;
                    if (at[p].Count(pr => pr.Mesh == Models.RailCorner) != 1 || at[p].Any(pr => pr.Mesh == Models.RailHalf)) return false;
                }
                return corners >= 3 && at[junction].Count(pr => pr.Mesh == Models.RailCorner) == 1 && at[junction].Count(pr => pr.Mesh == Models.RailHalf) == 2;
            }, "the track curves round its corners, and the points curve off a straight"),
            Shot("m_room0"),

            // a crawler rolling into the drop's edge and then the far wall
            Do(a => cr = Crawler(a)),
            KeepHeroAlive(true),
            Do(a => { P(a).Pos = new Vector2(8.6f, 7.5f); P(a).Facing = West; cr.Pos = new Vector2(4.5f, 7.5f); }),
            Until(a => cr.State == RockCrawler.S.Roll, 600, "the crawler rolls at Pip"),
            Do(a => P(a).Pos = new Vector2(2.5f, 2.5f)),
            Until(a => cr.State is not (RockCrawler.S.Roll or RockCrawler.S.Curl), 300, "the roll ends"),
            Check(a => cr.Walled == 1 && cr.OnItsBack, "a ball that bounces off one wall and hits another ends on its back"),
            Do(a => cr.Dead = true),
            KeepHeroAlive(false),

            // ---------------- (0,0) over the drop
            Ride(a => At(a, 0, 13, 1, 14, 10), "over the drop by cart"),
            Shot("m_over_drop"),
            Do(a => { P(a).Pos = new Vector2(14.3f, 6.0f); P(a).Facing = East; }),
            WalkInto(new Vector2(1, 0), a => W(a).CurrentRoom == new Point(1, 0) && P(a).Pos.X > 17.2f, 300, "east into the shaft room"),
            Wait(40),
            Do(a => { foreach (var e in W(a).All<Enemy>().ToList()) e.Dead = true; }),

            // ---------------- (1,0) the points
            Note("== the points"),
            Do(a => lever = W(a).All<PointsLever>().Single()),
            Check(a => !lever.Thrown, "the points are set for the lever's ledge"),
            Shot("m_room1"),
            Ride(a => At(a, 1, 12, 1, 14, 2), "the cart takes Pip to the lever's ledge"),
            Shot("m_lever_ledge"),
            OpenChest(new Vector2(29.5f, 2.5f), North),
            Check(a => a.Save.Has("chest:mn_points"), "the chest on the ledge"),
            Do(a => { P(a).Pos = new Vector2(29.4f, 2.5f); P(a).Facing = East; }),
            Press(Btn.Sword), Wait(20),
            Check(a => lever.Thrown, "a blow throws the points"),
            Drawn(2), Shot("m_points_thrown"),
            Ride(a => At(a, 1, 1, 1, 2, 10), "back to the start: a cart off a branch always takes the trunk"),
            Ride(a => At(a, 1, 12, 5, 14, 8), "now the cart goes to the far ledge"),
            Shot("m_far_ledge"),
            Do(a => { P(a).Pos = new Vector2(30.3f, 6.0f); P(a).Facing = East; }),
            WalkInto(new Vector2(1, 0), a => W(a).CurrentRoom == new Point(2, 0) && P(a).Pos.X > 33.2f, 300, "east to the lava lake"),
            Wait(40),
            Do(a => { foreach (var e in W(a).All<Enemy>().ToList()) e.Dead = true; }),

            // ---------------- (2,0) the lava lake and the cave-in
            Note("== the cave-in"),
            Check(a => W(a).All<Npc>().Any(n => n.Name == "Rubble") && W(a).All<CrackedWall>().Any(c => !c.Dead), "Rubble is shut in behind the fall"),
            Shot("m_room2"),
            Ride(a => At(a, 2, 9, 2, 14, 5), "across the lava to the island"),
            Shot("m_island"),
            Do(a => { a.Save.HasBombs = true; a.Save.Bombs = 10; }),
            KeepHeroAlive(true),
            Do(a => { P(a).Pos = new Vector2(Mine.CaveIn.X + 0.5f, 3.4f); P(a).Facing = North; }),
            BombAt(North, new Vector2(-1, 0)),
            KeepHeroAlive(false),
            Check(a => a.Save.Has("crack:" + Mine.CaveInId), "a bomb blasts the fall away"),
            Shot("m_rubble_free"),
            TalkTo("Rubble", a => a.Save.Has(Mine.RubbleFree) && !a.Play.HasDialogue, "Rubble's thanks"),
            Wait(5),
            Check(a => !W(a).All<Npc>().Any(n => n.Name == "Rubble" && !n.Dead), "and he's off home"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "Rubble's Cave-in" && !q.Done), "the errand waits on Dagny"),
            Ride(a => At(a, 2, 1, 1, 3, 10), "back across the lava"),
            Do(a => a.Play.WarpTo("mine", Mine.InsidePos, North)), Wait(80),
            Check(a => W(a).All<MineCart>().Count() == 3 && !W(a).All<Npc>().Any(n => n.Name == "Rubble"), "after a reload the carts are home and Rubble stays gone"),

            // ---------------- back up: Rubble at camp, Dagny's thanks
            Note("== Dagny's thanks"),
            WalkInto(new Vector2(0, 1), a => W(a).Map.Name == "cinder", 300, "out of the mine"),
            Wait(70),
            Check(a => Vector2.Distance(P(a).Pos, Mine.ExitPos) < 0.8f, "out by the headframe"),
            Check(a => W(a).All<Npc>().Any(n => n.Name == "Rubble"), "Rubble is back at the camp"),
            TalkTo("Rubble", a => !a.Play.HasDialogue, "Rubble at the camp"),
            Do(a => gems = a.Save.Gems),
            Teleport(36.5f, 29.6f, North), Wait(10),
            TalkTo("Dagny", a => a.Save.Has(Mine.RubbleDone) && !a.Play.HasDialogue, "Dagny's thanks"),
            Check(a => a.Save.Gems == Math.Min(999, gems + 50) && Quests.Log(a.Save).Any(q => q.Title == "Rubble's Cave-in" && q.Done), "fifty gems, and the errand is done"),

            // ---------------- later items: the ash nook (the Gale Fan) and the hot pool (the Flippers)
            Note("== the ash nook"),
            Do(a => { a.Save.HasFan = true; a.Save.HasFlippers = true; }),
            Teleport(Mine.NookGap.X + 0.5f, Mine.NookGap.Y - 0.6f, South), Wait(20),
            Shot("m_ash"),
            Equip("fan"), Face(South), Press(Btn.Item), Wait(40),
            Check(a => a.Save.Has("leaves:" + Mine.AshId), "a gust blows the ash out of the gap"),
            PathTo(new Vector2(39.5f, 51.5f), 400, 0.2f),
            Until(a => a.Save.Has("got:shell_cp_vault"), 120, "the shell in the nook"),
            Shot("m_nook"),
            Note("== the hot pool"),
            Teleport(14.5f, Mine.Islet.Y + 0.5f, West), Wait(20),
            Shot("m_hot_pool"),
            WalkInto(new Vector2(-1, 0), a => a.Save.Has("got:shell_cp_pot"), 400, "a swim to the islet, and the shell on it"),
            Shot("m_islet"),

        };
    }
}
