using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

public static class TestScripts
{
    public static List<Step> Get(string name, TestRunner t) => name switch
    {
        "tour" => Tour(),
        _ => Smoke(),
    };

    private static GameWorld W(PipApp a) => a.Play.World;
    private static Player P(PipApp a) => a.Play.World.Player;

    private static Step Teleport(float x, float z, float facing = MathHelper.Pi) => Do(a =>
    {
        P(a).Pos = new Vector2(x, z);
        P(a).Facing = facing;
    });

    private static Step Room(int cx, int cy, float lx = 8, float ly = 9) => Teleport(cx * 16 + lx, cy * 12 + ly);

    private static List<Step> StartNewGame() => new()
    {
        Wait(45),
        Press(Btn.Confirm),
        Until(a => a.Scene == a.Play, 200, "game starts"),
        Wait(30),
        SkipDialogue(),
        Wait(10),
    };

    private static List<Step> Smoke()
    {
        var s = new List<Step> { Wait(30), Shot("title") };
        s.AddRange(StartNewGame());
        s.Add(Shot("village_start"));
        return s;
    }

    private static List<Step> Tour()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            // walk to the elder and get the sword
            WalkTo(new Vector2(16.5f, 36.2f)),
            WalkTo(new Vector2(11.5f, 36.2f)),
            WalkTo(new Vector2(10.6f, 36.6f)),
            Move(new Vector2(0, -1), 6),
            Press(Btn.Interact),
            Wait(30),
            Shot("elder_talk"),
            SkipDialogue(),
            Until(a => a.Play.HasDialogue, 60, "item get text"),
            Wait(20),
            Shot("sword_get"),
            SkipDialogue(),
            Check(a => a.Save.HasSword, "has sword"),
            // brambles
            WalkTo(new Vector2(20.5f, 35.5f)),
            WalkTo(new Vector2(23.0f, 31.0f)),
            WalkTo(new Vector2(23.0f, 30.6f)),
            Move(new Vector2(0, -1), 3),
            Press(Btn.Sword), Wait(6),
            Shot("sword_swing"),
            Wait(20),
            Teleport(24.0f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Teleport(22.4f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Teleport(25.4f, 30.6f),
            Press(Btn.Sword), Wait(25),
            Wait(10),
            Check(a => a.Save.Has("brambles_cut"), "brambles cut"),
            Shot("brambles_cut"),
            WalkTo(new Vector2(23.9f, 26f)),
            Shot("meadow_south"),
            Teleport(24f, 18f),
            Wait(60),
            Shot("meadow_mid"),
            Teleport(36f, 19.5f),
            Wait(30),
            Shot("meadow_east"),
            Teleport(8.5f, 24.5f),
            Wait(30),
            Shot("pond"),
            Teleport(24.5f, 13.5f),
            Wait(40),
            Shot("ruin_approach"),
            Teleport(24.5f, 5.0f),
            Wait(40),
            Shot("ruin_arch"),
            WalkTo(new Vector2(24.5f, 2.5f), 120, 0.1f),
            Until(a => W(a).Map.IsDungeon, 120, "enter dungeon"),
            Wait(40),
            Shot("dungeon_entrance"),
            Room(2, 3), Wait(50), Shot("room_2_3_block"),
            Room(0, 3), Wait(50), Shot("room_0_3_locked"),
            Room(0, 2, 8, 7), Wait(90), Shot("room_0_2_bow"),
            Room(1, 2), Wait(50), Shot("room_1_2_bridge"),
            Room(2, 2), Wait(50), Shot("room_2_2_archers"),
            Room(1, 1), Wait(50), Shot("room_1_1_ante"),
            Room(0, 1), Wait(50), Shot("room_0_1_heart"),
            Room(2, 1), Wait(50), Shot("room_2_1_eyes"),
            Do(a => { a.Save.HasBow = true; a.Save.Arrows = 20; }),
            Room(1, 0, 8, 10), Wait(30), Shot("boss_room"),
            Until(a => W(a).All<Golem>().Any(g => g.State == Golem.S.Walk), 400, "boss wakes"),
            Wait(20),
            Shot("boss_awake"),
        });
        return s;
    }
}
