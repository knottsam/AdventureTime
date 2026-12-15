using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>The play scene's HUD: hearts, counters, item slots and the dungeon minimap, which fade when something is under them.</summary>
public sealed partial class PlayScene
{
    // HUD blocks fade out while Pip, an enemy or a pickup is underneath, so they never hide the action
    private readonly float[] _hudAlpha = { 1, 1, 1, 1 }; // hearts, counters, item slots, minimap
    private readonly List<Rectangle> _hudCovers = new();

    // for the tests: what was last drawn where
    public float HudAlpha(int block) => _hudAlpha[block];
    public Rectangle PlayerOnScreen => _hudCovers.Count > 0 ? _hudCovers[0] : Rectangle.Empty;
    public Rectangle? BannerArea { get; private set; }
    public bool BannerShowing => _bannerTime > 0;
    public bool BossNameShown { get; private set; }

    /// <summary>Screen boxes around Pip, the enemies and the pickups in view (Pip first), for fading the HUD and placing banners.</summary>
    private void FindHudCovers(Point size)
    {
        _hudCovers.Clear();
        var vp = World.Camera.View * World.Camera.Projection(size.X / (float)size.Y);
        Vector2? Screen(Vector3 p)
        {
            var v = Vector4.Transform(new Vector4(p, 1), vp);
            if (v.W <= 0.01f) return null;
            return new Vector2((v.X / v.W + 1) / 2 * size.X, (1 - v.Y / v.W) / 2 * size.Y);
        }
        void Add(Entity e, float height)
        {
            var feet = Screen(e.Pos3);
            var head = Screen(e.Pos3 + new Vector3(0, height, 0));
            if (feet == null || head == null) return;
            int w = (int)MathF.Max(40, (feet.Value.Y - head.Value.Y) * 0.9f);
            var r = new Rectangle((int)feet.Value.X - w / 2, (int)head.Value.Y - 8, w, (int)(feet.Value.Y - head.Value.Y) + 20);
            r.Inflate(10, 10);
            _hudCovers.Add(r);
        }
        Add(World.Player, 1.5f);
        foreach (var e in World.All<Enemy>())
            if (!World.Map.IsDungeon || World.InCurrentRoom(e.Pos)) Add(e, 1.5f);
        foreach (var p in World.All<Pickup>())
            if (!World.Map.IsDungeon || World.InCurrentRoom(p.Pos)) Add(p, 0.8f);
    }

    /// <summary>Eases a HUD block's alpha towards faint when something is under <paramref name="r"/>.</summary>
    private float HudFade(int block, Rectangle r)
    {
        bool covered = false;
        foreach (var c in _hudCovers)
            if (c.Intersects(r)) { covered = true; break; }
        float target = covered ? 0.25f : 1f;
        _hudAlpha[block] += (target - _hudAlpha[block]) * 0.15f;
        return _hudAlpha[block];
    }

