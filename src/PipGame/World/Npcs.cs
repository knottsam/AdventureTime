using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>The villagers of Bramblewick and what they have to say as the adventure progresses.</summary>
public static class Npcs
{
    /// <summary>Corvin after the game, a crow again, sweeping the square by the well for a year.</summary>
    public static Npc Sweeper(Vector2 pos) => new("Corvin", Models.CrowSweeper, pos, 0, w => new[]
    {
        "Oh. Pip. Mind the dust, I've just done that bit.",
        "Rowan says a year of sweeping will do me good. I said I'd rather be turned into a toad. Then I said sorry. I'm getting better at that part.",
        "Nobody ever thanked me for anything before. Mira from the shop thanked me for the square yesterday. I didn't know what to do with my wings.",
    });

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
        if (Vault.ColourGone(s))
            return s.Has("visited_vault")
                ? new[]
                {
                    "The Vault of Seasons, under the ruin... my grandmother used to sing about it. The whole year is kept down there, she said.",
                    "If Corvin's hidden the stones in its wings, take them back one at a time, in the order the year turns. Spring first. The year always starts with spring.",
                }
                : new[]
                {
                    "Pip! The stones... all five, gone in a single night. It was Corvin. I'd know that cackle anywhere.",
                    "Look around you. Without the stones the seasons have stopped, and the colour is draining out of everything.",
                    "Wren saw him dive into the Sunken Ruin. The old songs say there's something under it, older than the ruin itself. Be careful, little fox.",
                };
        if (s.Has("got:tidestone"))
            return new[] { "Five stones now. The old songs never mentioned the fifth, you know. I suppose some things are only written down by the ones who find them." };
        if (s.Has("got:galestone") && !s.Has("dredgemaw_defeated"))
            return new[]
            {
                "Nine days of rain, Pip. I've not seen the like since I was a cub.",
                "The old songs have one more verse I never understood: \"When the fourth wind blows, the deep one wakes.\" There's a TIDESTONE, Pip, kept in a sanctum under the marsh.",
                "If something's risen in Mossbrook, the Tidestone's in it. Ottilie in Reedholm knows that water better than anyone.",
            };
        if (s.Has("got:galestone"))
            return new[] { "Four stones, four seasons. Listen to those leaves rustle, Pip! I'd almost forgotten what autumn sounded like." };
        if (s.Has("chapter3_done"))
        {
            if (!s.Has("visited_isles"))
                return new[]
                {
                    "Pip, I've been reading the old songs again. They don't speak of three stones. They speak of FOUR.",
                    "Sun for summer, snow for winter, ember for the spring thaw... and the Galestone, which brings the autumn wind.",
                    "It was kept far above the clouds, on the Gale Isles, by a great storm owl called Stormwing.",
                    "All that meddling of Corvin's must have roused it. That's why the storm hangs over us and autumn never comes.",
                    "And the well! It's whistling because the old sky road has opened beside it. Step into the wind, and it'll carry you up.",
                };
            if (!s.HasFan)
                return new[] { "The sky folk who built the Windmill Spire lived by the wind. If there's anything up there to help you, it'll be inside that spire." };
            return new[] { "A fan that makes its own wind! The songs say Stormwing hides inside a whirlwind of its own. Perhaps a gale of yours could blow it apart." };
        }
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
            return new[] { "The brambles at the north fence have grown wild. Give them a good slash with that sword!", "Press {Sword} to swing." };
        if (!s.HasBow)
            return new[] { "The ruin is a maze of locked doors and old tricks. Push blocks, press switches, and keep an eye out for keys.", "Legends say a bow lies hidden somewhere inside." };
        if (!s.HasBigKey("dungeon"))
            return new[] { "A bow! Splendid. Those stone eyes in the ruin can't stand being hit by an arrow." };
        return new[] { "You have the Big Key? Then the guardian awaits. Strike its eye after it slams the ground, then go for the core!" };
    }

    public const int TonicCost = 40;

    private sealed record ShopItem(string Label, int Cost, Func<bool> Full, Action Give, string FullLine, string ThanksLine);

    public static Npc Shopkeeper(Vector2 pos) => new("Mira", Models.Shopkeeper, pos, 0, w => new[] { "" })
    {
        OnTalk = (w, npc) =>
        {
            var s = w.Save;
            // what's on the shelf depends on what Pip can use; the Tonic is always there
            var stock = new List<ShopItem>();
            if (s.HasBow) stock.Add(new("Arrows 15", 15, () => s.Arrows >= s.MaxArrows, () => s.Arrows = Math.Min(s.MaxArrows, s.Arrows + 10),
                "Your quiver's already full, dear! Go and use some.", "Pleasure doing business! Mind the pointy end."));
            if (s.HasBombs) stock.Add(new("Bombs 20", 20, () => s.Bombs >= s.MaxBombs, () => s.Bombs = Math.Min(s.MaxBombs, s.Bombs + 5),
                "You can't carry any more bombs, dear!", "Pleasure doing business! Careful with those."));
            stock.Add(new("Tonic " + TonicCost, TonicCost, () => s.Tonics >= s.MaxTonics, () => s.Tonics++,
                s.MaxTonics > 1 ? "Both your bottles are full, dear! Drink one before you buy another." : "You've already got one, dear! Drink it before you buy another.",
                s.MaxTonics > 1 ? "One Healing Tonic! If you take a fall, you'll gulp one down without even thinking. Room for two in that pack of yours." : "One Healing Tonic! If you take a fall, you'll gulp it down without even thinking. Come back for another after."));

            string question = s.HasBombs ? "What'll it be? Ten arrows, five bombs, or a Healing Tonic?"
                : s.HasBow ? "What'll it be? Ten arrows, or a Healing Tonic? A Tonic picks you right back up if you fall."
                : "Welcome to Mira's Odds & Ends! A Healing Tonic picks you right back up if you fall. Only " + TonicCost + " gems!";
            if (Vault.ColourGone(s)) question = "Grey, grey, grey! I can't sell a single ribbon when nobody can tell what colour it is. " + question;
            else if (s.Has("got:tidestone")) question = "Dry boots again! The whole vale's been in for tonics. " + question;
            else if (s.Has("got:galestone")) question = "Rain, rain, rain! Mossbrook's flooded, they say. Take a tonic for the swim. " + question;
            else if (s.Has("chapter3_done")) question = "This wind is blowing my awning to bits! " + question;
            var labels = stock.Select(i => i.Label).Append("Nothing").ToArray();
            w.App.Play.Ask("Mira", question, labels, choice =>
            {
                if (choice >= stock.Count)
                {
                    w.App.Play.Say("Mira", new[] { s.HasBow ? "Come back any time!" : "Come back any time! If you ever find a bow, I sell arrows too." });
                    return;
                }
                var item = stock[choice];
                if (item.Full()) { w.App.Play.Say("Mira", new[] { item.FullLine }); return; }
                if (s.Gems < item.Cost)
                {
                    w.App.Audio.Play("error");
                    w.App.Play.Say("Mira", new[] { "Oh dear, you're a bit short. Cut some grass, smash some pots... gems turn up everywhere!" });
                    return;
                }
                s.Gems -= item.Cost;
                item.Give();
                w.App.Audio.Play("gem");
                w.App.Play.Say("Mira", new[] { item.ThanksLine });
            });
            return true;
        },
    };

    public static Npc Fisher(Vector2 pos) => new("Tobbin", Models.Fisher, pos, MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "Ribbit... the pond's gone the colour of dishwater. Even the fish look glum.", "That crow flew north, Pip. Straight down into the old ruin. I saw him go." };
        if (s.Has("got:galestone")) return new[] { "Leaves on the water, a nip in the air, and the fish fattening up for winter. Autumn at last. Ribbit!" };
        if (s.Has("chapter3_done"))
            return new[]
            {
                "Ribbit... this wind! It keeps blowing my line into the reeds. And that ring of cloud up there hasn't moved in weeks.",
                "If you're going up the sky road, take a tip from an old fisher: wind pushes everything the same way. Use it, don't fight it.",
            };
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
        if (Vault.ColourGone(s))
            return new[] { "I SAW him, Pip! The crow! He went right down into the Sunken Ruin with all the stones!", "Everything's grey now. Even my red boots. You'll get the colours back, won't you? Pleeease?" };
        if (s.Has("got:galestone"))
            return new[] { "Look at all the leaves, Pip! Grandpa and I made the BIGGEST pile, and I jumped right in it!", "When I grow up I'm going to fly kites on the Gale Isles. Bryn said I could!" };
        if (s.Has("chapter3_done"))
            return new[]
            {
                "The well WHISTLES now, Pip! Grandpa says it's a whirlwind going all the way up into the sky. Are you really going up there?",
                "If you see any birds up there, tell them Wren the Bold says hello. Unless they're mean ones. Then bonk them.",
            };
        if (s.Has("chapter2_done") && !s.Has("got:emberstone"))
            return new[] { "I SAW it, Pip! A giant crow, with a pointy hat and a stick that was ON FIRE!", "You're going to beat him, right? Right?!" };
        if (s.Has("chapter1_done") && !s.Has("got:snowheart"))
            return new[] { "Brrr! It's so cold in the mornings now. Grandpa Rowan says you're going to the mountain!", "Bring me back a snowball? Pleeease?" };
        if (!s.Has("got:sunstone"))
            return new[]
            {
                "Ooh, a real sword! Here's a tip from me, Wren the Bold:",
                "Press {Roll} to roll. You can't be hurt mid-roll!",
                "And hold {Shield} to raise your shield. It stops arrows and spears from the front.",
            };
        return new[] { "When I grow up I'm going to be a hero just like you, Pip!" };
    });
}
