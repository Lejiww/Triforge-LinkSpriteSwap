# Link sprite swap

**A fan-made mod for [Triforge](https://github.com/Lejiww/Triforge), with no link to Nintendo. Nothing of the game is in it: no ROM, no
music, no map, no sprite.**

It changes the look of Link: more than 500 sprites of [alttpr.com](https://alttpr.com/sprites), four recolors of the game's own Link, or
any `.zspr` file you have. Each game file keeps its own sprite.

## Get it

In Triforge's launcher, on the **Browse** page. It needs Triforge 1.0.7 or newer.

## Use it

In the game: **Options > Mods > Link sprite swap**.

- **Local sprites**: those of the mod, then yours. "Add a sprite file…" takes a `.zspr` file of your computer or your phone. You can also
  put files in the mod's `Sprites` folder; a `.txt` file of the same name is shown as the sprite's description.
- **alttpr.com**: the sprites of the site, by name. L and R go from letter to letter. The one Link wears is kept with your local sprites.

## The Internet

The mod asks for nothing on the Internet until you press **Allow**. Then it asks two addresses:

- `https://alttpr.com/sprites`, for the list of the sprites;
- `https://alttpr-assets.s3.us-east-2.amazonaws.com/`, where the site keeps their files, for those you look at.

Nothing about you or your saves is sent. **Stop using the Internet**, on the same page, ends it.

## The sprites and their authors

The sprites are made by the randomizer's community and belong to their authors, whose names are shown beside them. None of them is in this
repository, nor in the mod.

## Build it

On Windows, with the .NET SDK 9 or newer and Triforge on your computer:

```
git clone https://github.com/Lejiww/Triforge-LinkSpriteSwap
cd Triforge-LinkSpriteSwap
dotnet build
```

The first build asks where your Triforge is, and makes its own copy of it in `.triforge`. Then `dotnet run` plays the game with the mod, and
`dotnet publish -p:PublishProfile=Triforge` makes the mod's `.tfmod` file, in `.triforge\Packages`.

| File | What it does |
|---|---|
| `src/LinkSpriteSwapMod.cs` | the mod: the sprites to choose from, the one each game file wears |
| `src/SpriteScreen.cs` | what the two pages share: the list, the animated preview, the buttons |
| `src/LocalScreen.cs`, `src/SiteScreen.cs` | the two pages |
| `src/SiteSprites.cs` | alttpr.com: its list and its files |
| `src/Recolor.cs`, `src/LinkPoses.cs`, `src/Question.cs` | the recolors, the poses of the preview, the questions asked first |

A bug, an idea: the [Discord server](https://discord.gg/kHYyqwqM4s), or the issues of this repository.

## License

MIT, see [LICENSE](LICENSE).
