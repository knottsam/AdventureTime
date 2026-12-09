using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>The villagers of Bramblewick and what they have to say as the adventure progresses.</summary>
public static class Npcs
{
    public static Npc Elder(Vector2 pos) => new("Elder Rowan", Models.Elder, pos, 0, w => ElderLines(w))
    {
        OnTalk = (w, npc) =>
        {
            if (w.Save.HasSword) return false;
            w.App.Play.Say("Elder Rowan", new[]
            {
                "Pip! There you are. Did you feel the ground shake again last night?",
                "The old Sunken Ruin to the north has woken. Its guardian, Gravelmaw, stirs... and the Sunstone that keeps our meadow green is fading.",
                "I'm too old to go myself. But you, little fox... you're braver than you think.",
                "Take my old sword and shield. They served me well when I was young.",
            }, () => w.App.Play.GiveSword());
            return true;
        },
    };

    private static string[] ElderLines(GameWorld w)
    {
        var s = w.Save;
        if (s.Has("got:emberstone"))
            return new[] { "All three stones, safe at last. Pip, you've done what no hero in our stories ever managed. I'm so proud of you." };
        if (s.Has("chapter2_done"))
        {
            if (!s.Has("visited_emberkeep"))
                return new[]
                {
                    "Pip! That quake... and the smoke from Cinder Peak! I've never seen the volcano so angry.",
                    "Wren saw a crow sorcerer flying west. I fear it's Corvin Ashfeather, from the old tales. He wanted the power of the seasons for himself.",
                    "He must have woken the guardians so that you'd free the Sunstone and the Snowheart... and now he's after the Emberstone in Ember Keep.",
                    "The quake knocked the rockfall off the west trail, past the pond. Hurry, Pip!",
                };
            return new[] { "Be careful in that keep. Corvin loves his fire. Remember what the old songs say: what is thrown can be returned." };
        }
        if (s.Has("got:snowheart"))
            return new[] { "The frost is gone and the Sunstone shines. Two great adventures, Pip! Bramblewick will be telling your story for generations." };
        if (s.Has("chapter1_done"))
        {
            if (!s.Has("ice_melted"))
                return new[]
                {
                    "Pip, thank goodness. Have you felt the frost each morning? It isn't natural.",
                    "It comes from Frostpeak, beyond the east woods. Long ago a creature called Shiverclaw guarded the Snowheart in the Glacier Temple up there.",
                    "The old trail east is sealed with ice. But the Sunstone holds the warmth of a thousand summers... Take it to the ice in the east woods.",
                    "Go through the meadow, past the brambles, and follow the trail into the woods on the east side.",
                };
            if (!s.HasHookshot)
                return new[] { "The ice melted? Wonderful! Climb to the Glacier Temple at Frostpeak's summit. There's an old hermit up there, Pell. He may help you." };
            return new[] { "A hookshot! I always wanted one of those. Be brave, Pip. The Snowheart is waiting." };
        }
        if (s.Has("got:sunstone"))
            return new[] { "You did it, Pip! I can feel the warmth of the Sunstone from here. The whole village is proud of you." };
        if (!s.Has("brambles_cut"))
            return new[] { "The brambles at the north fence have grown wild. Give them a good slash with that sword!", "Press J or SPACE (X on a gamepad) to swing." };
        if (!s.HasBow)
            return new[] { "The ruin is a maze of locked doors and old tricks. Push blocks, press switches, and keep an eye out for keys.", "Legends say a bow lies hidden somewhere inside." };
        if (!s.HasBigKey("dungeon"))
            return new[] { "A bow! Splendid. Those stone eyes in the ruin can't stand being hit by an arrow." };
        return new[] { "You have the Big Key? Then the guardian awaits. Strike its eye after it slams the ground, then go for the core!" };
    }

