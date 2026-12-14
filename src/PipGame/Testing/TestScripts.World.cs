using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The world script: what lets the lands grow. Overworld scenery is built in room-sized chunks and only
/// the chunks the camera can see are drawn. Each map starts its own random sequence as it loads. The
/// pack's map page fills in as Pip explores.
/// </summary>
public static partial class TestScripts
{
    private static int Seen(PipApp a, string land)
    {
        var m = W(a).Map.Name == land ? W(a).Map : Maps.Build(land).Map;
        int b = SaveData.ExploreBlock, bw = (m.W + b - 1) / b, n = 0;
        for (int by = 0; by * b < m.H; by++)
        for (int bx = 0; bx < bw; bx++)
            if (a.Save.IsExplored(land, bx, by, bw)) n++;
        return n;
    }

    private static int _seenAtStart;
    private static Map _landBefore;

    private static List<Step> WorldScript()
    {
        var s = StartNewGame();

        s.Add(Note("== The map page fills in as Pip explores"));
        s.Add(Check(a => Seen(a, "overworld") > 0, "the village is on the map from the start"));
        s.Add(Do(a => _seenAtStart = Seen(a, "overworld")));
        s.Add(Check(a => !a.Save.IsExplored("overworld", 24 / SaveData.ExploreBlock, 4 / SaveData.ExploreBlock, (Maps.MeadowW + SaveData.ExploreBlock - 1) / SaveData.ExploreBlock), "the ruin hollow isn't, yet"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));
        s.Add(Press(Btn.Right));
        s.Add(Wait(10));
        s.Add(Check(a => a.Play.OpenPackPage == "map", "the map is the pack's second page"));
        s.Add(Drawn(2));
        s.Add(Shot("w_map_start"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));
        s.Add(Teleport(24.5f, 14f, North));
        s.Add(Wait(30));
        s.Add(Teleport(24.5f, 6f, North));
        s.Add(Wait(30));
        s.Add(Check(a => a.Save.IsExplored("overworld", 24 / SaveData.ExploreBlock, 4 / SaveData.ExploreBlock, (Maps.MeadowW + SaveData.ExploreBlock - 1) / SaveData.ExploreBlock), "walking north fills in the ruin hollow"));
        s.Add(Check(a => Seen(a, "overworld") > _seenAtStart, "more of the meadow is on the map"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));
        s.Add(Check(a => a.Play.OpenPackPage == "map", "the pack opens on the page last shown"));
        s.Add(Drawn(2));
        s.Add(Shot("w_map_explored"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));

        s.Add(Note("== Underground, the page shows the land above, with Pip at the door he went in by"));
        s.Add(Do(a => { _seenAtStart = Seen(a, "overworld"); _landBefore = W(a).Map; }));
        s.Add(Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)));
        s.Add(Until(a => W(a).Map.Name == "dungeon", 200, "into the Sunken Ruin"));
        s.Add(Wait(30));
        s.Add(Check(a => a.Play.MapPageLand() == _landBefore, "the ruin's map page shows the meadow, as Pip left it"));
        s.Add(Check(a => a.Play.MapPagePip(a.Play.MapPageLand()) is Vector2 p && Vector2.Distance(p, new Vector2(24.5f, 2.5f)) < 1.5f, "Pip is marked at the ruin's door"));
        s.Add(Check(a => Seen(a, "overworld") == _seenAtStart, "nothing underground changes the meadow's map"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));
        s.Add(Drawn(2));
        s.Add(Shot("w_map_underground"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));

        s.Add(Note("== Old saves: a land whose dungeon Pip has been in shows whole"));
        s.Add(Do(a =>
        {
            a.Save.Explored.Remove("frostpeak");
            a.Save.Set("room:icetemple:1,3");
            a.Save.Write();
        }));
        s.Add(Check(a => SaveData.Read() is { } d && d.Explored.GetValueOrDefault("frostpeak") == "*" && !d.Explored.ContainsKey("cinder"),
            "Frostpeak is on the map, Cinder Peak (never visited) isn't"));
        s.Add(Do(a => a.Save.Flags.Remove("room:icetemple:1,3")));

        s.Add(Note("== Every land: drawn a few chunks at a time, its own random sequence"));
        foreach (var land in Maps.Lands) // (the meadow has been visited already: the second-visit check covers it)
        {
            s.Add(Do(a => a.Play.WarpTo(land, Maps.DefaultSpawn(land), North)));
            s.Add(Until(a => W(a).Map.Name == land, 200, $"{land} loads"));
            s.Add(Check(a => land == "overworld" || W(a).Seed == GameWorld.SeedFor(land, 0), $"{land}: its first visit starts its own random sequence, whatever came before"));
            s.Add(Wait(60));
            s.Add(Check(a => W(a).Static.Chunks.Count >= (W(a).Map.W / Map.RoomW) * (W(a).Map.H / Map.RoomH),
                $"{land}: scenery is built in room-sized chunks"));
            // in the middle of the land and at a corner, drawing skips most of the scenery
            foreach (var (fx, fy, name) in new[] { (0.5f, 0.5f, "middle"), (0.1f, 0.9f, "south-west corner") })
            {
                s.Add(Do(a => { P(a).Pos = new Vector2(W(a).Map.W * fx, W(a).Map.H * fy); W(a).Camera.Target = W(a).CameraGoal(); }));
                s.Add(Drawn(2));
                s.Add(Probe(a => $"{land} {name}: drew {a.Renderer.StaticChunksDrawn} of {W(a).Static.Chunks.Count} chunks, {a.Renderer.StaticVertsDrawn} of {W(a).Static.Chunks.Sum(c => (c.Main?.VertexCount ?? 0) + (c.Outline?.VertexCount ?? 0))} vertices"));
                s.Add(Check(a => a.Renderer.StaticChunksDrawn > 0 && a.Renderer.StaticChunksDrawn < W(a).Static.Chunks.Count,
                    $"{land} {name}: some chunks are drawn and some are culled"));
            }
            s.Add(Shot($"w_{land}"));
        }
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));
        s.Add(Drawn(2));
        s.Add(Shot("w_map_mossbrook"));
        s.Add(Press(Btn.Inventory));
        s.Add(Wait(10));
        s.Add(Do(a => a.Play.WarpTo("frostpeak", Maps.DefaultSpawn("frostpeak"), North)));
        s.Add(Until(a => W(a).Map.Name == "frostpeak", 200, "back to frostpeak"));
        s.Add(Check(a => W(a).Seed == GameWorld.SeedFor("frostpeak", 1), "a second visit doesn't repeat the first's sequence"));
        s.AddRange(OwlPerches());
        s.Add(Note("== Every door lands Pip on open ground, clear of anything solid and of other doors"));
        s.Add(Do(a => _badDoors = BadDoors()));
        s.Add(Probe(a => _badDoors.Count == 0 ? "all doors land clear" : "bad doors:\n  " + string.Join("\n  ", _badDoors)));
        s.Add(Check(a => _badDoors.Count == 0, "every door's landing is clear"));
        return s;
    }

    private static List<string> _badDoors = new();

    private static List<string> BadDoors()
    {
        var defs = Maps.All.ToDictionary(n => n, Maps.Build);
        // a map can change as the story goes: Mossbrook floods in chapter five, raising the Sanctum's ledge and door
        var flooded = Maps.Build("mossbrook");
        Mossbrook.Flood(flooded.Map);
        var sources = defs.ToList();
        sources.Add(new("mossbrook (flooded)", flooded));
        var bad = new List<string>();
        foreach (var (name, def) in sources)
            foreach (var w in def.Map.Warps)
            {
                string door = $"{name} {w.Area.X},{w.Area.Y} -> {w.TargetMap} {w.TargetPos.X:0.0},{w.TargetPos.Y:0.0}";
                if (!defs.TryGetValue(w.TargetMap, out var to)) { bad.Add(door + ": no such map"); continue; }
                // the Sanctum is only there in the flood; every other door into the vale works flooded or dry
                var targets = w.TargetMap != "mossbrook" ? new[] { to } : name == "sanctum" ? new[] { flooded } : new[] { to, flooded };
                foreach (var target in targets)
                {
                    var m = target.Map;
                    int tx = (int)MathF.Floor(w.TargetPos.X), ty = (int)MathF.Floor(w.TargetPos.Y);
                    var t = m[tx, ty];
                    if (Map.IsSolid(t) || Map.IsHole(t)) bad.Add(door + $": lands on {t}");
                    if (m.Warps.Any(o => o.Area.Contains(tx, ty))) bad.Add(door + ": lands on another door");
                    // what Pip clears to open a way in (a cracked boulder, a leaf drift) is gone by the time he comes out
                    var e = target.Entities.FirstOrDefault(e => e.Solid && e is not CrackedWall and not LeafPile && Vector2.Distance(e.Pos, w.TargetPos) < e.Radius + 0.35f);
                    if (e != null) bad.Add(door + $": lands on a {e.GetType().Name}");
                }
            }
        return bad.Distinct().ToList();
    }

    private static Step AtPerch(string land) => Talk(OwlPost.Landing(land), North);

    private static List<Step> OwlPerches() => new()
    {
        Note("== Pell's owl perches"),
        Check(a => OwlPost.Perches.All(p => Maps.Build(p.Land).Entities.OfType<OwlPerch>().Count(e => e.Land == p.Land) == 1), "every land has its perch"),
        Do(a => a.Play.WarpTo("overworld", OwlPost.Landing("overworld"), North)),
        Until(a => W(a).Map.Name == "overworld", 200, "back in the meadow"),
        Wait(30),
        AtPerch("overworld"),
        Check(a => a.Play.DialogueText?.Contains("worn smooth") == true, "before Pell, it's just an old perch"),
        SkipDialogue(),
        Check(a => a.Save.Has(OwlPost.FoundFlag("overworld")) && !OwlPost.Known(a.Save), "but it counts as found"),

        Do(a => a.Play.WarpTo("frostpeak", new Vector2(12.9f, 31.9f), North)),
        Until(a => W(a).Map.Name == "frostpeak", 200, "up to Frostpeak"),
        Wait(30),
        Talk(new Vector2(12.9f, 31.9f), North),
        Check(a => a.Play.HasDialogue, "talking to Pell"),
        SkipDialogue(),
        Check(a => OwlPost.Known(a.Save), "Pell tells Pip about his owls"),

        AtPerch("frostpeak"),
        Check(a => a.Play.DialogueText?.Contains("little brown owl") == true, "an owl comes to the perch the first time"),
        AdvanceUntil(a => a.Play.DialogueText == "Hoo? Where to?", 200, "the owl asks where to"),
        Until(a => !a.Play.DialogueTyping, 200, "the question typed out"),
        Drawn(2), Shot("w_perch_ask"),
        Press(Btn.Up), Wait(4), Press(Btn.Confirm), Wait(20),
        Check(a => !a.Play.HasDialogue && W(a).Map.Name == "frostpeak", "\"Stay here\" stays"),

        AtPerch("frostpeak"),
        Until(a => a.Play.DialogueText == "Hoo? Where to?" && !a.Play.DialogueTyping, 200, "asked straight away the second time"),
        Press(Btn.Confirm),
        Until(a => W(a).Map.Name == "overworld", 200, "the owls fly Pip to Bramblewick"),
        Wait(30),
        Check(a => Vector2.Distance(P(a).Pos, OwlPost.Landing("overworld")) < 0.5f, "landing by the meadow's perch"),
        Drawn(2), Shot("w_perch_landed"),
        Press(Btn.Inventory), Wait(10), Drawn(2), Shot("w_map_perch"), Press(Btn.Inventory), Wait(10),
    };
}
