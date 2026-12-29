using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace LinkSpriteSwap;

/// <summary>A line of a list: a sprite (of this device, of the site), a title over the lines that follow, or something to do.</summary>
internal sealed record Row(string Name, string Author = "", LinkSpriteSwapMod.Choice Mine = null, SiteSprite Site = null, bool IsTitle = false)
{
    public bool IsSprite => Mine != null || Site != null;
}

/// <summary>The button of the line under the cursor: its words, its color, what the help of its key says.</summary>
internal sealed record MainButton(string Label, Color Color, string Help = "Use");

/// <summary>Another button: the key that presses it, its words, what it does. With a mouse, the one of the line under the cursor
/// (<paramref name="OfTheLine"/>) stands beside the main one; for the others, the help of their key is the button.</summary>
internal sealed record SideButton(string Key, string Label, Color Color, Action Press, bool OfTheLine = false);

/// <summary>
/// A list of sprites, in HD: on the right the one under the cursor, large, walking and swinging, its four mails under it, its name, its
/// author, and the button to use it. Up / down: choose. Left / right: a page. A / Enter / a click on the chosen line: use it.
/// B / Escape: back. On a phone, for the fingers: everything bigger, the list under the finger, the buttons along the
/// bottom, across from Back. <see cref="LocalScreen"/> and <see cref="SiteScreen"/> say what is in the list.
/// </summary>
internal abstract class SpriteScreen : ModHdScreen
{
    protected readonly LinkSpriteSwapMod TheMod;
    private readonly List<(int Line, Rectangle Rect)> _drawn = new();
    private readonly List<(Rectangle Rect, Action Press)> _buttons = new();
    private readonly Rectangle[] _mails = new Rectangle[4];
    private Question _question;
    private Rectangle _list, _animLeft, _animRight;
    private float _top, _visible = 12, _rowH = 1;   // the first line shown, how many are (whole ones, but under a finger), their height
    private int _cursor, _anim, _pose, _poseTime, _mail, _clock, _stepped;
    private bool _animLocked;

    protected SpriteScreen(LinkSpriteSwapMod mod) => TheMod = mod;

    public override bool MadeForTouch => true;

    // ---- what each list says ---------------------------------------------------------------------------------------------
    protected abstract string Title { get; }
    protected abstract IReadOnlyList<Row> Rows { get; }
    /// <summary>The sprite of a line as the game draws it, null: not there yet, or the line is none.</summary>
    protected abstract LinkSprite Look(Row row);
    /// <summary>What is said of a line under its name; an error is shown as one.</summary>
    protected abstract (string Text, bool IsError) About(Row row);
    /// <summary>The button of a line (null: the list is empty), null: there is nothing to press.</summary>
    protected abstract MainButton Main(Row row);
    protected abstract void Press(Row row);
    protected virtual IEnumerable<SideButton> SideButtons => Enumerable.Empty<SideButton>();
    /// <summary>What an empty list says.</summary>
    protected virtual (string Text, bool IsError) Empty => ("", false);
    /// <summary>What stands over the list between two arrows (L / R, a sweep of the finger: <see cref="Turn"/>), null: nothing.</summary>
    protected virtual string Head => null;
    protected virtual void Turn(int way) { }
    protected virtual void Frame() { }

    // ---- the line under the cursor ---------------------------------------------------------------------------------------
    protected int Cursor => Math.Clamp(_cursor, 0, Math.Max(0, Rows.Count - 1));
    protected Row Current => Rows.Count > 0 ? Rows[Cursor] : null;
    /// <summary>Since when the cursor is where it is.</summary>
    protected double StillSince { get; private set; }
    /// <summary>What went wrong with the line under the cursor, null: nothing.</summary>
    protected string Problem { get; set; }

    protected static bool Worn(LinkSpriteSwapMod.Choice c) => c != null && c.Sprite == (Game.Graphics.Link.Current ?? Game.Graphics.Link.Original);

    protected void Ask(Question question) => _question = question;

