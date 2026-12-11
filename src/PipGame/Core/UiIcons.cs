using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PipGame.Core;

/// <summary>
/// The weapon and tool icons for the item slots and the pack: 24 by 24, so they draw at exactly two
/// screen pixels each in a slot. The straight-edged ones are drawn by hand below; the round ones (bomb,
/// fan, feather) are worked out from their shapes. Every one gets a one-pixel outline in its own dark.
/// </summary>
public sealed partial class Ui
{
    public const int ItemIconSize = 24;
    public Texture2D SwordIcon { get; private set; }
    public Texture2D BladeIcon { get; private set; }
    public Texture2D BowIcon { get; private set; }
    public Texture2D HookIcon { get; private set; }
    public Texture2D BombIcon { get; private set; }
    public Texture2D FanIcon { get; private set; }
    public Texture2D FeatherIcon { get; private set; }

    private static readonly string[] SwordRows =
    {
        "........................",
        ".....................WS.",
        "....................WSD.",
        "...................WSD..",
        "..................WSD...",
        ".................WSD....",
        "................WSD.....",
        "...............WSD......",
        "..............WSD.......",
        ".....YG......WSD........",
        "......YG....WSD.........",
        ".......YG..WSD..........",
        "........YGWSD...........",
        ".........YGD............",
        "........LBYG............",
        ".......BK..YG...........",
        "......LB....AA..........",
        ".....BK.................",
        "....LB..................",
        "...YG...................",
        "..YRA...................",
        "..GA....................",
        "........................",
        "........................",
    };

    private void BuildItemIcons()
    {
        SwordIcon = Art(SwordRows, new()
        {
            ['W'] = new Color(250, 252, 255), ['S'] = new Color(206, 216, 230), ['D'] = new Color(140, 152, 176),
            ['Y'] = new Color(255, 222, 110), ['G'] = new Color(226, 170, 54), ['A'] = new Color(170, 112, 40),
            ['L'] = new Color(168, 112, 70), ['B'] = new Color(122, 78, 48), ['K'] = new Color(84, 52, 36),
            ['R'] = new Color(226, 70, 80),
        }, new Color(40, 34, 48));

        // the Ember Blade: the same sword, glowing from within, on dark iron, with a few sparks
        var blade = (string[])SwordRows.Clone();
        Put(blade, 22, 5, 'E'); Put(blade, 20, 8, 'e'); Put(blade, 17, 10, 'E');
        BladeIcon = Art(blade, new()
        {
            ['W'] = new Color(255, 244, 190), ['S'] = new Color(255, 158, 70), ['D'] = new Color(208, 70, 44),
            ['Y'] = new Color(150, 128, 140), ['G'] = new Color(102, 86, 100), ['A'] = new Color(70, 58, 72),
            ['L'] = new Color(96, 70, 76), ['B'] = new Color(70, 50, 58), ['K'] = new Color(48, 34, 42),
            ['R'] = new Color(255, 140, 60), ['E'] = new Color(255, 210, 110), ['e'] = new Color(255, 120, 60),
        }, new Color(70, 24, 24), keepBare: "Ee");

        BowIcon = Art(new[]
        {
            "........................",
            "................GG......",
            "..............LD.T......",
            "............LLD..T......",
            "...........LD....T......",
            "..........LD.....T......",
            ".........LD......T......",
            ".........LD......T......",
            "........LMD......T......",
            "........LMD......T......",
            "...H....RRQ...FF.T......",
            ".WHHAAAAAAAAAAAAAT......",
            "...K....QQR...ff.T......",
            "........RRQ......T......",
            "........LMD......T......",
            "........LMD......T......",
            ".........LD......T......",
            ".........LD......T......",
            "..........LD.....T......",
            "...........LD....T......",
            "............LLD..T......",
            "..............LD.T......",
            "................GG......",
            "........................",
        }, new()
        {
            ['L'] = new Color(214, 156, 88), ['M'] = new Color(176, 118, 62), ['D'] = new Color(124, 78, 42),
            ['R'] = new Color(200, 70, 70), ['Q'] = new Color(130, 40, 50), ['G'] = new Color(240, 196, 70),
            ['T'] = new Color(240, 236, 220), ['A'] = new Color(200, 164, 110),
            ['W'] = new Color(240, 244, 250), ['H'] = new Color(170, 180, 196), ['K'] = new Color(110, 118, 136),
            ['F'] = new Color(250, 248, 240), ['f'] = new Color(220, 80, 80),
        }, new Color(50, 32, 24));

        HookIcon = Art(new[]
        {
            "........................",
            "...........WW...........",
            "..........WSSD..........",
            ".........WSSSDD.........",
            ".......SS.MSSD.DD.......",
            "......SS...MD...DD......",
            "......S....MD....D......",
            "...........CC...........",
            "..........C..C..........",
            "...........CC...........",
            "...........cc...........",
            "...........CC...........",
            "..........C..C..........",
            "...........CC...........",
            ".........BBNNKK.........",
            ".........BBNNKK.........",
            ".........YYGGAA.........",
            ".........BBNNKK.........",
            ".........BBNNKK.........",
            "..........K.LRQ.........",
            ".............LRQ........",
            "..............LRQ.......",
            "...............RQ.......",
            "........................",
        }, new()
        {
            ['W'] = new Color(250, 252, 255), ['S'] = new Color(208, 218, 232), ['M'] = new Color(160, 172, 192), ['D'] = new Color(120, 130, 150),
            ['C'] = new Color(176, 184, 200), ['c'] = new Color(120, 128, 146),
            ['B'] = new Color(150, 160, 186), ['N'] = new Color(110, 118, 142), ['K'] = new Color(76, 82, 104),
            ['Y'] = new Color(255, 222, 110), ['G'] = new Color(226, 170, 54), ['A'] = new Color(170, 112, 40),
            ['L'] = new Color(176, 120, 72), ['R'] = new Color(132, 86, 52), ['Q'] = new Color(92, 58, 38),
        }, new Color(30, 32, 44));

        BombIcon = Art(BombRows(), new()
        {
            ['W'] = new Color(210, 214, 240), ['L'] = new Color(112, 114, 156), ['B'] = new Color(70, 72, 106), ['K'] = new Color(42, 42, 66),
            ['G'] = new Color(150, 150, 164), ['g'] = new Color(100, 100, 116), ['F'] = new Color(190, 150, 100),
            ['Y'] = new Color(255, 214, 90), ['O'] = new Color(255, 140, 50), ['w'] = new Color(255, 250, 220),
        }, new Color(20, 20, 32), keepBare: "YOw");

        FanIcon = Art(FanRows(), new()
        {
            ['B'] = new Color(120, 182, 240), ['b'] = new Color(80, 138, 206), ['W'] = new Color(252, 246, 228), ['w'] = new Color(222, 212, 190),
            ['C'] = new Color(150, 98, 58), ['T'] = new Color(70, 110, 176), ['P'] = new Color(255, 206, 70),
            ['s'] = new Color(236, 246, 255),
        }, new Color(30, 40, 70), keepBare: "s");

        FeatherIcon = Art(FeatherRows(), new()
        {
            ['W'] = new Color(252, 250, 240), ['V'] = new Color(214, 214, 206), ['B'] = new Color(110, 196, 206), ['b'] = new Color(70, 150, 170),
            ['Q'] = new Color(176, 132, 80),
        }, new Color(40, 50, 60));
    }

