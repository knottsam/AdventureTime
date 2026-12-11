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
        return s;
    }
}