    /// <summary>Puts the cursor on a line (a title: on the next one that way), brought to the top of the list or just into view.</summary>
    protected void Move(int line, int way = 1, bool toTop = false)
    {
        int n = Rows.Count;
        if (n == 0)
            return;
        line = (line % n + n) % n;
        for (int i = 0; i < n && Rows[line].IsTitle; i++)
            line = (line + way + n) % n;
        int first = line > 0 && Rows[line - 1].IsTitle ? line - 1 : line;   // (its title is seen with it)
        if (first < _top) _top = first;
        if (line >= _top + _visible) _top = line - _visible + 1;
        if (toTop) _top = first;
        if (line == _cursor)
            return;
        (_cursor, StillSince, Problem) = (line, Age, null);
    }

    private void SetAnim(int a)
    {
        int m = LinkPoses.All.Length;
        _anim = (a % m + m) % m;
        _pose = _poseTime = 0;
        _animLocked = true;
    }

    // ---- what the player does --------------------------------------------------------------------------------------------
    protected LinkSpriteSwapMod.Choice Keep(string name, byte[] file)
    {
        try
        {
            Problem = null;
            return TheMod.Add(name, file);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Problem = ex.Message;
            Game.Sound.PlayEffect(SoundEffect.Error);
            return null;
        }
    }

    protected void Wear(LinkSpriteSwapMod.Choice sprite)
    {
        TheMod.Choose(sprite);
        Game.Sound.PlayEffect(SoundEffect.Switch);
    }

    public override void Update(UiInput input)
    {
        if (_question != null)
        {
            var asked = _question;
            if (asked.Update(input) && _question == asked)
                _question = null;
            return;
        }
        Frame();
        int n = Rows.Count, page = Math.Max(1, (int)_visible);
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Up) Move(Cursor - 1, -1);
        if (input.Down) Move(Cursor + 1);
        if (input.Left) Move(Math.Max(0, Cursor - page));
        if (input.Right) Move(Math.Min(Math.Max(0, n - 1), Cursor + page));
        if (Head != null && (input.PrevTab ? -1 : input.NextTab ? 1 : -input.Swipe) is not 0 and var way) Turn(way);
        if (input.Confirm) Press(Current);
        string key = input.PageUp ? "PageUp" : input.PageDown ? "PageDown" : null;
        if (key != null) SideButtons.FirstOrDefault(b => b.Key == key)?.Press();

        // Mouse and fingers: the list scrolls, a line selects (again: uses it), the arrows, the mails, the buttons.
        if (input.Wheel != 0 || input.Drag != 0)
            _top = Math.Clamp(_top - input.Wheel * 3 - input.Drag / _rowH, 0, Math.Max(0, n - _visible));
        if (input.Click)
            Clicked(input.Mouse);