    private static void Put(string[] rows, int x, int y, char c)
    {
        var a = rows[y].ToCharArray();
        a[x] = c;
        rows[y] = new string(a);
    }

    private static char[,] Blank() => new char[ItemIconSize, ItemIconSize];

    private static string[] ToRows(char[,] g)
    {
        var rows = new string[ItemIconSize];
        for (int y = 0; y < ItemIconSize; y++)
        {
            var a = new char[ItemIconSize];
            for (int x = 0; x < ItemIconSize; x++) a[x] = g[x, y] == '\0' ? '.' : g[x, y];
            rows[y] = new string(a);
        }
        return rows;
    }

    /// <summary>A round bomb lit from the top left, its cap and fuse at the top right and a spark on the fuse.</summary>
    private static string[] BombRows()
    {
        var g = Blank();
        var light = new Vector2(8.2f, 10.5f);
        for (int y = 0; y < ItemIconSize; y++)
        for (int x = 0; x < ItemIconSize; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            if (Vector2.Distance(p, new Vector2(11.5f, 14f)) > 8f) continue;
            float l = Vector2.Distance(p, light);
            float shade = Vector2.Dot(p - new Vector2(11.5f, 14f), Vector2.Normalize(new Vector2(1, 1)));
            g[x, y] = l < 1.6f ? 'W' : l < 3.6f ? 'L' : shade > 4.4f ? 'K' : 'B';
        }
        // the cap, the fuse and its spark
        for (int x = 11; x <= 14; x++) { g[x, 4] = x < 13 ? 'G' : 'g'; g[x, 5] = x < 12 ? 'G' : 'g'; g[x, 6] = 'g'; }
        g[13, 3] = 'F'; g[14, 2] = 'F'; g[15, 1] = 'F';
        g[17, 0] = 'Y'; g[16, 1] = 'w'; g[18, 1] = 'O'; g[17, 2] = 'Y'; g[16, 0] = 'O';
        return ToRows(g);
    }

