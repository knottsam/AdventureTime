using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The side quests: villagers' requests that run alongside the main story.
/// Each quest uses flags: q:NAME:start when asked, q:NAME:done when rewarded.
/// </summary>
public static class Quests
{
    public const int TotalHeartPieces = 16;

    public sealed class Entry
    {
        public string Title;
        public string Status;
        public bool Done;
    }

    /// <summary>Lets a villager's quest take over the conversation. Returns true if it did.</summary>
    public static bool Talk(GameWorld w, Npc npc)
    {
        var s = w.Save;
        var play = w.App.Play;
        switch (npc.Name)
        {
            case "Tobbin":
                if (!s.HasSword) return false;
                if (s.Has("got:lure") && !s.Has("q:lure:done"))
                {
                    play.Say("Tobbin", new[]
                    {
                        "Is that... my LUCKY LURE?! Ribbit! Ribbit!",
                        "Thank you, Pip. I've got nothing much to give, but I found this in my net last spring. Take it.",
                    }, () => { s.Set("q:lure:done"); play.GiveItem(ItemKind.HeartPiece, true); });
                    return true;
                }
                if (!s.Has("q:lure:start") && !s.Has("q:lure:done"))
                {
                    s.Set("q:lure:start");
                    play.Say("Tobbin", new[]
                    {
                        "Ribbit... oh, it's you, Pip. I'm in a bad way.",
                        "A goblin snatched my LUCKY LURE right out of my tackle box and ran off north. Towards the old ruin hollow, I think.",
                        "If you're up that way, keep an eye out for something red and white. It never fails to catch a fish!",
                    });
                    return true;
                }
                return false;

            case "Wren":
                if (!s.Has("chapter1_done")) return false;
                if (s.Has("got:lily") && !s.Has("q:lily:done"))
                {
                    play.Say("Wren", new[]
                    {
                        "A FROST LILY! It's even prettier than Grandpa said!",
                        "I'll keep it forever. Here, I found this shiny thing behind the well. You have it!",
                    }, () => { s.Set("q:lily:done"); play.GiveItem(ItemKind.HeartPiece, true); });
                    return true;
                }
                if (!s.Has("q:lily:start") && !s.Has("q:lily:done"))
                {
                    s.Set("q:lily:start");
                    play.Say("Wren", new[]
                    {
                        "Pip! Grandpa Rowan says there are flowers that grow in the SNOW up on Frostpeak. Frost lilies!",
                        "They never wilt. Could you bring me one? Pleeease? I bet they grow somewhere quiet, away from the path.",
                    });
                    return true;
                }
                return false;

            case "Old Pell":
                s.Set("q:purse:start");
                if (s.Has("got:purse") && !s.Has("q:purse:done"))
                {
                    play.Say("Old Pell", new[]
                    {
                        "Hoo! My old purse! I dropped that on the ledge thirty winters ago.",
                        "The coins are long spent, but here, this is worth more. I've been saving it for a brave traveller.",
                    }, () => { s.Set("q:purse:done"); play.GiveItem(ItemKind.HeartPiece, true); });
                    return true;
                }
                return false;

            case "Dagny":
                s.Set("q:pick:start");
                if (s.Has("got:pickaxe") && !s.Has("q:pick:done"))
                {
                    play.Say("Dagny", new[]
                    {
                        "My PICKAXE! You hooked it off that island? You're a marvel, fox!",
                        "Here. I dug this out of a seam last month. It's no use to a mole.",
                    }, () => { s.Set("q:pick:done"); play.GiveItem(ItemKind.HeartPiece, true); });
                    return true;
                }
                return BladeTalk(w);

            case "Bryn":
                if (!s.HasFan) return false;
                if (s.Has("got:kite") && !s.Has("q:kite:done"))
                {
                    play.Say("Bryn", new[]
                    {
                        "The COMET! You found her! Not a tear in her, either. Oh, you clever, clever fox.",
                        "I'll have her flying again the moment this storm lifts. Here, this was tied to her spool for luck. I think you need it more than I do.",
                    }, () => { s.Set("q:kite:done"); play.GiveItem(ItemKind.HeartPiece, true); });
                    return true;
                }
                if (!s.Has("q:kite:start") && !s.Has("q:kite:done"))
                {
                    s.Set("q:kite:start");
                    play.Say("Bryn", new[]
                    {
                        "The Gale Fan! The sky folk used those to turn the windmills. Say... could I ask a favour?",
                        "When the storm hit, my best kite, the COMET, snapped her string and fell clean through the clouds.",
                        "I watched her go down over that old ruin hollow, north of your meadow. The trees down there are shedding like mad in this wind.",
                        "She'll be buried in leaves by now. But a fan like that would blow them clear in no time!",
                    });
                    return true;
                }
                return false;

            case "Hazel":
                if (s.Has("got:moonpetal") && !s.Has("q:petal:done"))
                {
                    play.Say("Hazel", new[]
                    {
                        "Is that... a MOONPETAL? Still glowing, and not a petal bruised! You must have hopped like a frog.",
                        "One cup of moonpetal tea and the whole village will sleep sound for a month. Here, take this. It came up with my turnips.",
                    }, () => { s.Set("q:petal:done"); play.GiveItem(ItemKind.HeartPiece, true); });
                    return true;
                }
                if (!s.Has("q:petal:start") && !s.Has("q:petal:done"))
                {
                    s.Set("q:petal:start");
                    play.Say("Hazel", new[]
                    {
                        "Feverfew, nettle, a pinch of mint... oh! Hello, dear. I'm Hazel. Mind the herbs.",
                        "I'm one thing short of my sleeping tea: a MOONPETAL. They only grow out on the little island in the marsh.",
                        "The frogs get there on the stepping stones, but they're too far apart for my short legs. And I can't swim a stroke.",
                    });
                    return true;
                }
                return false;

            case "Mira":
                if (!s.Has("chapter2_done")) return false;
                if (s.Has("got:fireopal") && !s.Has("q:opal:done"))
                {
                    play.Say("Mira", new[]
                    {
                        "Is that a FIRE OPAL? Oh, it's gorgeous. I've wanted one for my window for years!",
                        "Let me make it worth your while. I'll stitch you a bigger quiver and a sturdier bomb bag.",
                    }, () =>
                    {
                        s.Set("q:opal:done");
                        s.MaxArrows = 50;
                        s.MaxBombs = 30;
                        s.Arrows = s.MaxArrows;
                        if (s.HasBombs) s.Bombs = s.MaxBombs;
                        w.App.Audio.Play("itemget");
                        play.Say("", new[] { "You got the BIG QUIVER and the BIG BOMB BAG!\nYou can now carry 50 arrows and 30 bombs." });
                    });
                    return true;
                }
                if (!s.Has("q:opal:start"))
                {
                    s.Set("q:opal:start");
                    play.Say("Mira", new[]
                    {
                        "Off to Cinder Peak, are you? Then do me a favour, dear.",
                        "They say FIRE OPALS form deep in the rock up there. Dagny the miner would know where. If you find one, bring it to me!",
                    });
                    return true;
                }
                return false;
        }
        return false;
    }

