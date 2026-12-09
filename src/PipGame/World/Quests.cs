using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The side quests: villagers' requests that run alongside the main story.
/// Each quest uses flags: q:NAME:start when asked, q:NAME:done when rewarded.
/// </summary>
public static class Quests
{
    public const int TotalHeartPieces = 8;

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
        return l;
    }
}
