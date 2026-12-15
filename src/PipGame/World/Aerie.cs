using Microsoft.Xna.Framework;
using PipGame.Core;
using PipGame.Entities;

namespace PipGame.World;

/// <summary>
/// The sky the Gale Isles grew into east of their old edge: Aerie, the kite-makers' village, over a bridge from
/// East Isle; the lighthouse isle north of it, its lamp dark since the storm broke the lens; and Aerie's dock,
/// where the cloud-whale comes in once the lamp glows again. The whale's back is a map of its own. Storm sprites
/// haunt the new isles. The errand: three pieces of the lens, one on a rock a hop off the lighthouse isle (the
/// Jump Feather), one at the bottom of the rain lake (the Flippers) and one on the whale's back, behind a bank of
/// cloud (the Gale Fan); Morrow the keeper fits them.
/// </summary>
public static class Aerie
{
    /// <summary>The Gale Isles' width before they grew (east only): everything in them kept its place.</summary>
    public const int OldW = 48;
    public const int GaleW = 68, GaleH = 44;

    public static readonly Vector2 LighthousePos = new(58.5f, 5.5f);
    public const float LampHeight = 4.75f;
    /// <summary>The rain lake on the lighthouse isle, and the islet in it (a piece of the lens; the Flippers).</summary>
    public static readonly Rectangle Lake = new(51, 6, 5, 5);
    public static readonly Point LakeIslet = new(53, 8);
    /// <summary>The rock a hop off the lighthouse isle's east point (a piece of the lens; the Jump Feather).</summary>
    public static readonly Rectangle LensRock = new(65, 8, 2, 2);
    /// <summary>Aerie's dock: the gangway that opens when the whale is in, and the warp at its end.</summary>
    public static readonly Rectangle Gangway = new(56, 34, 2, 2);
    public static readonly Vector2 DockPos = new(57.0f, 32.6f);

    public static readonly string[] LensIds = { "lens_rock", "lens_lake", "lens_whale" };
    public const string LampStart = "q:lamp:start", LampDone = "q:lamp:done";

    public static int Fitted(SaveData s) => LensIds.Count(id => s.Has("lamp:" + id));
    public static List<string> Held(SaveData s) => LensIds.Where(id => s.Has("got:" + id) && !s.Has("lamp:" + id)).ToList();
    /// <summary>Two pieces back in the lamp and it glows enough for the cloud-whale to find the dock; it stays for good.</summary>
    public static bool WhaleHere(SaveData s) => Fitted(s) >= 2;

    private static Vector2 C(int x, int y) => new(x + 0.5f, y + 0.5f);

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

    /// <summary>Raises an oval of ground out of the sky; ragged at the edge unless <paramref name="smooth"/>.</summary>
    private static void Oval(Map m, float cx, float cy, float rx, float ry, bool smooth = false)
    {
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
            for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                float d = dx * dx + dy * dy;
                if (d < 0.82f || (!smooth && d < 1.08f && Hash(x, y, 71) < 0.55f) || (smooth && d < 1)) m[x, y] = Tile.Grass;
            }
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

    private static bool NearOpen(Map m, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (m[x + dx, y + dy] is Tile.Path or Tile.Bridge or Tile.Sky or Tile.Solid or Tile.Water) return true;
        return false;
    }