    /// <summary>Dagny's Ember Blade: once Pip has bombs she asks for ember ore from her caved-in shaft, then forges it for gems.</summary>
    private static bool BladeTalk(GameWorld w)
    {
        var s = w.Save;
        var play = w.App.Play;
        if (!s.HasBombs || s.HasBlade) return false;
        if (s.Has("got:emberore"))
        {
            play.Ask("Dagny", $"EMBER ORE! That'll make a blade that bites. Give me the old sword and {SaveData.BladeCost} gems for the coal, and I'll forge it now.", new[] { "Forge it", "Not yet" }, choice =>
            {
                if (choice != 0)
                {
                    play.Say("Dagny", new[] { "Suit yourself. The ore keeps. So do I." });
                    return;
                }
                if (s.Gems < SaveData.BladeCost)
                {
                    w.App.Audio.Play("error");
                    play.Say("Dagny", new[] { $"That's not {SaveData.BladeCost} gems, fox. Coal doesn't grow on trees. Well, it did once. Come back when your purse is heavier." });
                    return;
                }
                s.Gems -= SaveData.BladeCost;
                w.App.Audio.Play("gem");
                play.Say("Dagny", new[] { "Right. Stand back from the fire...", "*CLANG* *CLANG* *hisss*", "There. Same old sword in your paw, but with a fire in its heart now. Mind how you swing it." }, play.GiveBlade);
            });
            return true;
        }
        if (!s.Has("q:blade:start"))
        {
            s.Set("q:blade:start");
            play.Say("Dagny", new[]
            {
                "That sword of yours... let me see. Good steel, but it's been chipping at stone guardians, hasn't it? It's gone soft.",
                "My old shaft south of camp runs into a seam of EMBER ORE. Best metal there is. The entrance caved in years back, mind.",
                "Blast it open, bring me a lump of ore and some gems for coal, and I'll forge you a proper blade.",
            });
            return true;
        }
        return false;
    }

