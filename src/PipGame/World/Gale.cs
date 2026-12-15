using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>Chapter four: the Gale Isles above the clouds, and the Windmill Spire where Stormwing keeps the Galestone.</summary>
public static partial class Gale
{
    public static readonly Vector2 EntryPos = new(24.5f, 37.4f);
    public static readonly Vector2 SpireExitPos = new(24.5f, 7.6f);
    public static readonly Vector2 SpireEntryPos = new(24.0f, 45.4f);
    public static readonly Point SkyRoadDown = new(24, 39);
    public static readonly Point SpireDoor = new(24, 5);

    private static float Hash(int x, int y, int salt = 0)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093 ^ y * 19349663 ^ salt * 83492791);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    private static Vector2 C(int x, int y) => new(x + 0.5f, y + 0.5f);

    /// <summary>Raises a roughly oval island out of the sky, with a slightly ragged edge.</summary>
    private static void Island(Map m, float cx, float cy, float rx, float ry)
    {
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
        for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
        {
            float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
            float d = dx * dx + dy * dy;
            if (d < 0.82f || (d < 1.08f && Hash(x, y, 31) < 0.55f)) m[x, y] = Tile.Grass;
        }
        // no lone tufts of ground off the edge: they read as specks and a jump could land on one for nothing
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
        for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
            if (m[x, y] == Tile.Grass && m[x - 1, y] == Tile.Sky && m[x + 1, y] == Tile.Sky && m[x, y - 1] == Tile.Sky && m[x, y + 1] == Tile.Sky)
                m[x, y] = Tile.Sky;
    }

    private static void Bridge(Map m, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (m[x, y] == Tile.Sky) m[x, y] = Tile.Bridge;
    }

    // the islet bridge in the west, lowered by the pinwheel
    private const int IsletBridgeX = 7, IsletBridgeY0 = 26, IsletBridgeY1 = 31; // only the sky tiles in this run become planks

    private static void LowerIsletBridge(GameWorld w, bool instant)
    {
        for (int y = IsletBridgeY0; y <= IsletBridgeY1; y++)
            if (w.Map[IsletBridgeX, y] == Tile.Sky) w.Map[IsletBridgeX, y] = Tile.Bridge;
        w.RebuildStatic();
        if (!instant)
        {
            w.App.Audio.Play("secret");
            for (int y = IsletBridgeY0; y <= IsletBridgeY1; y++) w.Poof(new Vector3(IsletBridgeX + 0.5f, 0.1f, y + 0.5f));
        }
    }

    // ================================================================== the Gale Isles
    public static MapDef Build()
    {
        var m = new Map("galeisles", Aerie.GaleW, Aerie.GaleH, Tile.Sky)
        {
            Skyward = true,
            Sky = new Color(132, 196, 246),
            Ambient = new Color(255, 248, 236),
            Music = "galeisles",
            DisplayName = "The Gale Isles",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        // ---- the islands
        Island(m, 24.5f, 36.0f, 6.5f, 4.6f);   // Landing Isle (south)
        Island(m, 24.5f, 21.0f, 8.5f, 5.8f);   // Harvest Isle (centre)
        Island(m, 8.0f, 22.0f, 5.2f, 5.4f);    // West Isle
        Island(m, 40.5f, 22.5f, 5.0f, 5.0f);   // East Isle
        Island(m, 24.5f, 7.0f, 7.5f, 4.6f);    // Spire Isle (north)
        Island(m, 7.5f, 33.0f, 2.4f, 2.2f);    // treasure islet (west, pinwheel bridge)
        Island(m, 42.0f, 11.0f, 1.8f, 1.6f);   // hook islet (north-east)
        m.Fill(41, 10, 43, 13, Tile.Grass);    // firm ground where the hookshot lands you
        m.Fill(40, 16, 43, 19, Tile.Grass);    // ...and on the way back

        // a little rock off the east side of Landing Isle, one jump across the gap (gem hoard)
        for (int y = 34; y <= 37; y++) m[31, y] = Tile.Sky;
        m.Fill(30, 35, 30, 36, Tile.Grass);
        m.Fill(32, 35, 33, 36, Tile.Grass);

        // ---- rope bridges
        Bridge(m, 24, 26, 25, 31);  // landing -> harvest
        Bridge(m, 12, 21, 17, 21);  // harvest -> west
        Bridge(m, 32, 22, 36, 22);  // harvest -> east
        Bridge(m, 24, 11, 25, 15);  // harvest -> spire

        // ---- paths
        m.Fill(24, 32, 25, 38, Tile.Path);
        for (int y = 15; y <= 26; y++) if (m[24, y] == Tile.Grass) { m[24, y] = Tile.Path; m[25, y] = Tile.Path; }
        for (int x = 15; x <= 33; x++) if (m[x, 21] == Tile.Grass) m[x, 21] = Tile.Path;
        for (int x = 25; x <= 33; x++) if (m[x, 22] == Tile.Grass) m[x, 22] = Tile.Path;
        for (int y = 6; y <= 11; y++) if (m[24, y] == Tile.Grass) { m[24, y] = Tile.Path; m[25, y] = Tile.Path; }

        // ---- Landing Isle: the sky road down, and Bryn's kite camp
        m[SkyRoadDown.X, SkyRoadDown.Y] = Tile.Path;
        m.Warps.Add(new Warp { Area = new Rectangle(SkyRoadDown.X, SkyRoadDown.Y, 1, 1), TargetMap = "overworld", TargetPos = Maps.SkyRoadLanding, TargetFacing = 0 });
        E.Add(Bryn(C(20, 35)));
        foreach (var (kx, ky, c) in new[] { (19, 33, new Color(240, 90, 70)), (21, 33, new Color(250, 200, 70)) })
        {
            m[kx, ky] = Tile.Solid;
            m.AddProp(Models.KiteStand, Matrix.CreateRotationY(0.3f) * Matrix.CreateTranslation(kx + 0.5f, 0, ky + 0.5f), c);
        }
        m[18, 36] = Tile.Solid;
        m.AddProp(Models.Barrel, Matrix.CreateTranslation(18.5f, 0, 36.5f));
        E.Add(new Chest("gi_jump", C(33, 35), ItemKind.GemHoard));
        E.Add(new SignPost(C(26, 36), "THE GALE ISLES\nMind the edges. It's a long way down."));

        // ---- Harvest Isle: an orchard stuck at the end of summer
        E.Add(new Slime(C(20, 19)) { Sky = true });
        E.Add(new Slime(C(29, 24)) { Sky = true });
        E.Add(new Slime(C(19, 24)) { Sky = true });
        E.Add(new Goblin(C(28, 18)) { Sky = true });
        E.Add(new Goblin(C(21, 22)) { Sky = true });
        E.Add(new Bat(C(30, 20)) { Sky = true });
        foreach (var (lx, ly) in new[] { (18, 18), (30, 23), (27, 17) }) E.Add(new LeafPile(C(lx, ly)));
        E.Add(new LeafPile(C(31, 19), ItemKind.GemBlue));
        E.Add(new SignPost(C(26, 25), "NORTH: the Windmill Spire\nWEST and EAST: the outer isles"));

        // ---- West Isle: leaf drifts, and a pinwheel that lowers a bridge to the islet
        E.Add(new Archer(C(5, 20)) { Sky = true });
        E.Add(new Slime(C(10, 24)) { Sky = true });
        E.Add(new LeafPile(C(4, 23), ItemKind.GemBlue));
        E.Add(new LeafPile(C(6, 18)));
        E.Add(new LeafPile(C(10, 19), ItemKind.Heart));
        var pin = new Pinwheel("gi_islet", C(9, 26), 0) { OnSpin = w => LowerIsletBridge(w, false) };
        E.Add(pin);
        E.Add(new SignPost(C(5, 26), "The old bridge winch.\nIt turns with the wind... if there were any wind down here."));
        E.Add(new Chest("gi_islet", C(7, 33), ItemKind.HeartPiece));

        // ---- East Isle: hawks, and hook posts out to a little islet
        E.Add(new Goblin(C(44, 21)) { Sky = true });
        E.Add(new Bat(C(38, 20)) { Sky = true });
        E.Add(new Bat(C(43, 24)) { Sky = true });
        E.Add(new HookPost(C(41, 18)));
        E.Add(new HookPost(C(42, 12)));
        E.Add(new Chest("gi_hook", C(42, 10), ItemKind.HeartPiece));

        // ---- Spire Isle: the Windmill Spire
        // the tower stands on solid tiles; its door (the warp) is in the middle of the south face
        m.Fill(21, 2, 27, 5, Tile.Solid);
        m[SpireDoor.X, SpireDoor.Y] = Tile.Path;
        m.AddProp(Models.WindmillTower, Matrix.CreateTranslation(24.5f, 0, 3.6f));
        m.Warps.Add(new Warp { Area = new Rectangle(SpireDoor.X, SpireDoor.Y, 1, 1), TargetMap = "windspire", TargetPos = SpireEntryPos, TargetFacing = MathHelper.Pi });
        E.Add(new WindmillSails(new Vector2(24.5f, 3.6f)) { Fast = w => w.Save.Has("got:galestone") });
        E.Add(new Goblin(C(20, 8)) { Sky = true });
        E.Add(new Goblin(C(29, 9)) { Sky = true });
        E.Add(new Archer(C(28, 6)) { Sky = true });
        E.Add(new SignPost(C(22, 8), "THE WINDMILL SPIRE\nBuilt by the sky folk. Kept by Stormwing."));

        // Gust Hollow, in a rock on East Isle, its mouth buried under a drift of leaves (Gale Fan)
        Caves.Mouth(m, "gust");
        m.Fill(39, 25, 41, 25, Tile.Grass);
        E.Add(new LeafPile(C(40, 25), null, "gi_gustdrift"));

        // ---- decoration: autumn trees, rocks and haystacks on open grass
        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            if (m[x, y] != Tile.Grass) continue;
            bool nearOpen = false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (m[x + dx, y + dy] is Tile.Path or Tile.Bridge or Tile.Sky or Tile.Solid) nearOpen = true;
            if (nearOpen) continue;
            if (Math.Abs(x - 24.5f) < 2 && y > 30) continue; // landing path
            if (x >= 37 && x <= 43 && y >= 22 && y <= 27) continue; // Gust Hollow
            float h = Hash(x, y, 5);
            if (h < 0.09f) m[x, y] = Tile.Tree;
            else if (h < 0.115f) m[x, y] = Tile.Boulder;
        }
        // keep the entity spots clear
        foreach (var e in E)
        {
            int ex = (int)MathF.Floor(e.Pos.X), ey = (int)MathF.Floor(e.Pos.Y);
            if (m[ex, ey] is Tile.Tree or Tile.Boulder) m[ex, ey] = Tile.Grass;
        }
        Aerie.Grow(m, E);

        for (int y = 0; y < m.H; y++)
        for (int x = 0; x < m.W; x++)
        {
            var t = m[x, y];
            float s = 0.85f + Hash(x, y, 7) * 0.35f;
            float rot = Hash(x, y, 8) * MathHelper.TwoPi;
            var at = Matrix.CreateScale(s) * Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f);
            if (t == Tile.Tree) m.AddProp(Hash(x, y, 9) < 0.5f ? Models.AutumnTree : Models.AutumnTreeRed, at);
            else if (t == Tile.Boulder) m.AddProp(Models.Boulder, at);
            else if (t == Tile.Grass && Hash(x, y, 10) < 0.06f)
                m.AddProp(Models.GrassTuft, Matrix.CreateRotationY(rot) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f), new Color(220, 170, 70), false);
        }

        def.OnLoad = w =>
        {
            w.Add(new Updraught(C(SkyRoadDown.X, SkyRoadDown.Y)));
            Aerie.OnLoad(w);
            if (w.Save.Has("pinwheel:gi_islet")) LowerIsletBridge(w, true);
        };
        return def;
    }

    public static Npc Bryn(Vector2 pos) => new("Bryn", Models.Hare, pos, 0, w =>
    {
        var s = w.Save;
        if (s.Has("got:galestone"))
            return s.Has("q:kite:done")
                ? new[] { "Look at the Comet go! A proper autumn wind, and my best kite back on her string. Thank you, little fox." }
                : new[] { "Feel that? A proper autumn wind! My kites haven't flown this well in years. If only the Comet were up there with them..." };
        if (s.Has("q:kite:start") && !s.Has("q:kite:done"))
            return new[] { "Any sign of the Comet? She went down over the ruin hollow, north of your meadow. Blow those leaf drifts about with your fan!" };
        if (s.Has("q:kite:done"))
            return new[] { "The Comet's safe in my tent until the storm lifts. Go and give Stormwing a good gust from me!" };
        if (!s.HasFan)
            return new[]
            {
                "Well I never. A fox, up here? You must have come up the sky road from Bramblewick.",
                "I'm Bryn. I keep the kites. Or I did, before Stormwing woke up in a temper and the storm closed in round the isles.",
                "It sits at the top of the Windmill Spire, up north over the bridges, clutching the Galestone. While it does, the autumn wind can't blow.",
                "Mind the edges, and mind the goblins. Their kite shields catch the wind, but they'll stop a sword dead.",
            };
        return new[]
        {
            "The Gale Fan! The sky folk used those to turn the windmills.",
            "Give those shield-goblins a good gust. Their kites act like sails!",
            "And if you're passing the West Isle, there's an old bridge winch out there with a pinwheel on top. It only needs a breeze.",
        };
    });
}
