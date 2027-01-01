<img src="Package/icon.png" alt="Link sprite swap" width="128">

# Link sprite swap

**A fan-made mod for [Triforge](https://github.com/Lejiww/Triforge), with no link to Nintendo. Nothing of the game is in it: no ROM, no
music, no map, no sprite.**

It changes the look of Link: his body, his clothes and his colors.

- **More than 500 sprites of [alttpr.com](https://alttpr.com/sprites)**, by name, with a moving picture of each one before you choose it.
- **Your own `.zspr` files**, added from the game, on a computer or a phone.
- **Four recolors** made from the game's own Link: Shadow, Crimson, Golden and Frost.
- **Each game file keeps its own sprite**, and the file select screen shows it.
- **Made for every way to play**: a controller, the keyboard, the mouse, or a finger on a phone.

## Get it

In Triforge's launcher, on the **Browse** page. It needs Triforge 1.0.7 or newer.

## First steps

1. In the game: **Options > Mods > Link sprite swap**.
2. Open **Local sprites** (those of the mod, and yours) or **alttpr.com**.
3. Choose a sprite and press **A**. Link wears it at once.

To add a file, choose **Add a sprite file…** in Local sprites.

## The Internet

The mod asks for nothing on the Internet until you press **Allow**. Then it asks two addresses:

- `https://alttpr.com/sprites`, for the list of the sprites;
- `https://alttpr-assets.s3.us-east-2.amazonaws.com/`, where the site keeps their files, for those you look at.

Nothing about you or your saves is sent. **Stop using the Internet**, on the same page, ends it.

## The guide

Everything is explained in the **[wiki](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki)**:

| Page | What you find there |
|---|---|
| [Choosing a sprite](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/Choosing-a-Sprite) | The screen, and every button |
| [The sprites of alttpr.com](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/Sprites-of-the-Site) | The list of the site, letter by letter |
| [Adding your own sprites](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/Adding-Your-Own-Sprites) | From the game or in the folder, a description, deleting one |
| [One sprite for each game file](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/One-Sprite-per-File) | When a sprite is kept, and by which file |
| [The Internet](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/The-Internet) | What is asked, when, and how to stop it |
| [The .zspr format](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/The-ZSPR-Format) | For those who draw sprites or write a tool |

## The sprites and their authors

The sprites are made by the randomizer's community and belong to their authors, whose names are shown beside them. None of them is in this
repository, nor in the mod. The mod is not made by alttpr.com, nor approved by it.

## Build it

You need the .NET SDK 9 or newer and Triforge on your computer (Windows, Linux or macOS):

```
git clone https://github.com/Lejiww/Triforge-LinkSpriteSwap
cd Triforge-LinkSpriteSwap
dotnet build
```

The first build asks where your Triforge is, and makes its own copy of it in `.triforge`. Then `dotnet run` plays the game with the mod, and
`dotnet publish -p:PublishProfile=Triforge` makes the mod's `.tfmod` file. [Building from source](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/Building-from-Source)
says the rest.

| File | What it does |
|---|---|
| `src/LinkSpriteSwapMod.cs` | the mod: the sprites to choose from, the one each game file wears |
| `src/SpriteScreen.cs` | what the two pages share: the list, the moving picture, the buttons |
| `src/LocalScreen.cs`, `src/SiteScreen.cs` | the two pages |
| `src/SiteSprites.cs` | alttpr.com: its list and its files |
| `src/Recolor.cs`, `src/LinkPoses.cs`, `src/Question.cs` | the recolors, the poses of the moving picture, the questions asked first |


## Questions, bugs, ideas

[Questions and problems](https://github.com/Lejiww/Triforge-LinkSpriteSwap/wiki/Questions-and-Problems) first, then the
[Discord server](https://discord.gg/kHYyqwqM4s) or the [issues](https://github.com/Lejiww/Triforge-LinkSpriteSwap/issues) of this repository.

## License

The code is under the MIT license, see [LICENSE](LICENSE).
