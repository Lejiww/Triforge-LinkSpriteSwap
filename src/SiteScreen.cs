using Triforge.Api;
using Triforge.Presentation.Ui;

namespace LinkSpriteSwap;

/// <summary>
/// The sprites of alttpr.com, by name, once the player has allowed the game to ask the site for them; the one Link wears is kept with
/// the local ones. L / R: the letter before, the next one. Y: the site is asked no more.
/// </summary>
internal sealed class SiteScreen : SpriteScreen
{
    private IReadOnlyList<Row> _rows = Array.Empty<Row>();

    public SiteScreen(LinkSpriteSwapMod mod) : base(mod)
    {
        if (mod.AsksTheSite)
            SiteSprites.AskAgain();
        else
            Ask(new Question("Go on the Internet?", "To show the sprites of alttpr.com, the game asks it for their list, as your browser does when you open its page, then the site that keeps "
                + "their files for those you look at. Nothing about you or your saves is sent. You can stop this whenever you like, on this page.",
                ("Not now", Close), ("Allow", () =>
                {
                    mod.AsksTheSite = true;
                    SiteSprites.AskAgain();
                })));
    }

    protected override string Title => "alttpr.com";
    protected override IReadOnlyList<Row> Rows => _rows;

    private bool NoList => TheMod.AsksTheSite && _rows.Count == 0 && SiteSprites.All.IsFaulted;
    private LinkSpriteSwapMod.Choice Kept(Row row) => row?.Site is { } site ? TheMod.Of(site.FileName) : null;
    private static bool Failed(Row row) => SiteSprites.Look(row.Site, ask: false) is { IsFaulted: true };

    protected override void Frame()
    {
        if (_rows.Count == 0 && TheMod.AsksTheSite && SiteSprites.All is { IsCompletedSuccessfully: true } all)
        {
            _rows = all.Result.Select(s => new Row(s.Name, s.Author, Site: s)).ToList();
            TheMod.Log($"{_rows.Count} sprites of alttpr.com");
        }
        // (one is fetched once the cursor rests on it, not all those it passes over)
        if (Current is { } row && Kept(row) == null && Age - StillSince > 0.35 && SiteSprites.Look(row.Site, ask: false) == null)
            SiteSprites.Look(row.Site, ask: true);
    }

    protected override LinkSprite Look(Row row) => Kept(row)?.Sprite
        ?? (SiteSprites.Look(row.Site, ask: false) is { IsCompletedSuccessfully: true } seen ? seen.Result : null);

    protected override (string, bool) About(Row row) => Kept(row) == null && Failed(row)
        ? (SiteSprites.Look(row.Site, ask: false).Exception.InnerException?.Message ?? "It could not be fetched.", true)
        : (row.Site.Tags.Length > 0 ? $"From alttpr.com: {row.Site.Tags}." : "From alttpr.com.", false);

    protected override (string, bool) Empty => !TheMod.AsksTheSite ? ("", false)
        : NoList ? (SiteSprites.All.Exception.InnerException?.Message ?? "alttpr.com did not answer.", true) : ("Asking alttpr.com for its sprites…", false);

    protected override MainButton Main(Row row) => row == null ? NoList ? new("Try again", UiTheme.Gold, "Try again") : null
        : Worn(Kept(row)) ? new("In use", UiTheme.Ok) : Look(row) != null ? new("Use this sprite", UiTheme.Gold)
        : Failed(row) ? new("Try again", UiTheme.Gold, "Try again") : new("On its way…", UiTheme.Dim);

    protected override IEnumerable<SideButton> SideButtons => TheMod.AsksTheSite
        ? new[] { new SideButton("PageUp", "Stop using the Internet", UiTheme.Dim, Stop) } : Array.Empty<SideButton>();

    protected override void Press(Row row)
    {
        if (row == null)
        {
            if (NoList)
                SiteSprites.AskAgain();
            return;
        }
        if (Kept(row) is not { } mine)
        {
            var look = SiteSprites.Look(row.Site, ask: true);
            if (!look.IsCompletedSuccessfully)
                return;   // (it is on its way, asked again if it could not be had)
            mine = Keep(row.Site.FileName, SiteSprites.Bytes(row.Site));
        }
        if (mine != null)
            Wear(mine);
    }

    private void Stop() => Ask(new Question("Stop using the Internet?", "The game asks alttpr.com for nothing more, until you allow it again here. The sprites you already took stay in the local ones.",
        ("Go on", null), ("Stop", () =>
        {
            TheMod.AsksTheSite = false;
            Close();
        })));

    // ---- by letters: what begins by a figure or a sign comes first, under one name
    private static string Letter(Row row) => char.ToUpperInvariant(row.Name[0]) is >= 'A' and <= 'Z' and var letter ? letter.ToString() : "0 - 9";

    protected override string Head => Current is { } row ? Letter(row) : null;

    protected override void Turn(int way)
    {
        string here = Letter(Current);
        int n = _rows.Count, line = Cursor;
        do line = (line + way + n) % n; while (Letter(_rows[line]) == here && line != Cursor);
        string there = Letter(_rows[line]);
        while (way < 0 && line > 0 && Letter(_rows[line - 1]) == there)   // (the first of that letter)
            line--;
        Move(line, toTop: true);
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
    }
}