    /// <summary>Lays out the new isles. Called after the Gale Isles' own scatter, before their props.</summary>
    public static void Grow(Map m, List<Entity> E)
    {
        // ---- Aerie's isle, over a bridge from East Isle
        Oval(m, 56.5f, 24.0f, 6.5f, 5.5f);
        Bridge(m, 44, 22, 51, 23);
        // ---- the lighthouse isle, north, over a bridge from Aerie
        Oval(m, 57.0f, 8.5f, 6.5f, 5.0f);
        m.Fill(50, 5, 56, 11, Tile.Grass);   // firm ground round the rain lake
        m.Fill(56, 3, 60, 7, Tile.Grass);    // ...and under the lighthouse
        m.Fill(60, 8, 63, 9, Tile.Grass);    // the east point
        Bridge(m, 56, 12, 57, 20);
        // the rock off the point, one hop across the gap
        for (int y = 6; y <= 11; y++) m[64, y] = Tile.Sky;
        m.Fill(LensRock.X, LensRock.Y, LensRock.Right - 1, LensRock.Bottom - 1, Tile.Grass);
        for (int y = LensRock.Y - 1; y <= LensRock.Bottom; y++) { m[LensRock.Right, y] = Tile.Sky; m[LensRock.X - 1, y] = Tile.Sky; }

        // ---- paths
        for (int x = 50; x <= 62; x++) if (m[x, 23] == Tile.Grass) { m[x, 23] = Tile.Path; m[x, 24] = Tile.Path; }
        for (int y = 13; y <= 30; y++) for (int x = 56; x <= 57; x++) if (m[x, y] == Tile.Grass) m[x, y] = Tile.Path;
        for (int y = 7; y <= 13; y++) for (int x = 56; x <= 57; x++) if (m[x, y] == Tile.Grass) m[x, y] = Tile.Path;

        // ---- Aerie: two kite-makers' cottages, kite stands, the folk
        foreach (var (hx, hy) in new[] { (53, 21), (60, 21) })
        {
            m.Fill(hx - 1, hy - 1, hx + 1, hy + 1, Tile.Solid);
            m.AddProp(Models.AerieHouse, Matrix.CreateTranslation(hx + 0.5f, 0, hy + 0.5f));
        }
        // the scraps of ground boxed in behind the cottages (only a hop reaches them): trees
        foreach (var (tx, ty) in new[] { (52, 19), (62, 21), (62, 22) })
            if (m[tx, ty] == Tile.Grass) m[tx, ty] = Tile.Tree;
        foreach (var (kx, ky, c) in new[] { (54, 26, new Color(240, 90, 70)), (59, 26, new Color(90, 170, 230)), (61, 25, new Color(250, 200, 70)) })
        {
            m[kx, ky] = Tile.Solid;
            m.AddProp(Models.KiteStand, Matrix.CreateRotationY(0.3f + kx) * Matrix.CreateTranslation(kx + 0.5f, 0, ky + 0.5f), c);
        }
        E.Add(Tamsin(new Vector2(55.4f, 25.6f)));
        E.Add(Wick(new Vector2(51.6f, 25.4f)));
        E.Add(new SignPost(C(51, 22), "AERIE\nKites made, mended and flown. Mind the gaps between the isles."));
        E.Add(new Breakable(C(62, 23), true));
        E.Add(new Breakable(C(51, 21), true));
        E.Add(new LeafPile(C(60, 27), ItemKind.GemBlue));

        // ---- the dock, south of the village: two mooring posts at its end
        Bridge(m, 56, 29, 57, 33);
        foreach (float x in new[] { 55.85f, 58.15f })
            m.AddProp(Models.DockPost, Matrix.CreateTranslation(x, -0.05f, 33.6f));
        E.Add(new SignPost(C(58, 29), "AERIE DOCK\nWhales call here. (When the light is lit.)"));

        // ---- the lighthouse, its keeper, the rain lake
        m.Fill(57, 4, 59, 6, Tile.Solid);
        m.AddProp(Models.Lighthouse, Matrix.CreateTranslation(LighthousePos.X, 0, LighthousePos.Y));
        E.Add(Morrow(new Vector2(57.0f, 7.8f)));
        m.Fill(Lake.X, Lake.Y, Lake.Right - 1, Lake.Bottom - 1, Tile.Water);
        m[LakeIslet.X, LakeIslet.Y] = Tile.Grass;
        E.Add(new Pickup(ItemKind.LensPiece, C(LakeIslet.X, LakeIslet.Y), LensIds[1]));
        E.Add(new Pickup(ItemKind.LensPiece, C(LensRock.X + 1, LensRock.Y), LensIds[0]));
        E.Add(new SignPost(C(55, 12), "THE RAIN LAKE\nIt has rained on this one lake for a hundred years. Nobody knows why."));

        // ---- storm sprites
        E.Add(new StormSprite(C(51, 27)));
        E.Add(new StormSprite(C(62, 27)));
        E.Add(new StormSprite(C(62, 13)));

        // ---- a sparse scatter of autumn trees and rocks
        for (int y = 2; y < m.H - 2; y++)
            for (int x = OldW; x < m.W - 2; x++)
            {
                if (m[x, y] != Tile.Grass || NearOpen(m, x, y)) continue;
                if (x >= 50 && x <= 63 && y >= 19 && y <= 28) continue;   // the village
                if (Shells.All.Any(sp => sp.Map == m.Name && Math.Abs(sp.X - x) <= 1 && Math.Abs(sp.Y - y) <= 1)) continue;
                if (E.Any(e => MathF.Abs(e.Pos.X - 0.5f - x) <= 1.1f && MathF.Abs(e.Pos.Y - 0.5f - y) <= 1.1f)) continue;
                float h = Hash(x, y, 72);
                if (h < 0.1f) m[x, y] = Tile.Tree;
                else if (h < 0.13f) m[x, y] = Tile.Boulder;
            }
    }

