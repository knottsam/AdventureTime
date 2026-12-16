using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>
/// Chapter five from its start: Ottilie's Flippers, the flooded marsh and the swim secrets, then
/// the Mirewood Sanctum from the door to the Tidestone: the tide crystals, the switch basins, the
/// shaft hall, Snapjaw, the sluice wall, the Big Key, Dredgemaw and the last ending.
/// </summary>
public static partial class TestScripts
{
    private static Step Chapter5Start(string map, Vector2 pos, float facing) => Do(a =>
    {
        a.Save = new SaveData
        {
            HasSword = true, HasShield = true, HasBow = true, HasHookshot = true, HasBombs = true, Bombs = 10, Arrows = 20, MaxHp = 20, Hp = 20, Gems = 80, Chapter = 5,
            Equipped = "bombs", HasFan = true, HasFeather = true,
        };
        foreach (var f in new[] { "got:sunstone", "chapter1_done", "brambles_cut", "visited_ruin", "boss_defeated", "got:snowheart", "chapter2_done", "ice_melted", "crab_defeated",
            "got:emberstone", "chapter3_done", "visited_emberkeep", "corvin_defeated", "visited_windspire", "stormwing_defeated", "got:galestone", "chapter4_done" }) a.Save.Set(f);
        a.Scene = a.Play;
        a.Play.Begin(map, pos, facing, false);
    });

    /// <summary>Walks to a dry spot beside a tide crystal and strikes it, then waits for the water to settle.</summary>
    private static Step Strike(Vector2 standAt, float facing, bool low) => new Lambda2(new Step[]
    {
        PathTo(standAt, 1500, 0.12f),
        Face(facing),
        Press(Btn.Sword),
        Until(a => Sanctum.TideLow(W(a)) == low, 60, low ? "the water falls" : "the water rises"),
        Wait(20),
    });

    /// <summary>Clears the pike out of the sanctum, so they don't knock Pip about on a long swim.</summary>
    private static Step NoPike() => Do(a => { foreach (var e in W(a).All<Pike>()) e.Dead = true; });

