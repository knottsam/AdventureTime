using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The story script: the thread under the chapters. The Old Song's twelve verses, distinct and in order, each on a
/// carved stone in a real map, on open ground Pip can reach, clear of doors, warps and other solid things; each read
/// with Interact and recorded; the pack's Old Song page appearing with the first verse; the Vault's quiet room shut at
/// eleven verses and open at twelve, and the young crow's memory playing there once. And Corvin's glimpses: the crow on
/// a pillar by the ruin's arch in chapter one, flying off as Pip comes; the black feathers by Gravelmaw's dais and in Stormwing's
/// loft; the crow below Pell's camp in chapter two and Pell's aside; the crow over the flood and Ottilie's aside in
/// chapter five; and none of them out of their chapters.
/// </summary>
public static partial class TestScripts
{
    private static Step StoryStart(int chapter, string map, Vector2 pos, float facing, params string[] flags) => Do(a =>
    {
        a.Save = new SaveData { HasSword = true, HasShield = true, MaxHp = 6, Hp = 6, Chapter = chapter };
        foreach (var f in flags) a.Save.Set(f);
        a.Scene = a.Play;
        a.Play.Begin(map, pos, facing, false);
    });

    private static WatchingCrow CrowHere(PipApp a) => W(a).All<WatchingCrow>().FirstOrDefault(c => !c.Dead);
    private static BlackFeather FeatherHere(PipApp a) => W(a).All<BlackFeather>().FirstOrDefault(f => !f.Dead);
    private static Door MemoryDoor(PipApp a) => W(a).All<Door>().First(d => d.Id == "v_memory");

    /// <summary>Warps to a stone's map, checks where it stands, then reads it from the south.</summary>
    private static List<Step> VisitStone(Story.Spot s) => new()
    {
        Do(a => a.Play.WarpTo(s.Map, Maps.DefaultSpawn(s.Map), Maps.DefaultFacing(s.Map))),
        Until(a => W(a).Map.Name == s.Map && !a.Play.Fading, 240, $"in {s.Map} for verse {s.Verse}"),
        Wait(20),
        Check(a =>
        {
            var w = W(a);
            var stones = w.All<SongStone>().ToList();
            var stone = stones.FirstOrDefault(st => st.Verse == s.Verse);
            if (stones.Count != 1 || stone == null || Vector2.Distance(stone.Pos, s.Pos) > 0.01f) { Console.WriteLine($"[story] {s.Map}: {stones.Count} stones"); return false; }
            var t = w.Map[s.X, s.Y];
            bool ground = !Map.IsSolid(t) && t != Tile.Water && t != Tile.Lava && t != Tile.Pit && t != Tile.Sky && t != Tile.Void;
            var crowd = w.Entities.Where(e => e != stone && !e.Dead && (e.Solid || e is Door || e is Chest || e is Pickup || e is Trigger == false && e.CanInteract)
                && Vector2.Distance(e.Pos, stone.Pos) < 1.2f).ToList();
            bool warp = w.Map.Warps.Any(wp => { var r = wp.Area; r.Inflate(1, 1); return r.Contains(new Point(s.X, s.Y)); });
            TrapSearch.Find(w, Maps.DefaultSpawn(s.Map), jump: true, swim: true);
            var beside = new[] { new Point(s.X, s.Y + 1), new Point(s.X - 1, s.Y), new Point(s.X + 1, s.Y), new Point(s.X, s.Y - 1) };
            bool reach = beside.Any(TrapSearch.LastReach.Contains);
            Console.WriteLine($"[story] verse {s.Verse} in {s.Map} ({s.X},{s.Y}): tile {t}, crowded by [{string.Join(", ", crowd.Select(e => e.GetType().Name))}], warp {warp}, reached {reach}");
            return ground && crowd.Count == 0 && !warp && reach;
        }, $"verse {s.Verse}'s stone stands in {s.Where}: on open ground, clear of other things, and Pip can reach it"),
        Teleport(s.Pos.X, s.Pos.Y + 0.95f, North),
        Until(a => W(a).RoomTransition <= 0, 120, "any room slide over"),
        Teleport(s.Pos.X, s.Pos.Y + 0.95f, North), // again, as a slide into the room nudges Pip along
        Do(a => { var w = W(a); foreach (var e in w.All<Enemy>()) if (w.Map.IsDungeon && w.Map.RoomOf(e.Pos) == w.Map.RoomOf(s.Pos)) e.Dead = true; }), // nothing to knock Pip away mid-read
        Until(a => W(a).RoomTransition <= 0 && P(a).State == Player.St.Normal, 120, "Pip standing by the stone"), Wait(6),
        Probe(a => $"[story] by verse {s.Verse}: Pip at {P(a).Pos}, state {P(a).State}, faces {P(a).FindInteractable()?.GetType().Name ?? "nothing"}, dialogue {a.Play.HasDialogue}: {a.Play.DialogueText}, room {W(a).CurrentRoom}"),
        Press(Btn.Interact), Wait(10),
        Check(a => a.Play.HasDialogue && a.Save.Has(Story.VerseFlag(s.Verse)), $"verse {s.Verse} read and recorded"),
        SkipDialogue(), Wait(10), SkipDialogue(), Wait(5),
    };

