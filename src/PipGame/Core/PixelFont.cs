using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PipGame.Core;

/// <summary>
/// A chunky 5x7 pixel font defined in code (upper-case only; lower-case is drawn as upper-case),
/// rendered with a dark outline so it reads well over the 3D scene.
/// </summary>
public sealed class PixelFont
{
    public const int GlyphW = 5, GlyphH = 7, Cell = 8; // 1px padding + 1px outline margin in the atlas
    private readonly Texture2D _atlas;
    private readonly Texture2D _outlineAtlas;
    private readonly Dictionary<char, int> _index = new();

    private static readonly (char ch, string rows)[] Glyphs =
    {
        ('A', ".###.#...##...#######...##...##...#"),
        ('B', "####.#...##...#####.#...##...#####."),
        ('C', ".###.#...##....#....#....#...#.###."),
        ('D', "####.#...##...##...##...##...#####."),
        ('E', "######....#....####.#....#....#####"),
        ('F', "######....#....####.#....#....#...."),
        ('G', ".###.#...##....#.####...##...#.####"),
        ('H', "#...##...##...#######...##...##...#"),
        ('I', ".###...#....#....#....#....#...###."),
        ('J', "..###...#....#....#....#.#..#..##.."),
        ('K', "#...##..#.#.#..##...#.#..#..#.#...#"),
        ('L', "#....#....#....#....#....#....#####"),
        ('M', "#...###.###.#.##.#.##...##...##...#"),
        ('N', "#...###..##.#.##..###...##...##...#"),
        ('O', ".###.#...##...##...##...##...#.###."),
        ('P', "####.#...##...#####.#....#....#...."),
        ('Q', ".###.#...##...##...##.#.##..#..##.#"),
        ('R', "####.#...##...#####.#.#..#..#.#...#"),
        ('S', ".#####....#.....###.....#....#####."),
        ('T', "#####..#....#....#....#....#....#.."),
        ('U', "#...##...##...##...##...##...#.###."),
        ('V', "#...##...##...##...##...#.#.#...#.."),
        ('W', "#...##...##...##.#.##.#.###.###...#"),
        ('X', "#...##...#.#.#...#...#.#.#...##...#"),
        ('Y', "#...##...#.#.#...#....#....#....#.."),
        ('Z', "#####....#...#...#...#...#....#####"),
        ('0', ".###.#...##..###.#.###..##...#.###."),
        ('1', "..#...##....#....#....#....#...###."),
        ('2', ".###.#...#....#...#...#...#...#####"),
        ('3', "#####...#...#.....#.....##...#.###."),
        ('4', "...#...##..#.#.#..#.#####...#....#."),
        ('5', "######....####.....#....##...#.###."),
        ('6', "..##..#...#....####.#...##...#.###."),
        ('7', "#####....#...#...#...#....#....#..."),
        ('8', ".###.#...##...#.###.#...##...#.###."),
        ('9', ".###.#...##...#.####....#...#..##.."),
        (' ', "..................................."),
        ('.', "..........................##...##.."),
        (',', ".....................##....#...#..."),
        ('!', "..#....#....#....#....#.........#.."),
        ('?', ".###.#...#....#...#...#.........#.."),
        ('\'', "..#....#...#......................."),
        ('"', ".#.#..#.#.........................."),
        (':', "......##...##........##...##......."),
        (';', "......##...##........##....#...#..."),
        ('-', "................###................"),
        ('+', ".......#....#..#####..#....#......."),
        ('/', "....#...#....#...#...#....#...#...."),
        ('(', "...#...#...#....#....#.....#.....#."),
        (')', ".#.....#.....#....#....#...#...#..."),
        ('%', "##..###..#...#...#...#...#..###..##"),
        ('&', ".##..#..#.#.#...#...#.#.##..#..##.#"),
        ('*', ".....#.#.#.###.#####.###.#.#.#....."),
        ('<', "...#...#...#...#.....#.....#.....#."),
        ('>', ".#.....#.....#.....#...#...#...#..."),
        ('=', "..........#####.....#####.........."),
        ('#', ".#.#..#.#.#####.#.#.#####.#.#..#.#."),
        ('_', "..............................#####"),
        ('[', ".###..#....#....#....#....#....###."),
        (']', ".###....#....#....#....#....#..###."),
        ('@', ".#.#.###############.###...#......."),
        ('^', "..#...#.#.#...#...................."),
        ('~', "..........#...#.#.#...#............"),
        ('\u2190', ".......#...#...#####.#.....#......."), // arrows, for key caps
        ('\u2192', ".......#.....#.#####...#...#......."),
        ('\u2191', "..#...###.#.#.#..#....#....#....#.."),
        ('\u2193', "..#....#....#....#..#.#.#.###...#.."),
    };

