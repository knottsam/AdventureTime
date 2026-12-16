using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The collect script: the glimmer shells, Marlo's rewards and the trading chain. First an audit of
/// every shell (the right number, each one reachable with every item, none sitting on anything else),
/// then a chapter-four game in Mossbrook Vale: shells picked up for real from under a bush, off the
/// ford's stepping stone, from under leaves and off the hookshot island; Marlo's three rewards (the
/// spare tonic bottle, the Hearty Charm, the Golden Shell) and what each does; then the whole Long
/// Swap from Tobbin to Elder Rowan, and the Guard Charm at the end of it.
/// </summary>
public static partial class TestScripts
{
    /// <summary>Marks shells as found, as if picked up, leaving out the ones named.</summary>
    private static Step GrantShells(int upTo, params string[] except) => Do(a =>
    {
        foreach (var sp in Shells.All)
        {
            if (a.Save.Shells >= upTo) break;
            if (except.Contains(sp.Id) || a.Save.Has("got:shell_" + sp.Id)) continue;
            a.Save.Set("got:shell_" + sp.Id);
            a.Save.Shells++;
        }
    });

    /// <summary>Stands Pip on a free side of a villager, facing them, and talks until a condition holds.</summary>
    private static Step TalkTo(string name, Func<PipApp, bool> done, string what) => new Lambda2(new Step[]
    {
        Do(a =>
        {
            var w = W(a);
            var npc = w.All<Npc>().FirstOrDefault(n => n.Name == name);
            if (npc == null) { Console.WriteLine($"[collect] no {name} here"); return; }
            foreach (var d in new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, -1) })
            {
                var at = npc.Pos + d * 0.95f;
                if (w.BoxBlocked(at, 0.3f, P(a))) continue;
                P(a).Pos = at;
                P(a).Facing = Entity.AngleOf(-d);
                P(a).StopMomentum();
                break;
            }
        }),
        Wait(5), Press(Btn.Interact), Wait(10),
        AdvanceUntil(a => done(a), 1200, what),
    });

    /// <summary>Opens the pack and takes a picture of each of its pages (it opens on whichever was last shown).</summary>
    private static Step[] PackPages(string name) => new[]
    {
        Press(Btn.Inventory), Wait(10), Drawn(2), Shot(name + "_page1"),
        Press(Btn.Right), Wait(10), Drawn(2), Shot(name + "_page2"),
        Press(Btn.Right), Wait(10), Drawn(2), Shot(name + "_page3"),
        Press(Btn.Right), Wait(10), Drawn(2), Shot(name + "_page4"),
        Press(Btn.Right), Wait(10), Drawn(2), Shot(name + "_page5"),
        Press(Btn.Inventory), Wait(10),
    };

    private static List<Step> CollectTour()
    {
        const string hook = "mv_pond";  // kept back to be the thirtieth, picked up for real
        var s = new List<Step>
        {
            Wait(30),
            Note("== The shells: thirty, each reachable, none on top of anything else"),
            Check(a => Shells.All.Length == Shells.Total && Shells.All.Select(x => x.Id).Distinct().Count() == Shells.Total, $"{Shells.Total} shells, each with its own id"),
            Check(a => Shells.All.All(x => Maps.All.Contains(x.Map)), "every shell is on a real map"),
            Chapter4Start("overworld", Maps.NewGameStart, North, fan: true),
            Do(a => { a.Save.HasFeather = true; a.Save.HasFlippers = true; a.Save.Set("pinwheel:ow_mill"); }), // the windmill turned, so its shell is out; the Flippers for the hot pool's islet
            Wait(20),
        };
        foreach (var map in Shells.All.Select(x => x.Map).Distinct())
        {
            s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
            s.Add(Wait(70));
            s.Add(Check(a =>
            {
                var w = W(a);
                TrapSearch.Find(w, Maps.DefaultSpawn(map), jump: true, swim: true);
                bool ok = true;
                foreach (var sp in Shells.All.Where(x => x.Map == map))
                {
                    var tile = new Point(sp.X, sp.Y);
                    var shell = w.All<Pickup>().FirstOrDefault(p => p.Id == "shell_" + sp.Id);
                    // anything else within a tile: another pickup, a chest, a post, a sign, a villager, a foe
                    var near = w.Entities.Where(e => e != shell && e is not Player && Vector2.Distance(e.Pos, sp.Pos) < 1.05f
                        && !(e.Pos == sp.Pos && e is Breakable or LeafPile)).ToList();
                    string bad = shell == null ? "isn't in the map"
                        : Map.IsSolid(w.Map[sp.X, sp.Y]) || Map.IsHole(w.Map[sp.X, sp.Y]) ? $"is on {w.Map[sp.X, sp.Y]}"
                        : !TrapSearch.LastReach.Contains(tile) ? "can't be reached"
                        : near.Count > 0 ? "is next to " + string.Join(", ", near.Select(e => e.GetType().Name + (e is Pickup p ? " " + p.Kind : ""))) : null;
                    if (bad != null) { Console.WriteLine($"[collect] shell {sp.Id} at {tile} on {map} {bad}"); ok = false; }
                }
                return ok;
            }, $"every shell on {map} can be reached and stands clear"));
        }

        s.AddRange(new[]
        {
            Note("== Picking shells up in Mossbrook Vale"),
            Do(a => a.Play.WarpTo("mossbrook", new Vector2(24.5f, 31.4f), North)), Wait(80),
            ClearFoes(40),
            Check(a => W(a).All<Pickup>().Any(p => p.Kind == ItemKind.Shell && p.Id == "shell_mv_village")
                && W(a).All<Breakable>().Any(b => b.Pos == new Vector2(24.5f, 29.5f)), "a shell waits under a bush behind Reedholm"),
            Teleport(24.5f, 30.45f, North), Wait(5),
            Check(a => a.Save.Shells == 0, "it can't be picked up through the bush"),
            Press(Btn.Sword), Wait(30),
            Shot("s_bush_cut"),
            PathTo(new Vector2(24.5f, 29.5f), 200, 0.2f), Wait(5),
            Check(a => a.Save.Shells == 1 && a.Save.Has("got:shell_mv_village") && !a.Play.HasDialogue, "cut the bush and picked up the shell, with no text to read"),
            Drawn(2),
            Check(a => a.Play.CurrentToast == $"Glimmer Shell! 1 of {Shells.Total}", "a word at the bottom of the screen says how many"),
            Shot("s_first_shell"),

            // the ford's stepping stone, a jump either side
            Teleport(9.5f, 18.5f, North), Wait(5),
            PathTo(new Vector2(9.5f, 17.35f), 300, 0.05f),
            Shot("s_shell_on_stone"),
            Hop(new Vector2(0, -1)),
            Check(a => a.Save.Has("got:shell_mv_ford") && a.Save.Shells == 2, "hopped onto the ford's stone for a shell"),
            Shot("s_ford"),
            Hop(new Vector2(0, -1)),
            Check(a => P(a).Pos.Y < 14f && P(a).State == Player.St.Normal, "and hopped on over to the far bank"),

            // under leaves in the south-east corner: the Gale Fan blows them off
            Teleport(43.5f, 34.5f, East), Wait(5),
            ClearFoes(15),
            Equip("fan"),
            GustAt(new Vector2(45.5f, 36.5f)),
            Until(a => !W(a).All<LeafPile>().Any(l => l.Id == "shell_mv_leaves"), 120, "the leaves blow away"),
            PathTo(new Vector2(45.5f, 36.5f), 300, 0.2f), Wait(5),
            Check(a => a.Save.Has("got:shell_mv_leaves") && a.Save.Shells == 3, "the shell under the leaves"),

            Note("== Marlo"),
            Do(a => a.Play.WarpTo("mossbrook", new Vector2(6.5f, 22.5f), West)), Wait(80),
            ClearFoes(40),
            Shot("s_marlo"),
            TalkTo("Marlo", a => a.Save.Has("q:shells:start") && !a.Play.HasDialogue, "Marlo tells Pip about the shells"),
            TalkTo("Marlo", a => !a.Play.HasDialogue, "and with three, just says how many"),
            Check(a => !a.Save.Has("shells:10") && a.Save.MaxTonics == 1, "no reward yet"),
            Press(Btn.Inventory), Wait(10), Press(Btn.Right), Wait(10), Press(Btn.Right), Wait(10), // items, map, quests
            Drawn(2), Shot("s_quests_page"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "Marlo's Glimmer Shells" && q.Status.Contains("3 of 30") && q.Status.Contains("reward at 10")), "the side quests list the shells"),
            Press(Btn.Inventory), Wait(10),

            GrantShells(10, hook),
            TalkTo("Marlo", a => a.Save.Has("shells:10") && !a.Play.HasDialogue, "ten shells: the spare bottle"),
            Check(a => a.Save.MaxTonics == 2 && a.Save.Tonics == 1, "room for two tonics now, and one in it"),
            Do(a => a.Save.Tonics = 2), Drawn(2),
            Shot("s_two_tonics"),
            // drink one: a blow that would knock Pip down leaves one in the pack
            Do(a => { a.Save.Hp = 1; P(a).Invuln = 0; P(a).TakeHit(new Hit { Damage = 2, Kind = HitKind.Sword, From = P(a).Pos + new Vector2(0, -1) }); }),
            Wait(2), Drawn(2),
            Check(a => a.Save.Tonics == 1 && a.Save.Hp > 0 && a.Play.CurrentToast == "You drank a Healing Tonic! One left.", "a tonic is drunk, and one is left"),

            GrantShells(20, hook),
            TalkTo("Marlo", a => a.Save.Has("shells:20") && !a.Play.HasDialogue, "twenty shells: the Hearty Charm"),
            Check(a => a.Save.HasCharm("hearty"), "got the Hearty Charm"),
            // a heart heals two halves; with the Hearty Charm, four
            Do(a => { a.Save.Charm = ""; a.Save.Hp = 4; W(a).Add(new Pickup(ItemKind.Heart, P(a).Pos)); }), Wait(30),
            Check(a => a.Save.Hp == 6, "a heart heals a whole heart without it"),
            Do(a => { a.Save.Charm = "hearty"; a.Save.Hp = 4; W(a).Add(new Pickup(ItemKind.Heart, P(a).Pos)); }), Wait(30),
            Check(a => a.Save.Hp == 8, "and two hearts with it"),

            GrantShells(29, hook),
            Note("== The thirtieth: off the grotto island, with the hookshot"),
            Teleport(42.5f, 9.4f, North), Wait(5),
            ClearFoes(15),
            Equip("hookshot"),
            HookTo(North, a => P(a).Pos.Y < 5f, "hooked over to the island"),
            PathTo(new Vector2(38.5f, 4.5f), 300, 0.2f),
            PathTo(new Vector2(38.5f, 3.5f), 300, 0.2f), Wait(5), Drawn(2),
            Check(a => a.Save.Shells == Shells.Total && a.Play.CurrentToast == $"Glimmer Shell! That's all {Shells.Total}!", "all thirty"),
            Shot("s_all_thirty"),
            TalkTo("Marlo", a => a.Save.Has("shells:30") && !a.Play.HasDialogue, "thirty shells: the Golden Shell"),
            Check(a => a.Save.GemMultiplier == 2, "the Golden Shell doubles gems"),
            Do(a => { a.Save.Gems = 0; W(a).Add(new Pickup(ItemKind.GemBlue, P(a).Pos)); }), Wait(30),
            Check(a => a.Save.Gems == 10, "a blue gem is worth ten now"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "Marlo's Glimmer Shells" && q.Done), "the shell quest is done"),

            Note("== The Long Swap"),
            Do(a =>
            {
                foreach (var f in new[] { "q:lure:done", "q:lily:done", "q:purse:done", "q:pick:done", "q:blade:done", "q:kite:done", "q:petal:done", "q:opal:done" })
                    a.Save.Set(f);
            }),
        });
        string[] maps = { "overworld", "overworld", "frostpeak", "cinder", "galeisles", "mossbrook", "mossbrook", "overworld" };
        for (int k = 0; k < maps.Length; k++)
        {
            int step = k;
            string who = step == 0 ? Quests.Trades[0].From : Quests.Trades[step - 1].To;
            if (step == 0 || maps[step] != maps[step - 1])
            {
                s.Add(Do(a => a.Play.WarpTo(maps[step], Maps.DefaultSpawn(maps[step]), Maps.DefaultFacing(maps[step]))));
                s.Add(Wait(80));
                s.Add(Do(a => { foreach (var e in W(a).All<Enemy>().ToList()) e.Dead = true; }));
            }
            s.Add(TalkTo(who, a => a.Save.TradeStep == step + 1 && !a.Play.HasDialogue, step < Quests.Trades.Length ? $"{who} hands over the {Quests.Trades[step].Item.ToLowerInvariant()}" : $"{who} ends the chain"));
            if (step == 2)
            {
                s.Add(Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Long Swap" && q.Status == "Carrying the frostberry jam. Take it to Dagny on Cinder Peak."), "the log says what Pip carries and where it goes"));
                s.AddRange(PackPages("s_swap"));
            }
        }
        s.AddRange(new[]
        {
            Check(a => a.Save.TradeStep == Quests.TradeDone && a.Save.HasCharm("guard"), "Elder Rowan gave the Guard Charm"),
            // the shield: a blow from the side gets through, unless Pip wears the Guard Charm
            Do(a => { a.Save.Charm = ""; a.Save.Hp = 10; P(a).Invuln = 0; P(a).Facing = North; P(a).Blocking = true;
                P(a).TakeHit(new Hit { Damage = 2, Kind = HitKind.Sword, From = P(a).Pos + new Vector2(1, 0) }); }),
            Check(a => a.Save.Hp == 8, "a blow from the side hurts through the shield"),
            Wait(150),
            Do(a => { a.Save.Charm = "guard"; a.Save.Hp = 10; P(a).Invuln = 0; P(a).Facing = North; P(a).Blocking = true;
                P(a).TakeHit(new Hit { Damage = 2, Kind = HitKind.Sword, From = P(a).Pos + new Vector2(1, 0) }); }),
            Check(a => a.Save.Hp == 10, "with the Guard Charm the shield stops it"),
            Do(a => { a.Save.Hp = 10; P(a).Invuln = 0; P(a).Facing = North; P(a).Blocking = true;
                P(a).TakeHit(new Hit { Damage = 2, Kind = HitKind.Sword, From = P(a).Pos + new Vector2(0, 1) }); }),
            Check(a => a.Save.Hp == 8, "but not a blow from behind"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Long Swap" && q.Done), "the Long Swap is done"),
            Wait(150),
        });
        s.AddRange(PackPages("s_end"));

        // the Progress page agrees with the save: every shell counted once, the pieces as many as Pip holds
        s.Add(Note("== The Progress page"));
        s.Add(Check(a => Completion.ShellCount(a.Save).Found == a.Save.Shells, "the tracker counts as many shells as the save holds"));
        s.Add(Check(a => Completion.QuestCount(a.Save).Total == Quests.All(a.Save).Count && Quests.Log(a.Save).All(q => Quests.All(a.Save).Any(e => e.Title == q.Title)), "every quest in the log is counted"));
        s.Add(Press(Btn.Inventory));
        s.Add(new PageStep { Page = "progress" });
        s.Add(Wait(10)); s.Add(Drawn(2)); s.Add(Shot("s_progress"));
        s.Add(Do(a => Console.WriteLine($"[collect] progress {Completion.Percent(a.Save)}%: hearts {Completion.Hearts(a.Save)}, shells {Completion.ShellCount(a.Save)}, verses {Completion.Verses(a.Save)}, maps {Completion.MapsAndCompasses(a.Save)}, quests {Completion.QuestCount(a.Save)}, charms {Completion.Charms(a.Save)}")));
        s.Add(Check(a => Completion.Percent(a.Save) is > 0 and < 100, "the Progress page shows a part-done game as between 0 and 100 per cent"));
        s.Add(Press(Btn.Inventory)); s.Add(Wait(10));

        // ---------------- every Heart Piece: the ones out in the world, map by map, and the quests' rewards
        var pieces = new List<(string Map, string Id)>();
        var flags = new List<string>(); // the flag each piece in the world sets once it's taken
        s.Add(Note("== The Heart Pieces"));
        // the two that only show once something is done: the snowdrift blown away, and the Sleeping Orchard's fruit
        s.Add(Do(a => { a.Save.Set("leaves:fp_drift"); a.Save.Set(Vault.OrchardFlag); }));
        foreach (var map in Maps.All)
        {
            s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
            s.Add(Wait(70));
            s.Add(Do(a =>
            {
                var w = W(a);
                foreach (var p in w.All<Pickup>().Where(p => p.Kind == ItemKind.HeartPiece)) { pieces.Add((map, p.Id)); flags.Add("got:" + p.Id); }
                foreach (var c in w.All<Chest>().Where(c => c.Item == ItemKind.HeartPiece)) { pieces.Add((map, c.Id)); flags.Add("chest:" + c.Id); }
            }));
        }
        s.Add(Check(a =>
        {
            Console.WriteLine($"[collect] {pieces.Count} Heart Pieces out in the world: {string.Join(", ", pieces.Select(p => p.Map + ":" + p.Id))}; {Quests.HeartPieceQuests.Length} from quests");
            return pieces.Count + Quests.HeartPieceQuests.Length == Quests.TotalHeartPieces;
        }, $"the Heart Pieces in the world and from quests add up to {Quests.TotalHeartPieces}"));
        s.Add(Check(a => pieces.All(p => !string.IsNullOrEmpty(p.Id)) && pieces.Select(p => p.Id).Distinct().Count() == pieces.Count
            && Quests.HeartPieceQuests.Distinct().Count() == Quests.HeartPieceQuests.Length, "each Heart Piece has its own id, and each quest gives one once"));
        s.Add(Check(a => pieces.All(p => p.Id != "hp_marsh"), "the marsh's old piece is Fen's to give now, not out in the reeds too"));

        // the Progress page's lists match the world, so moving a piece, shell or stone can't throw its counts off
        s.Add(Check(a => Completion.HeartPieces.Length == Quests.TotalHeartPieces
            && Completion.HeartPieces.Where(p => !p.FromQuest).Select(p => p.Flag).OrderBy(f => f).SequenceEqual(flags.OrderBy(f => f))
            && Completion.HeartPieces.Where(p => p.FromQuest).Select(p => p.Flag).OrderBy(f => f)
                .SequenceEqual(Quests.HeartPieceQuests.Select(f => f == Mirewood.LanternDone ? "got:hp_marsh" : f).OrderBy(f => f)),
            "the Progress page lists every Heart Piece in the world, and the one each quest gives (Fen's by the marsh's old id)"));
        s.Add(Check(a => Completion.HeartPieces.Where(p => !p.FromQuest).All(p => pieces.Any(x => p.Flag.EndsWith(":" + x.Id) && Completion.RowOf(x.Map) == p.Row)), "each Heart Piece is on the Progress page in the land it's found in"));
        s.Add(Check(a => Completion.MapDungeons.OrderBy(d => d).SequenceEqual(Maps.All.Where(m => Maps.Build(m).Map.MapChest).OrderBy(d => d)), "the Progress page counts a map and compass in every dungeon that has them"));
        s.Add(Check(a => Shells.All.All(x => Completion.Rows.Contains(Completion.RowOf(x.Map))) && Story.Stones.All(x => Completion.Rows.Contains(Completion.RowOf(x.Map)))
            && Completion.HeartPieces.All(p => Completion.Rows.Contains(p.Row)), "every find belongs to a row of the Progress page"));
        s.Add(Check(a => Completion.Percent(new SaveData()) == 0, "a new game is 0 per cent found"));
        return s;
    }
}
