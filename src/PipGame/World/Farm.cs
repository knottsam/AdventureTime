using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// Bramble Farm, in the ground Whisperwind Meadow grew into to the east and south: the badger family's
/// house and barn, the windmill (the Gale Fan turns its sails), the turnip field the moles have taken
/// over, the farm pond and the mill race that runs under the hill into a hidden pool (the Flippers).
/// Also a copse south-west of the village, and the Old Orchard, a small map of its own through the
/// woods north-west of the meadow, with a heart piece across its brook (the hookshot).
/// </summary>
public static class Farm
{
    /// <summary>The turnip field the moles dig in (inside its fence).</summary>
    public static readonly Rectangle TurnipField = new(31, 47, 14, 6);
    /// <summary>The windmill's middle tile: it stands on the three by three round it, its sails facing south.</summary>
    public static readonly Point MillTile = new(62, 37);
    /// <summary>Where the shell shaken loose by the windmill lands, in front of its door.</summary>
    public static readonly Vector2 MillShellPos = new(62.5f, 40.5f);
    /// <summary>The islet in the pool under the hill, at the far end of the mill race.</summary>
    public static readonly Point PoolIslet = new(62, 48);

    public const string MolesStart = "q:moles:start", MolesCleared = "q:moles:cleared", MolesDone = "q:moles:done";

    private static Vector2 C(int x, int y) => new(x + 0.5f, y + 0.5f);

