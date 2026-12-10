using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PipGame.Core;

/// <summary>2D drawing helpers and pixel-art icons for the HUD and menus, generated in code.</summary>
public sealed class Ui
{
    public readonly Texture2D Pixel;
    public readonly Texture2D Panel;
    public readonly Texture2D HeartFull, HeartHalf, HeartEmpty, GemIcon, ArrowIcon, KeyIcon, BigKeyIcon, BowIcon, SwordIcon, BladeIcon, FeatherIcon, ShieldIcon, SunIcon, ButtonA, HookIcon, SnowIcon, BombIcon, EmberIcon, TonicIcon, FanIcon, GaleIcon, ShellIcon, FlippersIcon, TideIcon;
    /// <summary>One icon for each charm, in the order of SaveData.Charms.</summary>
    public readonly Texture2D[] CharmIcons;
    public readonly PixelFont Font;
    private readonly GraphicsDevice _gd;

    public Ui(GraphicsDevice gd)
    {
        _gd = gd;
        Pixel = new Texture2D(gd, 1, 1);
        Pixel.SetData(new[] { Color.White });
        Panel = MakePanel();
        Font = new PixelFont(gd);

        var heartRows = new[]
        {
            ".OO...OO.",
            "ORRO.ORRO",
            "ORWRRRRRO",
            "ORRRRRRRO",
            ".ORRRRRO.",
            "..ORRRO..",
            "...ORO...",
            "....O....",
        };
        HeartFull = Icon(heartRows, new() { ['O'] = new Color(40, 20, 30), ['R'] = new Color(240, 60, 80), ['W'] = Color.White });
        var half = heartRows.Select(r => new string(r.Select((c, i) => i >= 5 && (c == 'R' || c == 'W') ? 'E' : c).ToArray())).ToArray();
        HeartHalf = Icon(half, new() { ['O'] = new Color(40, 20, 30), ['R'] = new Color(240, 60, 80), ['W'] = Color.White, ['E'] = new Color(90, 70, 80) });
        HeartEmpty = Icon(heartRows, new() { ['O'] = new Color(40, 20, 30), ['R'] = new Color(90, 70, 80), ['W'] = new Color(110, 90, 100) });

        GemIcon = Icon(new[]
        {
            "...O...",
            "..OGO..",
            ".OGWGO.",
            "OGGWGGO",
            "OGGGGGO",
            ".OGGGO.",
            "..OGO..",
            "...O...",
        }, new() { ['O'] = new Color(20, 40, 30), ['G'] = new Color(80, 220, 120), ['W'] = Color.White });

        ArrowIcon = Icon(new[]
        {
            "......OO",
            ".....OSO",
            "....OSO.",
            "...OWO..",
            "O.OWO...",
            "OOWO....",
            ".OO.....",
            "OO.O....",
        }, new() { ['O'] = new Color(40, 30, 30), ['S'] = new Color(220, 230, 240), ['W'] = new Color(190, 130, 70) });

        KeyIcon = Icon(new[]
        {
            ".OOO....",
            "OYYYO...",
            "OY.YO...",
            "OYYYO...",
            ".OYO....",
            ".OYOO...",
            ".OYYO...",
            ".OYOO...",
            ".OYYO...",
            "..OO....",
        }, new() { ['O'] = new Color(60, 40, 20), ['Y'] = new Color(250, 200, 60) });

        BigKeyIcon = Icon(new[]
        {
            ".OOOO...",
            "OPPPPO..",
            "OP..PO..",
            "OPPPPO..",
            ".OYYO...",
            ".OYYOO..",
            ".OYYYO..",
            ".OYYOO..",
            ".OYYYO..",
            "..OOO...",
        }, new() { ['O'] = new Color(60, 30, 40), ['Y'] = new Color(250, 200, 60), ['P'] = new Color(240, 90, 110) });

        BowIcon = Icon(new[]
        {
            "..OO....",
            ".OBWO...",
            "OB.W....",
            "OB.W....",
            "OB.W....",
            "OB.W....",
            ".OBWO...",
            "..OO....",
        }, new() { ['O'] = new Color(50, 30, 20), ['B'] = new Color(180, 120, 60), ['W'] = new Color(240, 240, 240) });

        SwordIcon = Icon(new[]
        {
            ".......O",
            "......OS",
            ".....OSO",
            "....OSO.",
            ".Y.OSO..",
            "..YSO...",
            "..BY....",
            ".B..Y...",
        }, new() { ['O'] = new Color(40, 40, 50), ['S'] = new Color(220, 230, 240), ['Y'] = new Color(250, 200, 60), ['B'] = new Color(120, 80, 50) });

        BladeIcon = Icon(new[]
        {
            ".......O",
            "......OE",
            ".....OEO",
            "....OEO.",
            ".Y.OEO..",
            "..YEO...",
            "..BY....",
            ".B..Y...",
        }, new() { ['O'] = new Color(90, 30, 30), ['E'] = new Color(255, 150, 80), ['Y'] = new Color(250, 200, 60), ['B'] = new Color(60, 44, 50) });

        ShieldIcon = Icon(new[]
        {
            ".OOOOOO.",
            "OWWWWWWO",
            "OWYYYYWO",
            "OWYWWYWO",
            "OWYYYYWO",
            ".OWWWWO.",
            "..OWWO..",
            "...OO...",
        }, new() { ['O'] = new Color(40, 30, 30), ['W'] = new Color(170, 110, 60), ['Y'] = new Color(250, 200, 60) });

        SunIcon = Icon(new[]
        {
            "...O...",
            "..OYO..",
            ".OYWYO.",
            "OYYWYYO",
            ".OYYYO.",
            "..OYO..",
            "...O...",
        }, new() { ['O'] = new Color(120, 70, 20), ['Y'] = new Color(255, 220, 90), ['W'] = Color.White });

        HookIcon = Icon(new[]
        {
            "....OOO...",
            "...OSSSO..",
            "..OS.O.SO.",
            "..OS.O..O.",
            "...O.OO...",
            "....OCO...",
            "....OCO...",
            "...OGGGO..",
            "...OGGGO..",
            "...OBBO...",
            "...OBBO...",
            "....OO....",
        }, new() { ['O'] = new Color(30, 30, 40), ['S'] = new Color(220, 230, 240), ['C'] = new Color(170, 180, 200), ['G'] = new Color(110, 110, 130), ['B'] = new Color(150, 100, 60) });

        SnowIcon = Icon(new[]
        {
            "...O...",
            "..OIO..",
            ".OIWIO.",
            "OIIWIIO",
            ".OIIIO.",
            "..OIO..",
            "...O...",
        }, new() { ['O'] = new Color(40, 70, 120), ['I'] = new Color(140, 220, 255), ['W'] = Color.White });

        BombIcon = Icon(new[]
        {
            "......Y.",
            ".....YO.",
            "....OO..",
            "..OOGGO.",
            ".OBBBBBO",
            "OBWBBBBO",
            "OBBBBBBO",
            "OBBBBBBO",
            ".OBBBBO.",
            "..OOOO..",
        }, new() { ['O'] = new Color(20, 20, 30), ['B'] = new Color(60, 60, 90), ['W'] = new Color(170, 170, 210), ['G'] = new Color(120, 120, 130), ['Y'] = new Color(255, 190, 60) });

        EmberIcon = Icon(new[]
        {
            "...O...",
            "..OYO..",
            ".ORYRO.",
            "ORRYRRO",
            ".ORRRO.",
            "..ORO..",
            "...O...",
        }, new() { ['O'] = new Color(90, 20, 20), ['R'] = new Color(255, 100, 40), ['Y'] = new Color(255, 230, 120) });

        FanIcon = Icon(new[]
        {
            "..OOOOO..",
            ".OBWBWBO.",
            "OBWBWBWBO",
            "OWBWBWBWO",
            ".OWBWBWO.",
            "..OOGOO..",
            "....C....",
            "....C....",
            "...OCO...",
        }, new() { ['O'] = new Color(30, 40, 70), ['B'] = new Color(120, 180, 240), ['W'] = new Color(250, 244, 226), ['G'] = new Color(250, 198, 60), ['C'] = new Color(112, 72, 44) });

        ShellIcon = Icon(new[]
        {
            "...OOO...",
            "..OPWPO..",
            ".OPWPWPO.",
            "OPWPWPWPO",
            "OWPWPWPWO",
            "OPWPWPWPO",
            ".OPWPWPO.",
            "..OOHOO..",
            "...OHO...",
        }, new() { ['O'] = new Color(90, 50, 70), ['P'] = new Color(244, 180, 200), ['W'] = new Color(255, 236, 230), ['H'] = new Color(200, 130, 160) });
        CharmIcons = new Texture2D[Models.CharmColours.Length];
        for (int i = 0; i < CharmIcons.Length; i++)
            CharmIcons[i] = Icon(new[]
            {
                "...OYO...",
                "..O...O..",
                "...OYO...",
                "..OYYYO..",
                ".OYGWGYO.",
                ".OYGGGYO.",
                ".OYGGGYO.",
                "..OYYYO..",
                "...OOO...",
            }, new() { ['O'] = new Color(40, 34, 30), ['Y'] = Pal.Gold, ['G'] = Models.CharmColours[i], ['W'] = Color.Lerp(Models.CharmColours[i], Color.White, 0.7f) });
        FeatherIcon = Icon(new[]
        {
            "......OOO.",
            ".....OWWBO",
            "....OWWQBO",
            "...OWWQWBO",
            "..OWWQWBO.",
            ".OWWQWBO..",
            ".OWQOOO...",
            "..QO......",
            ".Q........",
            "Q.........",
        }, new() { ['O'] = new Color(40, 50, 60), ['W'] = new Color(250, 248, 236), ['B'] = new Color(110, 190, 200), ['Q'] = new Color(160, 120, 70) });

        GaleIcon = Icon(new[]
        {
            "...O...",
            "..OWO..",
            ".OBWBO.",
            "OBBWBBO",
            ".OBBBO.",
            "..OBO..",
            "...O...",
        }, new() { ['O'] = new Color(30, 50, 90), ['B'] = new Color(150, 205, 255), ['W'] = Color.White });

        FlippersIcon = Icon(new[]
        {
            ".OOO..OOO.",
            "OGGGO.OGGGO",
            "OGLGO.OGLGO",
            "OGGGO.OGGGO",
            "OGLGGOOGLGGO",
            "OGGLGOOGGLGO",
            ".OGGGOOGGGO.",
            "..OOO..OOO..",
        }, new() { ['O'] = new Color(30, 60, 50), ['G'] = new Color(90, 180, 140), ['L'] = new Color(170, 230, 200) });

        TideIcon = Icon(new[]
        {
            "...O...",
            "..OWO..",
            ".OBWBO.",
            ".OBBBO.",
            "OBBWBBO",
            "OBBBBBO",
            ".OBBBO.",
            "..OOO..",
        }, new() { ['O'] = new Color(20, 50, 60), ['B'] = new Color(80, 190, 210), ['W'] = new Color(220, 250, 255) });

        TonicIcon = Icon(new[]
        {
            "..OOO..",
            "..OCO..",
            "..OWO..",
            ".OWWWO.",
            "OWGGGWO",
            "OGLGGGO",
            "OGGGGGO",
            "OGGGGGO",
            ".OOOOO.",
        }, new() { ['O'] = new Color(30, 40, 40), ['C'] = new Color(170, 110, 70), ['W'] = new Color(220, 240, 240), ['G'] = new Color(90, 220, 140), ['L'] = new Color(200, 255, 220) });

        ButtonA = Icon(new[]
        {
            "..OOOO..",
            ".OGGGGO.",
            "OGGWWGGO",
            "OGWGGWGO",
            "OGWWWWGO",
            "OGWGGWGO",
            ".OGGGGO.",
            "..OOOO..",
        }, new() { ['O'] = new Color(20, 40, 20), ['G'] = new Color(80, 190, 90), ['W'] = Color.White });
    }

