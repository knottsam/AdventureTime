using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>The play scene's item-get: what each item does to the save, and the held-up item with its message.</summary>
public sealed partial class PlayScene
{
    private int _chapterEnd; // 1 or 2 once a chapter's treasure is claimed

    public void GiveSword()
    {
        S.HasSword = true;
        S.HasShield = true;
        ItemSequence(Models.Sword, new[]
        {
            "You got Grandpa Rowan's SWORD and SHIELD!",
            "SWORD: {Sword}.\nSHIELD: hold {Shield}.\nROLL: {Roll}.",
        });
    }

    /// <summary>Dagny hands back Rowan's sword, reforged with ember ore.</summary>
    public void GiveBlade()
    {
        S.Set("q:blade:done");
        ItemSequence(Models.EmberBlade, new[]
        {
            "You got the EMBER BLADE!",
            "Grandpa Rowan's sword, reforged with ember ore. It strikes harder than before: most foes fall in fewer blows.",
        });
    }

    /// <summary>A charm's name, by its place in SaveData.Charms.</summary>
    public static string CharmName(int i) => new[] { "Clover Charm", "Swift Charm", "Whirl Charm", "Cloud Charm", "Lodestone Charm", "Hearty Charm", "Guard Charm" }[i];

    /// <summary>What a charm does, in a sentence without the full stop.</summary>
    public static string CharmText(int i) => new[]
    {
        "Foes and pots drop hearts and gems more often",
        "Pip rolls further",
        "A spin attack charges in half the time",
        "Pits and water don't hurt (lava still does)",
        "Loose gems fly to Pip",
        "Hearts you pick up heal twice as much",
        "The shield blocks blows from the sides too",
    }[i];