    private static List<Step> Playthrough5()
    {
        int maxHp = 0;
        return new List<Step>
        {
            Wait(30),
            Chapter5Start("mossbrook", Mossbrook.EntryPos, South),
            Wait(30),
            Check(a => W(a).Map[44, 22] == Tile.Solid && W(a).Map[45, 24] == Tile.Water, "the marsh is flooded and the sanctum has risen"),
            TalkTo("Ottilie", a => a.Save.HasFlippers && !a.Play.HasDialogue, "Ottilie gives Pip the Flippers"),
            Check(a => a.Save.HasFlippers, "Pip has the Flippers"),
            Press(Btn.Inventory), Wait(10), Drawn(2), Shot("t_pack_flippers"), Press(Btn.Left), Wait(10), Drawn(2), Shot("t_pack_controls"), Press(Btn.Inventory), Wait(10),

            // ---------------- a swim across the marsh to the red gem in its reeds (the heart piece is Fen's now)
            Note("== the flooded marsh"),
            PathTo(new Vector2(39.5f, 26.5f), 1500, 0.3f),
            Check(a => P(a).Swimming, "Pip swims in the marsh"),
            Shot("t_swim"),
            PathTo(new Vector2(33.5f, 21.5f), 900, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:mv_reedgem"), 300, "the gem in the marsh reeds"),
            Do(a => { P(a).Pos = new Vector2(40.5f, 26.5f); P(a).Facing = East; P(a).StopMomentum(); }), Wait(30),
            Shot("t_sanctum_outside"),

            // ---------------- the swim secrets in the older lands
            Do(a => a.Play.WarpTo("overworld", Maps.NewGameStart, North)), Wait(70),
            PathTo(new Vector2(Farm.PoolIslet.X + 0.5f, Farm.PoolIslet.Y + 0.5f), 4000, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:hp_deeppond") && !a.Play.HasDialogue, 300, "the heart piece in the pool under the hill"),
            Do(a => a.Play.WarpTo("frostpeak", Frostpeak.EntryPos, East)), Wait(70),
            PathTo(new Vector2(28.5f, 17.5f), 3000, 0.2f),
            AdvanceUntil(a => a.Save.Has("got:hp_spring") && !a.Play.HasDialogue, 300, "the warm spring's heart piece"),
            Shot("t_spring"),

            // ---------------- into the sanctum
            Note("== the Mirewood Sanctum"),
            Do(a => a.Play.WarpTo("mossbrook", Mossbrook.SanctumExitPos, North)), Wait(70),
            PathTo(new Vector2(43.0f, 25.4f), 300, 0.3f),
            Until(a => W(a).Map.Name == "sanctum", 200, "into the sanctum"),
            Wait(60),
            Check(a => a.Save.Has("visited_sanctum") && W(a).Map.Music == "sanctum" && !Sanctum.TideLow(W(a)), "in the sanctum, water high, with its music"),
            Shot("t_entrance"),

            // (0,3): the first crystal drains the basin; the switch on its floor shows the key
            NoPike(),
            PathTo(G(0, 3, 13, 6), 900, 0.3f),
            Strike(G(0, 3, 12.5f, 4.6f), North, true),
            Fight(),
            Check(a => W(a).Map[8, 42] == Tile.Silt, "the basin drains to silt"),
            Shot("t_tide_low"),
            PathTo(G(0, 3, 8.5f, 6.5f), 600, 0.15f),
            Until(a => a.Save.Has("reveal:s_keyA"), 60, "the switch on the basin floor shows a chest"),
            OpenChest(G(0, 3, 3.6f, 5.5f), West),
            Check(a => a.Save.Keys("sanctum") == 1, "the sanctum's first small key"),
            Strike(G(0, 3, 12.5f, 4.6f), North, false),

            // (2,3): the shaft hall, swum at high water
            PathTo(G(2, 3, 2.5f, 5.5f), 900, 0.3f),
            NoPike(),
            PathTo(G(2, 3, 7.5f, 5.5f), 600, 0.3f),
            Check(a => P(a).Swimming, "swimming the shaft hall"),
            Shot("t_shaft_hall"),
            PathTo(G(2, 3, 13.5f, 5.5f), 600, 0.3f),

            // (3,3): drain the basin, press its switch, a heart piece
            PathTo(G(3, 3, 13.5f, 5.5f), 600, 0.3f),
            NoPike(),
            Fight(),
            Strike(G(3, 3, 13.5f, 8.4f), South, true),
            PathTo(G(3, 3, 8.5f, 6.5f), 600, 0.15f),
            Until(a => a.Save.Has("reveal:s_heart"), 60, "the second switch shows a chest"),
            OpenChest(G(3, 3, 3.6f, 2.5f), West),
            Check(a => a.Save.Has("chest:s_heart"), "the sanctum's heart piece"),
            Strike(G(3, 3, 13.5f, 8.4f), South, false),

            // (3,2): swim out to the island
            OpenChest(G(3, 2, 8f, 7.0f), North),
            Check(a => a.Save.Has("chest:s_gems"), "the eel pool's island chest"),
            NoPike(),

            // (1,2) the hub, and (2,2) Snapjaw
            Note("== Snapjaw"),
            PathTo(G(1, 2, 13.5f, 5.5f), 2400, 0.3f),
            Do(a => { foreach (var c in W(a).All<MudCrab>()) if (W(a).InCurrentRoom(c.Pos)) c.Dead = true; }), // they keep to the shore while Pip swims
            PathTo(G(2, 2, 5.5f, 5.5f), 600, 0.3f),
            Until(a => W(a).All<Snapjaw>().Any(s => s.Awake), 120, "Snapjaw wakes"),
            Wait(30), Shot("t_snapjaw"),
            Check(a => W(a).All<Door>().Any(d => d.Id == "s_snapW" && !d.Open), "the den's door shuts behind Pip"),
            new SnapjawFight(),
            Check(a => a.Save.Has("snapjaw_defeated"), "Snapjaw defeated"),
            Until(a => a.Save.Has("reveal:s_keyB"), 120, "the key's chest appears"),
            OpenChest(G(2, 2, 8.5f, 6.6f), North),
            Check(a => a.Save.Keys("sanctum") == 2, "two small keys"),

            // the hub's locked west door, and the sluice
            PathTo(G(1, 2, 1.6f, 5.5f), 1200, 0.2f),
            Face(West), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:s_lockA"), "the hub's west door unlocks"),
            PathTo(G(0, 2, 8.5f, 8.5f), 600, 0.3f),
            Strike(G(0, 2, 3.6f, 8.5f), West, true),
            Fight(),
            PathTo(G(0, 2, 8f, 1.6f), 600, 0.12f),
            Shot("t_sluice"),
            BombAt(North, new Vector2(0, 1)),
            Check(a => a.Save.Has("crack:s_sluice"), "the sluice wall is blasted open"),

            // (0,1): raise the water and swim to the Big Key
            PathTo(G(0, 1, 8f, 10f), 600, 0.3f),
            NoPike(),
            Fight(),
            Strike(G(0, 1, 3.6f, 9.5f), West, false),
            PathTo(G(0, 1, 8f, 3f), 900, 0.2f),
            OpenChest(G(0, 1, 8f, 6.6f), North),
            Check(a => a.Save.HasBigKey("sanctum"), "the sanctum's Big Key"),
            Shot("t_bigkey"),

            // (1,1) through the second lock, and the boss door
            Check(a => W(a).All<Door>().First(d => d.Id == "s_lockB") is var d && d.Mirrored && d.Pos.X < 16 && d.Pos.X > 15, "seen from the Big Key room, the locked door stands in this room's own wall"),
            PathTo(G(0, 1, 14.6f, 6f), 900, 0.1f),
            Face(East), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:s_lockB"), "the antechamber unlocks"),
            PathTo(G(1, 1, 8f, 1.6f), 900, 0.2f),
            Face(North), Press(Btn.Interact), Wait(30),
            Check(a => a.Save.Has("door:s_boss"), "the boss door opens"),

            // (1,0) Dredgemaw
            Note("== Dredgemaw"),
            PathTo(G(1, 0, 8f, 8.6f), 600, 0.3f),
            Until(a => a.Play.HasDialogue || W(a).All<Dredgemaw>().Any(d => d.Awake), 300, "Dredgemaw speaks"), Wait(20), Shot("t_dredgemaw_speech"), SkipDialogue(),
            Until(a => W(a).All<Dredgemaw>().Any(d => d.State == Dredgemaw.S.Swim), 300, "Dredgemaw swims"),
            new DredgeFight(),
            Check(a => a.Save.Has("dredgemaw_defeated"), "Dredgemaw defeated"),
            Check(a => DredgeFight.Strands >= 4, "Dredgemaw was stranded by the falling water, again and again"),
            Check(a => W(a).All<TideCrystal>().Where(c => W(a).Map.RoomOf(c.Pos) == new Point(1, 0)).All(c => c.Drains >= 2), "both crystals had to take their turn"),
            Do(a => maxHp = a.Save.MaxHp),
            Until(a => W(a).All<Pickup>().Any(k => k.Kind == ItemKind.HeartContainer), 200, "heart container appears"),
            Check(a => Sanctum.TideLow(W(a)), "the pool drains when it's beaten"),
            PathTo(G(1, 0, 3.5f, 9.4f), 900, 0.2f),
            Wait(90), // a heart container can be picked up 1.2 seconds after it appears
            Move(new Vector2(0, -1), 20),
            AdvanceUntil(a => !a.Play.HasDialogue && a.Save.MaxHp == maxHp + 2, 600, "Dredgemaw's heart container"),
            Do(a => { var st = W(a).All<Pickup>().FirstOrDefault(k => k.Kind == ItemKind.Tidestone); if (st != null) P(a).Pos = st.Pos + new Vector2(0, 1.4f); }),
            Move(new Vector2(0, -1), 40),
            Until(a => a.Play.HasDialogue || a.Scene is Scenes.EndingScene, 60, "tidestone text"),
            Wait(30),
            Shot("t_tidestone"),
            SkipDialogue(),
            Until(a => a.Scene is Scenes.EndingScene, 200, "chapter five ending"),
            Wait(60 * 16),
            Shot("t_chapter5_ending"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && a.Play.HasDialogue, 200, "chapter six begins"),
            Wait(40),
            Shot("t_chapter6_intro"),
            SkipDialogue(),
            Check(a => a.Save.Chapter == 6 && !a.Save.Cleared && SaveData.Read()?.Has(Vault.StolenFlag) == true, "chapter six saved, the stones stolen"),
            Check(a => W(a).Map.Greyed, "the meadow has gone grey"),
            Drawn(2), Shot("t_grey_meadow"),
        };
    }

    /// <summary>A step towards a goal along the test path finder, or straight at it if there's no path.</summary>
    private static Vector2 Toward(GameWorld w, Vector2 from, Vector2 goal)
    {
        var path = FindPath(w, from, goal);
        if (path != null)
            foreach (var q in path)
                if (Vector2.Distance(q, from) > 0.3f) return Vector2.Normalize(q - from);
        var d = goal - from;
        return d.LengthSquared() > 0.01f ? Vector2.Normalize(d) : Vector2.Zero;
    }

    /// <summary>
    /// Fights Snapjaw: keeps away while it prowls, steps aside when it lines up to charge (so the charge
    /// ends in a wall and flips it), and hits it with the sword while it's on its back.
    /// </summary>
    private sealed class SnapjawFight : Step
    {
        public static int Hits;
        private int _lastHp;
        private bool _shot;

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            if (f == 0) _lastHp = a.Save.Hp;
            if (a.Save.Hp < _lastHp) Hits++;
            a.Save.Hp = a.Save.MaxHp;
            _lastHp = a.Save.Hp;
            var s = w.All<Snapjaw>().FirstOrDefault();
            if (s == null || s.Dead) { a.Input.ScriptMove = Vector2.Zero; t.Log($"Snapjaw beaten in {f} frames, {Hits} hits taken"); return true; }
            if (f > 60 * 150) { t.Fail($"Snapjaw still at {s.Hp} hp ({s.State})"); a.Input.ScriptMove = Vector2.Zero; return true; }
            if (s.Dying) { a.Input.ScriptMove = Vector2.Zero; return false; }
            var to = s.Pos - p.Pos;
            float dist = to.Length();
            var centre = G(2, 2, 8, 6);
            Vector2 mv = Vector2.Zero;
            switch (s.State)
            {
                case Snapjaw.S.Flipped:
                    if (!_shot) { _shot = true; t.RequestShot("t_snapjaw_flipped"); }
                    if (dist > 1.4f) mv = Toward(w, p.Pos, s.Pos);
                    if (dist < 1.8f) { p.Facing = Entity.AngleOf(to); a.Input.ScriptButtons[(int)Btn.Sword] = f % 14 < 2; }
                    break;
                case Snapjaw.S.Aim:
                case Snapjaw.S.Charge:
                    // step off the line it's charging along, towards the middle of the room
                    if (MathF.Abs(to.X) > MathF.Abs(to.Y)) mv = new Vector2(0, p.Pos.Y < centre.Y ? 1 : -1);
                    else mv = new Vector2(p.Pos.X < centre.X ? 1 : -1, 0);
                    break;
                default:
                    if (dist < 4f) mv = Toward(w, p.Pos, p.Pos - Vector2.Normalize(to) * 2 + (centre - p.Pos) * 0.3f);
                    break;
            }
            a.Input.ScriptMove = mv;
            return false;
        }
    }

    /// <summary>
    /// Fights Dredgemaw: waits beside the west crystal while the eel swims, strikes the crystal to drain
    /// the pool under it, runs out over the silt to hit it while it's stranded, and swims back when the
    /// water returns.
    /// </summary>
    private sealed class DredgeFight : Step
    {
        public static int Hits, Strands;
        private int _lastHp;
        private bool _wasStranded, _shot;
        private int _use; // which crystal to strike next: 0 the west one, 1 the east one

        public override bool Run(TestRunner t, int f)
        {
            var a = t.App;
            var w = W(a);
            var p = P(a);
            a.Input.ScriptButtons[(int)Btn.Sword] = false;
            a.Input.ScriptButtons[(int)Btn.Confirm] = false;
            if (f == 0) { _lastHp = a.Save.Hp; Hits = Strands = 0; _use = 0; }
            if (a.Save.Hp < _lastHp) Hits++;
            a.Save.Hp = a.Save.MaxHp;
            _lastHp = a.Save.Hp;
            var e = w.All<Dredgemaw>().FirstOrDefault();
            if (e == null || e.Dead) { a.Input.ScriptMove = Vector2.Zero; t.Log($"Dredgemaw beaten in {f} frames, stranded {Strands} times, {Hits} hits taken"); return true; }
            if (f > 60 * 200) { t.Fail($"Dredgemaw still at {e.Hp} hp ({e.State})"); a.Input.ScriptMove = Vector2.Zero; return true; }
            if (a.Play.HasDialogue) { a.Input.ScriptMove = Vector2.Zero; a.Input.ScriptButtons[(int)Btn.Confirm] = f % 20 < 2; return false; }
            if (e.Dying) { a.Input.ScriptMove = Vector2.Zero; return false; }
            if (f == 90) t.RequestShot("t_dredgemaw");
            if (e.Stranded && !_wasStranded) { Strands++; _use = 1 - _use; } // the crystals take turns
            _wasStranded = e.Stranded;
            // beside the crystal whose turn it is, on the side away from the pool
            var stand = _use == 0 ? G(1, 0, 2.3f, 5.5f) : G(1, 0, 13.7f, 6.5f);
            Vector2 mv = Vector2.Zero;
            if (e.Stranded)
            {
                if (!_shot && e.State == Dredgemaw.S.Stranded) { _shot = true; t.RequestShot("t_dredgemaw_stranded"); }
                var to = e.Pos - p.Pos;
                if (to.Length() > 1.3f) mv = Toward(w, p.Pos, e.Pos);
                if (to.Length() < 1.8f) { p.Facing = Entity.AngleOf(to); a.Input.ScriptButtons[(int)Btn.Sword] = f % 14 < 2; }
            }
            else if (Vector2.Distance(p.Pos, stand) > 0.25f)
                mv = Toward(w, p.Pos, stand);
            else if (!Sanctum.TideLow(w) && e.State is Dredgemaw.S.Swim or Dredgemaw.S.Spit && Vector2.Distance(e.Pos, p.Pos) > 3.9f)
            {
                // strike while the eel is round the far side of the pool, out of lunging reach
                p.Facing = _use == 0 ? East : West;
                a.Input.ScriptButtons[(int)Btn.Sword] = f % 40 < 2;
            }
            a.Input.ScriptMove = mv;
            return false;
        }
    }
}