    public PixelFont(GraphicsDevice device)
    {
        int cols = 16;
        int rows = (Glyphs.Length + cols - 1) / cols;
        int w = cols * Cell, h = rows * (GlyphH + 3);
        var fill = new Color[w * h];
        var outline = new Color[w * h];
        for (int gi = 0; gi < Glyphs.Length; gi++)
        {
            var (ch, rowsStr) = Glyphs[gi];
            var s = rowsStr.PadRight(35, '.');
            _index[ch] = gi;
            int ox = (gi % cols) * Cell + 1, oy = (gi / cols) * (GlyphH + 3) + 1;
            for (int y = 0; y < GlyphH; y++)
            for (int x = 0; x < GlyphW; x++)
            {
                if (s[y * 5 + x] != '#') continue;
                fill[(oy + y) * w + ox + x] = Color.White;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int px = ox + x + dx, py = oy + y + dy;
                    if (px >= 0 && py >= 0 && px < w && py < h) outline[py * w + px] = Color.White;
                }
            }
        }
        _atlas = new Texture2D(device, w, h);
        _atlas.SetData(fill);
        _outlineAtlas = new Texture2D(device, w, h);
        _outlineAtlas.SetData(outline);
    }

    private Rectangle Src(int gi, bool outlined)
    {
        int cols = 16;
        int ox = (gi % cols) * Cell + 1, oy = (gi / cols) * (GlyphH + 3) + 1;
        return outlined ? new Rectangle(ox - 1, oy - 1, GlyphW + 2, GlyphH + 2) : new Rectangle(ox, oy, GlyphW, GlyphH);
    }

    public static int Advance(int scale) => (GlyphW + 1) * scale;

    public Vector2 Measure(string text, int scale)
    {
        int maxW = 0, lines = 1, cur = 0;
        foreach (var c in text)
        {
            if (c == '\n')
            {
                lines++;
                maxW = Math.Max(maxW, cur);
                cur = 0;
                continue;
            }
            cur += Advance(scale);
        }
        maxW = Math.Max(maxW, cur);
        return new Vector2(Math.Max(0, maxW - scale), lines * LineHeight(scale) - 2 * scale);
    }

    public static int LineHeight(int scale) => (GlyphH + 3) * scale;

    /// <summary>True for colours too dark to sit on the dark outline (alpha is premultiplied).</summary>
    static bool IsDark(Color c)
    {
        if (c.A == 0) return false;
        float luma = (0.3f * c.R + 0.59f * c.G + 0.11f * c.B) * 255f / c.A;
        return luma < 120f;
    }

    public void Draw(SpriteBatch sb, string text, Vector2 pos, Color color, int scale = 3, bool outline = true, Color? outlineColor = null, int maxChars = int.MaxValue)
    {
        // a dark outline around dark text just smears it into a blob, so dark text
        // drawn with the default outline is drawn crisp instead
        if (outline && outlineColor == null && IsDark(color)) outline = false;
        var oc = outlineColor ?? new Color(28, 22, 30);
        oc = new Color(oc.R, oc.G, oc.B) * (color.A / 255f); // premultiplied, so faded text fades its outline too
        float x = pos.X, y = pos.Y;
        int count = 0;
        // outline pass then fill pass
        for (int pass = outline ? 0 : 1; pass < 2; pass++)
        {
            x = pos.X;
            y = pos.Y;
            count = 0;
            foreach (var raw in text)
            {
                if (count++ >= maxChars) break;
                if (raw == '\n')
                {
                    x = pos.X;
                    y += LineHeight(scale);
                    continue;
                }
                char c = char.ToUpperInvariant(raw);
                if (c != ' ' && _index.TryGetValue(c, out int gi))
                {
                    if (pass == 0)
                        sb.Draw(_outlineAtlas, new Rectangle((int)x - scale, (int)y - scale, (GlyphW + 2) * scale, (GlyphH + 2) * scale), Src(gi, true), oc);
                    else
                        sb.Draw(_atlas, new Rectangle((int)x, (int)y, GlyphW * scale, GlyphH * scale), Src(gi, false), color);
                }
                x += Advance(scale);
            }
        }
    }

    public void DrawCentered(SpriteBatch sb, string text, Vector2 centre, Color color, int scale = 3)
    {
        // centre each line independently
        var lines = text.Split('\n');
        float totalH = lines.Length * LineHeight(scale);
        float y = centre.Y - totalH / 2f;
        foreach (var line in lines)
        {
            var size = Measure(line, scale);
            Draw(sb, line, new Vector2(MathF.Round(centre.X - size.X / 2f), MathF.Round(y)), color, scale);
            y += LineHeight(scale);
        }
    }

    /// <summary>Word-wraps text to a pixel width.</summary>
    public string Wrap(string text, int scale, float width)
    {
        int maxChars = Math.Max(1, (int)(width / Advance(scale)));
        var outLines = new List<string>();
        foreach (var para in text.Split('\n'))
        {
            var words = para.Split(' ');
            var line = "";
            foreach (var w in words)
            {
                if (line.Length == 0) line = w;
                else if (line.Length + 1 + w.Length <= maxChars) line += " " + w;
                else
                {
                    outLines.Add(line);
                    line = w;
                }
            }
            outLines.Add(line);
        }
        return string.Join("\n", outLines);
    }
}