    public void GiveItem(ItemKind kind, bool hold)
    {
        if (World.Map.Name == "vault" && Vault.Stones.Any(st => st.kind == kind))
        {
            VaultStone(kind);
            return;
        }
        string[] text;
        switch (kind)
        {
            case ItemKind.Bow:
                S.HasBow = true;
                S.Arrows = Math.Max(S.Arrows, 20);
                text = new[] { "You got the BOW and 20 arrows!", "Press {Item} to fire.\nArrows shut stone eyes, flip beetles over, and reach things your sword can't." };
                break;
            case ItemKind.Key:
                S.AddKeys(World.Map.Name, 1);
                text = new[] { "You found a SMALL KEY!\nIt opens one locked door in this ruin." };
                break;
            case ItemKind.BigKey:
                S.Set("bigkey:" + World.Map.Name);
                text = new[] { "You found the BIG KEY!\nIt opens the great door to the guardian's lair." };
                break;
            case ItemKind.HeartContainer:
                S.MaxHp = Math.Min(SaveData.HpCap, S.MaxHp + 2);
                S.Hp = S.MaxHp;
                text = new[] { "HEART CONTAINER!\nYour life grew by one heart, and you're fully healed." };
                break;
            case ItemKind.GemHoard:
                S.Gems = Math.Min(999, S.Gems + 50);
                text = new[] { "A hidden stash! You found 50 gems." };
                break;
            case ItemKind.GemRed:
                S.Gems = Math.Min(999, S.Gems + 20);
                text = new[] { "A red gem! It's worth 20." };
                break;
            case ItemKind.Arrows:
                S.Arrows = Math.Min(S.MaxArrows, S.Arrows + 10);
                text = new[] { "You found 10 arrows." };
                break;
            case ItemKind.Sunstone:
                S.Set("got:sunstone");
                text = new[] { "You recovered the SUNSTONE!", "Warm golden light spills from your paws. Whisperwind Meadow will bloom again." };
                if (!S.Has("chapter1_done")) _chapterEnd = 1;
                break;
            case ItemKind.Hookshot:
                S.HasHookshot = true;
                S.Equipped = "hookshot";
                text = new[] { "You got the HOOKSHOT!", "Press {Item} to fire its chain. It pulls you to wooden posts, drags in small foes and grabs far-off items.\nPress {Swap} to switch between the bow and the hookshot." };
                break;
            case ItemKind.Snowheart:
                S.Set("got:snowheart");
                text = new[] { "You claimed the SNOWHEART!", "The bitter cold drains out of the air. Frostpeak's winter will finally loosen its grip." };
                if (!S.Has("chapter2_done")) _chapterEnd = 2;
                break;
            case ItemKind.BombBag:
                S.HasBombs = true;
                S.Bombs = Math.Max(S.Bombs, 10);
                S.Equipped = "bombs";
                text = new[] { "You found Dagny's BOMBS!", "Press {Item} to set one down, then stand back! Blasts break cracked walls and boulders and hurt almost anything, Pip included.\nPress {Swap} to switch items." };
                break;
            case ItemKind.HeartPiece:
            {
                S.HeartPieces++;
                int n = S.HeartPieces % 4;
                if (n == 0)
                {
                    S.MaxHp = Math.Min(SaveData.HpCap, S.MaxHp + 2);
                    S.Hp = S.MaxHp;
                    text = new[] { "You found a PIECE OF HEART!", "That makes four pieces: they join into a whole new HEART CONTAINER!" };
                }
                else text = new[] { $"You found a PIECE OF HEART! ({n}/4)", "Collect four to grow a new heart." };
                break;
            }
            case ItemKind.Kite:
                S.Set("got:kite");
                text = new[] { "You found the COMET!", "A blue kite with a gold spar and a ribbon tail, hardly torn at all. Bryn will be over the moon." };
                break;
            case ItemKind.Lure:
                S.Set("got:lure");
                text = new[] { "You found a LUCKY LURE!", "Red and white, with a little painted eye. This must be Tobbin's!" };
                break;
            case ItemKind.FrostLily:
                S.Set("got:lily");
                text = new[] { "You picked a FROST LILY!", "Its petals sparkle like frost and it never wilts. Wren will love it." };
                break;
            case ItemKind.Purse:
                S.Set("got:purse");
                text = new[] { "You found an old PURSE!", "It's stitched with a little owl. Maybe Old Pell would like it back." };
                break;
            case ItemKind.Pickaxe:
                S.Set("got:pickaxe");
                text = new[] { "You found a PICKAXE!", "Scratched into the handle: 'DAGNY'. She'll want this." };
                break;
            case ItemKind.FireOpal:
                S.Set("got:fireopal");
                text = new[] { "You found a FIRE OPAL!", "It glows with a warm, swirling light. Mira at the village shop would adore this." };
                break;
            case ItemKind.JumpFeather:
                S.HasFeather = true;
                S.Equipped = "feather";
                text = new[] { "You got the JUMP FEATHER!", "Press {Item} to leap. Run and jump to clear a one-tile gap: a pit, a ditch or a stretch of water.\nJump in place to hop over things that sweep along the ground.\nPress {Swap} to switch items." };
                break;
            case >= ItemKind.CharmClover and <= ItemKind.CharmGuard:
            {
                int i = kind - ItemKind.CharmClover;
                string id = SaveData.Charms[i];
                S.Set("charm:" + id);
                bool first = S.Charm == "";
                if (first) S.Charm = id;
                text = new[] { $"You found the {CharmName(i).ToUpperInvariant()}!", CharmText(i) + ".",
                    first ? "You're wearing it now. You can wear one charm at a time: press {Inventory} and turn to the CHARMS page to change it."
                          : "Press {Inventory} and turn to the CHARMS page to wear it. You can wear one charm at a time." };
                break;
            }
            case ItemKind.GoldenShell:
                S.Set("shells:30");
                text = new[] { "You got the GOLDEN SHELL!", "It hums like the sea. Every gem you pick up from now on is worth twice as much." };
                break;
            case ItemKind.Moonpetal:
                S.Set("got:moonpetal");
                text = new[] { "You picked a MOONPETAL!", "It glows a soft blue, even in daylight. Hazel the herbalist will be thrilled." };
                break;
            case ItemKind.DungeonMap:
                S.Set("map:" + World.Map.Name);
                text = new[] { "You found the DUNGEON MAP!", "Every room of this dungeon now shows on the little map in the corner, even the ones you haven't been in yet." };
                break;
            case ItemKind.Compass:
                S.Set("compass:" + World.Map.Name);
                text = new[] { "You found the COMPASS!", "The little map in the corner now marks every chest you haven't opened in this dungeon, and the guardian's lair." };
                break;
            case ItemKind.LensPiece:
            {
                int n = Aerie.LensIds.Count(id => S.Has("got:" + id) || S.Has("lamp:" + id)) + 1; // this one is marked taken just after
                text = new[] { $"You found a piece of the LIGHTHOUSE LENS! That's {Math.Min(n, 3)} of 3.", n >= 3 ? "That's all of them. Take them to Morrow at the lighthouse." : "Morrow the lighthouse keeper will want this." };
                break;
            }
            case ItemKind.EmberOre:
                S.Set("got:emberore");
                text = new[] { "You found EMBER ORE!", "It's warm to the touch, and something glows deep inside it. Dagny would know what to do with this." };
                break;
            case ItemKind.Emberstone:
                S.Set("got:emberstone");
                text = new[] { "You took back the EMBERSTONE!", "The volcano's fury cools to a gentle glow. With the Sunstone, the Snowheart and the Emberstone safe, surely the seasons will turn as they should..." };
                if (!S.Has("chapter3_done")) _chapterEnd = 3;
                break;
            case ItemKind.GaleFan:
                S.HasFan = true;
                S.Equipped = "fan";
                text = new[] { "You got the GALE FAN!", "Press {Item} to send a gust of wind. It shoves foes (right off a ledge, if you're lucky), spins pinwheels, scatters leaves and pushes blocks from afar.\nPress {Swap} to switch items." };
                break;
            case ItemKind.Galestone:
                S.Set("got:galestone");
                text = new[] { "You claimed the GALESTONE!", "A warm, rustling wind pours out across the isles. Far below, the leaves of Whisperwind Meadow begin to turn gold." };
                if (!S.Has("chapter4_done")) _chapterEnd = 4;
                break;
            case ItemKind.Flippers:
                S.HasFlippers = true;
                text = new[] { "You got the FLIPPERS!", "Walk into deep water to swim. You can go anywhere the water goes, but you can't use your sword, shield or items until you're back on dry land." };
                break;
            case ItemKind.Tidestone:
                S.Set("got:tidestone");
                text = new[] { "You took back the TIDESTONE!", "The marsh breathes out. All across Mossbrook Vale the water slips gently back between its banks, and the brook sings again." };
                if (!S.Has("chapter5_done")) _chapterEnd = 5;
                break;
            default:
                text = new[] { "You got something!" };
                break;
        }
        if (hold) ItemSequence(Pickup.MeshFor(kind), text);
        else Say("", text, AutoSave);
    }

