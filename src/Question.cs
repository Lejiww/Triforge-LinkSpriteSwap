using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace LinkSpriteSwap;

/// <summary>A question asked over the screen, with two answers side by side: the first changes nothing (the cursor starts on it, Back gives it).</summary>
internal sealed class Question
{
    private readonly string _title, _text;
    private readonly (string Label, Action Then)[] _answers;
    private readonly Rectangle[] _rects = new Rectangle[2];
    private int _at;

    public Question(string title, string text, (string Label, Action Then) no, (string Label, Action Then) yes) => (_title, _text, _answers) = (title, text, new[] { no, yes });

    /// <summary>True once an answer is given (and done).</summary>
    public bool Update(UiInput input)
    {
        int before = _at, given = input.Confirm ? _at : input.Back ? 0 : -1;
        if (input.Left || input.Up) _at = 0;
        if (input.Right || input.Down) _at = 1;
        if (_at != before) Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        for (int i = 0; i < 2; i++)
            if (input.Click && _rects[i].Contains(input.Mouse))
                given = i;
        if (given < 0)
            return false;
        Game.Sound.PlayEffect(given == 1 ? SoundEffect.Switch : SoundEffect.MenuCursor);
        _answers[given].Then?.Invoke();
        return true;
    }

    public void Draw(UiPainter p)
    {
        float S = p.S, bw = Math.Min(680 * S, p.Width - 60 * S), w = bw - 64 * S, bh = 48 * S;
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.72f);
        float textH = p.Wrap(_text, w, UiTextSize.Normal).Count * p.LineHeight(UiTextSize.Normal), h = 26 * S + p.LineHeight(UiTextSize.Title) + 8 * S + textH + 24 * S + bh + 28 * S;
        var box = new Rectangle((int)((p.Width - bw) / 2), (int)((p.Height - h) / 2), (int)bw, (int)h);
        p.Fill(box, new Color(22, 20, 26));
        p.Panel(box, UiTheme.Gold);
        float x = box.X + 32 * S, y = box.Y + 26 * S;
        p.Text(p.Ellipsis(_title, w, UiTextSize.Title), x, y, UiTheme.Gold, UiTextSize.Title);
        y += p.LineHeight(UiTextSize.Title) + 8 * S;
        p.Paragraph(_text, x, y, w, UiTheme.Text, UiTextSize.Normal);
        y += textH + 24 * S;
        for (int i = 0; i < 2; i++)
        {
            float each = Math.Min((w - 12 * S) / 2, p.Measure(_answers[i].Label, UiTextSize.Normal).X + 48 * S);
            _rects[i] = new Rectangle((int)x, (int)y, (int)each, (int)bh);
            SpriteScreen.Button(p, _rects[i], _answers[i].Label, i == 1 ? UiTheme.Gold : UiTheme.Dim, i == _at && !p.Touching);
            x += each + 12 * S;
        }
    }
}
