using Triforge.Api;

namespace LinkSpriteSwap;

/// <summary>
/// Changes Link's look. The choices: the game's own Link, a few recolors made from it, and every .zspr file in
/// the mod's Sprites folder (the Link sprites of the randomizer community), each with an optional description
/// in a .txt file of the same name. The mod's page (Options, Mods) opens the two places they are chosen in, with an animated preview:
/// those of this device (<see cref="LocalScreen"/>) and those of alttpr.com (<see cref="SiteScreen"/>). Each game file keeps
/// its own sprite (shown on the file select); a new one begins with the sprite chosen last, or with the game's Link (a line of the
/// options' Game file page).
/// </summary>
public sealed class LinkSpriteSwapMod : Mod
{
    public override string Id => "LinkSpriteSwap";
    public override string Name => "Link sprite swap";
    public override Version Version => new(1, 3, 1);
    public override string Author => "Triforge";
    public override string Description => "Changes the look of Link: choose among the sprites of alttpr.com, or add your own .zspr files.";
    public override string Website => "https://github.com/Lejiww/Triforge-LinkSpriteSwap";

    /// <summary>The sprites to choose from, the game's own Link first.</summary>
    internal readonly List<Choice> Choices = new();

    internal sealed record Choice(string Key, LinkSprite Sprite)
    {
        /// <summary>One of the files of the Sprites folder.</summary>
        public bool IsFile => Key.StartsWith(kFile, StringComparison.Ordinal);
    }

    private const string kFile = "file:";
    private ModContext _ctx;

    // Nothing to add when the game saves the file: its sprite is written in it as soon as it is chosen.
    public override void OnSaving(ModFileData data) { }