    /// <summary>The quest log shown in the pack.</summary>
    public static List<Entry> Log(SaveData s)
    {
        var l = new List<Entry>();
        void Add(string title, bool visible, bool done, string todo, string ret, bool have)
        {
            if (!visible) return;
            l.Add(new Entry { Title = title, Done = done, Status = done ? "Done!" : have ? ret : todo });
        }
        Add("Tobbin's Lucky Lure", s.Has("q:lure:start") || s.Has("got:lure"), s.Has("q:lure:done"),
            "A goblin took Tobbin's lure towards the ruin hollow.", "Bring the lure back to Tobbin at the village pond.", s.Has("got:lure"));
        Add("A Flower in the Snow", s.Has("q:lily:start") || s.Has("got:lily"), s.Has("q:lily:done"),
            "Wren wants a frost lily from somewhere quiet on Frostpeak.", "Give the frost lily to Wren.", s.Has("got:lily"));
        Add("Pell's Lost Purse", s.Has("q:purse:start") || s.Has("got:purse"), s.Has("q:purse:done"),
            "Pell dropped his purse on a ledge over the crevasse.", "Return the purse to Old Pell at his camp.", s.Has("got:purse"));
        Add("Dagny's Pickaxe", s.Has("q:pick:start") || s.Has("got:pickaxe"), s.Has("q:pick:done"),
            "Dagny's pickaxe is on an island in Cinder Peak's lava pool.", "Bring the pickaxe back to Dagny.", s.Has("got:pickaxe"));
        Add("Mira's Fire Opal", s.Has("q:opal:start") || s.Has("got:fireopal"), s.Has("q:opal:done"),
            "Find a fire opal on Cinder Peak. Something sealed with rock?", "Bring the fire opal to Mira's shop.", s.Has("got:fireopal"));
        Add("Dagny's Ember Blade", s.Has("q:blade:start") || s.Has("got:emberore"), s.HasBlade,
            "Dagny's old shaft south of her camp is caved in. Blast it open and find the ember ore.", $"Take the ore and {SaveData.BladeCost} gems to Dagny.", s.Has("got:emberore"));
        Add("Hazel's Moonpetal", s.Has("q:petal:start") || s.Has("got:moonpetal"), s.Has("q:petal:done"),
            "A moonpetal grows on the islet in Mossbrook's marsh. The stones are far apart.", "Take the moonpetal to Hazel in Reedholm.", s.Has("got:moonpetal"));
        Add("Bryn's Runaway Kite", s.Has("q:kite:start") || s.Has("got:kite"), s.Has("q:kite:done"),
            "Bryn's kite fell into the ruin hollow, under the leaves. Blow them clear with the Gale Fan.", "Take the Comet back to Bryn on the Gale Isles.", s.Has("got:kite"));
        return l;
    }
}
