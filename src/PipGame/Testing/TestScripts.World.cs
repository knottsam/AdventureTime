using Microsoft.Xna.Framework;
using PipGame.Core;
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
        s.Add(Check(a => !a.Save.IsExplored("overworld", 24 / SaveData.ExploreBlock, 4 / SaveData.ExploreBlock, 12), "the ruin hollow isn't, yet"));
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
        s.Add(Check(a => a.Save.IsExplored("overworld", 24 / SaveData.ExploreBlock, 4 / SaveData.ExploreBlock, 12), "walking north fills in the ruin hollow"));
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
        return s;
    }
}