    /// <summary>A season stone taken back from the Vault of Seasons, where Corvin hid it.</summary>
    private void VaultStone(ItemKind kind)
    {
        string[] text = kind switch
        {
            ItemKind.Sunstone => new[] { "You took back the SUNSTONE!", "It's warm in your paws, and somewhere in the vault a dry vine creaks. Strike a season crystal to bring spring back to the vault." },
            ItemKind.Emberstone => new[] { "You took back the EMBERSTONE!", "Its heat hums up through the floor. Strike a season crystal to turn the vault from one season you've won back to the next." },
            ItemKind.Galestone => new[] { "You took back the GALESTONE!", "A rustling wind stirs your fur. Autumn is yours to call on again." },
            _ => new[] { "You took back the SNOWHEART!", "Frost feathers out across the floor. All four season stones are yours again, and somewhere above, a seal has opened." },
        };
        ItemSequence(Pickup.MeshFor(kind), text);
    }

    private void ItemSequence(Mesh mesh, string[] text)
    {
        World.Player.BeginHold(mesh);
        _app.Audio.Play("itemget");
        Say("", text, () =>
        {
            World.Player.EndHold();
            AutoSave();
            if (_chapterEnd != 0)
            {
                int chapter = _chapterEnd;
                _chapterEnd = 0;
                FinishChapter(chapter);
            }
        });
        if (_dlg != null) _dlg.IsItem = true;
    }

    /// <summary>A chapter is over: mark it done, save Pip at home for the next one, and fade to its ending.</summary>
    public void FinishChapter(int chapter)
    {
        if (chapter == 1)
        {
            S.Set("chapter1_done");
            S.Chapter = 2;
        }
        else if (chapter == 2)
        {
            S.Set("chapter2_done");
            S.Chapter = 3;
        }
        else if (chapter == 3)
        {
            S.Set("chapter3_done");
            S.Chapter = 4;
        }
        else if (chapter == 4)
        {
            S.Set("chapter4_done");
            S.Chapter = 5;
        }
        else if (chapter == 5)
        {
            // that night Corvin takes the stones
            S.Set("chapter5_done");
            S.Set(Vault.StolenFlag);
            S.Chapter = 6;
        }
        else
        {
            // the stones are home: colour comes back, and the game is won
            S.Set("chapter6_done");
            S.Set(Vault.HomeFlag);
            S.Cleared = true;
        }
        S.Map = "overworld";
        S.X = Maps.NewGameStart.X;
        S.Z = Maps.NewGameStart.Y;
        S.Hp = S.MaxHp;
        S.Write();
        _app.Audio.PlayMusic("fanfare");
        StartFade(() => _app.ShowEnding(chapter), Color.White);
    }
}