    /// <summary>The new isles as they are in this save: the lamp, the rain, the whale at the dock.</summary>
    public static void OnLoad(GameWorld w)
    {
        w.Add(new LighthouseLamp(LighthousePos, LampHeight));
        w.Add(new RainCloud(C(LakeIslet.X, LakeIslet.Y), 3.5f));
        if (!WhaleHere(w.Save)) return;
        for (int y = Gangway.Y; y < Gangway.Bottom; y++)
            for (int x = Gangway.X; x < Gangway.Right; x++)
                w.Map[x, y] = Tile.Bridge;
        w.Map.Warps.Add(new Warp { Area = new Rectangle(Gangway.X, Gangway.Bottom - 1, Gangway.Width, 1), TargetMap = "whale", TargetPos = WhaleArrival, TargetFacing = MathHelper.Pi });
        w.RebuildStatic();
        w.Add(new DockedWhale(new Vector2(57.0f, 38.2f)));
    }

    // ================================================================== the cloud-whale's back

    public const int WhaleW = 44, WhaleH = 26;
    public static readonly Vector2 WhaleArrival = new(22.0f, 17.0f);
    /// <summary>The ring of barnacles by the head, its gap choked with cloud (the Gale Fan), and the lens piece inside.</summary>
    public static readonly Rectangle Hollow = new(31, 9, 5, 5);
    public static readonly Point HollowGap = new(31, 11);
    public const string CloudId = "gi_whalecloud";

    /// <summary>
    /// The cloud-whale's back: a long smooth hide crusted with barnacles, its head to the east and its flukes to the
    /// west, a blowhole that spouts. Storm sprites ride its wake. A bank of cloud has settled in a ring of
    /// barnacles by its head, over a piece of the lighthouse lens.
    /// </summary>
    public static MapDef WhaleBuild()
    {
        var m = new Map("whale", WhaleW, WhaleH, Tile.Sky)
        {
            Skyward = true,
            WhaleBack = true,
            Sky = new Color(150, 200, 246),
            Ambient = new Color(255, 250, 240),
            Music = "galeisles",
            DisplayName = "The Cloud-Whale",
        };
        var def = new MapDef { Map = m };
        var E = def.Entities;

        Oval(m, 21.5f, 11.5f, 16f, 6f, true);
        Oval(m, 5.5f, 11.5f, 3.5f, 2.2f, true);   // the narrowing towards the tail
        // the gangway down to Aerie's dock
        Bridge(m, 21, 17, 22, 21);
        m.Warps.Add(new Warp { Area = new Rectangle(21, 21, 2, 1), TargetMap = "galeisles", TargetPos = DockPos, TargetFacing = MathHelper.Pi });

        // the head, the flukes and the fins standing out round the back
        m.AddProp(Models.WhaleHead, Matrix.CreateRotationY(MathHelper.PiOver2) * Matrix.CreateTranslation(38.6f, 0, 11.5f));
        m.AddProp(Models.WhaleFluke, Matrix.CreateRotationY(MathHelper.PiOver2) * Matrix.CreateTranslation(1.2f, -0.2f, 11.5f));
        m.AddProp(Models.WhaleFin, Matrix.CreateScale(0.65f) * Matrix.CreateRotationX(0.35f) * Matrix.CreateRotationY(0.4f) * Matrix.CreateTranslation(27.5f, -0.9f, 18.6f));
        m.AddProp(Models.WhaleFin, Matrix.CreateScale(0.65f) * Matrix.CreateRotationX(0.35f) * Matrix.CreateRotationY(MathHelper.Pi - 0.4f) * Matrix.CreateTranslation(27.5f, -0.9f, 4.4f));

        // the blowhole, spouting
        m[26, 7] = Tile.Solid;
        m.AddProp(Models.Blowhole, Matrix.CreateTranslation(26.5f, 0, 7.5f));
        E.Add(new Steam(C(26, 7), 0.2f, 0.35f, 30, Color.White));

        // the ring of barnacles by the head, choked with cloud
        for (int x = Hollow.X; x < Hollow.Right; x++) { m[x, Hollow.Y] = Tile.Boulder; m[x, Hollow.Bottom - 1] = Tile.Boulder; }
        for (int y = Hollow.Y; y < Hollow.Bottom; y++) { m[Hollow.X, y] = Tile.Boulder; m[Hollow.Right - 1, y] = Tile.Boulder; }
        m[HollowGap.X, HollowGap.Y] = Tile.Grass;
        E.Add(new LeafPile(C(HollowGap.X, HollowGap.Y), null, CloudId) { Cloud = true, Size = 1.4f });
        E.Add(new Pickup(ItemKind.LensPiece, C(Hollow.X + 2, Hollow.Y + 2), LensIds[2]));

        // storm sprites in its wake
        E.Add(new StormSprite(C(13, 9)));
        E.Add(new StormSprite(C(19, 13)));
        E.Add(new StormSprite(C(27, 14)));

        // barnacles crusting the back here and there
        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
            {
                if (m[x, y] != Tile.Grass || NearOpen(m, x, y)) continue;
                if (x >= Hollow.X - 2 && y >= Hollow.Y - 1 && y <= Hollow.Bottom) continue;
                if (x >= 20 && x <= 23 && y >= 14) continue;
                if (Shells.All.Any(sp => sp.Map == m.Name && Math.Abs(sp.X - x) <= 1 && Math.Abs(sp.Y - y) <= 1)) continue;
                if (E.Any(e => MathF.Abs(e.Pos.X - 0.5f - x) <= 1.1f && MathF.Abs(e.Pos.Y - 0.5f - y) <= 1.1f)) continue;
                if (Hash(x, y, 73) < 0.07f) m[x, y] = Tile.Boulder;
            }
        for (int y = 0; y < m.H; y++)
            for (int x = 0; x < m.W; x++)
                if (m[x, y] == Tile.Boulder)
                    m.AddProp(Models.Barnacles, Matrix.CreateScale(0.9f + Hash(x, y, 74) * 0.4f) * Matrix.CreateRotationY(Hash(x, y, 75) * 6) * Matrix.CreateTranslation(x + 0.5f, 0, y + 0.5f));
        return def;
    }

