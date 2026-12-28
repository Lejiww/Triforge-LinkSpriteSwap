using Triforge.Api;
using Triforge.Presentation.Ui;

namespace LinkSpriteSwap;

/// <summary>
/// The sprites on this device: those of the mod, then the player's (their files, and those of alttpr.com once worn), under a line that
/// adds one. X: add a file. Y: delete one of the player's (asked first).
/// </summary>
internal sealed class LocalScreen : SpriteScreen
{
    private static readonly Row s_add = new("Add a sprite file…");
    private IReadOnlyList<Row> _rows;

    public LocalScreen(LinkSpriteSwapMod mod) : base(mod)
    {
        Fill();
        GoTo(mod.Choices.Find(Worn));
    }

    protected override string Title => "Local sprites";
    protected override IReadOnlyList<Row> Rows => _rows;

    private void Fill()
    {
        static Row Line(LinkSpriteSwapMod.Choice c) => new(c.Sprite.Name, c.Sprite.Author, c);
        _rows = new Row[] { new("From the mod", IsTitle: true) }.Concat(TheMod.Choices.Where(c => !c.IsFile).Select(Line))
            .Concat(new[] { new Row("Added by you", IsTitle: true), s_add }).Concat(TheMod.Choices.Where(c => c.IsFile).Select(Line)).ToList();
    }

    private void GoTo(LinkSpriteSwapMod.Choice c) => Move(Math.Max(0, _rows.ToList().FindIndex(r => r.Mine != null && r.Mine == c)));

    protected override LinkSprite Look(Row row) => row.Mine?.Sprite;

    protected override (string, bool) About(Row row) => (row.Mine?.Sprite.Description
        ?? "A Link sprite of this device, in a .zspr file. A copy of it is kept with the others here, and Link wears it at once.", false);

    protected override MainButton Main(Row row) => row == s_add ? new("Choose a file…", UiTheme.Gold, "Choose a file")
        : Worn(row.Mine) ? new("In use", UiTheme.Ok) : new("Use this sprite", UiTheme.Gold);

    protected override IEnumerable<SideButton> SideButtons
    {
        get
        {
            if (Current != s_add)
                yield return new("PageDown", "Add a file", UiTheme.Dim, AddFile);
            if (Current?.Mine is { IsFile: true } mine)
                yield return new("PageUp", "Delete", UiTheme.Bad, () => Delete(mine), OfTheLine: true);
        }
    }

    protected override void Press(Row row)
    {
        if (row.Mine != null)
            Wear(row.Mine);
        else
            AddFile();
    }

    private void AddFile() => Game.Ui.Files.Choose("Choose a Link sprite", new[] { ".zspr" }, (name, bytes) =>
    {
        if (Keep(name, bytes) is not { } mine)
            return;
        Fill();
        GoTo(mine);
        Wear(mine);
    });

    private void Delete(LinkSpriteSwapMod.Choice sprite) => Ask(new Question("Delete this sprite?", $"{sprite.Sprite.Name} is taken out of your sprites, and its file deleted.",
        ("Keep it", null), ("Delete", () =>
        {
            try
            {
                TheMod.Remove(sprite);
                Fill();
                Move(Cursor);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Problem = ex.Message;
            }
        })));
}