    private static List<Step> StoryTour()
    {
        var s = new List<Step>
        {
            Wait(30),
            // ---------------- the song itself
            Note("== the Old Song"),
            Check(a => Story.Verses.Length == Story.VerseCount && Story.Verses.Distinct().Count() == Story.VerseCount && Story.Verses.All(v => v.Split('\n').Length == 2),
                "twelve verses of two lines, none the same"),
            Check(a => Story.Verses.SelectMany(v => v.Split('\n')).All(l => l.Length <= 40), "no line longer than forty letters, so two columns fit on the pack's page"),
            Check(a => Story.Stones.Select(st => st.Verse).OrderBy(v => v).SequenceEqual(Enumerable.Range(1, Story.VerseCount)), "a stone for every verse, one each"),
            Check(a => Story.Stones.All(st => Maps.All.Contains(st.Map)), "every stone is in a real map"),
            Check(a => new[] { "dungeon", "icetemple", "emberkeep", "windspire", "burrow", "sanctum", "vault" }.All(d => Story.Stones.Any(st => st.Map == d)), "one in every dungeon"),
            Check(a => Story.Verses[11].Contains("crow") && Story.Verses[0].Contains("stones"), "it starts with the stones and ends with the young crow"),

            // ---------------- chapter one: the crow on the arch
            Note("== chapter one"),
            StoryStart(1, "overworld", new Vector2(24.5f, 12.5f), North),
            Wait(30),
            Check(a => CrowHere(a) is { } c && Vector2.Distance(c.Pos, new Vector2(29.5f, 3.5f)) < 0.1f && c.Y > 1.7f, "a crow in a pointed hat sits on a pillar by the ruin's arch"),
            Teleport(24.5f, 8.0f, North), Wait(6), Drawn(2), Shot("s_arch_crow"),
            WalkTo(new Vector2(26.5f, 5.0f), 240),
            Until(a => a.Save.Has(Story.ArchCrow) && CrowHere(a)?.Flown != false, 120, "as Pip comes near, it flies off"),
            Wait(12), Drawn(2), Shot("s_arch_flown"),
            Until(a => CrowHere(a) == null, 300, "and is gone"),
            Check(a => FeatherHere(a) == null, "no feather in the meadow"),
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)),
            Until(a => W(a).Map.Name == "dungeon" && !a.Play.Fading, 240, "into the Sunken Ruin"),
            Wait(10),
            Check(a => FeatherHere(a) == null, "no feather in the ruin before Gravelmaw is beaten"),

            // ---------------- chapter two: the feather, the crow on the pass, Pell
            Note("== chapter two"),
            Chapter2Start("overworld", new Vector2(24.5f, 12.5f), North),
            Wait(30),
            Check(a => CrowHere(a) == null, "no crow on the arch once Gravelmaw is beaten"),
            Do(a => a.Play.WarpTo("dungeon", new Vector2(24.5f, 7.5f), North)),
            Until(a => W(a).Map.Name == "dungeon" && !a.Play.Fading, 240, "into the Sunken Ruin"),
            Wait(30),
            Check(a => FeatherHere(a) is { } f && W(a).Map.RoomOf(f.Pos) == new Point(1, 0), "a black feather by Gravelmaw's dais"),
            Teleport(27.5f, 7.2f, North), Wait(6), Drawn(2), Shot("s_ruin_feather"),
            Teleport(27.5f, 5.45f, North), Wait(6),
            Press(Btn.Interact), Wait(10),
            Check(a => a.Play.HasDialogue && a.Save.Has(Story.RuinFeather), "looked at, it's picked up"),
            SkipDialogue(), Wait(5),
            Check(a => FeatherHere(a) == null, "and gone"),
            Do(a => a.Play.WarpTo("frostpeak", new Vector2(6.5f, 31.5f), North)),
            Until(a => W(a).Map.Name == "frostpeak" && !a.Play.Fading, 240, "up to Frostpeak"),
            Wait(20),
            Check(a => CrowHere(a) is { } c && !c.Flown, "a crow on the snow below Pell's camp"),
            Drawn(2), Shot("s_pass_crow"),
            WalkTo(new Vector2(6.5f, 29.5f), 240),
            Until(a => a.Save.Has(Story.PassCrow), 120, "it flies off as Pip comes"),
            Check(a =>
            {
                var pell = W(a).All<Npc>().First(n => n.Name == "Old Pell");
                var first = pell.Lines(W(a));
                var again = pell.Lines(W(a));
                return first.Last() == Story.PellLine && a.Save.Has(Story.PellAside) && again.Last() != Story.PellLine;
            }, "Pell tells of a crow asking about the Old Song, once"),