    private Texture2D Icon(string[] rows, Dictionary<char, Color> pal)
    {
        int w = rows.Max(r => r.Length), h = rows.Length;
        var data = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < rows[y].Length; x++)
            data[y * w + x] = pal.TryGetValue(rows[y][x], out var c) ? c : Color.Transparent;
        var t = new Texture2D(_gd, w, h);
        t.SetData(data);
        return t;
    }

    private Texture2D _panelFill;

    private Texture2D MakePanel()
    {
        // 24x24 rounded rectangle: one texture for the 3px border, one for the fill (9-sliced)
        const int s = 24, rad = 8;
        var border = new Color[s * s];
        var fill = new Color[s * s];
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float dx = Math.Max(0, Math.Max(rad - x - 0.5f, x + 0.5f - (s - rad)));
            float dy = Math.Max(0, Math.Max(rad - y - 0.5f, y + 0.5f - (s - rad)));
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > rad) continue;
            if (d > rad - 3 || x < 3 || y < 3 || x >= s - 3 || y >= s - 3) border[y * s + x] = Color.White;
            else fill[y * s + x] = Color.White;
        }
        _panelFill = new Texture2D(_gd, s, s);
        _panelFill.SetData(fill);
        var t = new Texture2D(_gd, s, s);
        t.SetData(border);
        return t;
    }

    public void Rect(SpriteBatch sb, Rectangle r, Color c) => sb.Draw(Pixel, r, c);

    /// <summary>Rounded panel: cream fill with a dark outline by default.</summary>
    public void DrawPanel(SpriteBatch sb, Rectangle r, Color? fill = null, Color? border = null)
    {
        var f = fill ?? new Color(255, 246, 224, 240);
        var b = border ?? new Color(60, 40, 50);
        Nine(sb, _panelFill, r, f);
        Nine(sb, Panel, r, b);
    }

    private void Nine(SpriteBatch sb, Texture2D tex, Rectangle r, Color col)
    {
        const int c = 8, s = 24, m = s - 2 * c;
        int iw = r.Width - 2 * c, ih = r.Height - 2 * c;
        var src = new[] { 0, c, s - c };
        var srcSize = new[] { c, m, c };
        var dx = new[] { r.X, r.X + c, r.Right - c };
        var dw = new[] { c, iw, c };
        var dy = new[] { r.Y, r.Y + c, r.Bottom - c };
        var dh = new[] { c, ih, c };
        for (int j = 0; j < 3; j++)
        for (int i = 0; i < 3; i++)
            sb.Draw(tex, new Rectangle(dx[i], dy[j], dw[i], dh[j]), new Rectangle(src[i], src[j], srcSize[i], srcSize[j]), col);
    }

    public void Text(SpriteBatch sb, string s, Vector2 pos, Color c, int scale = 3) => Font.Draw(sb, s, pos, c, scale);
    public void TextCentered(SpriteBatch sb, string s, Vector2 centre, Color c, int scale = 3) => Font.DrawCentered(sb, s, centre, c, scale);
}
