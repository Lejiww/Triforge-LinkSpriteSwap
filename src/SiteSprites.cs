using System.Net.Http;
using System.Text.Json;
using Triforge.Api;

namespace LinkSpriteSwap;

/// <summary>A sprite of alttpr.com: who drew it, where its file is, what the site says of it.</summary>
internal sealed record SiteSprite(string Name, string Author, string File, string Tags)
{
    /// <summary>Its file's name, the one it keeps in the mod's folder.</summary>
    public string FileName => Path.GetFileName(new Uri(File).AbsolutePath);
}

/// <summary>
/// The Link sprites of alttpr.com, asked as its own page asks them: their list from the site, a file from where the site keeps
/// them. Nothing is sent but these requests, and only once the player has allowed it.
/// </summary>
internal static class SiteSprites
{
    // where the site's list says its files are; nowhere else is asked
    private const string Files = "https://alttpr-assets.s3.us-east-2.amazonaws.com/";

    private static readonly HttpClient s_list = new() { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 8 << 20 };
    private static readonly HttpClient s_files = new() { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 1 << 20 };
    private static readonly Dictionary<string, Task<LinkSprite>> s_seen = new();
    private static readonly Dictionary<string, byte[]> s_bytes = new();
    private static Task<IReadOnlyList<SiteSprite>> s_all;

    /// <summary>Their list, by name, the game's own Link left out: asked once.</summary>
    public static Task<IReadOnlyList<SiteSprite>> All => s_all ??= Ask();

    /// <summary>The list asked once more, when it could not be had.</summary>
    public static void AskAgain()
    {
        if (s_all is { IsFaulted: true })
            s_all = Ask();
    }

    private static async Task<IReadOnlyList<SiteSprite>> Ask()
    {
        try
        {
            return Read(await s_list.GetByteArrayAsync("https://alttpr.com/sprites").ConfigureAwait(false));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new IOException("alttpr.com could not be reached. Check the Internet connection of this device.", ex);
        }
        catch (JsonException ex)
        {
            throw new IOException("alttpr.com did not answer with its sprites. Try again later.", ex);
        }
    }

    private static IReadOnlyList<SiteSprite> Read(byte[] answer)
    {
        using var doc = JsonDocument.Parse(answer);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            throw new JsonException("no list");
        static string Said(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
        static string Tags(JsonElement e) => e.TryGetProperty("tags", out var v) && v.ValueKind == JsonValueKind.Array
            ? string.Join(", ", v.EnumerateArray().Where(t => t.ValueKind == JsonValueKind.String).Select(t => t.GetString())) : "";
        return doc.RootElement.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object)
            .Select(e => new SiteSprite(Said(e, "name"), Said(e, "author"), Said(e, "file"), Tags(e)))
            .Where(s => s.Name.Length > 0 && s.Author != "Nintendo" && s.File.StartsWith(Files, StringComparison.Ordinal)
                        && Uri.TryCreate(s.File, UriKind.Absolute, out _) && s.File.EndsWith(".zspr", StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>A sprite as the game draws it, its file fetched the first time (null: not asked yet, and <paramref name="ask"/> is false).</summary>
    public static Task<LinkSprite> Look(SiteSprite sprite, bool ask)
    {
        if (s_seen.TryGetValue(sprite.File, out var seen) && !(ask && seen.IsFaulted))
            return seen;
        return ask ? s_seen[sprite.File] = Fetch(sprite) : null;
    }

    /// <summary>What the file of a sprite already looked at holds.</summary>
    public static byte[] Bytes(SiteSprite sprite)
    {
        lock (s_bytes)
            return s_bytes[sprite.File];
    }

    private static async Task<LinkSprite> Fetch(SiteSprite sprite)
    {
        try
        {
            byte[] file = await s_files.GetByteArrayAsync(sprite.File).ConfigureAwait(false);
            var look = LinkSprite.ReadZspr(file, sprite.FileName);
            lock (s_bytes)
                s_bytes[sprite.File] = file;
            return look;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new IOException($"{sprite.Name} could not be fetched. Check the Internet connection of this device.", ex);
        }
        catch (InvalidDataException ex)
        {
            throw new IOException($"{sprite.Name}: the site's file is not a Link sprite.", ex);
        }
    }
}