    /// <summary>A folding fan opened upward: paper panels in two colours between wooden ribs, a gold pivot, a handle, and a puff of wind.</summary>
    private static string[] FanRows()
    {
        var g = Blank();
        var pivot = new Vector2(12f, 18.5f);
        const float a0 = -MathF.PI * 0.92f, a1 = -MathF.PI * 0.08f;
        const int panels = 7;
        for (int y = 0; y < ItemIconSize; y++)
        for (int x = 0; x < ItemIconSize; x++)
        {
            var d = new Vector2(x + 0.5f, y + 0.5f) - pivot;
            float r = d.Length(), a = MathF.Atan2(d.Y, d.X);
            if (r > 14.6f || r < 1f || a < a0 || a > a1) continue;
            float t = (a - a0) / (a1 - a0) * panels;
            int panel = Math.Min(panels - 1, (int)t);
            float edge = MathF.Min(t - panel, panel + 1 - t) * r * (a1 - a0) / panels; // distance to the nearest rib, in pixels
            if (r < 4.5f) g[x, y] = 'C';
            else if (r > 13.4f) g[x, y] = 'T';
            else if (edge < 0.55f) g[x, y] = 'C';
            else g[x, y] = panel % 2 == 0 ? (r < 9f ? 'B' : 'b') : (r < 9f ? 'W' : 'w');
        }
        for (int y = 17; y <= 19; y++) for (int x = 11; x <= 12; x++) g[x, y] = 'P';
        for (int y = 20; y <= 22; y++) { g[11, y] = 'C'; g[12, y] = 'C'; }
        // a little gust curling off to the left
        foreach (var (x, y) in new[] { (1, 6), (2, 5), (3, 5), (4, 5), (5, 6), (2, 9), (3, 8), (4, 8), (5, 9) }) g[x, y] = 's';
        return ToRows(g);
    }

    /// <summary>A feather laid from the bottom left to the top right: white vane split by a few barbs, a teal tip, and the quill.</summary>
    private static string[] FeatherRows()
    {
        var g = Blank();
        Vector2 root = new(3.5f, 21.5f), tip = new(20.5f, 2.5f);
        var axis = tip - root;
        float len = axis.Length();
        axis /= len;
        var side = new Vector2(-axis.Y, axis.X); // points down and right of the spine
        for (int y = 0; y < ItemIconSize; y++)
        for (int x = 0; x < ItemIconSize; x++)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f) - root;
            float t = Vector2.Dot(p, axis) / len, s = Vector2.Dot(p, side);
            if (t < 0 || t > 1) continue;
            if (t < 0.22f)
            {
                if (MathF.Abs(s) < 0.7f) g[x, y] = 'Q';
                continue;
            }
            float w = 4.6f * MathF.Sin(MathF.PI * MathF.Pow((t - 0.22f) / 0.78f, 0.75f));
            if (MathF.Abs(s) > w) continue;
            float along = t * len;
            // the barbs part here and there along the edge of the vane
            if (MathF.Abs(s) > w - 1.4f && (int)(along + (s > 0 ? 1.5f : 0)) % 4 == 0) continue;
            if (MathF.Abs(s) < 0.55f) g[x, y] = 'Q';
            else if (t > 0.78f) g[x, y] = s > 0 ? 'b' : 'B';
            else g[x, y] = s > 0 ? 'V' : 'W';
        }
        return ToRows(g);
    }

    /// <summary>
    /// Builds an icon from rows of palette letters and gives it a one-pixel outline in its own dark
    /// colour (every clear pixel touching a filled one, corners included). Letters in keepBare (sparks,
    /// wind) get no outline of their own.
    /// </summary>
    private Texture2D Art(string[] rows, Dictionary<char, Color> pal, Color outline, string keepBare = "")
    {
        int w = rows.Max(r => r.Length), h = rows.Length;
        char At(int x, int y) => x >= 0 && y >= 0 && y < h && x < rows[y].Length ? rows[y][x] : '.';
        var data = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            char c = At(x, y);
            if (pal.TryGetValue(c, out var col)) { data[y * w + x] = col; continue; }
            bool edge = false;
            for (int dy = -1; dy <= 1 && !edge; dy++)
            for (int dx = -1; dx <= 1 && !edge; dx++)
            {
                char n = At(x + dx, y + dy);
                edge = pal.ContainsKey(n) && keepBare.IndexOf(n) < 0;
            }
            data[y * w + x] = edge ? outline : Color.Transparent;
        }
        var t = new Texture2D(_gd, w, h);
        t.SetData(data);
        return t;
    }
}