        // The poses at the game's pace, 60 steps a second whatever the screen's pictures (Vaskie's, 144 a second: Link ran); behind,
        // six steps at most are made up. Every few seconds the next animation, unless one was picked.
        int now = (int)(Age * 60);
        _stepped = Math.Clamp(_stepped, now - 6, now);
        for (; _stepped < now; _stepped++)
            StepPose();
    }

    private void StepPose()
    {
        var poses = LinkPoses.All[_anim].Poses;
        if (++_poseTime >= poses[_pose].Frames)
        {
            _poseTime = 0;
            _pose = (_pose + 1) % poses.Length;
        }
        if (!_animLocked && ++_clock % 150 == 0)
        {
            _anim = (_anim + 1) % LinkPoses.All.Length;
            _pose = _poseTime = 0;
        }
    }

    private void Clicked(Point at)
    {
        foreach (var (rect, press) in _buttons)
            if (rect.Contains(at))
            {
                press();
                return;
            }
        foreach (var (line, rect) in _drawn)
            if (rect.Contains(at) && _list.Contains(at))
            {
                if (line == Cursor) Press(Current); else Move(line);
                return;
            }
        if (Current?.IsSprite != true)
            return;
        if (_animLeft.Contains(at)) SetAnim(_anim - 1);
        if (_animRight.Contains(at)) SetAnim(_anim + 1);
        for (int m = 0; m < 4; m++)
            if (_mails[m].Contains(at)) _mail = m;
    }

    // ---- drawing ---------------------------------------------------------------------------------------------------------
    internal static void Button(UiPainter p, Rectangle r, string label, Color color, bool on = false)
    {
        p.Fill(r, color * 0.22f);
        p.Frame(r, color, 1);
        if (on)
            p.Ringed(r);
        float w = p.Measure(label, UiTextSize.Normal).X, zoom = Math.Min(1, (r.Width - 16 * p.S) / Math.Max(1, w));
        p.Text(label, r.Center.X - w * zoom / 2, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal) * zoom) / 2, color == UiTheme.Dim ? UiTheme.Text : color, UiTextSize.Normal, zoom);
    }

    // a button that can be clicked or tapped
    private void Pressed(UiPainter p, Rectangle r, string label, Color color, Action press)
    {
        Button(p, r, label, color);
        _buttons.Add((r, press));
    }

    public override void Draw(UiPainter p)
    {
        _buttons.Clear();
        float S = p.S, M = 44 * S;
        bool phone = p.Height < 620 * S;   // (low for the size of its letters)
        p.Background();
        p.Glow(new Vector2(p.Width * 0.72f, p.Height * 0.4f), 420 * S, 300 * S, new Color(80, 200, 230) * 0.12f);
        float x = M + p.Logo(M, phone ? 9 * S : 22 * S, phone ? 40 * S : 46 * S) + 22 * S, ty = phone ? 10 * S : 26 * S;
        x += p.Text(TheMod.Name + "  ›  ", x, ty, UiTheme.Dim, UiTextSize.Title);
        p.Text(Title, x, ty, UiTheme.Text, UiTextSize.Title);
        if (Current?.IsSprite == true)
            p.TextRight($"{Rows.Take(Cursor + 1).Count(r => r.IsSprite)} / {Rows.Count(r => r.IsSprite)}", p.Width - M, phone ? 22 * S : 40 * S, UiTheme.Dim, UiTextSize.Small);

        float top = (phone ? 58 : 100) * S, bottom = p.Height - 64 * S;
        var list = new Rectangle((int)M, (int)top, (int)((p.Width - 2 * M) * 0.42f), (int)(bottom - top));
        var view = new Rectangle(list.Right + (int)(24 * S), (int)top, (int)(p.Width - M - list.Right - 24 * S), (int)(bottom - top));
        p.Panel(list);
        p.Panel(view, UiTheme.Gold);
        DrawList(p, list, phone);
        if (Current != null)
            DrawView(p, view, phone);
        if (phone && p.Touching)
        {
            // along the bottom, from the right, across from Back
            float right = p.Width - M, h = 46 * S, y = p.Height - 55 * S;
            void Bottom(string label, Color color, Action press)
            {
                float w = p.Measure(label, UiTextSize.Normal).X + 48 * S;
                Pressed(p, new Rectangle((int)(right - w), (int)y, (int)w, (int)h), label, color, press);
                right -= w + 12 * S;
            }
            if (Main(Current) is { } main)
                Bottom(main.Label, main.Color, () => Press(Current));
            foreach (var side in SideButtons)
                Bottom(side.Label, side.Color, side.Press);
        }
        DrawKeys(p, M);
        _question?.Draw(p);
    }

    private void DrawList(UiPainter p, Rectangle list, bool phone)
    {
        float S = p.S, pad = 10 * S, barH = (p.Touching ? 46 : 38) * S, headH = 0;
        if (Head is { } head)
        {
            headH = barH;
            p.Fill(new Rectangle(list.X, list.Y, list.Width, (int)headH), UiTheme.BarBack);
            p.Fill(new Rectangle(list.X, list.Y + (int)(headH - S), list.Width, Math.Max(1, (int)S)), UiTheme.PanelLine);
            p.TextCentered(head, list.Center.X, list.Y + (headH - p.LineHeight(UiTextSize.Normal)) / 2, UiTheme.Gold);
            p.Arrow(new Vector2(list.X + 24 * S, list.Y + headH / 2), -1, 12 * S, UiTheme.Gold);
            p.Arrow(new Vector2(list.Right - 24 * S, list.Y + headH / 2), 1, 12 * S, UiTheme.Gold);
            _buttons.Add((new Rectangle(list.X, list.Y, list.Width / 2, (int)headH), () => Turn(-1)));
            _buttons.Add((new Rectangle(list.Center.X, list.Y, list.Width / 2, (int)headH), () => Turn(1)));
        }
        // (a tall phone: the other buttons at the foot of the list; a wide one has them along the bottom)
        var sides = phone || !p.Touching ? new() : SideButtons.ToList();
        float foot = sides.Count > 0 ? barH + pad : 0, left = list.X + pad;
        foreach (var side in sides)
        {
            float w = Math.Min((list.Width - (sides.Count + 1) * pad) / sides.Count, p.Measure(side.Label, UiTextSize.Normal).X + 56 * S);
            Pressed(p, new Rectangle((int)left, (int)(list.Bottom - foot), (int)w, (int)barH), side.Label, side.Color, side.Press);
            left += w + pad;
        }

        float rowH = _rowH = (phone ? 48 : 40) * S;
        _list = new Rectangle(list.X, (int)(list.Y + headH + pad), list.Width, (int)(list.Height - headH - 2 * pad - foot));
        _visible = Math.Max(1, p.Touching ? _list.Height / rowH : (int)(_list.Height / rowH));
        float first = _top = Math.Clamp(p.Touching ? _top : MathF.Ceiling(_top), 0, Math.Max(0, Rows.Count - _visible));
        _drawn.Clear();
        if (Rows.Count == 0)
        {
            var (said, isError) = Empty;
            float y = _list.Y + 12 * S;
            y += p.Paragraph(said, _list.X + 22 * S, y, _list.Width - 44 * S, isError ? UiTheme.Bad : UiTheme.Dim, UiTextSize.Normal) + 20 * S;
            if (!phone && Main(null) is { } main)
                Pressed(p, new Rectangle((int)(_list.X + 22 * S), (int)y, (int)(p.Measure(main.Label, UiTextSize.Normal).X + 56 * S), (int)((p.Touching ? 48 : 42) * S)), main.Label, main.Color, () => Press(null));
            return;
        }
        if (p.Touching)
            p.Clip(_list);
        for (int i = (int)first; i < first + _visible && i < Rows.Count; i++)
            DrawRow(p, i, new Rectangle(list.X + (int)pad, (int)(_list.Y + (i - first) * rowH), list.Width - (int)(2 * pad + 12 * S), (int)(rowH - 4 * S)));
        if (p.Touching)
            p.Clip(null);
        if (Rows.Count > _visible)
        {
            float thumbH = Math.Max(24 * S, _list.Height * _visible / Rows.Count), thumbY = _list.Y + (_list.Height - thumbH) * first / Math.Max(1, Rows.Count - _visible);
            p.Fill(new Rectangle(list.Right - (int)(12 * S), _list.Y, (int)(4 * S), _list.Height), UiTheme.BarBack);
            p.Fill(new Rectangle(list.Right - (int)(12 * S), (int)thumbY, (int)(4 * S), (int)thumbH), UiTheme.Gold * 0.8f);
        }
    }

    private void DrawRow(UiPainter p, int line, Rectangle r)
    {
        float S = p.S;
        var row = Rows[line];
        if (row.IsTitle)
        {
            p.Text(row.Name, r.X + 4 * S, r.Bottom - p.LineHeight(UiTextSize.Small) - 5 * S, UiTheme.Dim, UiTextSize.Small);
            p.Fill(new Rectangle(r.X, r.Bottom - Math.Max(1, (int)S), r.Width, Math.Max(1, (int)S)), UiTheme.PanelLine);
            return;
        }
        _drawn.Add((line, r));
        bool on = line == Cursor;
        if (on)
        {
            p.Fill(r, UiTheme.Selection);
            p.Fill(new Rectangle(r.X, r.Y, (int)(3 * S), r.Height), UiTheme.Gold);
        }
        float x = r.X + 16 * S, y = r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2;
        if (!row.IsSprite)
        {
            Plus(p, new Vector2(x + 7 * S, r.Center.Y), 7 * S, UiTheme.Gold);
            x += 26 * S;
        }
        float nameW = p.Text(p.Ellipsis(row.Name, r.Width * (row.Author.Length != 0 ? 0.62f : 0.85f), UiTextSize.Normal), x, y, on || !row.IsSprite ? UiTheme.Gold : UiTheme.Text);
        if (row.Author.Length != 0)
            p.Text(p.Ellipsis(row.Author, r.Width - nameW - 70 * S, UiTextSize.Small), x + 12 * S + nameW, y + 3 * S, UiTheme.Faint, UiTextSize.Small);
        if (Worn(row.Mine ?? (row.Site is { } site ? TheMod.Of(site.FileName) : null)))
            p.Check(new Vector2(r.Right - 16 * S, r.Center.Y), 9 * S, UiTheme.Ok);
    }

    private static void Plus(UiPainter p, Vector2 at, float size, Color color)
    {
        p.Line(at - new Vector2(size, 0), at + new Vector2(size, 0), Math.Max(2, size * 0.3f), color);
        p.Line(at - new Vector2(0, size), at + new Vector2(0, size), Math.Max(2, size * 0.3f), color);
    }

    // Link large on a lit floor, the animation's name and the four mails under him; his name, his author and the button beside him.
    private void DrawView(UiPainter p, Rectangle view, bool phone)
    {
        float S = p.S;
        var row = Current;
        float size = LinkPoses.Size * MathF.Max(1, MathF.Floor(Math.Min(view.Width * 0.42f, view.Height * 0.5f) / LinkPoses.Size));   // whole pixels
        float px = view.X + (phone ? 24 : 40) * S, py = view.Y + (phone ? 20 : 30) * S, cy = py + size;
        var square = new Rectangle((int)px, (int)py, (int)size, (int)size);
        if (row.IsSprite)
            cy = DrawLink(p, square, Look(row), phone);
        else
        {
            p.Fill(square, UiTheme.BarBack);
            p.Frame(square, UiTheme.PanelLine, Math.Max(1, (int)(2 * S)));
            Plus(p, square.Center.ToVector2(), size * 0.18f, UiTheme.Gold);
        }

        // right of the preview, or under it in a narrow window
        float tx = px + size + (phone ? 28 : 40) * S, tw = view.Right - tx - 30 * S, ty = py;
        if (tw < 220 * S)
        {
            tx = px;
            tw = view.Width - 70 * S;
            ty = cy + 20 * S;
        }
        p.Text(p.Ellipsis(row.Name, tw, UiTextSize.Title), tx, ty, UiTheme.Gold, UiTextSize.Title);
        ty += p.LineHeight(UiTextSize.Title);
        if (row.Author.Length != 0)
        {
            p.Text(p.Ellipsis("by " + row.Author, tw, UiTextSize.Normal), tx, ty, UiTheme.Dim);
            ty += p.LineHeight(UiTextSize.Normal);
        }
        ty += 10 * S;
        var (about, isError) = Problem != null ? (Problem, true) : About(row);
        int lines = phone ? Math.Max(1, (int)((view.Bottom - 14 * S - ty) / p.LineHeight(UiTextSize.Normal))) : 6;
        ty += p.Paragraph(about, tx, ty, tw, isError ? UiTheme.Bad : UiTheme.Text, UiTextSize.Normal, lines) + 24 * S;
        if (phone)
            return;   // (its button is along the bottom; with a controller, the help of its buttons there)
        void Beside(string label, Color color, Action press)
        {
            var r = new Rectangle((int)tx, (int)ty, (int)Math.Min(tw, p.Measure(label, UiTextSize.Normal).X + 56 * S), (int)((p.Touching ? 48 : 42) * S));
            Pressed(p, r, label, color, press);
            ty = r.Bottom + 10 * S;
        }
        if (Main(row) is { } main)
            Beside(main.Label, main.Color, () => Press(row));
        if (!p.Touching)
            foreach (var side in SideButtons.Where(b => b.OfTheLine))
                Beside(side.Label, side.Color, side.Press);
    }

    // (what is under him ends where it returns)
    private float DrawLink(UiPainter p, Rectangle square, LinkSprite sprite, bool phone)
    {
        float S = p.S, px = square.X, size = square.Width;
        var anim = LinkPoses.All[_anim];
        p.Fill(new Rectangle(square.X - 6, square.Y - 6, square.Width + 12, square.Height + 12), new Color(40, 72, 48));
        p.Fill(square, new Color(96, 144, 96));
        if (sprite != null)
            p.Pixels(LinkPoses.Size, LinkPoses.Size, LinkPoses.Render(sprite, anim.Poses[_pose], _mail, anim.Mirror), square);

        float cy = square.Bottom + (phone ? 12 : 20) * S, lineH = (p.Touching ? 44 : 30) * S, arrowW = (p.Touching ? 44 : 28) * S;
        _animLeft = new Rectangle((int)px, (int)cy, (int)arrowW, (int)lineH);
        _animRight = new Rectangle((int)(px + size - arrowW), (int)cy, (int)arrowW, (int)lineH);
        // (the arrows at the picture's edges, the name in what is left between them)
        p.Arrow(new Vector2(px + 8 * S, _animLeft.Center.Y), -1, 12 * S, UiTheme.Gold);
        p.Arrow(new Vector2(px + size - 8 * S, _animRight.Center.Y), 1, 12 * S, UiTheme.Gold);
        float wide = p.Measure(anim.Name, UiTextSize.Normal).X, zoom = Math.Min(1, (size - 40 * S) / wide);
        p.Text(anim.Name, px + (size - wide * zoom) / 2, cy + (lineH - p.LineHeight(UiTextSize.Normal) * zoom) / 2, UiTheme.Text, UiTextSize.Normal, zoom);
        cy += lineH + (phone ? 6 : 12) * S;
        const int w = LinkPoses.CloseWidth, h = LinkPoses.CloseHeight;
        float gap = 8 * S, k = MathF.Max(1, MathF.Floor((size - 3 * gap) / 4 / w)), each = (size - 3 * gap) / 4;
        for (int m = 0; m < 4; m++)
        {
            var r = _mails[m] = new Rectangle((int)(px + m * (each + gap)), (int)cy, (int)each, (int)(h * k));
            p.Fill(r, new Color(96, 144, 96) * (m == _mail ? 1 : 0.55f));
            if (sprite != null)
                p.Pixels(w, h, LinkPoses.Close(LinkPoses.Render(sprite, anim.Poses[_pose], m, anim.Mirror)), new Rectangle((int)(r.Center.X - w * k / 2), r.Y, (int)(w * k), (int)(h * k)));
            p.Frame(r, m == _mail ? UiTheme.Gold : UiTheme.PanelLine, Math.Max(1, (int)(2 * S)));
        }
        return cy + h * k;
    }

    private void DrawKeys(UiPainter p, float x)
    {
        if (p.Touching)
            return;
        var keys = new List<(string[] Keys, string What)>();
        if (Rows.Count > 0) keys.AddRange(new[] { (new[] { "UpDown" }, "Choose"), (new[] { "LeftRight" }, "Page") });
        if (Head != null) keys.Add((new[] { "PrevTab", "NextTab" }, "Letter"));
        if (Main(Current) is { } main) keys.Add((new[] { "Confirm" }, main.Help));
        keys.AddRange(SideButtons.Select(b => (new[] { b.Key }, b.Label)));
        keys.Add((new[] { "Back" }, "Back"));
        float S = p.S, y = p.Height - 42 * S;
        foreach (var (glyphs, what) in keys)
        {
            float from = x;
            foreach (var g in glyphs)
                x += p.Glyph(g, x, y) + 5 * S;
            bool on = glyphs.Length == 1 && p.HintArea(glyphs[0], from, y, x + 3 * S + p.Measure(what, UiTextSize.Small).X - from);
            x += 3 * S + p.Text(what, x + 3 * S, y, on ? UiTheme.Text : UiTheme.Dim, UiTextSize.Small) + 24 * S;
        }
    }
}