    public static Npc Shopkeeper(Vector2 pos) => new("Mira", Models.Shopkeeper, pos, 0, w => new[] { "" })
    {
        OnTalk = (w, npc) =>
        {
            var s = w.Save;
            if (!s.HasBow)
            {
                w.App.Play.Say("Mira", new[]
                {
                    "Welcome to Mira's Odds & Ends! ...Not that you've anything to shoot with yet.",
                    "If you ever find a bow, come back. I sell arrows, 10 for 15 gems.",
                });
                return true;
            }
            if (s.HasBombs)
            {
                w.App.Play.Ask("Mira", "What'll it be? Ten arrows for 15 gems, or five bombs for 20?", new[] { "Arrows (15)", "Bombs (20)", "Nothing" }, choice =>
                {
                    if (choice == 2) { w.App.Play.Say("Mira", new[] { "Come back any time!" }); return; }
                    int cost = choice == 0 ? 15 : 20;
                    bool full = choice == 0 ? s.Arrows >= s.MaxArrows : s.Bombs >= s.MaxBombs;
                    if (full) { w.App.Play.Say("Mira", new[] { "You can't carry any more of those, dear!" }); return; }
                    if (s.Gems < cost) { w.App.Audio.Play("error"); w.App.Play.Say("Mira", new[] { "Oh dear, you're a bit short." }); return; }
                    s.Gems -= cost;
                    if (choice == 0) s.Arrows = Math.Min(s.MaxArrows, s.Arrows + 10);
                    else s.Bombs = Math.Min(s.MaxBombs, s.Bombs + 5);
                    w.App.Audio.Play("gem");
                    w.App.Play.Say("Mira", new[] { "Pleasure doing business! Careful with those." });
                });
                return true;
            }
            if (s.Arrows >= s.MaxArrows)
            {
                w.App.Play.Say("Mira", new[] { "Your quiver's already full, dear! Go and use some." });
                return true;
            }
            w.App.Play.Ask("Mira", "Arrows! Ten for 15 gems. Want some?", new[] { "Buy (15 gems)", "No thanks" }, choice =>
            {
                if (choice != 0)
                {
                    w.App.Play.Say("Mira", new[] { "Suit yourself. I'll be here!" });
                    return;
                }
                if (s.Gems < 15)
                {
                    w.App.Audio.Play("error");
                    w.App.Play.Say("Mira", new[] { "Oh dear, you're a bit short. Cut some grass, smash some pots... gems turn up everywhere!" });
                    return;
                }
                s.Gems -= 15;
                s.Arrows = Math.Min(s.MaxArrows, s.Arrows + 10);
                w.App.Audio.Play("gem");
                w.App.Play.Say("Mira", new[] { "Pleasure doing business! Mind the pointy end." });
            });
            return true;
        },
    };

    public static Npc Fisher(Vector2 pos) => new("Tobbin", Models.Fisher, pos, MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (s.Has("got:emberstone")) return new[] { "Warm days, cool nights, fish biting. Perfect. Ribbit." };
        if (s.Has("chapter2_done")) return new[] { "The pond's practically steaming! Ribbit.", "Fire beetles have tougher shells than the others. I hear they don't care for explosions, though." };
        if (s.Has("got:snowheart")) return new[] { "No more ice on my pond. Bliss. Ribbit." };
        if (s.Has("chapter1_done")) return new[] { "Ribbit... my pond froze over last night. In SPRING! Something's wrong up on Frostpeak.", "Those ice bats up there flutter in loops. Wait for them to swoop close, then swing." };
        if (s.Has("got:sunstone")) return new[] { "Fish are biting again now the Sunstone's back. Ribbit!" };
        return new[]
        {
            "Ribbit. Quiet, you'll scare the fish.",
            "...Heading to the ruin? Then listen. Those armoured beetles charge in straight lines. Sidestep, and let them bonk into a wall.",
            "When they're dizzy, or if you get behind them, their shell's no use. Or flip 'em with an arrow, if you have one.",
        };
    });

    public static Npc Kid(Vector2 pos) => new("Wren", Models.Kid, pos, MathHelper.Pi, w =>
    {
        var s = w.Save;
        if (!s.HasSword)
            return new[] { "The path north is all brambles! Grandpa Rowan says only a proper sword could cut through.", "He lives in the house to the west, by the path." };
        if (s.Has("chapter2_done") && !s.Has("got:emberstone"))
            return new[] { "I SAW it, Pip! A giant crow, with a pointy hat and a stick that was ON FIRE!", "You're going to beat him, right? Right?!" };
        if (s.Has("chapter1_done") && !s.Has("got:snowheart"))
            return new[] { "Brrr! It's so cold in the mornings now. Grandpa Rowan says you're going to the mountain!", "Bring me back a snowball? Pleeease?" };
        if (!s.Has("got:sunstone"))
            return new[]
            {
                "Ooh, a real sword! Here's a tip from me, Wren the Bold:",
                "Press L or SHIFT (B on a gamepad) to roll. You can't be hurt mid-roll!",
                "And hold I or CTRL (a trigger on a gamepad) to raise your shield. It stops arrows and spears from the front.",
            };
        return new[] { "When I grow up I'm going to be a hero just like you, Pip!" };
    });
}