    private void DrawHud(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        FindHudCovers(size);

        // hearts: one slim row along the top left
        int hearts = S.MaxHp / 2;
        const int hs = 30, step = 33, perRow = 16;
        int heartRows = (hearts - 1) / perRow + 1;
        var heartsBox = new Rectangle(18, 14, Math.Min(hearts, perRow) * step + 6, heartRows * 30 + 6);
        float ha = HudFade(0, heartsBox);
        for (int i = 0; i < hearts; i++)
        {
            int hp = S.Hp - i * 2;
            var tex = hp >= 2 ? ui.HeartFull : hp == 1 ? ui.HeartHalf : ui.HeartEmpty;
            float pulse = S.Hp <= 2 && i == 0 ? 1 + MathF.Abs(MathF.Sin(World.Time * 6)) * 0.15f : 1;
            int sz = (int)(hs * pulse);
            int x = 22 + (i % perRow) * step - (sz - hs) / 2, y = 18 + (i / perRow) * 30 - (sz - hs) / 2;
            sb.Draw(tex, new Rectangle(x, y, sz, sz * 8 / 9), Color.White * ha);
        }

        // counters: gems, ammo, tonic and keys along the bottom left
        var counters = new List<(Texture2D icon, string text)> { (ui.GemIcon, S.Gems.ToString("000")) };
        if (S.HasBow) counters.Add((ui.ArrowIcon, S.Arrows.ToString("00")));
        if (S.HasBombs) counters.Add((ui.BombSmall, S.Bombs.ToString("00")));
        if (S.Tonics > 0) counters.Add((ui.TonicIcon, S.Tonics > 1 ? "x" + S.Tonics : ""));
        if (World.Map.IsDungeon)
        {
            counters.Add((ui.KeyIcon, "x" + S.Keys(World.Map.Name)));
            if (S.HasBigKey(World.Map.Name)) counters.Add((ui.BigKeyIcon, ""));
        }
        int cw = 0;
        foreach (var (icon, text) in counters) cw += CounterWidth(icon, text);
        cw -= counters[^1].text.Length > 0 ? 22 : 12; // no gap after the last one
        int cy = size.Y - 22 - 30;
        var countersBox = new Rectangle(14, cy - 10, cw + 20, 50);
        float ca = HudFade(1, countersBox);
        ui.DrawPanel(sb, countersBox, new Color(30, 22, 40) * (0.55f * ca), new Color(255, 236, 200) * (0.6f * ca));
        int cx = 24;
        foreach (var (icon, text) in counters) DrawCounter(sb, icon, text, ref cx, cy, ca);

        // item slots (top right)
        int slot = 72;
        var active = S.ActiveItem;
        var owned = S.OwnedItems;
        int slots = (active != null ? 1 : 0) + (S.HasSword ? 1 : 0);
        int left = size.X - 24 - slots * slot - Math.Max(0, slots - 1) * 12;
        var slotsBox = new Rectangle(left - 16, 12, size.X - left + 4, slot + (active != null && owned.Count > 1 ? 56 : 14));
        float sa = slots > 0 ? HudFade(2, slotsBox) : 1;
        int sx = size.X - 24 - slot;
        if (active != null)
        {
            Texture2D IconOf(string it) => it == "bow" ? ui.BowIcon : it == "hookshot" ? ui.HookIcon : it == "fan" ? ui.FanIcon : it == "feather" ? ui.FeatherIcon : ui.BombIcon;
            var icon = IconOf(active);
            bool usable = active switch { "bow" => S.Arrows > 0, "bombs" => S.Bombs > 0, _ => true };
            DrawSlot(sb, new Rectangle(sx, 18, slot, slot), icon, In.Label(Btn.Item), usable, sa);
            if (owned.Count > 1)
            {
                // the next item in the swap order sits under the slot, with the swap key beside it
                var other = IconOf(owned[(owned.IndexOf(active) + 1) % owned.Count]);
                var or = new Rectangle(sx + slot - 40, 18 + slot + 8, 40, 40);
                ui.DrawPanel(sb, or, new Color(255, 246, 224, 170) * sa, new Color(60, 40, 50) * sa);
                sb.Draw(other, new Rectangle(or.X + 8, or.Y + 6, 24, 24 * other.Height / other.Width), Color.White * (0.8f * sa));
                string swap = In.Label(Btn.Swap);
                ui.Font.Draw(sb, swap, new Vector2(or.X - 12 - ui.Font.Measure(swap, 2).X, or.Y + 13), Color.White * sa, 2);
            }
            sx -= slot + 12;
        }
        if (S.HasSword) DrawSlot(sb, new Rectangle(sx, 18, slot, slot), S.HasBlade ? ui.BladeIcon : ui.SwordIcon, In.Label(Btn.Sword), true, sa);

        if (World.Map.IsDungeon) DrawMinimap(sb, size);

        // interaction prompt
        var target = World.Player.State == Player.St.Normal ? World.Player.FindInteractable() : null;
        if (target != null && _dlg == null && _overlay == Overlay.None && !TalkBlocked(target))
        {
            string label = In.Label(Btn.Interact) + ": " + target.InteractLabel;
            var m = ui.Font.Measure(label, 3);
            var r = new Rectangle((int)(size.X / 2 - m.X / 2 - 18), size.Y - 92, (int)m.X + 36, 46);
            ui.DrawPanel(sb, r, new Color(40, 30, 50, 220), new Color(255, 240, 200));
            ui.Text(sb, label, new Vector2(r.X + 18, r.Y + 13), Color.White);
        }

        // boss health
        var boss = World.All<Enemy>().FirstOrDefault(e => e is IBoss b && b.Awake && !b.Dying && World.InCurrentRoom(e.Pos)) as IBoss;
        BossNameShown = false;
        if (boss != null)
        {
            float frac = boss.HpFraction;
            int w = 520, h = 22;
            var r = new Rectangle(size.X / 2 - w / 2, size.Y - 54, w, h);
            if (_bannerTime <= 0) // the banner already names it
            {
                ui.TextCentered(sb, boss.BossName, new Vector2(size.X / 2f, r.Y - 20), new Color(255, 220, 200), 3);
                BossNameShown = true;
            }
            ui.Rect(sb, new Rectangle(r.X - 4, r.Y - 4, r.Width + 8, r.Height + 8), new Color(30, 20, 30));
            ui.Rect(sb, r, new Color(80, 40, 50));
            ui.Rect(sb, new Rectangle(r.X, r.Y, (int)(r.Width * frac), r.Height), boss.BarColour);
            ui.Rect(sb, new Rectangle(r.X, r.Y, (int)(r.Width * frac), 5), Color.White * 0.35f);
        }
    }

