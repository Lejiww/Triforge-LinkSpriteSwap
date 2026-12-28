using Triforge.Api;

namespace LinkSpriteSwap;

/// <summary>Makes a recolor of a Link sprite: the green colors of every mail palette take another hue.</summary>
internal static class Recolor
{
    public static LinkSprite Make(LinkSprite from, string name, float hue, float satScale, float valScale, string description)
    {
        var pal = (byte[])from.Palette.Clone();
        for (int i = 0; i < pal.Length; i += 2)
        {
            ushort c = BitConverter.ToUInt16(pal, i);
            float r = (c & 0x1f) / 31f, g = (c >> 5 & 0x1f) / 31f, b = (c >> 10 & 0x1f) / 31f;
            ToHsv(r, g, b, out float h, out float s, out float v);
            if (h < 70 || h > 170 || s < 0.25f)
                continue;   // not the green of the tunic
            ToRgb(hue, Math.Clamp(s * satScale, 0, 1), Math.Clamp(v * valScale, 0, 1), out r, out g, out b);
            c = (ushort)((int)MathF.Round(r * 31) | (int)MathF.Round(g * 31) << 5 | (int)MathF.Round(b * 31) << 10);
            BitConverter.GetBytes(c).CopyTo(pal, i);
        }
        var s2 = from.WithPalette(pal, name);
        s2.Author = "Triforge";
        s2.Description = description;
        return s2;
    }

    private static void ToHsv(float r, float g, float b, out float h, out float s, out float v)
    {
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        v = max;
        s = max == 0 ? 0 : d / max;
        h = d == 0 ? 0 : max == r ? 60 * ((g - b) / d % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
        if (h < 0) h += 360;
    }

    private static void ToRgb(float h, float s, float v, out float r, out float g, out float b)
    {
        float c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c;
        (r, g, b) = (h % 360) switch
        {
            < 60 => (c, x, 0f), < 120 => (x, c, 0f), < 180 => (0f, c, x),
            < 240 => (0f, x, c), < 300 => (x, 0f, c), _ => (c, 0f, x),
        };
        r += m; g += m; b += m;
    }
}