            // ---------------- chapter four: the feather in Stormwing's loft
            Note("== chapter four"),
            Chapter4Start("windspire", new Vector2(24.5f, 9.5f), North),
            Do(a => a.Save.Set("stormwing_defeated")),
            Do(a => a.Play.WarpTo("windspire", new Vector2(24.5f, 9.5f), North)),
            Until(a => W(a).Map.Name == "windspire" && !a.Play.Fading, 240, "in the Windmill Spire"),
            Wait(30),
            Check(a => FeatherHere(a) is { } f && W(a).Map.RoomOf(f.Pos) == new Point(1, 0), "a black feather in Stormwing's loft, once it's beaten"),
            Teleport(26.5f, 9.45f, North), Wait(6), Press(Btn.Interact), Wait(10),
            Check(a => a.Save.Has(Story.SpireFeather), "looked at"),
            SkipDialogue(), Wait(5),
            Check(a => CrowHere(a) == null, "no crow there"),

            // ---------------- chapter five: the crow over the flood, Ottilie
            Note("== chapter five"),
            Chapter5Start("mossbrook", Mossbrook.EntryPos, South),
            Wait(30),
            Check(a => CrowHere(a) is { } c && c.Y > 2, "a crow wheels over the flood"),
            Check(a => W(a).Map.Name == "mossbrook" && Vector2.Distance(P(a).Pos, new Vector2(22f, 16.4f)) > 6, "well away from Pip as Mossbrook opens"),
            Check(a =>
            {
                var ottilie = W(a).All<Npc>().First(n => n.Name == "Ottilie");
                return ottilie.Lines(W(a)).Last() == Story.OttilieLine && ottilie.Lines(W(a)).Last() != Story.OttilieLine;
            }, "Ottilie mentions him, once"),
            Teleport(26f, 20.5f, North), Wait(10), Drawn(2), Shot("s_flood_crow"),
            Teleport(23f, 18.6f, North),
            Until(a => a.Save.Has(Story.FloodCrow), 240, "it makes off as Pip comes near"),

