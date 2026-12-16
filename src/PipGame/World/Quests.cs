using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The side quests: villagers' requests that run alongside the main story.
/// Each quest uses flags: q:NAME:start when asked, q:NAME:done when rewarded.
/// </summary>
public static class Quests
{
    public const int TotalHeartPieces = 21;

    /// <summary>
    /// The flag each quest sets as it hands over a Heart Piece. The rest are out in the world, as pickups or in
    /// chests; the collect script counts those map by map and checks the two add up to <see cref="TotalHeartPieces"/>.
    /// </summary>
    public static readonly string[] HeartPieceQuests =
    {
        "q:lure:done", "q:lily:done", "q:purse:done", "q:pick:done", Mirewood.LanternDone, "q:kite:done", "q:petal:done",
    };

    public sealed class Entry
    {
        public bool Visible;
        public string Title;
        public string Status;
        public bool Done;
    }

    /// <summary>Lets a villager's quest take over the conversation. Returns true if it did.</summary>
    public static bool Talk(GameWorld w, Npc npc) => npc.Name == "Marlo" ? ShellTalk(w) : QuestTalk(w, npc) || Trade(w, npc);

    private static bool QuestTalk(GameWorld w, Npc npc)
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

            case "Juniper":
                if (s.Has(Lodge.LeveretDone))
                {
                    if (s.Hp >= s.MaxHp) return false;
                    play.Say("Juniper", new[] { "Look at you, frozen to the whiskers! Sit by the stove a minute. There. Warm right through." },
                        () => { s.Hp = s.MaxHp; w.App.Audio.Play("heart"); });
                    return true;
                }
                if (s.Has(Lodge.LeveretHome))
                {
                    play.Say("Juniper", new[]
                    {
                        "Flurry! Oh, you silly, silly leveret. Come here. You're like ice!",
                        "Pip, I don't know how to thank you. Here, it's the lodge's takings for the winter. No, take it. I insist.",
                        "And any time you're cold, come and sit by the stove. That's a promise.",
                    }, () => { s.Set(Lodge.LeveretDone); play.GiveItem(ItemKind.GemHoard, true); });
                    return true;
                }
                if (!s.Has(Lodge.LeveretStart))
                {
                    s.Set(Lodge.LeveretStart);
                    play.Say("Juniper", new[]
                    {
                        "Oh! A visitor. Welcome to Hoarfrost Lodge, dear. I'm sorry, I'm all of a flutter.",
                        "It's Flurry, my youngest. She went out after snowflakes this morning and she hasn't come back. She'll be in the woods south-east of here.",
                        "There are wolves in those woods. They hunt in pairs, round and round you, and one always comes at you from behind. Please, could you look for her?",
                    });
                    return true;
                }
                return false;