    /// <summary>A small map of the dungeon's rooms: visited rooms fill in as Pip explores. A dungeon with floors shows the one Pip is on, named.</summary>
    private void DrawMinimap(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var m = World.Map;
        var floor = m.FloorOf(Map.CellOf(World.Player.Pos)).Cells;
        int cols = floor.Width, rows = floor.Height;
        const int cw = 26, ch = 19, gap = 3;
        int w = cols * (cw + gap) + 14, h = rows * (ch + gap) + 14;
        var r = new Rectangle(size.X - w - 20, size.Y - h - 20, w, h);
        float a = HudFade(3, r);
        ui.DrawPanel(sb, r, new Color(30, 22, 40, 190) * a, new Color(255, 236, 200, 200) * a);
        bool bigKey = S.HasBigKey(m.Name);
        bool hasMap = S.Has("map:" + m.Name), hasCompass = S.Has("compass:" + m.Name);
        // the compass marks every chest not yet opened, hidden ones too
        var chests = hasCompass ? World.All<Chest>().Where(c => !S.Has("chest:" + c.Id)).GroupBy(c => Map.CellOf(c.Pos)).ToDictionary(g => g.Key, g => g.Count()) : null;
        var bossCell = m.BossCell;
        for (int ry = 0; ry < rows; ry++)
        for (int rx = 0; rx < cols; rx++)
        {
            var at = new Point(floor.X + rx, floor.Y + ry);
            // only cells that are real rooms (their centre tile is floor-ish)
            var c = m.RoomCentre(at);
            if (m[(int)c.X, (int)c.Y] == Tile.Void) continue;
            var cell = new Rectangle(r.X + 7 + rx * (cw + gap), r.Y + 7 + ry * (ch + gap), cw, ch);
            // a big room's cells join up across the gaps between them
            var room = m.RoomOfCell(at);
            var span = m.RoomCells(room);
            if (at.X < room.X + span.X - 1) cell.Width += gap;
            if (at.Y < room.Y + span.Y - 1) cell.Height += gap;
            bool seen = S.Has($"room:{m.Name}:{room.X},{room.Y}");
            bool here = World.CurrentRoom == room;
            bool boss = at == bossCell;
            // a dungeon with a map to find keeps its unseen rooms dark until Pip has it
            if (m.MapChest && !hasMap && !seen && !here && !(boss && bigKey)) continue;
            var col = here ? ((int)(World.Time * 3) % 2 == 0 ? new Color(250, 150, 60) : new Color(255, 200, 120))
                : seen ? new Color(200, 180, 160) : hasMap ? new Color(130, 116, 112) : new Color(80, 70, 90);
            if (!seen && !here && !hasMap && !(boss && bigKey)) col *= 0.6f;
            ui.Rect(sb, cell, col * a);
            if (boss && (seen || bigKey || hasCompass)) ui.Rect(sb, new Rectangle(cell.Center.X - 4, cell.Center.Y - 4, 8, 8), new Color(220, 50, 70) * a);
            if (chests != null && chests.TryGetValue(at, out int nc))
                for (int i = 0; i < nc; i++)
                    ui.Rect(sb, new Rectangle(cell.X + 3 + i * 6, cell.Bottom - 7, 4, 4), new Color(255, 214, 90) * a);
            // a stair in a room Pip has seen: a small pale step
            if (seen && World.Entities.Any(e => e is Stairs && Map.CellOf(e.Pos) == at))
                ui.Rect(sb, new Rectangle(cell.Center.X - 3, cell.Center.Y - 3, 6, 6), new Color(90, 120, 170) * a);
        }
        if (m.Floors.Count > 1)
        {
            var name = m.FloorOf(Map.CellOf(World.Player.Pos)).Name;
            ui.Text(sb, name, new Vector2(r.X + 2, r.Y - 28), new Color(255, 236, 200) * a, 3);
        }
    }

    private int CounterWidth(Texture2D icon, string text)
    {
        int iw = icon.Width * 30 / icon.Height + 6;
        return iw + (text.Length > 0 ? (int)_app.Ui.Font.Measure(text, 3).X + 22 : 12);
    }

    private void DrawCounter(SpriteBatch sb, Texture2D icon, string text, ref int x, int y, float a)
    {
        int ih = 30, iw = icon.Width * ih / icon.Height;
        sb.Draw(icon, new Rectangle(x, y, iw, ih), Color.White * a);
        x += iw + 6;
        if (text.Length > 0)
        {
            _app.Ui.Text(sb, text, new Vector2(x, y + 5), Color.White * a, 3);
            x += (int)_app.Ui.Font.Measure(text, 3).X + 22;
        }
        else x += 12;
    }

    private void DrawSlot(SpriteBatch sb, Rectangle r, Texture2D icon, string key, bool enabled, float a)
    {
        var ui = _app.Ui;
        ui.DrawPanel(sb, r, new Color(255, 246, 224, 220) * a, new Color(60, 40, 50) * a);
        int s = r.Width - 24;
        sb.Draw(icon, new Rectangle(r.X + 12, r.Y + 10, s, s), Color.White * ((enabled ? 1 : 0.35f) * a));
        // the key badge grows to fit longer names (SPACE, START), hanging off the slot's corner
        int tw = (int)ui.Font.Measure(key, 2).X;
        int bw = Math.Max(34, tw + 22);
        var kr = new Rectangle(r.Right + 6 - bw, r.Bottom - 26, bw, 32);
        ui.DrawPanel(sb, kr, new Color(60, 40, 70) * a, new Color(255, 240, 200) * a);
        ui.Text(sb, key, new Vector2(kr.X + (bw - tw) / 2, kr.Y + 9), Color.White * a, 2);
    }
}