            // ---------------- chapter six: every stone, the page and the quiet room
            Note("== the stones"),
            Chapter6Start("overworld", Maps.NewGameStart, North),
            Do(a => { foreach (var st in Vault.Stones) a.Save.Set("got:" + st.id); }),
            Wait(30),
            Check(a => CrowHere(a) == null && FeatherHere(a) == null, "no glimpses in chapter six"),
            Do(a => a.Play.WarpTo("mossbrook", Mossbrook.EntryPos, South)),
            Until(a => W(a).Map.Name == "mossbrook" && !a.Play.Fading, 240, "Mossbrook in chapter six"),
            Wait(10),
            Check(a => CrowHere(a) == null, "no crow over Mossbrook once the flood is over"),
        };

        foreach (var spot in Story.Stones.Where(st => st.Verse == 1)) s.AddRange(VisitStone(spot));
        s.Add(Teleport(20.5f, 39.3f, North));
        s.Add(Wait(6)); s.Add(Drawn(2)); s.Add(Shot("s_stone"));
        // the page shows with the first verse
        s.Add(Press(Btn.Inventory)); s.Add(Wait(10));
        s.Add(new PageStep { Page = "song" });
        s.Add(Check(a => a.Play.OpenPackPage == "song", "the pack has an Old Song page once a verse is read"));
        s.Add(Drawn(2)); s.Add(Shot("s_page_one"));
        s.Add(Press(Btn.Inventory)); s.Add(Wait(10));

        foreach (var spot in Story.Stones.Where(st => st.Verse != 1 && st.Verse != 12)) s.AddRange(VisitStone(spot));
        // the sanctum's stone stays dry at either tide
        var sanct = Story.Stones.First(st => st.Map == "sanctum");
        s.AddRange(new[]
        {
            Do(a => a.Play.WarpTo("sanctum", Maps.DefaultSpawn("sanctum"), Maps.DefaultFacing("sanctum"))),
            Until(a => W(a).Map.Name == "sanctum" && !a.Play.Fading, 240, "back in the sanctum"),
            Wait(10),
            Check(a =>
            {
                var w = W(a);
                bool dry = true;
                foreach (bool low in new[] { true, false, true })
                {
                    Sanctum.SetTide(w, low, true);
                    var t = w.Map[sanct.X, sanct.Y];
                    dry &= t != Tile.Water && !Map.IsSolid(t);
                }
                return dry;
            }, "the sanctum's stone stands dry at low tide and high"),
        });

        // ---------------- the Vault: the quiet room shut at eleven verses, open at twelve
        s.AddRange(new[]
        {
            Note("== the quiet room"),
            Check(a => Story.Found(a.Save) == 11, "eleven verses read"),
            Do(a => a.Play.WarpTo("vault", new Vector2(1 * 16 + 12.5f, 1 * 12 + 2.5f), North)),
            Until(a => W(a).Map.Name == "vault" && !a.Play.Fading, 240, "in the Vault's Turning Room"),
            Wait(40),
            Check(a => W(a).CurrentRoom == new Point(1, 1) && !MemoryDoor(a).Open, "the door in the Turning Room's north wall stays shut at eleven verses"),
            Drawn(2), Shot("s_door_shut"),
        });
        s.AddRange(VisitStone(Story.Stones.First(st => st.Verse == 12)));
        s.AddRange(new[]
        {
            Check(a => Story.AllFound(a.Save), "all twelve verses read"),
            Press(Btn.Inventory), Wait(10),
            new PageStep { Page = "song" },
            Drawn(2), Shot("s_page_all"),
            Press(Btn.Inventory), Wait(10),
            Teleport(1 * 16 + 14.5f, 1 * 12 + 9.5f, North), // into the Turning Room: the slide nudges Pip west, so not by the pit
            Until(a => W(a).CurrentRoom == new Point(1, 1) && W(a).RoomTransition <= 0, 120, "in the Turning Room"),
            Teleport(1 * 16 + 12.5f, 1 * 12 + 2.5f, North), Wait(60),
            Until(a => MemoryDoor(a).Open, 120, "the whole song opens the door"),
            Drawn(2), Shot("s_door_open"),
            WalkTo(new Vector2(1 * 16 + 13f, 1 * 12 + 1.2f), 240),
            WalkTo(new Vector2(1 * 16 + 13f, 9.5f), 240),
            Until(a => W(a).CurrentRoom == Vault.MemoryRoom && W(a).RoomTransition <= 0, 200, "through it into the quiet room"),
            Check(a => W(a).All<CrowMemory>().Single() is { Seen: false }, "a bare tree with a young crow on its branch"),
            Drawn(2), Shot("s_memory_room"),
            Move(new Vector2(-0.6f, -0.8f), 60), // towards the tree: the memory stops Pip when it begins
            Until(a => a.Play.HasDialogue, 200, "the memory begins as Pip comes near"),
            AdvanceUntil(a => a.Play.DialogueSpeaker == "Young crow" && !a.Play.DialogueTyping, 900, "the young crow calls for the seasons"),
            Drawn(2), Shot("s_memory_calling"),
            AdvanceUntil(a => a.Save.Has(Story.MemoryFlag) && !a.Play.HasDialogue, 900, "the memory plays out"),
            Check(a => W(a).All<Chest>().All(c => W(a).Map.RoomOf(c.Pos) != Vault.MemoryRoom) && !W(a).All<Pickup>().Any(p => W(a).Map.RoomOf(p.Pos) == Vault.MemoryRoom), "no prize"),
            Wait(60), Drawn(2), Shot("s_memory_after"),
            Teleport(1 * 16 + 9f, 6.5f, North), Wait(60),
            Check(a => !a.Play.HasDialogue, "it plays only once"),
        });
        return s;
    }

    /// <summary>Steps the open pack to the named page.</summary>
    private sealed class PageStep : Step
    {
        public string Page;
        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            if (a.Play.OpenPackPage == Page) { a.Input.ScriptButtons[(int)Btn.Right] = false; return true; }
            if (f > 600) { t.Fail($"no pack page '{Page}'"); return true; }
            a.Input.ScriptButtons[(int)Btn.Right] = f % 12 < 2; // a short press every twelve frames
            return false;
        }
    }
}