            case "Burdock":
                if (!s.HasSword || s.Has(Farm.MolesDone)) return false;
                if (s.Has(Farm.MolesCleared))
                {
                    play.Say("Burdock", new[]
                    {
                        "Not a single mole! I can hear the turnips growing, Pip. Listen. That's the sound of peace.",
                        "Here, this was meant for the new plough. You've earned it more than the plough has.",
                    }, () => { s.Set(Farm.MolesDone); play.GiveItem(ItemKind.GemHoard, true); });
                    return true;
                }
                if (!s.Has(Farm.MolesStart))
                {
                    s.Set(Farm.MolesStart);
                    play.Say("Burdock", new[]
                    {
                        "Afternoon, young fox. Burdock's the name, and this is my farm. What's left of it.",
                        "Moles! The turnip field's thick with them. They tunnel up, they throw clods at Marigold when she goes to weed, and they're eating my best turnips from underneath.",
                        "You've a sword there. Would you clear them out for me? You'll only get a swipe at one when it pops up to throw. Mind your head.",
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
                if (!OwlPost.Known(s))
                {
                    // the first talk: his usual news, then his owls
                    s.Set(OwlPost.KnownFlag);
                    play.Say("Old Pell", npc.Lines(w).Concat(OwlPost.PellLines).ToArray());
                    return true;
                }
                return false;

            case "Flint":
                if (s.Has(Mine.RubbleStart) || s.Has(Mine.RubbleFree)) return false;
                s.Set(Mine.RubbleStart);
                play.Say("Flint", new[]
                {
                    "Fox! You've not seen a young mole, have you? Hat too big for him? No?",
                    "That's Rubble, Dagny's nephew. He rode a cart down to the bottom level this morning, and then the roof came in behind him.",
                    "We can hear him knocking, so he's all right, but the fall's solid rock. It'll want blasting, and the carts are the only way down.",
                });
                return true;

            case "Rubble":
                if (s.Has(Mine.RubbleFree)) return false;
                s.Set(Mine.RubbleStart);
                play.Say("Rubble", new[]
                {
                    "Light! LIGHT! Oh, it's a fox. Hello, fox! Did you make that bang? That was the best bang I've ever heard.",
                    "I've been in here AGES. I ate my sandwich at once, which was a mistake.",
                    "I'm going straight back up to the camp. Tell Aunt Dagny I'm sorry! No, don't. I'll tell her. No... you tell her.",
                }, () =>
                {
                    s.Set(Mine.RubbleFree);
                    npc.Dead = true;
                    w.Burst(new Microsoft.Xna.Framework.Vector3(npc.Pos.X, 0.4f, npc.Pos.Y), new Microsoft.Xna.Framework.Color(150, 140, 130), 12, 2.4f, 0.08f);
                    w.App.Audio.Play("rumble", 0.5f);
                });
                return true;

            case "Dagny":
                if (s.Has(Mine.RubbleFree) && !s.Has(Mine.RubbleDone))
                {
                    play.Say("Dagny", new[]
                    {
                        "Rubble came up the shaft black as a chimney and grinning like a fool. Said a fox blew the mountain open for him.",
                        "That boy. Thank you, Pip. Here, this is the best of the month's digging. Don't argue.",
                    }, () => { s.Set(Mine.RubbleDone); play.GiveItem(ItemKind.GemHoard, true); });
                    return true;
                }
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

            case "Fen":
            {
                if (s.Has(Mirewood.LanternDone) || Vault.ColourGone(s)) return false;
                if (!s.Has(Mirewood.LanternStart))
                {
                    s.Set(Mirewood.LanternStart);
                    play.Say("Fen", new[]
                    {
                        "Oh! I thought you were a fish. A big orange one. I'm Fen. I fish the Mirewood, down the brook. Or I did.",
                        "The old ferry route through the drowned wood had three lanterns, to keep the marsh lights off the water. One stormy night the lights blew every one of them out.",
                        "Now they float out over the deep and beckon, and they tug you towards them. Two of my best rods went in after them. Very nearly me too.",
                        "Would you light the lanterns again? Ottilie's ferry will take you. One's on the west isle, over a gap no plank crosses. One's in a hollow on the root isle, walled in since a boulder rolled into its mouth. And one's on an islet right out in the deep.",
                    });
                    return true;
                }
                if (Mirewood.Lit(s) < Mirewood.LanternIds.Length) return false;
                // the reward is the Heart Piece that used to sit on the reeds in the marsh: an old save that took it there gets gems
                bool piece = !s.Has("got:hp_marsh");
                play.Say("Fen", new[]
                {
                    "All three lanterns, burning! I saw the last one from the jetty, a little gold star out in the deep.",
                    "The lights won't come near the ferry route now. Here: I found this in my net last spring, tangled in the reeds out in the marsh. You'll have more use for it than me.",
                }, () =>
                {
                    s.Set(Mirewood.LanternDone);
                    if (piece) { s.Set("got:hp_marsh"); play.GiveItem(ItemKind.HeartPiece, true); }
                    else play.GiveItem(ItemKind.GemHoard, true);
                });
                return true;
            }

            case "Morrow":
            {
                if (s.Has(Aerie.LampDone) || Vault.ColourGone(s)) return false;
                if (!s.Has(Aerie.LampStart))
                {
                    s.Set(Aerie.LampStart);
                    play.Say("Morrow", new[]
                    {
                        "Ah. A visitor. Forgive the gloom, young fox. This light has burned every night for forty years, until the storm.",
                        "A gust tore through the lamp room and smashed the great lens to pieces. Three pieces flew out of the window.",
                        "One landed on the rock off the point, a hop across the gap. One sank in the rain lake. The third went out on the wind, and I couldn't say where.",
                        "Without the light, the cloud-whale can't find Aerie in the haze. Bring me the pieces, would you? These old legs don't hop.",
                    });
                    return true;
                }
                var held = Aerie.Held(s);
                if (held.Count == 0) return false;
                int before = Aerie.Fitted(s);
                foreach (var id in held) s.Set("lamp:" + id);
                int now = Aerie.Fitted(s);
                if (now >= 3)
                {
                    play.Say("Morrow", new[]
                    {
                        "The last piece! Let me fit it... there. Stand back, young fox.",
                        "LOOK at it! The beam reaches clean across the isles! I can see Landing Isle from here. I can see the MEADOW from here.",
                        "You've no idea what this means to an old bird. Here, take this. A keeper's wages pile up, with nothing to spend them on.",
                    }, () => { s.Set(Aerie.LampDone); play.GiveItem(ItemKind.GemHoard, true); });
                    return true;
                }
                if (now >= 2 && before < 2)
                {
                    play.Say("Morrow", new[]
                    {
                        held.Count > 1 ? "Two pieces at once! Let me fit them... there." : "Another piece! Let me fit it... there.",
                        "It's dim, but it's a light. And... do you see it? Out in the haze, south of Aerie. Something BIG.",
                        "The cloud-whale! It's turning in towards the dock! Ha! It remembered!",
                        "And something glints on its back, I'd swear to it. Go and see, young fox. Go on!",
                    });
                    return true;
                }
                play.Say("Morrow", new[] { "A piece of my lens! Let me fit it. There. Not much of a glow yet, but it's a start." });
                return true;
            }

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

            case "Ottilie":
                if (!s.Has("got:galestone") || s.HasFlippers) return false;
                play.Say("Ottilie", new[]
                {
                    "Pip! Look at it all. The brook's in the marsh, the marsh is in the village, and my ferry's tied to a chimney.",
                    "And see out there, past the moonpetal rock? That old green temple came up out of the water on the third night. Glowing, it was.",
                    "No boat could reach it in this. But a swimmer could. Here: my spare FLIPPERS. Too big for me, perfect for a fox.",
                }, () => play.GiveItem(ItemKind.Flippers, true));
                return true;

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

    // ================================================================== Marlo's glimmer shells

    /// <summary>The shell counts Marlo rewards.</summary>
    public static readonly int[] ShellRewards = { 10, 20, 30 };

    /// <summary>Marlo: an introduction, then one reward per talk for each ten shells.</summary>
    private static bool ShellTalk(GameWorld w)
    {
        var s = w.Save;
        var play = w.App.Play;
        if (!s.Has("q:shells:start"))
        {
            s.Set("q:shells:start");
            play.Say("Marlo", new[]
            {
                "Ah, a young traveller. Do you know what a GLIMMER SHELL is? No? They shine like a pearl in the moonlight.",
                $"The river carried them all over the five lands long ago. There are {Shells.Total} of them, if my old books are right.",
                "Bring me ten and I'll give you something useful. Twenty, something better. All thirty... well. You'll see.",
                s.Shells > 0 ? $"Oh! You've already got {s.Shells}. Splendid! Come and talk to me again." : "Keep your eyes open, little fox. Under bushes, under leaves, on rocks out in the water...",
            });
            return true;
        }
        int next = ShellRewards.FirstOrDefault(n => !s.Has("shells:" + n));
        if (next == 0 || s.Shells < next) return false; // nothing to give yet: his usual words
        bool more = ShellRewards.Any(n => n > next && !s.Has("shells:" + n) && s.Shells >= n);
        switch (next)
        {
            case 10:
                play.Say("Marlo", new[] { "Ten glimmer shells! Look at them shine.", "Here's an old bottle of mine. It holds a HEALING TONIC, and I've filled it for you. Now you can carry two." }, () =>
                {
                    s.Set("shells:10");
                    s.Tonics = Math.Min(s.MaxTonics, s.Tonics + 1);
                    w.App.Audio.Play("itemget");
                    play.Say("", new[] { "You got a SPARE BOTTLE, full of Healing Tonic!\nYou can carry two tonics now. Mira sells refills." }, () => MoreShells(w, more));
                });
                break;
            case 20:
                play.Say("Marlo", new[] { "Twenty! Your eyes are sharper than mine ever were.", "When I was young I found this charm in a shell bed. It never did much for me. Tortoises don't fight much." }, () =>
                {
                    s.Set("shells:20");
                    play.GiveItem(ItemKind.CharmHearty, true);
                });
                break;
            default:
                play.Say("Marlo", new[] { "All THIRTY. I never thought I'd see the whole set in my lifetime.", "Then you should have the one I found first. The only golden one. It brings luck to whoever carries it." }, () =>
                {
                    s.Set("shells:30");
                    play.GiveItem(ItemKind.GoldenShell, true);
                });
                break;
        }
        return true;
    }

    private static void MoreShells(GameWorld w, bool more)
    {
        if (more) w.App.Play.Say("Marlo", new[] { "And there's more where that came from! Talk to me again." });
    }

    // ================================================================== the trading chain

    /// <summary>One swap in the chain: Pip carries Item from From to To, who's found Where.</summary>
    public sealed record Swap(string From, string Item, string To, string Where);

    /// <summary>
    /// The Long Swap, round all five lands. SaveData.TradeStep counts the swaps made: at step k (1 to 7)
    /// Pip carries Trades[k - 1].Item; at step 8 Elder Rowan has given the Guard Charm.
    /// </summary>
    public static readonly Swap[] Trades =
    {
        new("Tobbin", "PAINTED FLOAT", "Wren", "in Bramblewick"),
        new("Wren", "KNITTED MITTENS", "Old Pell", "on Frostpeak"),
        new("Old Pell", "FROSTBERRY JAM", "Dagny", "on Cinder Peak"),
        new("Dagny", "SPARKLY GEODE", "Bryn", "on the Gale Isles"),
        new("Bryn", "KITE STRING", "Ottilie", "at the Reedholm ferry"),
        new("Ottilie", "REED BASKET", "Hazel", "in Reedholm"),
        new("Hazel", "SLEEPY TEA", "Elder Rowan", "in Bramblewick"),
    };

    public static int TradeDone => Trades.Length + 1;

    /// <summary>What each person in the chain says when Pip hands something over (the first, Tobbin, just gives).</summary>
    private static readonly string[][] TradeLines =
    {
        new[] { "Ribbit! Since you brought my lure back, I've been tidying the tackle box.", "Look at this old PAINTED FLOAT. Wren's always admiring it. Would you take it to her?" },
        new[] { "Tobbin's float! It's so bright! I'm going to hang it in my window.", "Here, take these KNITTED MITTENS. Grandma made them, but they're far too big for me. Somebody somewhere cold might want them." },
        new[] { "Mittens? Hoo! My old wingtips haven't been this warm in thirty winters.", "Take this jar of FROSTBERRY JAM. Too sweet for an owl. Miners have a sweet tooth, I hear." },
        new[] { "Frostberry jam?! On toast, after a long dig... fox, you're a treasure.", "I dug this SPARKLY GEODE out of the rock. Pretty, but no use to a mole. Somebody up on the sky isles loves shiny things." },
        new[] { "Oh, it glitters like a star! It's going on the Comet's tail.", "Have a spool of KITE STRING. Strongest string there is. The ferry otter down south is always mending ropes." },
        new[] { "Kite string! Strong enough to hold the ferry in a flood. Thank you, little fox!", "Take this REED BASKET. I wove one too many. Hazel's always wanting a basket for her herbs." },
        new[] { "A new basket! My old one is more hole than basket. Let me fill it for you...", "There. A pouch of SLEEPY TEA. You know someone who needs a good night's rest, I'd wager." },
        new[] { "Sleepy tea? Ah, Pip. I've not slept well since the ground first shook. That's very kind.", "Here. I wore this charm when I was young and foolish. It saved my tail more than once. Your turn now." },
    };

    /// <summary>The trading chain: starts with Tobbin once his lure is home, then each person swaps with the next.</summary>
    private static bool Trade(GameWorld w, Npc npc)
    {
        var s = w.Save;
        var play = w.App.Play;
        int k = s.TradeStep;
        if (k >= TradeDone) return false;
        if (k == 0)
        {
            if (npc.Name != Trades[0].From || !s.Has("q:lure:done")) return false;
        }
        else if (npc.Name != Trades[k - 1].To) return false;
        play.Say(npc.Name, TradeLines[k], () =>
        {
            s.TradeStep = k + 1;
            if (k == Trades.Length)
            {
                play.GiveItem(ItemKind.CharmGuard, true);
                return;
            }
            var t = Trades[k];
            w.App.Audio.Play("itemget");
            play.Say("", new[] { $"You got the {t.Item}!\nTake it to {t.To} {t.Where}." });
        });
        return true;
    }

    /// <summary>The quest log shown in the pack: the quests Pip has heard of.</summary>
    public static List<Entry> Log(SaveData s) => All(s).Where(e => e.Visible).ToList();

    /// <summary>Every side quest, heard of or not (the completion tracker counts them all).</summary>
    public static List<Entry> All(SaveData s)
    {
        var l = new List<Entry>();
        void Add(string title, bool visible, bool done, string todo, string ret, bool have)
        {
            l.Add(new Entry { Visible = visible, Title = title, Done = done, Status = done ? "Done!" : have ? ret : todo });
        }
        Add("Tobbin's Lucky Lure", s.Has("q:lure:start") || s.Has("got:lure"), s.Has("q:lure:done"),
            "A goblin took Tobbin's lure towards the ruin hollow.", "Bring the lure back to Tobbin at the village pond.", s.Has("got:lure"));
        Add("Moles in the Turnips", s.Has(Farm.MolesStart), s.Has(Farm.MolesDone),
            "Clear the moles from Burdock's turnip field at Bramble Farm. Strike when they pop up.", "The field is clear. Tell Burdock.", s.Has(Farm.MolesCleared));
        Add("The Lost Leveret", s.Has(Lodge.LeveretStart), s.Has(Lodge.LeveretDone),
            "Find Flurry, the snow hares' youngest, lost in the wolves' woods south-east of Hoarfrost Lodge, and bring her home.", "Flurry is home. Tell Juniper.", s.Has(Lodge.LeveretHome));
        Add("A Flower in the Snow", s.Has("q:lily:start") || s.Has("got:lily"), s.Has("q:lily:done"),
            "Wren wants a frost lily from somewhere quiet on Frostpeak.", "Give the frost lily to Wren.", s.Has("got:lily"));
        Add("Pell's Lost Purse", s.Has("q:purse:start") || s.Has("got:purse"), s.Has("q:purse:done"),
            "Pell dropped his purse on a ledge over the crevasse.", "Return the purse to Old Pell at his camp.", s.Has("got:purse"));
        Add("Rubble's Cave-in", s.Has(Mine.RubbleStart), s.Has(Mine.RubbleDone),
            "Dagny's nephew Rubble is trapped behind a cave-in at the bottom of her mine, below the lower camp on Cinder Peak.", "Rubble is free. Tell Dagny at her camp.", s.Has(Mine.RubbleFree));
        Add("The Lighthouse Lens", s.Has(Aerie.LampStart), s.Has(Aerie.LampDone),
            $"Find the three pieces of the lighthouse lens for Morrow, on the isle north of Aerie in the Gale Isles. {Aerie.Fitted(s)} fitted so far.", "Take the lens pieces to Morrow at the lighthouse.", Aerie.Held(s).Count > 0);
        Add("The Ferry Lanterns", s.Has(Mirewood.LanternStart), s.Has(Mirewood.LanternDone),
            $"Relight the three ferry lanterns in the Mirewood for Fen, down the brook from Reedholm on Ottilie's ferry. {Mirewood.Lit(s)} lit so far.", "All three lanterns are lit. Tell Fen at Reedholm's ferry stop.", Mirewood.Lit(s) >= Mirewood.LanternIds.Length);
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
        int next = ShellRewards.FirstOrDefault(n => !s.Has("shells:" + n));
        Add("Marlo's Glimmer Shells", s.Has("q:shells:start") || s.Shells > 0, next == 0,
            $"Found {s.Shells} of {Shells.Total}. " + (s.Has("q:shells:start") ? $"Marlo in Reedholm has a reward at {next}." : "An old tortoise in Reedholm collects them."),
            $"Found {s.Shells} of {Shells.Total}. Show them to Marlo in Reedholm for a reward.", next > 0 && s.Shells >= next && s.Has("q:shells:start"));
        int k = s.TradeStep;
        Add("The Long Swap", k > 0, k >= TradeDone,
            "", k is > 0 and <= 7 ? $"Carrying the {Trades[k - 1].Item.ToLowerInvariant()}. Take it to {Trades[k - 1].To} {Trades[k - 1].Where}." : "", true);
        return l;
    }
}
