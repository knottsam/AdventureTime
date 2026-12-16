using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PipGame.Core;
using PipGame.Entities;
using PipGame.World;

namespace PipGame.Scenes;

/// <summary>The play scene's dialogue (pages, typing, questions), area and boss name banners, and toasts.</summary>
public sealed partial class PlayScene
{
    // dialogue
    private sealed class Dialogue
    {
        public string Speaker;
        public Queue<string> Pages;
        public string Current;
        public float Shown;
        public Action OnDone;
        public string[] Choices;
        public Action<int> OnChoice;
        public int Selected;
        public bool IsItem;
        public Entity Source; // the NPC, sign or chest Pip talked to, if any
    }
    private Dialogue _dlg;
    private string _bannerTitle, _bannerSub;
    private float _bannerTime;
    private float _toastTime;
    private string _toast;

    public bool HasDialogue => _dlg != null;
    public string DialogueText => _dlg?.Current;
    public string DialogueSpeaker => _dlg?.Speaker;
    public bool DialogueTyping => _dlg != null && _dlg.Shown < _dlg.Current.Length;

    /// <summary>
    /// A moment after a conversation closes when talking to the same NPC again is ignored, so mashing
    /// past the last page doesn't restart it. Anyone else can be talked to straight away.
    /// </summary>
    public float TalkCooldown;
    private Entity _lastTalkedTo;
    public bool TalkBlocked(Entity target) => TalkCooldown > 0 && target == _lastTalkedTo;

    /// <summary>Set while Pip is talking to something, so the dialogue it opens knows who it belongs to.</summary>
    public Entity Talking;

    // ------------------------------------------------------------ talking, banners and toasts (used by entities too)
    public void Say(string speaker, string[] pages, Action onDone = null)
    {
        if (pages == null || pages.Length == 0)
        {
            onDone?.Invoke();
            return;
        }
        _dlg = new Dialogue { Speaker = speaker, Pages = new Queue<string>(pages), OnDone = onDone, Source = Talking };
        NextPage();
    }

    public void Ask(string speaker, string question, string[] choices, Action<int> onChoice)
    {
        _dlg = new Dialogue { Speaker = speaker, Pages = new Queue<string>(new[] { question }), Choices = choices, OnChoice = onChoice, Source = Talking };
        NextPage();
    }

    private void NextPage()
    {
        _dlg.Current = In.Expand(_dlg.Pages.Dequeue()); // {Sword} and friends become the key or button to press
        _dlg.Shown = 0;
    }

    private int _bannerY = -1; // chosen when the banner is first drawn
    private bool _bannerLow;

    public void Banner(string title, string sub, bool low = false)
    {
        if (string.IsNullOrEmpty(title)) return;
        _bannerY = -1;
        _bannerLow = low;
        _bannerTitle = title;
        _bannerSub = sub;
        _bannerTime = 3.2f;
    }

    /// <summary>The message showing at the bottom of the screen, if any (for the tests).</summary>
    public string CurrentToast => _toastTime > 0 ? _toast : null;

    public void Toast(string text)
    {
        _toast = In.Expand(text);
        _toastTime = 2f;
    }

    private void UpdateDialogue(float dt)
    {
        var d = _dlg;
        int before = (int)d.Shown;
        d.Shown += dt * 55;
        if ((int)d.Shown != before && (int)d.Shown < d.Current.Length && (int)d.Shown % 3 == 0 && !d.IsItem) _app.Audio.Play("text", 0.5f);
        bool done = d.Shown >= d.Current.Length;

        if (done && d.Choices != null && d.Pages.Count == 0)
        {
            if (In.Pressed(Btn.Up) || In.Pressed(Btn.Left)) { d.Selected = (d.Selected + d.Choices.Length - 1) % d.Choices.Length; _app.Audio.Play("menu"); }
            if (In.Pressed(Btn.Down) || In.Pressed(Btn.Right)) { d.Selected = (d.Selected + 1) % d.Choices.Length; _app.Audio.Play("menu"); }
        }

        if (In.Pressed(Btn.Confirm) || In.Pressed(Btn.Sword) || In.Pressed(Btn.Back))
        {
            if (!done)
            {
                d.Shown = d.Current.Length;
                return;
            }
            if (d.Pages.Count > 0)
            {
                NextPage();
                _app.Audio.Play("menu");
                return;
            }
            bool back = In.Pressed(Btn.Back);
            _dlg = null;
            In.Consume();
            TalkCooldown = 0.3f;
            _lastTalkedTo = d.Source;
            Talking = d.Source; // a follow-on dialogue belongs to the same NPC
            if (d.Choices != null)
            {
                _app.Audio.Play("select");
                d.OnChoice?.Invoke(back ? d.Choices.Length - 1 : d.Selected);
            }
            else d.OnDone?.Invoke();
            Talking = null;
        }
    }