    private static float Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093 ^ y * 19349663 ^ salt * 83492791);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    private static void Building(Map m, int ax, int ay, Mesh mesh)
    {
        m.Fill(ax - 1, ay - 1, ax + 1, ay + 1, Tile.Solid);
        m.AddProp(mesh, Matrix.CreateTranslation(ax + 0.5f, 0, ay + 0.5f));
    }

    /// <summary>Lays out the farm and the copse in the meadow's new ground. Called before the meadow scatters its trees and flowers.</summary>
    public static void Grow(Map m, List<Entity> E)
    {
        // the farm's own music: the yard and the windmill east of the old meadow's edge, and the field, pond and hill along the south
        m.MusicAreas.Add((new Rectangle(48, 22, m.W - 48, 22), "farm"));
        m.MusicAreas.Add((new Rectangle(30, 44, m.W - 30, m.H - 44), "farm"));

        // ---- the farm track down the middle, from the yard to the south track
        m.Fill(56, 30, 57, 45, Tile.Path);
        E.Add(new SignPost(C(45, 34), "EAST: Bramble Farm\nTurnips, eggs and honest work."));
        // the lane in from the village, and the track along the south past the field to the Mossbrook road
        m.Fill(48, 35, 55, 35, Tile.Path);
        m.Fill(28, 44, 55, 45, Tile.Path);
        E.Add(new SignPost(C(29, 43) + new Vector2(0, 0.6f), "BRAMBLE FARM\nPlease shut the gate. Mind the moles."));
        // a hedge between the farm and the road south of the ford, so the farm is no way round it
        for (int y = Maps.SouthFord.Top; y < m.H - 2; y++) { m[28, y] = Tile.Tree; m[29, y] = Tile.Tree; }

        // ---- the farmyard: the house, the barn, bales of hay
        Building(m, 52, 27, Models.House);
        Building(m, 61, 27, Models.Barn);
        m.Fill(49, 30, 64, 30, Tile.Path);
        foreach (var (hx, hy) in new[] { (64, 27), (64, 28), (59, 31) })
        {
            m[hx, hy] = Tile.Solid;
            m.AddProp(Models.HayBale, Matrix.CreateRotationY(hx * 0.7f) * Matrix.CreateTranslation(hx + 0.5f - 0.4f, 0, hy + 0.5f));
        }
        // a vegetable bed by the house
        for (int x = 48; x <= 50; x++)
            for (int y = 32; y <= 33; y++)
            {
                m[x, y] = Tile.Path;
                m.AddProp(Models.Turnip, Matrix.CreateRotationY(x * 1.3f + y) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f), outline: false);
            }

        // ---- the windmill on the rise east of the track. Its sails have stuck; a strong enough gust would free them
        m.Fill(MillTile.X - 1, MillTile.Y - 1, MillTile.X + 1, MillTile.Y + 1, Tile.Solid);
        E.Add(new SignPost(C(59, 40), "The old windmill. Its sails have been stuck fast for years.\nBurdock says a really good gust might shift them."));

        // ---- the turnip field, fenced, with a gate in the middle of its north side and a scarecrow
        var f = TurnipField;
        for (int x = f.Left - 1; x <= f.Right; x++) { m[x, f.Top - 1] = Tile.Fence; m[x, f.Bottom] = Tile.Fence; }
        for (int y = f.Top - 1; y <= f.Bottom; y++) { m[f.Left - 1, y] = Tile.Fence; m[f.Right, y] = Tile.Fence; }
        m[37, f.Top - 1] = Tile.Path; m[38, f.Top - 1] = Tile.Path;
        m.Fill(f.Left, f.Top, f.Right - 1, f.Bottom - 1, Tile.Path);
        for (int y = f.Top + 1; y < f.Bottom; y += 2)
            for (int x = f.Left; x < f.Right; x++)
                m.AddProp(Models.Turnip, Matrix.CreateRotationY(x * 2.1f + y) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f), outline: false);
        m[41, 49] = Tile.Solid;
        m.AddProp(Models.Scarecrow, Matrix.CreateRotationY(0.3f) * Matrix.CreateTranslation(41.5f, 0, 49.5f));
        foreach (var (mx, my) in new[] { (33, 48), (36, 51), (40, 48), (43, 51) })
            E.Add(new FieldMole(C(mx, my), f));

        // ---- the farm pond, and the mill race that runs east out of it into the hill
        m.Fill(48, 46, 52, 50, Tile.Water);
        m.AddProp(Models.Lilypad, Matrix.CreateTranslation(49.5f, -0.26f, 48.5f), outline: false);
        m.Fill(53, 47, 59, 48, Tile.Water);
        // the hill: a ring of rock round a hidden pool, the race running in through its west side
        m.Fill(59, 44, 65, 52, Tile.Cliff);
        m.Fill(60, 45, 64, 51, Tile.Water);
        m[59, 47] = Tile.Water; m[59, 48] = Tile.Water;
        m[PoolIslet.X, PoolIslet.Y] = Tile.Grass;
        m.AddProp(Models.MillRace, Matrix.CreateTranslation(59.5f, 0, 48f));
        E.Add(new Pickup(ItemKind.HeartPiece, C(PoolIslet.X, PoolIslet.Y), "hp_deeppond"));
        E.Add(new SignPost(C(54, 49), "The mill race. It runs under the hill.\nTansy swears there's a pool in there."));

        // ---- the badgers
        E.Add(Burdock(new Vector2(35.5f, 45.3f)));
        E.Add(Marigold(new Vector2(49.5f, 30.6f)));
        E.Add(Tansy(new Vector2(58.5f, 41.5f)));

        // ---- the copse south-west of the village: a path in from the Mossbrook road, south of the ford, to a
        // clearing. Its north edge is solid woods, so it is no way round the ford either.
        for (int y = 44; y <= 53; y++)
            for (int x = 2; x <= 25; x++)
            {
                if (y < Maps.SouthFord.Bottom) { m[x, y] = Hash(x, y, 22) < 0.5f ? Tile.Tree : Tile.Pine; continue; }
                float dx = x - 6, dy = y - 48;
                if (y == 48 && x >= 6 || dx * dx + dy * dy < 6) continue;
                if (Hash(x, y, 21) < 0.62f) m[x, y] = Hash(x, y, 22) < 0.5f ? Tile.Tree : Tile.Pine;
            }
        m.Fill(7, 48, 25, 48, Tile.Path);
        E.Add(new Chest("ow_copse", C(5, 48), ItemKind.GemHoard));
        E.Add(new Slime(C(13, 48)));
        E.Add(new Slime(C(20, 48)));
    }

    /// <summary>The farm as it is in this save: the windmill (turning once fanned), and the moles gone once the field is cleared.</summary>
    public static void OnLoad(GameWorld w)
    {
        var s = w.Save;
        var mill = new Pinwheel("ow_mill", C(MillTile.X, MillTile.Y), 0) { Mill = true, OnSpin = ww => MillShell(ww, true) };
        w.Add(mill);
        if (s.Has("pinwheel:ow_mill")) MillShell(w, false);
        if (s.Has(MolesCleared))
        {
            foreach (var mole in w.All<FieldMole>().Where(x => x.Field == TurnipField).ToList()) mole.Dead = true;
            return;
        }
        var f = TurnipField;
        w.Add(new Trigger(new Vector2(f.Center.X, f.Center.Y), MolesCleared,
            ww => ww.Save.Has(MolesStart) && !ww.All<FieldMole>().Any(x => x.Field == TurnipField),
            ww => { ww.App.Audio.Play("secret"); ww.App.Play.Toast("The turnip field is clear! Tell Burdock."); }));
    }

    /// <summary>The windmill's sails turn, the stones grind, and a glimmer shell that was stuck in the works drops out.</summary>
    private static void MillShell(GameWorld w, bool now)
    {
        if (w.Save.Has("got:shell_ow_gap")) return;
        w.Add(new Pickup(ItemKind.Shell, MillShellPos, "shell_ow_gap"));
        if (now)
        {
            w.Burst(new Vector3(MillShellPos.X, 1.2f, MillShellPos.Y - 1.2f), new Color(240, 230, 200), 12, 2.5f, 0.1f);
            w.App.Audio.Play("secret");
        }
    }

    // ================================================================== the badgers

    public static Npc Burdock(Vector2 pos) => new("Burdock", Models.Burdock, pos, MathHelper.Pi, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "The turnips have gone grey, Pip. Grey! Marigold won't let me cook them. Says they look poorly." };
        if (s.Has(MolesDone))
            return s.Has("pinwheel:ow_mill")
                ? new[] { "The old mill's turning again! I'd given up on her. Fancy that, a fox with a pocket gale." }
                : new[] { "Not a mole in sight. The turnips are coming up lovely.", "If only the old mill would turn. Her sails have been stuck since the big storm. It'd take a proper gust to shift them." };
        if (s.Has(MolesStart))
            return new[] { "They're still at it. You'll only get a swipe at them when they pop up to throw.", "Old Granny Burdock used to say a bang on the ground brings a mole up quick. Not that we ever had anything that went bang." };
        if (!s.HasSword)
            return new[] { "Mind yourself, little one. There's moles in that field and they've a fierce throwing arm." };
        return new[] { "Moles, moles, moles." };
    });

    public static Npc Marigold(Vector2 pos) => new("Marigold", Models.Marigold, pos, 0, w =>
    {
        var s = w.Save;
        if (s.Has(Vault.HomeFlag))
            return new[] { "The colour's back! I hung the washing out this morning just to look at it." };
        if (Vault.ColourGone(s))
            return new[] { "The hens won't lay. They just stand there, looking at the grey sky. I don't blame them." };
        if (s.Has("got:tidestone"))
            return new[] { "Five stones and a sunny week. I've a cake in the oven for Rowan's festival." };
        if (s.Has("got:galestone"))
            return new[] { "Burdock's been out raking leaves all morning. He loves autumn. I love the apple pies." };
        if (s.Has("chapter2_done"))
            return new[] { "Did you feel that quake? Every egg in the coop cracked. Scrambled eggs for a week." };
        if (s.Has("chapter1_done"))
            return new[] { "The frost got the early peas, but the turnips don't mind it. Tough as old boots, turnips." };
        return new[]
        {
            "Hello, dear! You're the little fox from the village, aren't you? Rowan's always going on about you.",
            "If you're out by the Old Orchard, past the pond, mind the brook. It's wider than it looks.",
        };
    });

    public static Npc Tansy(Vector2 pos) => new("Tansy", Models.Tansy, pos, 0, w =>
    {
        var s = w.Save;
        if (s.Has("got:hp_deeppond"))
            return new[] { "You swam through to the pool under the hill?! I KNEW it was there! Nobody ever believes me." };
        if (Vault.ColourGone(s))
            return new[] { "Everything's gone grey. Even the windmill. Even ME. Look!" };
        if (s.HasFlippers)
            return new[] { "Are those FLIPPERS? You could swim up the mill race! It goes right under the hill. There's a pool in there, I've seen it glinting through the arch." };
        return new[]
        {
            "The mill race goes right under the hill, and there's a secret pool on the other side. I've seen it glinting!",
            "Ma says I'm not allowed to swim in it. I can't swim anyway.",
        };
    });

    // ================================================================== the Old Orchard

    public static readonly Vector2 OrchardEntryPos = new(OrchardW - 2.5f, 13.0f);
    public const int OrchardW = 34, OrchardH = 26;

    /// <summary>The nook across the brook, between the woods, where the heart piece is.</summary>
    public static readonly Rectangle OrchardNook = new(18, 2, 6, 3);

    /// <summary>
    /// The Old Orchard: rows of old apple trees south of a brook. Across the brook, in a nook in the woods,
    /// a heart piece. The brook is three tiles wide, too wide to jump; a post on each side lets the
    /// hookshot across and back.
    /// </summary>
    public static MapDef Orchard()
    {
        var m = new Map("orchard", OrchardW, OrchardH, Tile.Grass)
        {
            Sky = new Color(150, 214, 250),
            Music = "overworld",
            DisplayName = "The Old Orchard",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // the rim of woods, and the woods north of the brook
        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
                if (x < 2 || x >= m.W - 2 || y < 2 || y >= m.H - 2 || y <= 4)
                    m[x, y] = Hash(x, y, 30) < 0.5f ? Tile.Tree : Tile.Pine;
        // the nook across the brook
        m.Fill(OrchardNook.Left, OrchardNook.Top, OrchardNook.Right - 1, OrchardNook.Bottom - 1, Tile.Grass);
        E.Add(new HookPost(C(19, 2)));
        E.Add(new Pickup(ItemKind.HeartPiece, C(21, 3), "hp_pond"));
        // the brook, across the whole orchard
        m.Fill(2, 5, m.W - 3, 7, Tile.Water);
        foreach (var (lx, ly) in new[] { (6, 6), (13, 5), (27, 7) })
            m.AddProp(Models.Lilypad, Matrix.CreateRotationY(lx) * Matrix.CreateTranslation(lx + 0.5f, -0.26f, ly + 0.5f), outline: false);
        E.Add(new HookPost(C(22, 9)));
        E.Add(new SignPost(C(17, 9), "The brook is deep and quick here.\nSomeone drove a post in on the far side, long ago."));

        // the way in, from the meadow trail on the east side
        m.Fill(m.W - 3, 12, m.W - 1, 13, Tile.Path);
        m.Warps.Add(new Warp { Area = new Rectangle(m.W - 1, 12, 1, 2), TargetMap = "overworld", TargetPos = Maps.OrchardTrailPos, TargetFacing = MathHelper.PiOver2 });
        E.Add(new SignPost(C(29, 11), "THE OLD ORCHARD\nPlanted by the first folk of Bramblewick. Help yourself to a windfall."));

        // the apple trees, in their old rows
        for (int y = 11; y <= 21; y += 4)
            for (int x = 5; x <= 25; x += 4)
            {
                int ox = (y / 4) % 2 == 0 ? 0 : 2;
                if (x + ox > 26) continue;
                m[x + ox, y] = Tile.Solid;
                float s = 0.9f + Hash(x, y, 31) * 0.25f;
                m.AddProp(Models.AppleTree, Matrix.CreateScale(s) * Matrix.CreateRotationY(Hash(x, y, 32) * MathHelper.TwoPi) * Matrix.CreateTranslation(x + ox + 0.5f, 0, y + 0.5f));
            }
        // windfalls, a few bushes and tufts
        for (int y = 8; y < m.H - 2; y++)
            for (int x = 2; x < m.W - 2; x++)
            {
                if (m[x, y] != Tile.Grass) continue;
                float h = Hash(x, y, 33);
                if (h < 0.05f) m.AddProp(Models.Flower, Matrix.CreateTranslation(x + 0.3f + Hash(x, y, 34) * 0.4f, 0, y + 0.3f + Hash(x, y, 35) * 0.4f), new Color(220, 60, 60), false);
                else if (h < 0.18f) m.AddProp(Models.GrassTuft, Matrix.CreateRotationY(h * 40) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f), null, false);
            }
        foreach (var (bx, by) in new[] { (30, 16), (30, 17), (12, 23), (20, 22) })
            E.Add(new Breakable(C(bx, by), false));
        // the orchard's keepers these days
        E.Add(new Slime(C(11, 14)));
        E.Add(new Slime(C(21, 18)));
        E.Add(new Goblin(C(15, 20)));

        // the woods: one prop per tree tile
        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
            {
                var t = m[x, y];
                if (t is not (Tile.Tree or Tile.Pine)) continue;
                var at = Matrix.CreateScale(0.85f + Hash(x, y, 36) * 0.35f) * Matrix.CreateRotationY(Hash(x, y, 37) * MathHelper.TwoPi) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f);
                m.AddProp(t == Tile.Tree ? Models.Tree : Models.PineTree, at);
            }

        def.OnLoad = w =>
        {
            if (w.Save.Has("got:galestone"))
            {
                // autumn: the woods round the orchard turn
                foreach (var p in w.Map.Props)
                    if (p.Mesh == Models.Tree) p.Mesh = Models.AutumnTree;
                w.RebuildStatic();
            }
        };
        return def;
    }
}
