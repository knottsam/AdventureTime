using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;
using static PipGame.Testing.TestRunner;

namespace PipGame.Testing;

/// <summary>Scripts for the game's systems: menus, dialogue, checkpoint, spawns, traps, audio and saving.</summary>
public static partial class TestScripts
{
    private static List<Step> Menus()
    {
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Do(a => { a.Save.HasSword = a.Save.HasShield = a.Save.HasBow = true; a.Save.Arrows = 12; a.Save.Gems = 37; }),
            Press(Btn.Pause), Wait(10),
            Shot("m_pause"),
            Press(Btn.Down), Wait(4),
            Press(Btn.Confirm), Wait(20),
            Check(a => SaveData.Exists(), "save file written"),
            Shot("m_saved_toast"),
            Press(Btn.Inventory), Wait(10),
            Shot("m_inventory"),
            Press(Btn.Inventory), Wait(10),
            Check(a => !a.Play.HasOverlay, "inventory closed"),
            // Controls: rebind the sword to K (the item key moves to J), then a gamepad button
            Press(Btn.Pause), Wait(6),
            Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4), Press(Btn.Down), Wait(4),
            Press(Btn.Confirm), Wait(10),
            Shot("m_controls"),
            Press(Btn.Confirm), Wait(4),
            Do(a => a.Input.Inject(key: "W")), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "J", "a movement key is refused"),
            Do(a => a.Input.Inject(key: "K")), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "K" && a.Settings.KeyBindings["Item"][0] == "J", "sword and item keys swapped"),
            Check(a => a.Input.Label(Btn.Sword) == "K" && a.Input.Expand("Press {Sword}.") == "Press K.", "prompts follow the new key"),
            Shot("m_controls_swapped"),
            Press(Btn.Confirm), Wait(4),
            Do(a => a.Input.Inject(pad: "LB")), Wait(4),
            Check(a => a.Settings.PadBindings["Sword"][0] == "LB" && !a.Settings.PadBindings["Shield"].Contains("LB"), "sword on LB, taken from the shield"),
            Check(a => SaveData.Exists() && File.ReadAllText(Path.Combine(SaveData.SaveDir, "settings.json")).Contains("\"LB\""), "bindings saved"),
            Do(a => a.Input.UsingGamepad = true),
            Check(a => a.Input.Label(Btn.Sword) == "LB" && a.Input.Label(Btn.Item) == "Y", "gamepad prompts"),
            Wait(2),
            Shot("m_controls_pad"),
            // cancelling leaves the binding alone
            Press(Btn.Confirm), Wait(4),
            Do(a => a.Input.Inject(key: "Escape")), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "K", "cancel keeps the binding"),
            // reset to defaults is the row above Sword
            Press(Btn.Up), Wait(4), Press(Btn.Confirm), Wait(4),
            Check(a => a.Settings.KeyBindings["Sword"][0] == "J" && a.Settings.PadBindings["Sword"][0] == "X", "reset to defaults"),
            Press(Btn.Back), Wait(6),
            Check(a => a.Play.HasOverlay, "back to the pause menu"),
            Press(Btn.Back), Wait(6),
            Check(a => !a.Play.HasOverlay, "pause closed"),
            // an older settings file, from before the Jump button: Jump takes RT from the shield, which keeps LT and LB,
            // but never takes a key some other action has as its only one
            Check(a =>
            {
                var pad = Bindings.DefaultPad();
                pad.Remove("Jump");
                pad["Shield"] = new() { "LT", "RT", "LB" };
                Bindings.Complete(pad, Bindings.DefaultPad());
                var keys = Bindings.DefaultKeys();
                keys.Remove("Jump");
                keys["Interact"] = new() { "O" };
                Bindings.Complete(keys, Bindings.DefaultKeys());
                return pad["Jump"].SequenceEqual(new[] { "RT" }) && pad["Shield"].SequenceEqual(new[] { "LT", "LB" })
                    && keys["Jump"].Count == 0 && keys["Interact"].SequenceEqual(new[] { "O" });
            }, "an older settings file gains Jump on RT, taken from the shield's spares"),
            // every action's own key, held on a real keyboard, reaches the game through the bindings (scripts press the
            // virtual buttons directly, so this is the only check of the read itself: the Jump Feather's O once did nothing)
            Check(a =>
            {
                var input = new Input();
                foreach (var b in Bindings.Remappable)
                {
                    var key = Enum.Parse<Microsoft.Xna.Framework.Input.Keys>(Bindings.DefaultKeys()[b.ToString()][0]);
                    input.FakeKeys = new Microsoft.Xna.Framework.Input.KeyboardState(key);
                    input.Update(true);
                    if (!input.Down(b)) { Console.WriteLine($"  {key} did not press {b}"); return false; }
                    input.FakeKeys = new Microsoft.Xna.Framework.Input.KeyboardState();
                    input.Update(true);
                }
                return true;
            }, "each action's key presses it, Jump on O included"),
            Do(a => a.Input.UsingGamepad = false),
            // talk to the shopkeeper and buy arrows
            Teleport(37.5f, 36.9f, North),
            Press(Btn.Interact),
            AdvanceUntil(a => a.Play.HasDialogue, 60, "shop dialogue"),
            Wait(60),
            Shot("m_shop"),
            Press(Btn.Confirm), Wait(20),
            SkipDialogue(),
            Check(a => a.Save.Arrows == 22 && a.Save.Gems == 22, "bought 10 arrows for 15 gems"),
            // game over
            Do(a => a.Save.Hp = 1),
            Teleport(24f, 27.5f, North),
            Do(a => a.Play.World.Add(new Slime(new Vector2(24f, 26.6f)))),
            Until(a => a.Play.HasOverlay, 600, "game over screen"),
            Wait(20),
            Shot("m_gameover"),
            Press(Btn.Confirm),
            Until(a => !a.Play.HasOverlay && a.Play.World.Player.State == Player.St.Normal && a.Save.Hp == 6, 200, "respawned"),
            Wait(30),
            // return to entrance: one press only asks, the second goes
            Teleport(30.5f, 20.5f, North), Wait(20),
            Press(Btn.Pause), Wait(6),
            Press(Btn.Up), Wait(4), Press(Btn.Up), Wait(4),
            Press(Btn.Confirm), Wait(10),
            Shot("m_return_confirm"),
            Check(a => a.Play.HasOverlay && Vector2.Distance(P(a).Pos, new Vector2(30.5f, 20.5f)) < 0.5f, "one press only asks to confirm"),
            Press(Btn.Confirm),
            Until(a => !a.Play.HasOverlay && Vector2.Distance(P(a).Pos, Maps.DefaultSpawn("overworld")) < 1f, 200, "back at the entrance"),
            Wait(30),
            Check(a => a.Save.HasBow && a.Save.Hp == 6, "items and health kept"),
            Shot("m_returned"),
            // quit to title and continue: quitting saves, so nothing since the last save is lost
            Do(a => _gemsAtQuit = a.Save.Gems),
            Press(Btn.Pause), Wait(6),
            Press(Btn.Up), Wait(4),
            Press(Btn.Confirm),
            Until(a => a.Scene is Scenes.TitleScene, 200, "title"),
            Wait(50),
            Shot("m_title_continue"),
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play, 200, "continued"),
            Wait(40),
            Check(a => a.Save.HasBow && a.Save.Gems == _gemsAtQuit, "loaded the game as it was on quitting"),
            Shot("m_continued"),
            // buy a Healing Tonic (second on the shelf: arrows, tonic, nothing)
            Do(a => a.Save.Gems = 50),
            Teleport(37.5f, 36.9f, North),
            Press(Btn.Interact),
            AdvanceUntil(a => a.Play.HasDialogue, 60, "shop dialogue"),
            Until(a => !a.Play.DialogueTyping, 300, "Mira's question typed out"),
            Press(Btn.Right), Wait(4),
            Shot("m_shop_tonic"),
            Press(Btn.Confirm), Wait(20),
            SkipDialogue(),
            Check(a => a.Save.HasTonic && a.Save.Gems == 50 - Npcs.TonicCost, "bought a Healing Tonic"),
            Shot("m_tonic_hud"),
            // a fatal blow drinks it instead of ending the game
            Do(a => a.Save.Hp = 1),
            Teleport(24f, 27.5f, North),
            Do(a => a.Play.World.Add(new Slime(new Vector2(24f, 26.6f)))),
            Until(a => !a.Save.HasTonic, 600, "tonic drunk"),
            Wait(10),
            Shot("m_tonic_drunk"),
            Check(a => P(a).State != Player.St.Dead && a.Save.Hp == a.Save.MaxHp, "the tonic saved Pip"),
        });
        return s;
    }

    /// <summary>Turning pages next to an NPC mustn't restart the conversation; Back on a question picks the last answer.</summary>
    private static List<Step> Dialogue()
    {
        int answer = -1;
        // a real key sets several virtual buttons at once: E is Interact + Confirm, Space is Sword + Confirm
        static Step[] Key(params Btn[] bs) => new[]
        {
            Do(a => { foreach (var b in bs) a.Input.ScriptButtons[(int)b] = true; }),
            Wait(2),
            Do(a => { foreach (var b in bs) a.Input.ScriptButtons[(int)b] = false; }),
        };
        var E = new[] { Btn.Interact, Btn.Confirm };
        var Space = new[] { Btn.Sword, Btn.Confirm };
        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            // stand facing Mira, so a press that leaked through would talk to her instead
            Teleport(37.5f, 36.9f, North),
            Wait(10),
            Check(a => P(a).FindInteractable() != null, "facing the shopkeeper"),
            Do(a => { a.Play.Talking = P(a).FindInteractable(); a.Play.Say("Test", new[] { "Page one.", "Page two.", "Page three." }); a.Play.Talking = null; }),
            Wait(30),
            Shot("d_next_hint"),
        });
        s.AddRange(Key(E));
        s.AddRange(new[]
        {
            Wait(30),
            Check(a => a.Play.DialogueText == "Page two.", "E turns to page two"),
        });
        s.AddRange(Key(Space));
        s.AddRange(new[]
        {
            Wait(30),
            Check(a => a.Play.DialogueText == "Page three.", "Space turns to page three"),
            Shot("d_close_hint"),
        });
        s.AddRange(Key(E));
        s.Add(Check(a => !a.Play.HasDialogue, "E on the last page closes it"));
        s.Add(Wait(2));
        s.AddRange(Key(E));
        s.AddRange(new[]
        {
            Wait(4),
            Check(a => !a.Play.HasDialogue, "a mashed press straight after doesn't reopen it"),
            Wait(30),
        });
        s.AddRange(Key(E));
        s.AddRange(new[]
        {
            Wait(10),
            Check(a => a.Play.HasDialogue, "a deliberate press talks to her again"),
            SkipDialogue(),
            Do(a => a.Play.Ask("Test", "Yes or no?", new[] { "Yes", "No" }, i => answer = i)),
            Wait(40),
            Press(Btn.Back), Wait(4),
            Check(a => answer == 1, "Back picks the last answer"),
            // the sword button swings at a sign rather than reading it (fighting next to one mustn't open it)
            Do(a => a.Save.HasSword = true),
            Teleport(25.5f, 37.4f, North), Wait(30),
            Check(a => P(a).FindInteractable() is SignPost, "facing the village sign"),
            Press(Btn.Sword), Wait(4),
            Check(a => !a.Play.HasDialogue && P(a).State == Player.St.Swing, "the sword button swings at a sign instead of reading it"),
            Wait(40),
            Press(Btn.Interact), Wait(10),
            Check(a => a.Play.HasDialogue, "the talk button still reads it"),
            SkipDialogue(),
            // and so it does at a perch or a person: only the talk button talks (fighting near them mustn't start a conversation)
            Teleport(OwlPost.Landing("overworld").X, OwlPost.Landing("overworld").Y, North), Wait(30),
            Check(a => P(a).FindInteractable() is OwlPerch, "facing the meadow's owl perch"),
            Press(Btn.Sword), Wait(4),
            Check(a => !a.Play.HasDialogue && P(a).State == Player.St.Swing, "the sword button swings at a perch"),
            Wait(40),
            Do(a =>
            {
                var n = W(a).All<Npc>().First(n => !W(a).BoxBlocked(n.Pos + new Vector2(0, 0.9f), P(a).Radius, P(a)));
                P(a).Pos = n.Pos + new Vector2(0, 0.9f);
                P(a).Facing = North;
            }),
            Wait(20),
            Check(a => P(a).FindInteractable() is Npc, "facing someone in the village"),
            Press(Btn.Sword), Wait(4),
            Check(a => !a.Play.HasDialogue && P(a).State == Player.St.Swing, "the sword button swings beside a person"),
            Wait(40),
            Press(Btn.Interact), Wait(10),
            Check(a => a.Play.HasDialogue, "the talk button talks to them"),
            SkipDialogue(),
        });
        return s;
    }

    /// <summary>Game over in a dungeon: back at the entrance until the boss door is open, then just outside it.
    /// Also checks the frost and fire variants' tricks.</summary>
    private static List<Step> Checkpoint()
    {
        static Step[] DieAndContinue(string what) => new[]
        {
            Do(a => { a.Save.Hp = 1; P(a).Invuln = 0; }),
            Do(a => W(a).Add(new Slime(P(a).Pos + new Vector2(0, -0.4f)))),
            Until(a => a.Play.HasOverlay, 600, "game over screen (" + what + ")"),
            Wait(20),
            Press(Btn.Confirm),
            Until(a => !a.Play.HasOverlay && P(a).State == Player.St.Normal && a.Save.Hp == 6, 200, "respawned (" + what + ")"),
            Wait(10),
        };
        static Step Near(Vector2 target, string what) => Check(a => Vector2.Distance(P(a).Pos, target) < 0.6f, what);
        static Step SpotIsClear(string map) => Check(a =>
            W(a).Map.Name == map && !Map.IsSolid(W(a).TileAt(Maps.BossCheckpointPos)) && W(a).TileAt(Maps.BossCheckpointPos) is not (Tile.Pit or Tile.Lava)
            && !W(a).BoxBlocked(Maps.BossCheckpointPos, P(a).Radius, P(a)), "checkpoint spot is clear in " + map);
        static Step Warp(string map) => Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map)));

        var s = new List<Step>();
        s.AddRange(StartNewGame());
        s.Add(Do(a => { a.Save.HasSword = a.Save.HasShield = true; }));

        // the Sunken Ruin, boss door still sealed: back to the entrance
        s.Add(Warp("dungeon"));
        s.Add(Until(a => W(a).Map.Name == "dungeon" && P(a).State == Player.St.Normal, 200, "in the ruin"));
        s.Add(Wait(30));
        s.AddRange(DieAndContinue("door sealed"));
        s.Add(Near(Maps.DefaultSpawn("dungeon"), "respawned at the ruin entrance"));

        // boss door open: back just outside it, facing it
        s.Add(Do(a => a.Save.Set("door:" + Maps.BossDoorId("dungeon"))));
        s.AddRange(DieAndContinue("door open"));
        s.Add(Near(Maps.BossCheckpointPos, "respawned outside the boss door"));
        s.Add(SpotIsClear("dungeon"));
        s.Add(Wait(60));
        s.Add(Check(a => !W(a).All<Enemy>().Any(e => W(a).Map.RoomOf(e.Pos) == W(a).Map.RoomOf(Maps.BossCheckpointPos)), "the room before the boss stays cleared"));
        s.Add(Shot("c_checkpoint_ruin"));

        // saving in the dungeon now stores the checkpoint too
        s.Add(Do(a => a.Play.SaveGame()));
        s.Add(Check(a => Vector2.Distance(new Vector2(a.Save.X, a.Save.Z), Maps.BossCheckpointPos) < 0.01f, "save stores the checkpoint"));

        // the other two dungeons put Pip somewhere clear as well
        foreach (var map in new[] { "icetemple", "emberkeep" })
        {
            s.Add(Warp(map));
            s.Add(Until(a => W(a).Map.Name == map && P(a).State == Player.St.Normal, 200, "in " + map));
            s.Add(SpotIsClear(map));
        }

        // frost slimes chill on contact, fire slimes leave embers where they land
        s.Add(Warp("overworld"));
        s.Add(Until(a => W(a).Map.Name == "overworld" && P(a).State == Player.St.Normal, 200, "back outside"));
        s.Add(KeepHeroAlive(true));
        s.Add(Do(a => { P(a).Invuln = 0; W(a).Add(new Slime(P(a).Pos + new Vector2(0, -0.3f), frost: true)); }));
        s.Add(Until(a => P(a).Chill > 0, 300, "frost slime chills Pip"));
        s.Add(Check(a => W(a).All<Slime>().Any(sl => sl.Frost && sl.MaxHp == 3), "frost slimes have 3 HP"));
        s.Add(Do(a => { foreach (var sl in W(a).All<Slime>()) sl.Dead = true; }));
        s.Add(Do(a => W(a).Add(new Slime(P(a).Pos + new Vector2(2.5f, 0)) { Fire = true })));
        s.Add(Until(a => W(a).All<EmberPatch>().Any(), 300, "fire slime leaves embers"));
        s.Add(Shot("c_embers"));
        s.Add(KeepHeroAlive(false));
        return s;
    }

    /// <summary>True if a box of this half-size around a point overlaps a solid tile (tiles only: no entities, no room bounds).</summary>
    private static bool TileBlocked(GameWorld w, Vector2 c, float half)
    {
        for (int y = (int)MathF.Floor(c.Y - half); y <= (int)MathF.Floor(c.Y + half); y++)
        for (int x = (int)MathF.Floor(c.X - half); x <= (int)MathF.Floor(c.X + half); x++)
            if (w.Map.SolidAt(x, y)) return true;
        return false;
    }

    /// <summary>Every enemy in every map must start somewhere it can move: not inside a tree, rock, wall or hole.</summary>
    private static List<Step> Spawns()
    {
        var s = new List<Step> { Wait(30), Chapter3Start("overworld", Maps.NewGameStart, North), Wait(20) };
        foreach (var map in Maps.All)
        {
            s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
            s.Add(Wait(70));
            s.Add(Check(a =>
            {
                var w = W(a);
                var bad = w.All<Enemy>().Where(e => !e.Dead && e is not Golem && e is not Crab && e is not Corvin && e is not Stormwing && e is not Pike && e is not Dredgemaw && e is not MagmaSalamander && e is not Crayfish // pike, the eel and Siltclaw live in the water, Cinderjaw in the lava
                    && (TileBlocked(w, e.Pos, e.Radius) && !(e.SkimsWater && w.TileAt(e.Pos) == Tile.Water) || !e.Flies && Map.IsHole(w.TileAt(e.Pos)))).ToList(); // bats and storm sprites fly over holes, marsh lights over deep water
                foreach (var e in bad) Console.WriteLine($"[spawns] {map}: {e.GetType().Name} at {e.Pos} on {w.TileAt(e.Pos)}");
                return bad.Count == 0;
            }, $"no enemy starts stuck in {map}"));
            if (!Maps.IsDungeonMap(map)) continue;
            // nothing solid may stand in an open doorway or on the tile just inside it, where
            // Pip arrives after a room transition
            s.Add(Check(a =>
            {
                var w = W(a);
                var tiles = new List<Point>();
                for (int cy = 0; cy < w.Map.H / Map.RoomH; cy++)
                for (int cx = 0; cx < w.Map.W / Map.RoomW; cx++)
                {
                    int ox = cx * Map.RoomW, oy = cy * Map.RoomH;
                    foreach (var (dx, dy, ix, iy) in new[] { (7, 0, 7, 1), (8, 0, 8, 1), (7, 11, 7, 10), (8, 11, 8, 10), (0, 5, 1, 5), (0, 6, 1, 6), (15, 5, 14, 5), (15, 6, 14, 6) })
                    {
                        if (w.Map.SolidAt(ox + dx, oy + dy)) continue; // no doorway on this side
                        tiles.Add(new Point(ox + dx, oy + dy));
                        tiles.Add(new Point(ox + ix, oy + iy));
                    }
                }
                bool ok = true;
                foreach (var e in w.Entities)
                {
                    if (!e.Solid || e.Dead || e is Enemy || e is Door || e is CrackedWall || e is VaultIce || e is Player) continue; // doors, cracked walls and the vault's ice wall belong there
                    var h = e.CollHalf;
                    foreach (var t in tiles)
                        if (MathF.Abs(e.Pos.X - (t.X + 0.5f)) < h.X + 0.5f && MathF.Abs(e.Pos.Y - (t.Y + 0.5f)) < h.Y + 0.5f)
                        {
                            Console.WriteLine($"[spawns] {map}: {e.GetType().Name} at {e.Pos} blocks the doorway at {t}");
                            ok = false;
                            break;
                        }
                }
                return ok;
            }, $"no solid object blocks a doorway in {map}"));
        }
        // and if Pip ever does end up on top of something solid, Pip can walk off it
        Vector2 start = Vector2.Zero;
        s.AddRange(new[]
        {
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)), Wait(70),
            Until(a => P(a).State == Player.St.Normal, 300, "Pip standing in the ruin"),
            Do(a =>
            {
                var w = W(a);
                foreach (var e in w.All<Enemy>()) e.Dead = true;
                bool Open(Vector2 q) => w.TileAt(q) is Tile.Floor or Tile.Carpet;
                // any solid thing in this room with open floor to its south
                var thing = w.Entities.FirstOrDefault(e => e.Solid && !e.Dead && e is not Door && e is not Enemy && e is not Player
                    && w.InCurrentRoom(e.Pos) && Open(e.Pos + new Vector2(0, 1)) && Open(e.Pos + new Vector2(0, 1.6f)));
                if (thing == null) return;
                P(a).Pos = thing.Pos + new Vector2(0.05f, 0.05f);
                start = P(a).Pos;
            }),
            Check(a => start != Vector2.Zero, "found something solid to stand Pip on"),
            Wait(5),
            Move(new Vector2(0, 1), 12),
            Check(a => Vector2.Distance(P(a).Pos, start) > 0.4f, "Pip walks off something solid it was stuck on"),
        });
        return s;
    }

    /// <summary>
    /// No map has a pocket Pip can get into but not out of (see <see cref="TrapSearch"/>), with
    /// every puzzle untouched and again with every puzzle solved (bridges raised, switches held), and
    /// with the Jump Feather it reaches nothing new on the older maps except the jump secrets.
    /// </summary>
    /// <summary>The only places on the older maps that the Jump Feather is meant to open up.</summary>
    private static readonly (string map, Rectangle area)[] JumpSecrets =
    {
        ("overworld", new Rectangle(33, 39, 1, 1)),     // the village-pond islet
        ("frostpeak", new Rectangle(28, 32, 3, 3)),     // the snowy patch inside the crack
        ("upperslopes", new Rectangle(5, 7, 9, 6)),     // the Floe Tarn: its floes and island (the Flippers reach no more)
        ("cinder", new Rectangle(23, 32, 3, 3)),        // the rock inside the lava ring
        ("galeisles", new Rectangle(32, 35, 2, 2)),     // the little rock east of Landing Isle
        ("cinder", new Rectangle(37, 9, 3, 1)),         // the ledge in front of the Smoke Hole...
        ("cinder", new Rectangle(38, 8, 1, 1)),         // ...and its mouth
        ("galeisles", new Rectangle(65, 8, 2, 2)),     // the rock off the lighthouse isle's point (a piece of the lens)
    };

    /// <summary>The only dry land the Flippers are meant to open up (the Sanctum's ledge only once the marsh floods).</summary>
    private static readonly (string map, Rectangle area, bool flood)[] SwimSecrets =
    {
        ("overworld", new Rectangle(62, 48, 1, 1), false),     // the islet in the pool under the hill at Bramble Farm, up the mill race
        ("frostpeak", new Rectangle(28, 17, 1, 1), false),     // the rock in the warm spring
        ("cinder", new Rectangle(10, 47, 1, 1), false),        // the islet in the hot pool below the lower camp
        ("galeisles", new Rectangle(53, 8, 1, 1), false),     // the islet in the lighthouse isle's rain lake (a piece of the lens)
        ("mossbrook", new Rectangle(33, 21, 1, 1), false),     // the reeds in the open marsh
        ("mossbrook", new Rectangle(41, 26, 4, 1), true),      // the Sanctum's ledge, once the marsh floods...
        ("mossbrook", new Rectangle(42, 25, 2, 1), true),      // ...and its door
        ("mirewood", new Rectangle(34, 20, 2, 2), false),     // the Mirewood's lantern islet out in the deep (a ferry lantern)
    };

    private static List<Step> Traps()
    {
        var solved = new[] { "eye:d_eyeBridge", "eye:e_eye", "leaves:fp_drift", "pinwheel:gi_islet", "pinwheel:w_hub", "reveal:d_bow", "reveal:e_bombs",
            "reveal:i_hookshot", "reveal:w_fan", "switch:d_swA", "switch:d_swB", "switch:e_sw", "switch:i_swA", "switch:i_swB", "switch:w_sw", "stormwing_defeated", "got:galestone",
            "tide:low", "switch:s_swA", "switch:s_swB", "reveal:s_keyA", "reveal:s_heart", "reveal:s_keyB", "snapjaw_defeated", "crack:s_sluice", "dredgemaw_defeated",
            "sun:dungeon:3,3", "sun:dungeon:3,2", "sun:dungeon:3,1", "sun:dungeon:3,0", "sun:d_crystal", "hound_defeated",
            "burrow:water", "burrow:stair", "mole_defeated", "thaw:icetemple:4,3", "thaw:icetemple:3,3", "serpent_defeated",
            "keep:low", "e_works_open", "salamander_defeated",
            "spire:west", "spire:gallery_west", "w_loft_open", "kestrel_defeated",
            "sanct:sealed", "crayfish_defeated" };
        var s = new List<Step> { Wait(30) };
        foreach (bool done in new[] { false, true })
        {
            s.Add(Chapter4Start("overworld", Maps.NewGameStart, North, fan: true));
            if (done) s.Add(Do(a => { foreach (var f in solved) a.Save.Set(f); }));
            s.Add(Wait(20));
            foreach (var map in Maps.All)
            {
                string label = $"{map}{(done ? " (puzzles solved)" : "")}";
                s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
                s.Add(Wait(70));
                s.Add(Check(a =>
                {
                    var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn(map));
                    Console.WriteLine($"[traps] {label}: {TrapSearch.LastStats}");
                    foreach (var t in traps) Console.WriteLine($"[traps] {label}: {t}");
                    return traps.Count == 0;
                }, $"no traps in {label}"));
                s.Add(Check(a =>
                {
                    var walk = TrapSearch.LastReach;
                    var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn(map), jump: true);
                    foreach (var t in traps) Console.WriteLine($"[traps] {label}, jumping: {t}");
                    if (map is "mossbrook" or "mirewood" or "burrow" or "sanctum" or "vault" || Caves.Is(map)) return traps.Count == 0; // made with the feather in mind
                    var extra = TrapSearch.LastReach.Where(p => !walk.Contains(p) && !JumpSecrets.Any(j => j.map == map && j.area.Contains(p))).ToList();
                    if (extra.Count > 0) Console.WriteLine($"[traps] {label}: the feather reaches {extra.Count} tile(s) it shouldn't: {string.Join(" ", extra.Take(12))}");
                    bool secretsOk = true;
                    foreach (var (_, area) in JumpSecrets.Where(j => j.map == map))
                    {
                        var p = area.Location;
                        bool ok = TrapSearch.LastReach.Contains(p) && !walk.Contains(p);
                        if (!ok) Console.WriteLine($"[traps] {label}: the jump secret at {p} should need the feather (walk {walk.Contains(p)}, jump {TrapSearch.LastReach.Contains(p)})");
                        secretsOk &= ok;
                    }
                    return traps.Count == 0 && extra.Count == 0 && secretsOk;
                }, $"the Jump Feather opens no traps or shortcuts in {label}"));
                s.Add(Check(a =>
                {
                    TrapSearch.Find(W(a), Maps.DefaultSpawn(map), jump: true);
                    var dry = TrapSearch.LastReach;
                    var traps = TrapSearch.Find(W(a), Maps.DefaultSpawn(map), jump: true, swim: true);
                    foreach (var t in traps) Console.WriteLine($"[traps] {label}, swimming: {t}");
                    if (map is "sanctum" or "vault") return traps.Count == 0; // made with the flippers in mind
                    var m = W(a).Map;
                    var extra = TrapSearch.LastReach.Where(p => m[p.X, p.Y] != Tile.Water && !dry.Contains(p)
                        && !SwimSecrets.Any(j => j.map == map && j.area.Contains(p))).ToList();
                    if (extra.Count > 0) Console.WriteLine($"[traps] {label}: the flippers reach {extra.Count} tile(s) they shouldn't: {string.Join(" ", extra.Take(12))}");
                    bool secretsOk = true;
                    foreach (var (_, area, _) in SwimSecrets.Where(j => j.map == map && (done || !j.flood)))
                    {
                        var p = area.Location;
                        bool ok = TrapSearch.LastReach.Contains(p) && !dry.Contains(p);
                        if (!ok) Console.WriteLine($"[traps] {label}: the swim secret at {p} should need the flippers (dry {dry.Contains(p)}, swim {TrapSearch.LastReach.Contains(p)})");
                        secretsOk &= ok;
                    }
                    return traps.Count == 0 && extra.Count == 0 && secretsOk;
                }, $"the Flippers open no traps or shortcuts in {label}"));
            }
        }
        return s;
    }

    /// <summary>Every sound and track, built the way the game builds them, for the audio checks.</summary>
    private static List<(string name, bool music, float[] data)> _sounds;

    /// <summary>
    /// The audio check. Always runs with real playback at zero volume (even with --mute). First it
    /// builds every sound and track offline and checks the samples: every track exists, nothing is
    /// silent or broken, the music is level and doesn't clip, loops join without a click, and the
    /// stereo is balanced and not too wide. Then it checks live playback: the tracks load in the
    /// background, the title and each map play their music, battle themes cut in while the old
    /// track fades, and asking for a track that doesn't exist is caught.
    /// </summary>
    private static List<Step> AudioCheck()
    {
        static IEnumerable<string> Bad(Func<(string name, bool music, float[] data), string> problem) =>
            _sounds.Select(problem).Where(p => p != null);
        static Step Clean(string what, Func<(string name, bool music, float[] data), string> problem) => Check(a =>
        {
            var bad = Bad(problem).ToList();
            foreach (var b in bad) Console.WriteLine($"[audio] {b}");
            return bad.Count == 0;
        }, what);
        static double Rms(float[] d, int start, int stride)
        {
            double sum = 0;
            for (int i = start; i < d.Length; i += stride) sum += d[i] * d[i];
            return Math.Sqrt(sum / (d.Length / stride));
        }

        var s = new List<Step>
        {
            Do(a => _sounds = Audio.Analyse()),
            Check(a => Audio.Tracks.All(n => _sounds.Any(x => x.music && x.name == n)) && _sounds.Count(x => x.music) == Audio.Tracks.Length,
                "every track in Audio.Tracks is built, and no others"),
            Clean("no sound is empty, silent or broken", x =>
                x.data.Length == 0 ? $"{x.name} is empty"
                : x.data.Any(v => !float.IsFinite(v)) ? $"{x.name} has broken samples"
                : Rms(x.data, 0, 1) < 0.003 ? $"{x.name} is silent (rms {Rms(x.data, 0, 1):0.0000})"
                : null),
            Clean("the music is level and doesn't clip", x =>
            {
                if (!x.music) return null;
                double rms = Rms(x.data, 0, 1), peak = x.data.Max(v => Math.Abs(v));
                return rms is < 0.14 or > 0.2 || peak > 0.95 ? $"{x.name}: rms {rms:0.000}, peak {peak:0.000}" : null;
            }),
            Clean("looping tracks join without a click", x =>
            {
                if (!x.music || x.name == "fanfare") return null;
                var d = x.data;
                for (int ch = 0; ch < 2; ch++)
                {
                    // the jump from the last sample back to the first, against the biggest jump within the track
                    // (a click is a jump that stands out; a good join measures well under a tenth)
                    double seam = Math.Abs(d[ch] - d[d.Length - 2 + ch]), most = 0;
                    for (int i = ch + 2; i < d.Length; i += 2) most = Math.Max(most, Math.Abs(d[i] - d[i - 2]));
                    if (seam > most * 0.25) return $"{x.name}: the loop jumps {seam:0.000} (the biggest step inside is {most:0.000})";
                }
                return null;
            }),
            Clean("the music is in stereo, balanced and not too wide", x =>
            {
                if (!x.music) return null;
                double l = Rms(x.data, 0, 2), r = Rms(x.data, 1, 2), side = 0, mid = 0;
                for (int i = 0; i < x.data.Length; i += 2)
                {
                    side += Math.Pow((x.data[i] - x.data[i + 1]) / 2, 2);
                    mid += Math.Pow((x.data[i] + x.data[i + 1]) / 2, 2);
                }
                double width = Math.Sqrt(side / mid), balance = l / r;
                return width is < 0.08 or > 0.35 || balance is < 0.8 or > 1.25 ? $"{x.name}: width {width:0.000}, left/right {balance:0.00}" : null;
            }),
            Do(a => _sounds = null),

            // live playback
            UntilSeconds(a => a.Audio.TracksLoaded == Audio.Tracks.Length, 60, "every track renders and loads in the background"),
            Until(a => a.Audio.CurrentMusic == "title" && a.Audio.MusicPlaying, 60, "the title theme plays"),
        };
        s.AddRange(StartNewGame());
        s.Add(Wait(90));
        s.Add(Check(a => a.Audio.CurrentMusic == "overworld" && a.Audio.MusicPlaying && a.Audio.TracksFading == 0, "the meadow theme plays and the title has faded out"));
        s.Add(Chapter4Start("overworld", Maps.NewGameStart, North));
        foreach (var map in Maps.All.Skip(1).Append("overworld"))
        {
            s.Add(Do(a => a.Play.WarpTo(map, Maps.DefaultSpawn(map), Maps.DefaultFacing(map))));
            s.Add(Wait(60));
            s.Add(Check(a => a.Audio.CurrentMusic == W(a).Map.MusicAt(P(a).Pos) && a.Audio.MusicPlaying, $"{map} plays its own music"));
        }
        // Bramble Farm and Hoarfrost Lodge have tracks of their own, which hold a little past their edge
        s.AddRange(new[]
        {
            Check(a => W(a).Map.MusicAt(new Vector2(47.0f, 35.5f)) == "overworld" && W(a).Map.MusicAt(new Vector2(48.5f, 35.5f)) == "farm"
                && W(a).Map.MusicAt(new Vector2(36.5f, 49.5f)) == "farm" && W(a).Map.MusicAt(new Vector2(27.0f, 50.0f)) == "overworld", "the farm's music covers the yard and the field, not the road south"),
            Teleport(47.0f, 35.5f, East),
            Wait(30),
            Check(a => a.Audio.CurrentMusic == "overworld", "just short of the farm, the meadow theme plays"),
            Teleport(50.5f, 35.5f, East),
            UntilSeconds(a => a.Audio.CurrentMusic == "farm" && a.Audio.MusicPlaying && a.Audio.TracksFading == 0, 10, "in the farmyard the farm's tune takes over"),
            Teleport(47.0f, 35.5f, West),
            Wait(30),
            Check(a => a.Audio.CurrentMusic == "farm", "just out of the farm, its tune holds on"),
            Teleport(44.0f, 35.5f, West),
            UntilSeconds(a => a.Audio.CurrentMusic == "overworld" && a.Audio.MusicPlaying, 10, "back in the meadow, the meadow theme returns"),
            Do(a => a.Play.WarpTo("frostpeak", Lodge.LodgeDoor + new Vector2(0, 1.5f), South)),
            UntilSeconds(a => W(a).Map.Name == "frostpeak" && a.Audio.CurrentMusic == "lodge" && a.Audio.MusicPlaying, 10, "arriving at the lodge plays the lodge's waltz"),
            Do(a => a.Audio.PlayMusic("boss")),
            Wait(30),
            Check(a => a.Audio.CurrentMusic == "boss", "a battle theme over the lodge isn't swapped back"),
            Do(a => a.Audio.PlayMusic("lodge")),
            UntilSeconds(a => a.Audio.MusicPlaying && a.Audio.TracksFading == 0, 10, "the lodge's waltz again"),
        });
        s.Add(Check(a =>
        {
            var cam = W(a).Camera;
            var c = new Vector2(cam.Target.X, cam.Target.Z);
            var h = cam.GroundHalfSize;
            var (vMid, pMid) = a.Audio.Placement("hit", c);
            var (vLeft, pLeft) = a.Audio.Placement("hit", c - new Vector2(h.X * 0.8f, 0));
            var (vRight, pRight) = a.Audio.Placement("hit", c + new Vector2(h.X * 0.8f, 0));
            var (vFar, pFar) = a.Audio.Placement("hit", c + new Vector2(h.X * 4, 0));
            var (vTune, pTune) = a.Audio.Placement("secret", c - new Vector2(h.X * 0.8f, 0));
            var (vPip, pPip) = a.Audio.Placement("hit", null);
            Console.WriteLine($"[audio] middle {vMid:0.00}/{pMid:0.00}, left {vLeft:0.00}/{pLeft:0.00}, right {vRight:0.00}/{pRight:0.00}, far {vFar:0.00}/{pFar:0.00}");
            return MathF.Abs(pMid) < 0.05f && vMid > 0.95f
                && pLeft < -0.4f && pRight > 0.4f && MathF.Abs(pLeft + pRight) < 0.05f && pFar <= 0.75f
                && vLeft < vMid && vFar < vLeft && vFar >= 0.35f
                && pTune == 0 && vTune == 1 && pPip == 0 && vPip == 1;
        }, "sounds pan by where they are on screen and fade off it; tunes and Pip's own stay in the middle"));
        s.AddRange(new[]
        {
            Do(a => a.Audio.PlayMusic("boss")),
            Check(a => a.Audio.MusicPlaying && a.Audio.TracksFading == 1, "a battle theme starts at once while the old track fades"),
            Wait(40),
            Check(a => a.Audio.CurrentMusic == "boss" && a.Audio.TracksFading == 0, "the old track has faded out"),
            Do(a => a.Audio.PlayMusic("fanfare")),
            Check(a => a.Audio.MusicPlaying, "the fanfare plays"),
            Do(a => a.Audio.StopMusic()),
            Wait(60),
            Check(a => a.Audio.CurrentMusic == null && !a.Audio.MusicPlaying && a.Audio.TracksFading == 0, "stopped music fades away"),
            Do(a => a.Audio.PlayMusic("no-such-track")),
            Check(a => Audio.UnknownRequests.Remove("no-such-track"), "asking for a track that doesn't exist is caught"),
        });
        return s;
    }

    private static int _gemsAtQuit;

    /// <summary>Pause > Quit to title: the pause menu's last item.</summary>
    private static List<Step> QuitToTitle()
    {
        var s = new List<Step> { Press(Btn.Pause), Wait(6) };
        for (int i = 0; i < 7; i++) { s.Add(Press(Btn.Down)); s.Add(Wait(4)); }
        s.Add(Press(Btn.Confirm));
        s.Add(Until(a => a.Scene != a.Play, 120, "back at the title"));
        s.Add(Wait(30));
        return s;
    }

    /// <summary>
    /// Saving: the game saves itself (starting out, changing area, entering a dungeon room, getting an
    /// item), quitting to the title or closing the window keeps progress, a damaged save falls back to
    /// the backup, and a save that fails says so.
    /// </summary>
    private static List<Step> Saving()
    {
        var s = new List<Step> { Wait(30) };
        s.AddRange(StartNewGame());
        s.AddRange(new[]
        {
            Check(a => SaveData.Exists(), "starting a game saves it"),

            // a new area
            Do(a => a.Play.WarpTo("dungeon", Maps.DungeonEntryPos, North)),
            Until(a => !a.Play.Busy, 200, "in the Sunken Ruin"),
            Check(a => SaveData.Read()?.Map == "dungeon", "entering a new area saves"),

            // a new dungeon room: one room north of the entrance
            Do(a => P(a).Pos += new Vector2(0, -Map.RoomH)),
            Wait(60),
            Check(a =>
            {
                var r = W(a).CurrentRoom;
                return SaveData.Read()?.Has($"room:dungeon:{r.X},{r.Y}") == true;
            }, "entering a dungeon room saves"),

            // an item, once its message closes
            Do(a => a.Play.GiveItem(ItemKind.HeartPiece, true)),
            Wait(20),
            Check(a => SaveData.Read()?.HeartPieces == 0, "not saved while the item's message is up"),
            SkipDialogue(),
            Wait(10),
            Check(a => SaveData.Read()?.HeartPieces == 1, "getting an item saves once its message closes"),

            Do(a => a.Save.Set("test:before_quit")),
        });
        s.AddRange(QuitToTitle());
        s.AddRange(new[]
        {
            Check(a => SaveData.Read()?.Has("test:before_quit") == true, "quitting to the title keeps progress"),

            // closing the window (the same call the game makes on exit)
            Press(Btn.Confirm),
            Until(a => a.Scene == a.Play && !a.Play.Busy, 200, "continued"),
            Do(a => a.Save.Set("test:before_close")),
            Do(a => a.SaveOnExit()),
            Check(a => SaveData.Read()?.Has("test:before_close") == true, "closing the window keeps progress"),

            // a damaged save: the one before it is the backup
            Do(a => File.WriteAllText(SaveData.SavePath, "{ \"Chapter\": 1, \"Gems\": ")),
            Check(a => SaveData.Read() is { } d && d.Has("test:before_quit") && !d.Has("test:before_close"), "a damaged save falls back to the backup"),
            Check(a => a.Play.SaveGame() && SaveData.Read()?.Has("test:before_close") == true, "saving again mends it"),

            // a save that can't be written says so
            Do(a => Directory.CreateDirectory(SaveData.SavePath + ".tmp")),
            Check(a => !a.Play.SaveGame(), "a save that can't be written reports it"),
            Do(a => { a.Save.Set("test:after_fail"); Directory.Delete(SaveData.SavePath + ".tmp"); }),
            Check(a => SaveData.Read()?.Has("test:before_close") == true && SaveData.Read()?.Has("test:after_fail") == false, "the last good save is untouched"),
        });
        return s;
    }
}