    /// <summary>
    /// Where a banner goes: the first of a few heights (a boss's name prefers low, an area's high) that
    /// covers nothing in view; failing that, the first that at least leaves Pip clear. It stays there.
    /// </summary>
    private int BannerHeight(Point size, int w, int h)
    {
        var heights = _bannerLow ? new[] { 440, 300, 120 } : new[] { 120, 440, 300 };
        Rectangle At(int y) => new(size.X / 2 - w / 2, y, w, h);
        foreach (var y in heights)
            if (!_hudCovers.Any(c => c.Intersects(At(y)))) return y;
        foreach (var y in heights)
            if (_hudCovers.Count == 0 || !_hudCovers[0].Intersects(At(y))) return y;
        return heights[0];
    }

    private void DrawBanner(SpriteBatch sb, Point size)
    {
        float a = MathHelper.Clamp(MathF.Min(_bannerTime, 3.2f - _bannerTime) * 2.5f, 0, 1);
        var ui = _app.Ui;
        var m = ui.Font.Measure(_bannerTitle, 5);
        int w = (int)m.X + 80;
        int h = string.IsNullOrEmpty(_bannerSub) ? 70 : 104;
        if (_bannerY < 0) _bannerY = BannerHeight(size, w, h);
        var r = new Rectangle(size.X / 2 - w / 2, _bannerY, w, h);
        BannerArea = r;
        ui.DrawPanel(sb, r, new Color(40, 30, 50) * (0.85f * a), new Color(255, 230, 170) * a);
        ui.Font.DrawCentered(sb, _bannerTitle, new Vector2(size.X / 2f, r.Y + 38), new Color(255, 236, 190) * a, 5);
        if (!string.IsNullOrEmpty(_bannerSub))
            ui.Font.DrawCentered(sb, _bannerSub, new Vector2(size.X / 2f, r.Y + 78), Color.White * a, 2);
    }

    private void DrawToast(SpriteBatch sb, Point size)
    {
        float a = MathHelper.Clamp(_toastTime * 3, 0, 1);
        var ui = _app.Ui;
        var m = ui.Font.Measure(_toast, 3);
        var r = new Rectangle((int)(size.X / 2 - m.X / 2 - 20), 130, (int)m.X + 40, 48);
        ui.DrawPanel(sb, r, new Color(40, 30, 50) * (0.85f * a), new Color(140, 230, 150) * a);
        ui.Text(sb, _toast, new Vector2(r.X + 20, r.Y + 14), Color.White * a);
    }

    private void DrawDialogue(SpriteBatch sb, Point size)
    {
        var ui = _app.Ui;
        var d = _dlg;
        int w = Math.Min(1000, size.X - 80), h = 200;
        var r = new Rectangle(size.X / 2 - w / 2, size.Y - h - 30, w, h);
        ui.DrawPanel(sb, r);
        if (!string.IsNullOrEmpty(d.Speaker))
        {
            var nm = ui.Font.Measure(d.Speaker, 3);
            var nr = new Rectangle(r.X + 24, r.Y - 26, (int)nm.X + 36, 46);
            ui.DrawPanel(sb, nr, new Color(240, 128, 46), new Color(60, 40, 50));
            ui.Text(sb, d.Speaker, new Vector2(nr.X + 18, nr.Y + 13), Color.White);
        }
        var text = ui.Font.Wrap(d.Current, 3, w - 70);
        // wrapping only swaps spaces for line breaks, so the typed count maps straight across
        ui.Font.Draw(sb, text, new Vector2(r.X + 34, r.Y + 34), new Color(60, 40, 50), 3, false, maxChars: (int)d.Shown);

        bool done = d.Shown >= d.Current.Length;
        if (done && d.Choices != null && d.Pages.Count == 0)
        {
            for (int i = 0; i < d.Choices.Length; i++)
            {
                int step = Math.Min(320, (w - 100) / d.Choices.Length); // up to four answers fit on one line
                var pos = new Vector2(r.X + 70 + i * step, r.Bottom - 56);
                if (i == d.Selected) ui.Text(sb, ">", pos - new Vector2(28, 0), new Color(240, 128, 46));
                ui.Font.Draw(sb, d.Choices[i], pos, i == d.Selected ? new Color(240, 128, 46) : new Color(60, 40, 50), 3, false);
            }
        }
        else if (done)
        {
            // say which button moves things on, and whether there's more to come
            string hint = In.Label(Btn.Interact) + ": " + (d.Pages.Count > 0 ? "Next" : "Close");
            float bob = MathF.Sin(World.Time * 5) * 2;
            var m = ui.Font.Measure(hint, 2);
            ui.Font.Draw(sb, hint, new Vector2(r.Right - 34 - m.X, r.Bottom - 34 + bob), new Color(240, 128, 46), 2, false);
        }
    }
}
