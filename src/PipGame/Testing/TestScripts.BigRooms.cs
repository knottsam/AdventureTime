using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// The big rooms script: the Sunken Ruin's great hall, two screens wide. It is one room for the
/// camera (which scrolls with Pip but never past the hall's walls), for enemies (which chase across
/// it) and for the dungeon map, and the slide still plays at its doorways.
/// </summary>
public static partial class TestScripts
{
    private static List<Step> BigRooms()
    {
        var hall = new Point(1, 3);
        int entered = 0;
        Goblin goblin = null;
        float CamX(PipApp a) => W(a).Camera.Target.X;

        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)), Wait(70),
            Until(a => P(a).State == Player.St.Normal, 300, "Pip standing in the ruin"),

            Note("== One room, two cells"),
            Check(a => W(a).CurrentRoom == hall, "the entrance is the hall"),
            Check(a => W(a).Map.RoomOf(G(2, 3, 8, 6)) == hall && W(a).Map.RoomOf(G(1, 3, 8, 6)) == hall, "both cells belong to the hall"),
            Check(a => W(a).Map.RoomOf(G(1, 2, 8, 6)) == new Point(1, 2) && W(a).Map.RoomOf(G(0, 3, 8, 6)) == new Point(0, 3), "the rooms around it are still their own"),
            Check(a => W(a).Map.RoomRect(hall) == new Rectangle(16, 36, 32, 12), "the hall is 32 by 12 tiles"),
            Check(a => W(a).All<Enemy>().Where(e => Map.CellOf(e.Pos) == new Point(2, 3)).Any(e => W(a).IsActive(e)), "enemies at the far end are awake"),
            Check(a => MathF.Abs(CamX(a) - 24) < 0.3f, "the camera starts against the hall's west wall"),
            Shot("big_entrance"),

            Note("== Enemies chase across the hall"),
            Do(a =>
            {
                goblin = W(a).All<Goblin>().First(e => W(a).Map.RoomOf(e.Pos) == hall);
                foreach (var e in W(a).All<Enemy>()) if (e != goblin) e.Dead = true;
                goblin.Pos = G(2, 3, 2.5f, 6);
            }),
            Teleport(G(1, 3, 13, 6).X, G(1, 3, 13, 6).Y, East),
            Check(a => !W(a).BoxBlocked(G(1, 3, 15.5f, 6), 0.3f, goblin, ignoreEntities: true), "the old seam doesn't hold enemies back"),
            Do(a => a.Save.Hp = a.Save.MaxHp),
            Until(a => { a.Save.Hp = a.Save.MaxHp; return goblin.Pos.X < 31.5f; }, 300, "the goblin chases Pip into the west half"),
            Do(a => { foreach (var e in W(a).All<Enemy>()) e.Dead = true; foreach (var p in W(a).All<Pickup>()) p.Dead = true; }),

            Note("== Walking across scrolls the camera, with no slide"),
            Do(a => W(a).RoomEntered += r => entered++),
            Teleport(G(1, 3, 8, 6).X, G(1, 3, 8, 6).Y, East), Wait(60),
            PathTo(G(2, 3, 8, 6), 600, 0.2f), Wait(60),
            Check(a => entered == 0 && W(a).RoomTransition <= 0, "no room change inside the hall"),
            Check(a => MathF.Abs(CamX(a) - P(a).Pos.X) < 0.3f, "the camera follows Pip in the middle of the hall"),
            Shot("big_middle"),
            PathTo(G(2, 3, 13.5f, 6), 600, 0.2f), Wait(60),
            Check(a => MathF.Abs(CamX(a) - 40) < 0.3f, "the camera stops at the east wall"),
            Shot("big_east"),
            PathTo(G(1, 3, 3, 6), 900, 0.2f), Wait(60),
            Check(a => entered == 0, "still the same room after walking back"),
            Check(a => MathF.Abs(CamX(a) - 24) < 0.3f, "the camera stops at the west wall"),

            Note("== The doorways still slide"),
            PathTo(G(1, 3, 8, 2), 600, 0.2f),
            WalkTo(G(1, 2, 8, 9), 300, 0.3f),
            Check(a => entered == 1 && W(a).CurrentRoom == new Point(1, 2), "went north into the bridge room"),
            Wait(40),
            WalkTo(G(1, 3, 8, 3), 300, 0.3f),
            Until(a => W(a).RoomTransition <= 0 && P(a).State == Player.St.Normal, 120, "the slide back is over"),
            Check(a => entered == 2 && W(a).CurrentRoom == hall && P(a).Pos.Y > 36.5f, "back in the hall, just inside it"),
            Wait(40),
            Check(a => MathF.Abs(CamX(a) - 24) < 0.3f, "the camera is on the hall's west end"),
            PathTo(G(1, 3, 2, 6), 600, 0.2f),
            WalkTo(G(0, 3, 13, 6), 300, 0.3f),
            Check(a => entered == 3 && W(a).CurrentRoom == new Point(0, 3), "went west into the west hall"),
            Wait(40),
            WalkTo(G(1, 3, 3, 6), 300, 0.3f),
            Until(a => W(a).RoomTransition <= 0 && P(a).State == Player.St.Normal, 120, "the slide back is over"),
            Check(a => entered == 4 && W(a).CurrentRoom == hall && P(a).Pos.X > 16.5f, "back in the hall from the west"),
            Check(a => W(a).RoomEntryPos.X > 17f, "a fall would put Pip back inside the hall, not in the doorway"),

            Note("== The dungeon map"),
            Check(a => a.Save.Has("room:dungeon:1,3") && !a.Save.Has("room:dungeon:2,3"), "the map knows the hall by one name"),
            Drawn(10),
            Shot("big_map"),
        });
        s.AddRange(CinderPit());
        s.AddRange(MillFloor());
        return s;
    }

    /// <summary>Ember Keep's Cinder Pit: an arena two screens tall, fought in two waves behind shut doors.</summary>
    private static List<Step> CinderPit()
    {
        var pit = new Point(2, 2);
        int entered = 0;
        Door Shutter(PipApp a, string id) => W(a).All<Door>().First(d => d.Id == id);
        bool Foes(PipApp a) => W(a).All<Enemy>().Any(e => W(a).InCurrentRoom(e.Pos));
        float CamZ(PipApp a) => W(a).Camera.Target.Z;

        return new List<Step>
        {
            Note("== The Cinder Pit"),
            Chapter3Start("emberkeep", Cinder.KeepEntryPos, North), Wait(60),
            Do(a => { foreach (var e in W(a).All<Enemy>()) if (W(a).InCurrentRoom(e.Pos)) e.Dead = true; }),
            Check(a => W(a).Map.RoomRect(pit) == new Rectangle(32, 24, 16, 24), "the pit is 16 by 24 tiles"),
            Check(a => Cinder.PitSecondWaveAt.All(p => W(a).TileAt(p) == Tile.Floor && W(a).Map.RoomOf(p) == pit), "the second wave arrives on open floor inside the pit"),
            Check(a => Shutter(a, "e_gauntletW").Open && Shutter(a, "e_pitW").Open, "both doors stand open"),
            Teleport(G(1, 3, 13, 6).X, G(1, 3, 13, 6).Y, East), Wait(20),
            PathTo(G(2, 3, 3, 6), 600, 0.3f),
            Check(a => W(a).CurrentRoom == pit, "into the pit from the entrance"),
            Until(a => !Shutter(a, "e_gauntletW").Open && !Shutter(a, "e_pitW").Open, 120, "both doors shut behind Pip"),
            Check(a => CamZ(a) > 42.5f, "the camera starts on the pit's south end"),
            Do(a => W(a).RoomEntered += r => entered++),
            Shot("pit_south"),

            Note("== First wave"),
            // the first wave is cleared outright: Fight would carry straight on into the second, which comes the frame after
            Do(a => { foreach (var e in W(a).All<Enemy>()) if (W(a).InCurrentRoom(e.Pos)) e.Dead = true; }),
            Until(a => Foes(a), 120, "the second wave bursts in"),
            Check(a => W(a).All<Beetle>().Count(b => W(a).InCurrentRoom(b.Pos)) == 2 && W(a).All<Goblin>().Count(g => W(a).InCurrentRoom(g.Pos)) == 1, "two magma beetles and a goblin"),
            Check(a => !Shutter(a, "e_gauntletW").Open && !Shutter(a, "e_pitW").Open && !a.Save.Has("reveal:e_bombs"), "the doors stay shut between waves"),
            Wait(10), Shot("pit_second_wave"),

            Note("== Second wave"),
            Fight(3600),
            Until(a => a.Save.Has("reveal:e_bombs") && a.Save.Has("reveal:e_gems"), 120, "the chests appear"),
            Until(a => Shutter(a, "e_gauntletW").Open && Shutter(a, "e_pitW").Open, 120, "both doors open"),
            Check(a => entered == 0, "the whole fight was in one room"),
            Do(a => { foreach (var p in W(a).All<Pickup>()) p.Dead = true; }),
            OpenChest(G(2, 3, 8f, 6.6f), North),
            Check(a => a.Save.HasBombs, "the Bomb Bag"),

            Note("== Across the moat"),
            PathTo(G(2, 2, 4, 6), 900, 0.3f), Wait(60),
            Check(a => entered == 0 && W(a).CurrentRoom == pit, "still in the pit north of the moat"),
            Check(a => MathF.Abs(CamZ(a) - 30.6f) < 0.3f, "the camera stops at the pit's north wall"),
            Shot("pit_north"),
            OpenChest(G(2, 2, 7.5f, 9.6f), North),
            Check(a => a.Save.Has("chest:e_gems"), "the red gems"),
            PathTo(G(2, 2, 1.5f, 6), 600, 0.3f),
            WalkTo(G(1, 2, 13, 6), 300, 0.3f),
            Check(a => entered == 1 && W(a).CurrentRoom == new Point(1, 2), "out of the north door into the hub"),
            Drawn(10), Shot("pit_map"),
        };
    }
    /// <summary>The Windmill Spire's mill floor: the hub and the block room as one hall, both Gale Fan puzzles in it.</summary>
    private static List<Step> MillFloor()
    {
        var mill = new Point(1, 2);
        int entered = 0;
        Vector2 blockStart = Vector2.Zero;
        PushBlock Block(PipApp a) => W(a).All<PushBlock>().First(b => W(a).Map.RoomOf(b.Pos) == mill);
        Step KillHere() => Do(a => { foreach (var e in W(a).All<Enemy>()) if (W(a).InCurrentRoom(e.Pos)) e.Dead = true; foreach (var p in W(a).All<Pickup>()) p.Dead = true; });

        return new List<Step>
        {
            Note("== The Windmill Spire's mill floor"),
            Chapter4Start("windspire", Gale.SpireEntryPos, North, fan: true), Wait(60),
            Check(a => W(a).Map.RoomRect(mill) == new Rectangle(16, 24, 32, 12) && W(a).Map.RoomOf(G(2, 2, 8, 6)) == mill, "the hub and the block room are one hall"),
            PathTo(G(1, 3, 8, 2), 600, 0.3f),
            WalkTo(G(1, 2, 8, 9.6f), 300, 0.3f),
            Until(a => W(a).CurrentRoom == mill && W(a).RoomTransition <= 0, 120, "onto the mill floor"),
            KillHere(),
            Do(a => { blockStart = Block(a).Pos; W(a).RoomEntered += r => entered++; }),
            Gust(North), Wait(30),
            Check(a => a.Save.Has("pinwheel:w_hub"), "the hub's pinwheel turns"),
            PathTo(G(2, 2, 4.4f, 5.5f), 900, 0.08f), Wait(40),
            Check(a => entered == 0 && W(a).Camera.Target.X > 34 && MathF.Abs(W(a).Camera.Target.X - P(a).Pos.X) < 0.3f, "walked to the east end with no slide, the camera following"),
            Gust(East), Wait(40),
            Check(a => Block(a).Pos != blockStart && !a.Save.Has("switch:w_sw"), "one gust moves the block, not yet onto the switch"),
            Shot("mill_east"),
            PathTo(G(1, 2, 8, 10), 900, 0.3f),
            WalkTo(G(1, 3, 8, 3), 300, 0.3f),
            Until(a => W(a).CurrentRoom == new Point(1, 3) && W(a).RoomTransition <= 0, 120, "out to the entrance"),
            WalkTo(G(1, 2, 8, 9.6f), 300, 0.3f),
            Until(a => W(a).CurrentRoom == mill && W(a).RoomTransition <= 0, 120, "back onto the mill floor"),
            Check(a => Block(a).Pos == blockStart, "the unsolved block is back where it started"),
            Drawn(10), Shot("mill_map"),
        };
    }
}
