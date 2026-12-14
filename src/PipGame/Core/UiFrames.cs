using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PipGame.Core;

/// <summary>
/// The menus' shared look: a wooden frame round a parchment page, ribbon titles, folder tabs,
/// headings with a rule, item slots, key caps, meters, switches and tick boxes. Everything is drawn
/// from plain rectangles on a two-pixel grid, so it stays crisp next to the pixel font.
/// </summary>
public sealed partial class Ui
{
    public static readonly Color Ink = new(60, 40, 50), Soft = new(110, 78, 92), Accent = new(232, 120, 40), AccentDark = new(170, 74, 30),
        Paper = new(255, 246, 224), PaperShade = new(240, 224, 194), Wood = new(132, 88, 60), WoodLight = new(176, 124, 84), WoodDark = new(86, 54, 40),
        Edge = new(40, 26, 30), GoldLine = new(226, 180, 86), Leaf = new(78, 150, 84);

    private Texture2D _paper;

    /// <summary>A tile of parchment grain: faint speckles and fibres on the cream, so a big page isn't a flat colour.</summary>
    private Texture2D Parchment()
    {
        if (_paper != null) return _paper;
        const int s = 64;
        var data = new Color[s * s];
        static uint H(int x, int y, int k)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + k * 982451653);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            // speckle on a 2px grid, plus the odd short horizontal fibre
            uint h = H(x / 2, y / 2, 1);
            float v = 1f - (h % 100 < 14 ? 0.025f : 0f) - (h % 100 < 3 ? 0.03f : 0f);
            if (H(x / 6, y / 2, 2) % 100 < 4) v -= 0.02f;
            data[y * s + x] = new Color(v, v, v);
        }
        _paper = new Texture2D(_gd, s, s);
        _paper.SetData(data);
        return _paper;
    }

    /// <summary>A rectangle with its corners rounded off in two-pixel steps.</summary>
    public void Round(SpriteBatch sb, Rectangle r, Color c, int rad = 6)
    {
        rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
        if (rad <= 1) { Rect(sb, r, c); return; }
        for (int i = 0; i < rad; i += 2)
        {
            float dy = rad - i - 1f;
            int inset = rad - (int)MathF.Round(MathF.Sqrt(Math.Max(0, rad * rad - dy * dy)));
            inset = inset / 2 * 2;
            Rect(sb, new Rectangle(r.X + inset, r.Y + i, r.Width - 2 * inset, 2), c);
            Rect(sb, new Rectangle(r.X + inset, r.Bottom - i - 2, r.Width - 2 * inset, 2), c);
        }
        Rect(sb, new Rectangle(r.X, r.Y + rad, r.Width, r.Height - 2 * rad), c);
    }

    /// <summary>Fills a rectangle with the parchment, tinted.</summary>
    public void PaperFill(SpriteBatch sb, Rectangle r, Color tint)
    {
        var t = Parchment();
        for (int y = r.Y; y < r.Bottom; y += t.Height)
        for (int x = r.X; x < r.Right; x += t.Width)
        {
            int w = Math.Min(t.Width, r.Right - x), h = Math.Min(t.Height, r.Bottom - y);
            sb.Draw(t, new Rectangle(x, y, w, h), new Rectangle(0, 0, w, h), tint);
        }
    }

    /// <summary>Darkens the game behind a menu, more towards the edges of the screen.</summary>
    public void Dim(SpriteBatch sb, Point size)
    {
        Rect(sb, new Rectangle(0, 0, size.X, size.Y), new Color(16, 8, 24) * 0.62f);
        for (int i = 0; i < 6; i++)
        {
            int m = 16 + i * 14;
            var c = new Color(10, 4, 16) * 0.07f;
            Rect(sb, new Rectangle(0, 0, size.X, m), c);
            Rect(sb, new Rectangle(0, size.Y - m, size.X, m), c);
            Rect(sb, new Rectangle(0, 0, m, size.Y), c);
            Rect(sb, new Rectangle(size.X - m, 0, m, size.Y), c);
        }
    }

    /// <summary>How far in from a frame's edge its page starts.</summary>
    public const int FrameBorder = 16;

    /// <summary>The menus' frame: a shadow, a dark edge, a wooden band with gold studs at the corners, a gold line, and parchment inside.</summary>
    public Rectangle Frame(SpriteBatch sb, Rectangle r)
    {
        Round(sb, new Rectangle(r.X + 8, r.Y + 10, r.Width, r.Height), Color.Black * 0.35f, 12);
        Round(sb, r, Edge, 12);
        var wood = Inflate(r, -4);
        Round(sb, wood, Wood, 10);
        Rect(sb, new Rectangle(wood.X + 8, wood.Y + 2, wood.Width - 16, 2), WoodLight);
        Rect(sb, new Rectangle(wood.X + 8, wood.Bottom - 4, wood.Width - 16, 2), WoodDark);
        // a grain line along the band
        for (int x = wood.X + 24; x < wood.Right - 24; x += 46)
        {
            Rect(sb, new Rectangle(x, wood.Y + 6, 18, 2), WoodDark * 0.5f);
            Rect(sb, new Rectangle(x + 22, wood.Bottom - 8, 14, 2), WoodDark * 0.5f);
        }
        var gold = Inflate(r, -(FrameBorder - 4));
        Round(sb, gold, Edge, 6);
        Round(sb, Inflate(gold, -2), GoldLine, 4);
        var page = Inflate(r, -FrameBorder);
        Round(sb, page, Paper, 4);
        PaperFill(sb, Inflate(page, -2), Paper);
        // a soft shade inside the top and left edges of the page
        Rect(sb, new Rectangle(page.X + 2, page.Y + 2, page.Width - 4, 4), PaperShade * 0.8f);
        Rect(sb, new Rectangle(page.X + 2, page.Y + 6, 4, page.Height - 8), PaperShade * 0.5f);
        foreach (var (cx, cy) in new[] { (r.X + 8, r.Y + 8), (r.Right - 8, r.Y + 8), (r.X + 8, r.Bottom - 8), (r.Right - 8, r.Bottom - 8) })
            Stud(sb, new Point(cx, cy));
        return page;
    }

    /// <summary>A small gold diamond.</summary>
    public void Stud(SpriteBatch sb, Point c, int size = 4)
    {
        for (int i = -size; i <= size; i += 2)
        {
            int w = (size - Math.Abs(i)) * 2 + 2;
            Rect(sb, new Rectangle(c.X - w / 2 - 2, c.Y + i - 2, w + 4, 2), Edge);
        }
        for (int i = -size + 2; i <= size - 2; i += 2)
        {
            int w = (size - Math.Abs(i)) * 2 - 2;
            Rect(sb, new Rectangle(c.X - w / 2, c.Y + i, w, 2), GoldLine);
        }
        Rect(sb, new Rectangle(c.X - 2, c.Y - 2, 2, 2), Color.White * 0.8f);
    }

    private static Rectangle Inflate(Rectangle r, int by) => new(r.X - by, r.Y - by, r.Width + 2 * by, r.Height + 2 * by);

    /// <summary>A ribbon across the top of a frame with the title on it, its forked ends folded behind.</summary>
    public void Ribbon(SpriteBatch sb, string title, Point centreTop)
    {
        var size = Font.Measure(title, 4);
        int w = (int)size.X + 64, h = 48;
        var body = new Rectangle(centreTop.X - w / 2, centreTop.Y - h / 2, w, h);
        foreach (int side in new[] { -1, 1 })
        {
            // the tail: tucked behind the body, lower down, with a notch cut into its end
            int tx = side < 0 ? body.X - 36 : body.Right - 4;
            var tail = new Rectangle(tx, body.Y + 12, 40, h);
            for (int i = -2; i < h + 2; i += 2)
            {
                // the notch is deepest halfway down the tail's end
                int cut = Math.Max(0, 14 - Math.Abs(i - h / 2) * 14 / (h / 2));
                bool rim = i < 0 || i >= h;
                var row = side < 0 ? new Rectangle(tail.X + cut, tail.Y + i, tail.Width - cut, 2) : new Rectangle(tail.X, tail.Y + i, tail.Width - cut, 2);
                Rect(sb, new Rectangle(row.X - (side < 0 ? 2 : 0), row.Y, row.Width + 2, 2), Edge);
                if (!rim) Rect(sb, side < 0 ? new Rectangle(row.X, row.Y, row.Width, 2) : new Rectangle(row.X, row.Y, row.Width - 2, 2), AccentDark);
            }
            // the fold where it tucks under
            Rect(sb, new Rectangle(side < 0 ? body.X - 2 : body.Right - 10, body.Bottom - 2, 12, 14), Edge);
        }
        Round(sb, Inflate(body, 2), Edge, 4);
        Rect(sb, body, Accent);
        Rect(sb, new Rectangle(body.X, body.Y, body.Width, 4), new Color(250, 170, 90));
        Rect(sb, new Rectangle(body.X, body.Bottom - 6, body.Width, 6), AccentDark);
        Rect(sb, new Rectangle(body.X + 6, body.Y + 8, body.Width - 12, 2), new Color(255, 220, 170) * 0.5f);
        Rect(sb, new Rectangle(body.X + 6, body.Bottom - 12, body.Width - 12, 2), new Color(255, 220, 170) * 0.5f);
        Font.Draw(sb, title, new Vector2(centreTop.X - size.X / 2f, centreTop.Y - size.Y / 2f - 2), Paper, 4, true, Edge);
    }

    /// <summary>Folder tabs along a frame's top edge, the current one joined to the page. Returns the tabs' rectangles.</summary>
    public Rectangle[] Tabs(SpriteBatch sb, Rectangle frame, string[] names, int current)
    {
        const int h = 40, gap = 6, pad = 22;
        var widths = names.Select(n => (int)Font.Measure(n, 2).X + pad * 2).ToArray();
        int total = widths.Sum() + gap * (names.Length - 1);
        int x = frame.Center.X - total / 2;
        var rects = new Rectangle[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            bool on = i == current;
            var t = new Rectangle(x, frame.Y - h + (on ? 0 : 8), widths[i], h + (on ? FrameBorder + 2 : 4));
            rects[i] = t;
            Round(sb, new Rectangle(t.X - 2, t.Y - 2, t.Width + 4, t.Height + 2), Edge, 8);
            if (on)
            {
                Round(sb, new Rectangle(t.X, t.Y, t.Width, t.Height), Paper, 6);
                PaperFill(sb, new Rectangle(t.X + 4, t.Y + 6, t.Width - 8, t.Height - 6), Paper);
                Rect(sb, new Rectangle(t.X + 6, t.Y + 2, t.Width - 12, 2), Color.White * 0.7f);
                Font.Draw(sb, names[i], new Vector2(t.X + pad, t.Y + 14), Accent, 2, false);
            }
            else
            {
                Round(sb, t, WoodDark, 6);
                Rect(sb, new Rectangle(t.X + 6, t.Y + 2, t.Width - 12, 2), Wood);
                Font.Draw(sb, names[i], new Vector2(t.X + pad, t.Y + 12), new Color(230, 206, 170), 2, false);
            }
            x += widths[i] + gap;
        }
        return rects;
    }

    /// <summary>A heading in the accent colour with a rule under it that ends in a gold stud. Returns the y below it.</summary>
    public int Heading(SpriteBatch sb, string text, int x, int y, int width, int scale = 3)
    {
        Font.Draw(sb, text, new Vector2(x, y), Accent, scale, false);
        int ly = y + (int)Font.Measure(text, scale).Y + 8;
        Rect(sb, new Rectangle(x, ly, width - 12, 2), Soft * 0.45f);
        Rect(sb, new Rectangle(x, ly + 2, width - 12, 2), Color.White * 0.5f);
        Stud(sb, new Point(x + width - 4, ly + 1), 4);
        return ly + 16;
    }

    /// <summary>A stitched line down a page between two columns.</summary>
    public void Divider(SpriteBatch sb, int x, int y0, int y1)
    {
        for (int y = y0 + 12; y < y1 - 12; y += 10)
        {
            Rect(sb, new Rectangle(x, y, 2, 6), Soft * 0.45f);
            Rect(sb, new Rectangle(x + 2, y, 2, 6), Color.White * 0.45f);
        }
        Stud(sb, new Point(x + 1, y0 + 4), 4);
        Stud(sb, new Point(x + 1, y1 - 4), 4);
    }

    /// <summary>A sunken square an icon sits in.</summary>
    public void Slot(SpriteBatch sb, Rectangle r, bool lit = false)
    {
        Round(sb, r, lit ? AccentDark : Soft * 0.6f, 6);
        Round(sb, Inflate(r, -2), lit ? new Color(255, 228, 176) : PaperShade, 4);
        Rect(sb, new Rectangle(r.X + 4, r.Y + 2, r.Width - 8, 2), Ink * 0.15f);
        Rect(sb, new Rectangle(r.X + 4, r.Bottom - 4, r.Width - 8, 2), Color.White * 0.6f);
    }

    /// <summary>Draws a pixel-art icon centred in a box at a whole-number scale, so it stays crisp.</summary>
    public void IconIn(SpriteBatch sb, Texture2D icon, Rectangle box, Color tint, int fit = 0)
    {
        int room = fit > 0 ? fit : Math.Min(box.Width, box.Height) - 8;
        int k = Math.Max(1, room / Math.Max(icon.Width, icon.Height));
        int w = icon.Width * k, h = icon.Height * k;
        sb.Draw(icon, new Rectangle(box.Center.X - w / 2, box.Center.Y - h / 2, w, h), tint);
    }

    /// <summary>The band behind the chosen line of a menu.</summary>
    public void Highlight(SpriteBatch sb, Rectangle r)
    {
        Round(sb, r, Accent * 0.55f, 6);
        Round(sb, Inflate(r, -2), new Color(255, 222, 170), 4);
        Rect(sb, new Rectangle(r.X + 6, r.Y + 2, r.Width - 12, 2), Color.White * 0.6f);
    }

    /// <summary>A little arrow pointing at the chosen line, nudging back and forth.</summary>
    public void Pointer(SpriteBatch sb, Point at, float time)
    {
        int nudge = (int)(time * 4) % 2 * 2;
        for (int i = 0; i < 7; i++)
        {
            int w = (4 - Math.Abs(i - 3)) * 2;
            Rect(sb, new Rectangle(at.X + nudge - 2, at.Y + (i - 3) * 2 - 1, w + 4, 2), Edge);
        }
        for (int i = 1; i < 6; i++)
        {
            int w = (3 - Math.Abs(i - 3)) * 2;
            Rect(sb, new Rectangle(at.X + nudge, at.Y + (i - 3) * 2 - 1, w, 2), Accent);
        }
    }

    private static readonly Dictionary<string, Color> FaceButtons = new() { ["A"] = new(80, 180, 90), ["B"] = new(220, 80, 70), ["X"] = new(80, 140, 230), ["Y"] = new(230, 180, 50) };

    /// <summary>One key or button drawn as a key cap: face buttons as coloured rounds. Returns its width.</summary>
    public int KeyCap(SpriteBatch sb, string label, Vector2 pos, bool pad = false, bool dim = false)
    {
        label = label.Trim().ToUpperInvariant();
        int tw = (int)Font.Measure(label, 2).X;
        int w = Math.Max(30, tw + 16), h = 30;
        var r = new Rectangle((int)pos.X, (int)pos.Y, w, h);
        float a = dim ? 0.45f : 1f;
        if (pad && FaceButtons.TryGetValue(label, out var face))
        {
            Round(sb, r, Edge * a, 14);
            Round(sb, new Rectangle(r.X + 2, r.Y + 2, w - 4, h - 4), face * a, 12);
            Rect(sb, new Rectangle(r.X + 8, r.Y + 4, w - 16, 2), Color.White * 0.5f * a);
            Font.Draw(sb, label, new Vector2(r.Center.X - tw / 2f + 2, r.Y + 10), Edge * 0.5f * a, 2, false); // a soft drop shadow
            Font.Draw(sb, label, new Vector2(r.Center.X - tw / 2f, r.Y + 8), Color.White * a, 2, false);
            return w;
        }
        Round(sb, r, Edge * a, 6);
        Round(sb, new Rectangle(r.X + 2, r.Y + 2, w - 4, h - 4), new Color(196, 180, 160) * a, 4);
        Round(sb, new Rectangle(r.X + 2, r.Y + 2, w - 4, h - 8), new Color(252, 248, 240) * a, 4);
        Font.Draw(sb, label, new Vector2(r.Center.X - tw / 2f, r.Y + 7), Ink * a, 2, false);
        return w;
    }

    /// <summary>Key caps for a list of keys or buttons ("J, SPACE"), side by side. Returns their total width.</summary>
    public int KeyCaps(SpriteBatch sb, string labels, Vector2 pos, bool pad = false, bool dim = false)
    {
        int x = 0;
        foreach (var l in labels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            x += KeyCap(sb, l, pos + new Vector2(x, 0), pad, dim) + 6;
        return Math.Max(0, x - 6);
    }

    /// <summary>How wide a row of key caps would be.</summary>
    public int KeyCapsWidth(string labels) =>
        labels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Sum(l => Math.Max(30, (int)Font.Measure(l.ToUpperInvariant(), 2).X + 16) + 6) - 6;

    /// <summary>A hint: key caps then what they do, e.g. [ESC] Back. Returns its width.</summary>
    public int Hint(SpriteBatch sb, string keys, string what, Vector2 pos, bool pad = false)
    {
        int w = KeyCaps(sb, keys, pos, pad);
        Font.Draw(sb, what, new Vector2(pos.X + w + 10, pos.Y + 8), Soft, 2, false);
        return w + 10 + (int)Font.Measure(what, 2).X;
    }

    public int HintWidth(string keys, string what) => KeyCapsWidth(keys) + 10 + (int)Font.Measure(what, 2).X;

    /// <summary>A level shown as a row of five blocks, filled up to it.</summary>
    public void Meter(SpriteBatch sb, Vector2 pos, float level, bool lit)
    {
        int filled = (int)MathF.Round(level / 0.2f);
        for (int i = 0; i < 5; i++)
        {
            int h = 12 + i * 4;
            var r = new Rectangle((int)pos.X + i * 22, (int)pos.Y + 28 - h, 16, h);
            Rect(sb, r, Edge);
            Rect(sb, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), i < filled ? (lit ? Accent : Leaf) : PaperShade);
            if (i < filled) Rect(sb, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, 2), Color.White * 0.45f);
        }
        if (filled == 0) Font.Draw(sb, "OFF", new Vector2(pos.X + 118, pos.Y + 8), Soft, 2, false);
    }

    /// <summary>An on/off switch.</summary>
    public void Switch(SpriteBatch sb, Vector2 pos, bool on)
    {
        var r = new Rectangle((int)pos.X, (int)pos.Y, 64, 30);
        Round(sb, r, Edge, 14);
        Round(sb, Inflate(r, -2), on ? Leaf : new Color(190, 170, 160), 12);
        var knob = new Rectangle(on ? r.Right - 28 : r.X + 2, r.Y + 2, 26, 26);
        Round(sb, knob, Edge, 12);
        Round(sb, Inflate(knob, -2), Paper, 10);
        Font.Draw(sb, on ? "ON" : "OFF", new Vector2(r.Right + 12, r.Y + 8), on ? Leaf : Soft, 2, false);
    }

    /// <summary>A tick box, ticked when done.</summary>
    public void TickBox(SpriteBatch sb, Rectangle r, bool done)
    {
        Round(sb, r, done ? new Color(40, 90, 50) : Soft, 4);
        Round(sb, Inflate(r, -2), done ? new Color(210, 240, 200) : Paper, 2);
        if (!done) return;
        // a chunky tick
        int u = Math.Max(2, r.Width / 10 / 2 * 2);
        var c = Leaf;
        for (int i = 0; i < 3; i++) Rect(sb, new Rectangle(r.X + 2 * u + i * u, r.Y + r.Height / 2 + i * u - u, u * 2, u * 2), c);
        for (int i = 0; i < 5; i++) Rect(sb, new Rectangle(r.X + 4 * u + i * u, r.Y + r.Height / 2 + u - i * u - u / 2, u * 2, u * 2), c);
    }

    /// <summary>A bar filled part way, for counts such as how much of a land is explored.</summary>
    public void Bar(SpriteBatch sb, Rectangle r, float fraction, Color fill)
    {
        Round(sb, r, Edge, 6);
        Round(sb, Inflate(r, -2), PaperShade, 4);
        int w = (int)((r.Width - 4) * MathHelper.Clamp(fraction, 0, 1)) / 2 * 2;
        if (w > 0)
        {
            Round(sb, new Rectangle(r.X + 2, r.Y + 2, w, r.Height - 4), fill, 4);
            Rect(sb, new Rectangle(r.X + 6, r.Y + 4, Math.Max(0, w - 8), 2), Color.White * 0.45f);
        }
    }

    /// <summary>A small label on a rounded tag, such as EQUIPPED or WORN.</summary>
    public int Tag(SpriteBatch sb, string text, Vector2 pos, Color c)
    {
        int w = (int)Font.Measure(text, 2).X + 14;
        var r = new Rectangle((int)pos.X, (int)pos.Y, w, 22);
        Round(sb, r, c, 6);
        Font.Draw(sb, text, new Vector2(r.X + 7, r.Y + 4), Paper, 2, false);
        return w;
    }

    // ------------------------------------------------------------------ the big heart for the Pieces of Heart page
    private Texture2D _bigHeart, _bigHeartEmpty;
    private const int HeartW = 37, HeartH = 33, HeartSeamX = 18, HeartSeamY = 14;

    /// <summary>
    /// A large pixel-art heart: a smooth heart shape, shaded from a light at the top left with
    /// dithered steps between the tones, a gloss on each lobe, and seams marking its four quarters.
    /// The empty one is the same shape as a pale socket pressed into the page.
    /// </summary>
    private Texture2D BuildBigHeart(bool full)
    {
        const int w = HeartW, h = HeartH;
        // inside the heart, leaving off the single pixel at the very tip so it ends in a clean point
        bool In(int px, int py) => Shape(px, py) && (Shape(px - 1, py) || Shape(px + 1, py) || Shape(px, py + 1));
        bool Shape(int px, int py)
        {
            if (px < 1 || py < 1 || px >= w - 1 || py >= h - 1) return false;
            float x = (px + 0.5f - w / 2f) / (w / 2f - 1.5f) * 1.16f;
            float y = 1.22f - (py + 0.5f - 1f) / (h - 2.5f) * 2.3f;
            float a = x * x + y * y - 1;
            return a * a * a - x * x * y * y * y <= 0;
        }
        Color outline = full ? new Color(70, 18, 36) : new Color(160, 128, 118);
        Color seam = full ? new Color(110, 24, 46) : new Color(176, 146, 132);
        Color[] tones = full
            ? new[] { new Color(255, 128, 138), new Color(236, 62, 82), new Color(190, 36, 62), new Color(136, 22, 48) }
            : new[] { new Color(248, 238, 218), new Color(234, 220, 194), new Color(220, 202, 174), new Color(204, 184, 156) };
        Color gloss = full ? new Color(255, 236, 240) : new Color(255, 250, 240);
        var data = new Color[w * h];
        for (int py = 0; py < h; py++)
        for (int px = 0; px < w; px++)
        {
            Color c = Color.Transparent;
            if (In(px, py))
            {
                if (px == HeartSeamX || py == HeartSeamY) c = seam;
                else
                {
                    // light from the top left; dither where one tone meets the next
                    float g = (px - w * 0.3f) / w * 0.55f + (py - h * 0.25f) / h * 1.0f;
                    float[] steps = { 0.08f, 0.42f, 0.66f };
                    int t = 0;
                    for (int i = 0; i < steps.Length; i++)
                    {
                        float edge = steps[i] + ((px + py) % 2 == 0 ? 0.03f : -0.03f);
                        if (g > edge) t = i + 1;
                    }
                    // the rim on the shadowed side is darkest
                    if (!In(px + 1, py) || !In(px, py + 1)) t = 3;
                    else if (!In(px - 1, py) || !In(px, py - 1)) t = Math.Min(t, 1);
                    c = tones[t];
                }
            }
            else if (In(px - 1, py) || In(px + 1, py) || In(px, py - 1) || In(px, py + 1)) c = outline;
            data[py * w + px] = c;
        }
        // a gloss on each lobe: an oval on the left one, a smaller one on the right, and a sparkle
        void Gloss(int cx, int cy, int rx, int ry)
        {
            for (int py = cy - ry; py <= cy + ry; py++)
            for (int px = cx - rx; px <= cx + rx; px++)
            {
                float dx = (px - cx) / (float)rx, dy = (py - cy) / (float)ry;
                if (dx * dx + dy * dy <= 1.05f && In(px, py) && px != HeartSeamX && py != HeartSeamY) data[py * w + px] = gloss;
            }
        }
        Gloss(9, 7, 3, 2);
        Gloss(26, 6, 1, 1);
        var tex = new Texture2D(_gd, w, h);
        tex.SetData(data);
        return tex;
    }

    /// <summary>Draws the big heart with so many of its quarters filled (top left, top right, bottom left, bottom right), on a soft shadow, at a whole-number scale.</summary>
    public Rectangle HeartPieces(SpriteBatch sb, Point centre, int filled, int scale = 5)
    {
        _bigHeart ??= BuildBigHeart(true);
        _bigHeartEmpty ??= BuildBigHeart(false);
        int w = HeartW * scale, h = HeartH * scale;
        var r = new Rectangle(centre.X - w / 2, centre.Y - h / 2, w, h);
        sb.Draw(_bigHeartEmpty, new Rectangle(r.X + scale * 2, r.Y + scale * 2, w, h), Color.Black * 0.18f);
        sb.Draw(_bigHeartEmpty, r, Color.White);
        for (int q = 0; q < Math.Min(4, filled); q++)
        {
            bool right = q % 2 == 1, bottom = q >= 2;
            var src = new Rectangle(right ? HeartSeamX : 0, bottom ? HeartSeamY : 0, right ? HeartW - HeartSeamX : HeartSeamX + 1, bottom ? HeartH - HeartSeamY : HeartSeamY + 1);
            sb.Draw(_bigHeart, new Rectangle(r.X + src.X * scale, r.Y + src.Y * scale, src.Width * scale, src.Height * scale), src, Color.White);
        }
        return r;
    }
}
