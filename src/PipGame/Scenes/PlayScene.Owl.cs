using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>
/// The owl's map card: the five lands laid out as they lie round the meadow (the Gale Isles up in the
/// sky, Cinder Peak to the west, Frostpeak to the east, Mossbrook to the south). The arrows move
/// between found perches in the direction pressed, Confirm flies there and Back stays.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Where each land sits on the card, as fractions of the map area.</summary>
    private static readonly Dictionary<string, Vector2> OwlCardSpot = new()
    {
        ["galeisles"] = new(0.5f, 0.1f),
        ["cinder"] = new(0.16f, 0.5f),
        ["overworld"] = new(0.5f, 0.5f),
        ["frostpeak"] = new(0.84f, 0.5f),
        ["mossbrook"] = new(0.5f, 0.9f),
    };

    private string _owlHere, _owlSel;
    private HashSet<string> _owlCanGo = new();
    private Action<string> _owlFly;

    public bool OwlMapOpen => _overlay == Overlay.OwlMap;
    /// <summary>The land picked on the owl's card (for the tests).</summary>
    public string OwlMapSelected => _owlSel;

    /// <summary>Opens the owl's card at the perch in <paramref name="here"/>, offering the found perches in <paramref name="canGo"/>.</summary>
    public void OpenOwlMap(string here, IEnumerable<string> canGo, Action<string> fly)
    {
        _owlHere = here;
        _owlCanGo = canGo.Where(l => l != here).ToHashSet();
        _owlFly = fly;
        // start on the found perch nearest this one on the card
        var from = OwlCardSpot[here];
        _owlSel = _owlCanGo.OrderBy(l => Vector2.DistanceSquared(OwlCardSpot[l], from)).ThenBy(l => Array.FindIndex(OwlPost.Perches, p => p.Land == l)).FirstOrDefault();
        _overlay = Overlay.OwlMap;
    }

    private void UpdateOwlMap()
    {
        if (In.Pressed(Btn.Back) || In.Pressed(Btn.Pause))
        {
            _overlay = Overlay.None;
            _app.Audio.Play("pause");
            In.Consume();
            TalkCooldown = 0.3f;
            return;
        }
        var dir = In.Pressed(Btn.Left) ? new Vector2(-1, 0) : In.Pressed(Btn.Right) ? new Vector2(1, 0)
            : In.Pressed(Btn.Up) ? new Vector2(0, -1) : In.Pressed(Btn.Down) ? new Vector2(0, 1) : Vector2.Zero;
        if (dir != Vector2.Zero && _owlSel != null)
        {
            var next = OwlStep(_owlSel, dir);
            if (next != null) { _owlSel = next; _app.Audio.Play("menu"); }
        }
        if ((In.Pressed(Btn.Confirm) || In.Pressed(Btn.Sword)) && _owlSel != null)
        {
            _overlay = Overlay.None;
            In.Consume();
            TalkCooldown = 0.3f;
            _app.Audio.Play("select");
            _owlFly?.Invoke(_owlSel);
        }
    }

    /// <summary>The found perch the arrow points at from <paramref name="from"/>: the nearest within a wide cone that way, skipping over Pip's own land.</summary>
    private string OwlStep(string from, Vector2 dir)
    {
        var at = OwlCardSpot[from];
        string best = null;
        float bestScore = float.MaxValue;
        foreach (var l in _owlCanGo)
        {
            if (l == from) continue;
            var d = OwlCardSpot[l] - at;
            float len = d.Length(), dot = Vector2.Dot(d / len, dir);
            if (dot < 0.4f) continue;
            float score = len * (1 + 3 * (1 - dot)); // straight on beats nearer but off to the side
            if (score < bestScore) { bestScore = score; best = l; }
        }
        return best;
    }

    // ------------------------------------------------------------ drawing

    /// <summary>A small picture of each land, a character a block, and the colour for each character.</summary>
    private static readonly Dictionary<string, (string[] Rows, Dictionary<char, Color> Ink, Color Badge)> OwlIcons = new()
    {
        ["overworld"] = (new[]
        {
            ".....RR.....",
            "....RRRR....",
            "...RRRRRR...",
            "..RRRRRRRR..",
            ".RRRRRRRRRR.",
            "..WWWWWWWW..",
            "..WDDWWWWW..",
            "..WDDWWGGW..",
            "..WDDWWGGW..",
            "..WDDWWWWW..",
        }, new() { ['R'] = new(196, 84, 70), ['W'] = new(246, 232, 204), ['D'] = new(124, 82, 56), ['G'] = new(120, 186, 230) }, new(168, 214, 136)),
        ["frostpeak"] = (new[]
        {
            ".....SS.....",
            "....SSSS....",
            "...SSSSSS...",
            "...MSSMSM...",
            "..MMMMMMMM..",
            "..MMMMMMMMM.",
            ".MMMMMMMMMM.",
            ".MMMMMMMMMMM",
            "MMMMMMMMMMMM",
        }, new() { ['S'] = new(250, 252, 255), ['M'] = new(122, 136, 170) }, new(196, 222, 240)),
        ["cinder"] = (new[]
        {
            "....s..s....",
            ".....ss.....",
            "....LLLL....",
            "...MMLLMM...",
            "...MMMLMM...",
            "..MMMMMMMM..",
            "..MMMMMMMMM.",
            ".MMMMMMMMMM.",
            "MMMMMMMMMMMM",
        }, new() { ['s'] = new(170, 160, 160), ['L'] = new(244, 120, 40), ['M'] = new(110, 74, 66) }, new(232, 176, 140)),
        ["galeisles"] = (new[]
        {
            "...CC.......",
            "..CCCC.CC...",
            ".CCCCCCCCC..",
            "CCCCCCCCCCC.",
            "..GGGGGGGG..",
            "...EEEEEE...",
            "....EEEE....",
            ".....EE.....",
        }, new() { ['C'] = new(255, 255, 255), ['G'] = new(110, 178, 90), ['E'] = new(150, 108, 76) }, new(170, 210, 246)),
        ["mossbrook"] = (new[]
        {
            "..T.....T...",
            "..T..T..T...",
            "..r..T..r...",
            "..r..r..r.r.",
            ".rr..r.rr.r.",
            "..r.rr..r.r.",
            "BBBBBBBBBBBB",
            ".bBBBBbBBBB.",
            "BBBBBBBBBBBB",
        }, new() { ['T'] = new(130, 86, 56), ['r'] = new(84, 150, 84), ['B'] = new(84, 150, 200), ['b'] = new(170, 214, 240) }, new(176, 220, 196)),
    };

    private void DrawOwlMap(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        ui.Dim(sb, size);
        var r = new Rectangle(size.X / 2 - 490, size.Y / 2 - 310, 980, 620);
        var page = ui.Frame(sb, r);
        ui.Ribbon(sb, "OWL POST", new Point(r.Center.X, r.Y + 6));
        ui.Font.DrawCentered(sb, "Hoo? Where to?", new Vector2(page.Center.X, page.Y + 56), Ui.Soft, 2);

        bool grey = Vault.ColourGone(S);
        Color Tone(Color c) => grey ? Renderer3D.Desaturate(c, Map.FullGrey) : c;
        var area = new Rectangle(page.X + 40, page.Y + 90, page.Width - 80, page.Height - 170);
        Point Spot(string land) => new((int)(area.X + OwlCardSpot[land].X * area.Width), (int)(area.Y + OwlCardSpot[land].Y * area.Height));

        // the roads out of the meadow, dotted (the one up to the isles is the whirlwind's)
        foreach (var land in OwlCardSpot.Keys.Where(l => l != "overworld"))
        {
            var a = Spot("overworld").ToVector2();
            var b = Spot(land).ToVector2();
            float len = Vector2.Distance(a, b);
            // the road south starts below the meadow's name and tag
            for (float t = land == "mossbrook" ? 118 : 56; t < len - 56; t += 16)
            {
                var p = Vector2.Lerp(a, b, t / len);
                ui.Rect(sb, new Rectangle((int)p.X / 2 * 2 - 2, (int)p.Y / 2 * 2 - 2, 4, 4), Ui.Soft * 0.45f);
            }
        }

        const int px = 4, badge = 46; // a badge's half size
        foreach (var p in OwlPost.Perches)
        {
            var land = p.Land;
            var c = Spot(land);
            bool here = land == _owlHere, open = _owlCanGo.Contains(land), sel = land == _owlSel;
            bool known = land == "overworld" || S.Explored.ContainsKey(land) || open;
            float fade = here || open ? 1f : 0.45f;
            var (rows, ink, tint) = OwlIcons[land];

            var box = new Rectangle(c.X - badge, c.Y - badge, badge * 2, badge * 2);
            if (sel)
            {
                float pulse = MathF.Sin(World.Time * 5) * 0.5f + 0.5f;
                ui.Round(sb, new Rectangle(box.X - 8, box.Y - 8, box.Width + 16, box.Height + 16), Ui.Accent * (0.35f + 0.3f * pulse), 18);
            }
            ui.Round(sb, new Rectangle(box.X + 4, box.Y + 6, box.Width, box.Height), Color.Black * 0.18f * fade, 14);
            ui.Round(sb, box, Ui.Edge * fade, 14);
            ui.Round(sb, new Rectangle(box.X + 2, box.Y + 2, box.Width - 4, box.Height - 4), (sel ? Ui.GoldLine : here ? Ui.Accent : Ui.WoodLight) * fade, 12);
            ui.Round(sb, new Rectangle(box.X + 6, box.Y + 6, box.Width - 12, box.Height - 12), Tone(tint) * fade, 10);
            if (known)
            {
                int iw = rows[0].Length * px, ih = rows.Length * px;
                var o = new Point(c.X - iw / 2, c.Y - ih / 2);
                for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (ink.TryGetValue(rows[y][x], out var col))
                        ui.Rect(sb, new Rectangle(o.X + x * px, o.Y + y * px, px, px), Tone(col) * fade);
            }
            else ui.Font.DrawCentered(sb, "?", c.ToVector2(), Ui.Soft * 0.8f, 6);

            // the name under the badge (beside it for the isles and the vale, up and down the middle),
            // with Pip's own land and unfound perches said so
            string name = known ? p.Name : "???";
            var nm = ui.Font.Measure(name, 3);
            bool beside = land is "galeisles" or "mossbrook";
            var nameAt = beside ? new Vector2(box.Right + 44 + nm.X / 2, c.Y - (here || !open ? 12 : 0)) : new Vector2(c.X, box.Bottom + 22);
            if (sel)
            {
                var band = new Rectangle((int)(nameAt.X - nm.X / 2) - 34, (int)nameAt.Y - 18, (int)nm.X + 52, 38);
                ui.Highlight(sb, band);
                ui.Pointer(sb, new Point(band.X + 12, band.Center.Y), World.Time);
            }
            ui.Font.Draw(sb, name, new Vector2(nameAt.X - nm.X / 2 + (sel ? 6 : 0), nameAt.Y - nm.Y / 2), sel ? Ui.AccentDark : Ui.Ink * (here || open ? 1f : 0.55f), 3, false);
            string note = here ? "You are here" : open ? null : known ? "No perch found" : null;
            if (note != null)
            {
                int tw = (int)ui.Font.Measure(note, 2).X + 14;
                ui.Tag(sb, note, new Vector2(beside ? nameAt.X - nm.X / 2 : c.X - tw / 2, nameAt.Y + 20), here ? Ui.Accent : Ui.Soft * 0.7f);
            }
        }

        Hints(sb, page, ("↑, ↓, ←, →", "Choose"), (In.Label(Btn.Interact), "Fly"), (In.UsingGamepad ? "B" : "ESC", "Stay here"));
    }
}