    // ================================================================== the folk

    public static Npc Tamsin(Vector2 pos) => new("Tamsin", Models.Tamsin, pos, 0, w =>
    {
        var s = w.Save;
        if (s.Has(Vault.HomeFlag))
            return new[] { "Red, gold, blue! I'd forgotten what colour a kite was. I'm making a dozen, all different." };
        if (Vault.ColourGone(s))
            return new[] { "Every kite in Aerie's gone grey. Grey kites in a grey sky. You can't even see them up there." };
        if (WhaleHere(s))
            return new[] { "The whale's back! Wick hasn't stopped grinning. Mind its barnacles, they're sharp as anything." };
        return new[]
        {
            "Welcome to Aerie, little fox! We make the best kites in the sky. Bryn learned everything she knows from me. Well. Most of it.",
            "Those storm sprites came in with the storm. Spiteful things. They'll blow you off the edge if you stand near it, and their whirlwinds turn a blade. A good gust of wind sorts them out.",
        };
    });

    public static Npc Wick(Vector2 pos) => new("Wick", Models.Wick, pos, MathHelper.PiOver2, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "Is the whale grey too? I bet the whale's grey too." };
        if (WhaleHere(s))
            return new[] { "THE WHALE! Did you ride it? Did you? Mum says I'm not allowed till I'm nine." };
        return new[]
        {
            "There used to be a cloud-whale that came to our dock. Every week! It followed the lighthouse in.",
            "Then the storm broke the light, and it never came back. I bet it's lost out there in the haze.",
        };
    });

    public static Npc Morrow(Vector2 pos) => new("Morrow", Models.Morrow, pos, 0, w =>
    {
        var s = w.Save;
        if (Vault.ColourGone(s))
            return new[] { "The beam still turns. Grey, but it turns. A light's a light, young fox." };
        if (s.Has(LampDone))
            return new[] { "Forty years I've kept this light. Never has it shone so bright. That's your doing." };
        if (WhaleHere(s))
            return new[] { "Something glinted on the whale's back as it came in. I'd wager that's the last of my lens." };
        if (s.Has(LampStart))
            return new[] { "Three pieces of lens: one on the rock off the point, one in the rain lake, and one... somewhere out on the wind." };
        return new[] { "Mind the lamp room stairs. Ninety-nine of them. I counted." };
    });
}