    // Nothing on a server: how Link looks is each player's own choice, on their own screen.
    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext ctx)
    {
        _ctx = ctx;
        var original = Game.Graphics.Link.Original;
        Choices.Add(new("original", original));
        foreach (var (name, hue, sat, val, desc) in kRecolors)
            Choices.Add(new($"recolor:{name}", Recolor.Make(original, name, hue, sat, val, desc)));

        string folder = ctx.PathOf("Sprites");
        Directory.CreateDirectory(folder);
        var files = Directory.GetFiles(folder, "*.zspr").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        for (int i = 0; i < files.Length; i++)
        {
            string file = files[i];
            ctx.Progress($"Sprites: {Path.GetFileNameWithoutExtension(file)}", i, files.Length);
            try
            {
                Choices.Add(Read(file));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                ctx.LogWarning($"{Path.GetFileName(file)} skipped: {ex.Message}");
            }
        }
        ctx.Log($"{Choices.Count} sprites to choose from");

        // The sprite chosen last time (until a game file is played: each one has its own).
        var chosen = Find(ctx.Settings.Get("Sprite", "original"));
        if (chosen != null && chosen.Key != "original")
            Game.Graphics.Link.Apply(chosen.Sprite);

        // Each game file keeps its sprite, shown on the file select and put on when the file is played.
        Game.Graphics.Link.FileLook = file => _fileLooks[file];
        Game.Events.Game.ModuleChanged.Subscribe(e =>
        {
            if (e.Current == GameModule.FileSelect)
                for (int file = 1; file <= 3; file++)
                    _fileLooks[file] = Wears(ctx.FileData.GetOf<string>(file, "Sprite")).Sprite;
        });
        Game.Events.Game.FileStarted.Subscribe(_ => PutOn(ctx));
        Game.Events.Game.StateLoaded.Subscribe(_ => PutOn(ctx));

        ctx.AddOption(OptionsPage.GameFile, "Link in a new game file", "The sprite you chose last, or the game's own Link. A game file that has its sprite keeps it.",
            new[] { "Last sprite", "Original" }, () => NewFilesKeepIt ? 0 : 1, v => ctx.Settings.Set("NewFileKeeps", v == 0));
        ctx.AddMenu("Local sprites", () => new LocalScreen(this));
        ctx.AddMenu("alttpr.com", () => new SiteScreen(this));
    }

    /// <summary>The player allowed the game to ask alttpr.com for its sprites.</summary>
    internal bool AsksTheSite
    {
        get => _ctx.Settings.Get("AskSite", false);
        set => _ctx.Settings.Set("AskSite", value);
    }

    private static Choice Read(string file)
    {
        var s = LinkSprite.LoadZspr(file);
        string txt = Path.ChangeExtension(file, ".txt");
        s.Description = File.Exists(txt) ? File.ReadAllText(txt).Trim() : $"A Link sprite made by {(s.Author.Length != 0 ? s.Author : "someone")}.";
        return new(kFile + Path.GetFileName(file), s);
    }

    /// <summary>The sprite of a file of the Sprites folder, by its name (null: none).</summary>
    internal Choice Of(string fileName) => Find(kFile + fileName);

    /// <summary>Keeps a sprite's file with the others (another file of this name and other contents stays).</summary>
    /// <exception cref="InvalidDataException">It is not a Link sprite.</exception>
    internal Choice Add(string name, byte[] bytes)
    {
        LinkSprite.ReadZspr(bytes, name);
        string folder = _ctx.PathOf("Sprites"), stem = string.Concat(Path.GetFileNameWithoutExtension(name).Split(Path.GetInvalidFileNameChars())), file = stem + ".zspr";
        for (int n = 2; File.Exists(Path.Combine(folder, file)) && !File.ReadAllBytes(Path.Combine(folder, file)).AsSpan().SequenceEqual(bytes); n++)
            file = $"{stem} ({n}).zspr";
        if (Of(file) is { } there)
            return there;
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, file), bytes);
        var c = Read(Path.Combine(folder, file));
        int at = Choices.FindIndex(o => o.IsFile && StringComparer.OrdinalIgnoreCase.Compare(o.Key, c.Key) > 0);
        Choices.Insert(at < 0 ? Choices.Count : at, c);
        return c;
    }

    /// <summary>Deletes a sprite's file; Link has the game's own look again if he wore it.</summary>
    internal void Remove(Choice c)
    {
        string file = _ctx.PathOf(Path.Combine("Sprites", c.Key[kFile.Length..]));
        File.Delete(file);
        File.Delete(Path.ChangeExtension(file, ".txt"));
        Choices.Remove(c);
        if (c.Sprite == Game.Graphics.Link.Current)
            Choose(Choices[0]);
    }

    private readonly LinkSprite[] _fileLooks = new LinkSprite[4];

    private Choice Find(string key) => key == null ? null : Choices.Find(c => c.Key == key);

    // A new game file begins with the sprite chosen last.
    private bool NewFilesKeepIt => _ctx.Settings.Get("NewFileKeeps", true);

    // What a game file wears, by what is written in it: nothing in a new one; the game's Link when the sprite's file is gone.
    private Choice Wears(string key) => Find(key ?? (NewFilesKeepIt ? _ctx.Settings.Get("Sprite", "original") : null)) ?? Choices[0];

    // A game file starts (or a save state of one is loaded): its own sprite.
    private void PutOn(ModContext ctx)
    {
        if (ctx.FileData.File == 0)
            return;
        var c = Wears(ctx.FileData.Get<string>("Sprite"));
        ctx.FileData.Set("Sprite", c.Key);
        if (c.Sprite != (Game.Graphics.Link.Current ?? Game.Graphics.Link.Original))
            Game.Graphics.Link.Apply(c.Sprite);
    }

    internal void Choose(Choice c)
    {
        Game.Graphics.Link.Apply(c.Sprite);
        _ctx.Settings.Set("Sprite", c.Key);
        // In a game file: the file's sprite, kept at once (a look is not progress to wait for the game's save).
        var module = Game.World.Module;
        if (_ctx.FileData.File != 0 && module >= GameModule.LoadingFile && module != GameModule.Attract)
        {
            _ctx.FileData.Set("Sprite", c.Key);
            _ctx.FileData.Save();
        }
    }

    // Recolors of the game's Link: his green tunic and cap take another hue (skin, hair and outline stay).
    private static readonly (string name, float hue, float sat, float val, string desc)[] kRecolors =
    {
        ("Shadow", 270, 0.55f, 0.55f, "A dark violet tunic like the shadow of the hero."),
        ("Crimson", 355, 1.0f, 0.95f, "A deep red tunic for a fiery hero."),
        ("Golden", 45, 1.0f, 1.1f, "A tunic of gold worthy of the Triforce."),
        ("Frost", 195, 0.6f, 1.15f, "An icy blue tunic from the frozen north."),
    };
}
