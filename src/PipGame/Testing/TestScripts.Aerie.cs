using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The aerie script: the Gale Isles grown to the east. Aerie and its kite-makers, the storm sprites (their whirl
/// turns the sword; a gust strips it and leaves them dizzy and open; near an edge they blow Pip towards the drop),
/// the lighthouse and Morrow's errand: the lens piece on the rock (the Jump Feather), the one in the rain lake
/// (the Flippers), the cloud-whale coming in to the dock once two are fitted, its back and the last piece behind a
/// bank of cloud (the Gale Fan), the lamp lit and the reward, and the two shells moved out here. Also no way on
/// foot to anything that needs an item.
/// </summary>
public static partial class TestScripts
{
    private static StormSprite SpriteNear(PipApp a, Vector2 at) => W(a).All<StormSprite>().Where(s => !s.Dead).OrderBy(s => Vector2.Distance(s.Pos, at)).FirstOrDefault();

    private static List<Step> AerieTour()
    {
        StormSprite sp = null;
        Vector2 before = Vector2.Zero;
        int gems = 0;
        return new List<Step>
        {
            Wait(30),
            Chapter4Start("galeisles", Gale.EntryPos, North, fan: true),
            Wait(40),
            Check(a => W(a).Map.W == Aerie.GaleW && W(a).Map.H == Aerie.GaleH, "the Gale Isles have grown to 68 by 44"),
            Check(a => W(a).Map.Warps.Any(w => w.TargetMap == "overworld") && W(a).Map.Warps.Any(w => w.TargetMap == "windspire") && !W(a).Map.Warps.Any(w => w.TargetMap == "whale"),
                "the sky road and the spire are where they were, and no whale is at the dock yet"),

            // ---------------- nothing new on foot but Aerie and the lighthouse isle
            Note("== on foot in chapter four"),
            Check(a =>
            {
                var reach = WalkReach(W(a), Gale.EntryPos);
                bool village = reach.Contains(new Point(56, 24)), lighthouse = reach.Contains(new Point(57, 8)), dock = reach.Contains(new Point(57, 33));
                bool rock = reach.Contains(new Point(Aerie.LensRock.X, Aerie.LensRock.Y)), islet = reach.Contains(Aerie.LakeIslet), gang = reach.Contains(new Point(Aerie.Gangway.X, Aerie.Gangway.Bottom - 1));
                Console.WriteLine($"[aerie] on foot: {reach.Count} tiles; Aerie {village}, the lighthouse {lighthouse}, the dock {dock}; the rock {rock}, the lake's islet {islet}, the gangway {gang}");
                return village && lighthouse && dock && !rock && !islet && !gang;
            }, "Aerie, the lighthouse and the dock are a walk away; the rock, the lake's islet and the whale's gangway are not"),
            Do(a =>
            {
                // an older save saw the narrower isles: 12 blocks by 11, the old north-east corner seen
                var old = new char[12 * 11];
                Array.Fill(old, '0');
                old[0 * 12 + 11] = '1';
                a.Save.Explored["galeisles"] = new string(old);
            }),
            Check(a =>
            {
                int bw = (Aerie.GaleW + 3) / 4;
                return a.Save.IsExplored("galeisles", 11, 0, bw) && !a.Save.IsExplored("galeisles", 12, 0, bw) && a.Save.Explored["galeisles"].Length % bw == 0;
            }, "the map page keeps what an older save had seen of the narrower isles"),

            // ---------------- Aerie
            Note("== Aerie"),
            Teleport(56.5f, 24.4f, South), Wait(40),
            Shot("a_aerie"),
            Check(a => W(a).All<Npc>().Count(n => n.Name is "Tamsin" or "Wick" or "Morrow") == 3, "Tamsin, Wick and Morrow are here"),
            TalkTo("Tamsin", a => !a.Play.HasDialogue, "Tamsin the kite-maker"),
            TalkTo("Wick", a => !a.Play.HasDialogue, "Wick"),
            Teleport(57.0f, 31.0f, South), Wait(10), Shot("a_dock_empty"),

            // ---------------- storm sprites
            Note("== storm sprites"),
            Do(a => { foreach (var e in W(a).All<Enemy>().Where(e => e is not StormSprite).ToList()) e.Dead = true; }),
            Do(a => sp = SpriteNear(a, new Vector2(51.5f, 27.5f))),
            KeepHeroAlive(true),
            Check(a => { int hp = sp.Hp; sp.TakeHit(new Hit { Damage = 1, Kind = HitKind.Sword, From = sp.Pos + new Vector2(0, -1), Source = P(a) }); return sp.Hp == hp && sp.Shielded; }, "the sprite's whirl turns the sword"),
            Do(a => { var p = P(a); p.Pos = sp.Pos + new Vector2(2.5f, -1.0f); p.StopMomentum(); sp.Pos = sp.Pos; }),
            Equip("fan"),
            Do(a => { sp.Pos = P(a).Pos + new Vector2(-2.2f, 0); P(a).Facing = West; }),
            Press(Btn.Item), Wait(10),
            Check(a => sp.Stripped == 1 && sp.State == StormSprite.S.Dizzy && !sp.Shielded, "a gust tears its whirl away: dizzy and open"),
            Drawn(2), Shot("a_sprite_dizzy"),
            Do(a => { var p = P(a); var d = Vector2.Normalize(p.Pos - sp.Pos); p.Pos = sp.Pos + d * 0.8f; p.Facing = Entity.AngleOf(-d); }),
            Press(Btn.Sword), Wait(20),
            Check(a => sp.Hp < 2 || sp.Dead, "and the sword bites"),
            Until(a => sp.Dead || sp.Shielded, 400, "it is beaten, or whips up a new whirl"),
            Do(a => sp.Dead = true),
            // near an edge it blows Pip towards the drop
            Do(a =>
            {
                sp = SpriteNear(a, new Vector2(62.5f, 27.5f));
                var w = W(a);
                for (float r = 2.0f; r < 4.2f; r += 0.5f)
                    for (int k = 0; k < 12; k++)
                    {
                        var at = sp.Pos + new Vector2(MathF.Cos(k * 0.52f), MathF.Sin(k * 0.52f)) * r;
                        int tx = (int)MathF.Floor(at.X), ty = (int)MathF.Floor(at.Y);
                        if (Map.IsSolid(w.Map[tx, ty]) || Map.IsHole(w.Map[tx, ty]) || w.BoxBlocked(at, 0.3f, P(a))) continue;
                        bool edge = false;
                        for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) if (w.Map[tx + dx, ty + dy] == Tile.Sky) edge = true;
                        if (!edge) continue;
                        P(a).Pos = at; P(a).StopMomentum();
                        return;
                    }
            }),
            Do(a => before = P(a).Pos),
            Until(a => sp.State == StormSprite.S.Puff, 600, "near the edge, a sprite puffs up its cheeks"),
            Drawn(1), Shot("a_sprite_puff"),
            Do(a => before = P(a).Pos),
            Until(a => sp.State == StormSprite.S.Blow, 60, "and blows"),
            Drawn(1), Shot("a_sprite_blow"),
            Until(a => sp.State != StormSprite.S.Blow, 120, "the blast ends"),
            Check(a => { float moved = Vector2.Distance(P(a).Pos, before); Console.WriteLine($"[aerie] the blast moved Pip {moved:0.00} tiles (state {P(a).State})"); return sp.Blows == 1 && (moved > 0.8f || P(a).State != Player.St.Normal); }, "the blast shoves Pip towards the drop"),
            Do(a => { foreach (var s in W(a).All<StormSprite>()) s.Dead = true; }),
            Until(a => P(a).State == Player.St.Normal, 300, "Pip on his feet"),
            KeepHeroAlive(false),

            // ---------------- the lighthouse
            Note("== the lighthouse"),
            Teleport(57.0f, 10.5f, North), Wait(10),
            TalkTo("Morrow", a => a.Save.Has(Aerie.LampStart) && !a.Play.HasDialogue, "Morrow tells of the broken lens"),
            Check(a => Quests.Log(a.Save).Any(q => q.Title == "The Lighthouse Lens" && !q.Done), "the errand is in the quest log"),
            Teleport(57.0f, 14.5f, North), Wait(10), Drawn(2), Shot("a_lighthouse_dark"),

            // the rock off the point (the Jump Feather)
            Do(a => a.Save.HasFeather = true),
            Teleport(63.5f, 8.5f, East), Wait(10),
            Hop(new Vector2(1, 0), "a_hop"),
            Check(a => Aerie.LensRock.Contains((int)P(a).Pos.X, (int)P(a).Pos.Y), "a hop onto the rock"),
            PathTo(new Vector2(Aerie.LensRock.X + 1.5f, Aerie.LensRock.Y + 0.5f), 200, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:lens_rock") && !a.Play.HasDialogue && P(a).State == Player.St.Normal, 400, "the first piece of the lens"),
            Teleport(Aerie.LensRock.X + 0.5f, Aerie.LensRock.Y + 0.5f, West), Wait(10),
            Hop(new Vector2(-1, 0)),
            Check(a => P(a).Pos.X < 64, "and back"),

            // the rain lake (the Flippers)
            Do(a => a.Save.HasFlippers = true),
            Teleport(50.5f, Aerie.LakeIslet.Y + 0.5f, East), Wait(10),
            Shot("a_rain_lake"),
            WalkInto(new Vector2(1, 0), a => a.Save.Has("got:lens_lake"), 400, "a swim to the lake's islet, and the second piece"),
            AdvanceUntil(a => !a.Play.HasDialogue && P(a).State == Player.St.Normal, 400, "done holding it up"),

            // two pieces fitted: the whale comes in
            Teleport(57.0f, 10.5f, North), Wait(10),
            TalkTo("Morrow", a => Aerie.Fitted(a.Save) == 2 && !a.Play.HasDialogue, "Morrow fits two pieces"),
            Check(a => Aerie.WhaleHere(a.Save) && Aerie.Held(a.Save).Count == 0, "with two pieces in, the whale comes"),
            Teleport(58.5f, 9.0f, North), Wait(10), Drawn(2), Shot("a_lamp_dim"),
            Do(a => a.Play.WarpTo("galeisles", Aerie.DockPos, South)), Wait(80),
            Check(a => W(a).All<DockedWhale>().Any() && W(a).Map[Aerie.Gangway.X, Aerie.Gangway.Y] == Tile.Bridge && W(a).Map.Warps.Any(w => w.TargetMap == "whale"), "the whale is moored at the dock, the gangway down"),
            Shot("a_whale_docked"),

            // ---------------- the whale's back
            Note("== the cloud-whale"),
            WalkInto(new Vector2(0, 1), a => W(a).Map.Name == "whale", 300, "down the gangway onto the whale"),
            Wait(70),
            Check(a => W(a).Map.DisplayName == "The Cloud-Whale" && Vector2.Distance(P(a).Pos, Aerie.WhaleArrival) < 1, "on the cloud-whale's back"),
            Shot("a_whale_back"),
            Do(a => { foreach (var e in W(a).All<Enemy>().ToList()) e.Dead = true; }),
            Teleport(Aerie.HollowGap.X - 0.6f, Aerie.HollowGap.Y + 0.5f, East), Wait(10),
            Shot("a_cloud_bank"),
            Equip("fan"), Face(East), Press(Btn.Item), Wait(40),
            Check(a => a.Save.Has("leaves:" + Aerie.CloudId), "a gust blows the cloud out of the barnacles"),
            PathTo(new Vector2(Aerie.Hollow.X + 2.5f, Aerie.Hollow.Y + 2.5f), 300, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:lens_whale") && !a.Play.HasDialogue && P(a).State == Player.St.Normal, 400, "the last piece of the lens"),
            Shot("a_last_piece"),
            PathTo(new Vector2(6.5f, 11.5f), 900, 0.2f),
            Until(a => a.Save.Has("got:shell_gi_north"), 120, "the shell on the whale's tail"),
            Shot("a_tail"),
            PathTo(new Vector2(22.0f, 18.5f), 900, 0.2f),
            WalkInto(new Vector2(0, 1), a => W(a).Map.Name == "galeisles", 300, "back down to the dock"),
            Wait(70),
            Check(a => Vector2.Distance(P(a).Pos, Aerie.DockPos) < 1, "on the dock"),

            // ---------------- the lamp lit
            Note("== the lamp lit"),
            Do(a => gems = a.Save.Gems),
            Teleport(57.0f, 10.5f, North), Wait(10),
            TalkTo("Morrow", a => a.Save.Has(Aerie.LampDone) && !a.Play.HasDialogue, "Morrow fits the last piece"),
            Check(a => a.Save.Gems == Math.Min(999, gems + 50) && Aerie.Fitted(a.Save) == 3 && Quests.Log(a.Save).Any(q => q.Title == "The Lighthouse Lens" && q.Done), "the lamp is lit: fifty gems, and the errand is done"),
            Until(a => P(a).State == Player.St.Normal && !a.Play.HasDialogue, 200, "done holding up the gems"),
            Teleport(58.5f, 9.0f, North), Wait(30), Drawn(2), Shot("a_lamp_lit"),

            // ---------------- the shell under the leaves on the lighthouse isle
            Teleport(60.5f, 12.6f, North), Wait(10),
            Equip("fan"), Face(North), Press(Btn.Item), Wait(40),
            PathTo(new Vector2(60.5f, 11.5f), 200, 0.2f),
            Until(a => a.Save.Has("got:shell_gi_west"), 120, "the shell under the leaves"),
        };
    }
}
