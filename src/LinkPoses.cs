using Triforge.Api;

namespace LinkSpriteSwap;

/// <summary>
/// One picture of Link as the game composes it: a 16x16 head over a 16x16 body (and sometimes an 8x8 hand),
/// each part's tiles taken from the sheet at the offsets the game uses (top row, bottom row; the right half is
/// the next tile). Recorded from the game itself.
/// </summary>
public readonly record struct Pose(int HeadTop, int HeadBottom, int BodyTop, int BodyBottom, int HeadX, int HeadY,
                                   bool BodyFlip = false, int Extra = -1, int ExtraX = 0, int ExtraY = 0, int Frames = 2);

/// <summary>An animation of the preview: its name and poses.</summary>
public sealed record Animation(string Name, Pose[] Poses, bool Mirror = false);

public static class LinkPoses
{
    private static Pose P(int ht, int hb, int bt, int bb, int hx, int hy, int frames, bool bodyFlip = false) =>
        new(ht - 0x8000, hb - 0x8000, bt - 0x8000, bb - 0x8000, hx, hy, bodyFlip, Frames: frames);

    private static readonly Pose[] kWalkDown =
    {
        P(0x8040, 0x8240, 0x8500, 0x8700, 0, 0, 2, true), P(0x8040, 0x8240, 0x8540, 0x8740, 0, -1, 3),
        P(0x8040, 0x8240, 0xC940, 0xCB40, 0, -2, 2), P(0x8040, 0x8240, 0xC980, 0xCB80, 0, 0, 2),
        P(0x8040, 0x8240, 0x8500, 0x8700, 0, 0, 2, true), P(0x8040, 0x8240, 0x8540, 0x8740, 0, -1, 3, true),
        P(0x8040, 0x8240, 0xC940, 0xCB40, 0, -2, 2, true), P(0x8040, 0x8240, 0xC980, 0xCB80, 0, 0, 1, true),
    };

    private static readonly Pose[] kWalkUp =
    {
        P(0x8080, 0x8280, 0x8580, 0x8780, 0, 0, 2), P(0x8080, 0x8280, 0x8800, 0x8A00, 0, -1, 3),
        P(0x8080, 0x8280, 0xC9C0, 0xCBC0, 0, -2, 2), P(0x8080, 0x8280, 0xCCC0, 0xCEC0, 0, 0, 2),
        P(0x8080, 0x8280, 0xCDC0, 0xCFC0, 0, 0, 2), P(0x8080, 0x8280, 0xCD00, 0xCF00, 0, -1, 3),
        P(0x8080, 0x8280, 0xCD40, 0xCF40, 0, -2, 2), P(0x8080, 0x8280, 0xCD80, 0xCF80, 0, 0, 1),
    };

    private static readonly Pose[] kWalkRight =
    {
        P(0x8000, 0x8200, 0x8400, 0x8600, -1, 0, 2), P(0x8000, 0x8200, 0x8440, 0x8640, -1, -1, 3),
        P(0xA8C0, 0xAAC0, 0x8480, 0x8680, 0, -1, 2), P(0xA900, 0xAB00, 0xC1C0, 0xC3C0, -1, 0, 2),
        P(0x8000, 0x8200, 0xC900, 0xCB00, -1, 0, 2), P(0x8000, 0x8200, 0xC580, 0xC780, -1, -1, 3),
        P(0xA8C0, 0xAAC0, 0xC5C0, 0xC7C0, 0, -1, 2), P(0xA900, 0xAB00, 0xC8C0, 0xCAC0, 0, 0, 1),
    };

    private static readonly Pose[] kSword =
    {
        P(0x8000, 0x8200, 0x8400, 0x8600, -1, 0, 16),
        P(0x8000, 0x8200, 0x8880, 0x8A80, -1, 1, 2), P(0x8000, 0x8200, 0x88C0, 0x8AC0, -1, 1, 1),
        P(0x8000, 0x8200, 0x88C0, 0x8AC0, 1, 1, 1),
        P(0x8000, 0x8200, 0x8900, 0x8B00, 1, 2, 1) with { Extra = 0xE780 - 0x8000, ExtraX = 11, ExtraY = 12 },
        P(0x8000, 0x8200, 0xE9C0, 0xEBC0, 4, 2, 6) with { Extra = 0xE780 - 0x8000, ExtraX = 15, ExtraY = 12 },
        P(0x8000, 0x8200, 0x8900, 0x8B00, 1, 2, 1) with { Extra = 0xE780 - 0x8000, ExtraX = 11, ExtraY = 12 },
        P(0x8000, 0x8200, 0x8940, 0x8B40, 0, 1, 3),
    };

    public static readonly Animation[] All =
    {
        new("WALK DOWN", kWalkDown), new("WALK LEFT", kWalkRight, Mirror: true), new("WALK UP", kWalkUp),
        new("WALK RIGHT", kWalkRight), new("SWORD", kSword),
    };

    /// <summary>Size of a rendered pose; Link's 16x24 body sits at (8, 4) inside it.</summary>
    public const int Size = 32;

    /// <summary>The part of a rendered pose that holds Link, whatever he does but swing: for the small pictures.</summary>
    public const int CloseWidth = 24, CloseHeight = 28;

    /// <summary>That part of a rendered pose.</summary>
    public static uint[] Close(uint[] pose)
    {
        var px = new uint[CloseWidth * CloseHeight];
        for (int y = 0; y < CloseHeight; y++)
            Array.Copy(pose, (y + 2) * Size + (Size - CloseWidth) / 2, px, y * CloseWidth, CloseWidth);
        return px;
    }

    /// <summary>A pose of a sprite as RGBA pixels (Size x Size), in a mail palette (0 green... 3 bunny).</summary>
    public static uint[] Render(LinkSprite sprite, Pose p, int mail, bool mirror)
    {
        var px = new uint[Size * Size];
        const int ox = 8, oy = 4;
        // Drawn back to front: body, head, hand (the game puts the hand and head in front).
        Part16(px, sprite, p.BodyTop, p.BodyBottom, ox, oy + 8, p.BodyFlip, mail);
        Part16(px, sprite, p.HeadTop, p.HeadBottom, ox + p.HeadX, oy + p.HeadY, false, mail);
        if (p.Extra >= 0)
            Tile8(px, sprite, p.Extra, ox + p.ExtraX, oy + p.ExtraY, false, mail);
        if (mirror)
            for (int y = 0; y < Size; y++)
                System.Array.Reverse(px, y * Size, Size);
        return px;
    }

    private static void Part16(uint[] px, LinkSprite s, int top, int bottom, int x, int y, bool flip, int mail)
    {
        int l = flip ? 8 : 0, r = flip ? 0 : 8;
        Tile8(px, s, top, x + l, y, flip, mail);
        Tile8(px, s, top + 32, x + r, y, flip, mail);
        Tile8(px, s, bottom, x + l, y + 8, flip, mail);
        Tile8(px, s, bottom + 32, x + r, y + 8, flip, mail);
    }

    private static void Tile8(uint[] px, LinkSprite s, int offset, int x, int y, bool flip, int mail)
    {
        for (int ty = 0; ty < 8; ty++)
            for (int tx = 0; tx < 8; tx++)
            {
                int i = s.PixelIndex(offset, flip ? 7 - tx : tx, ty);
                int dx = x + tx, dy = y + ty;
                if (i != 0 && (uint)dx < Size && (uint)dy < Size)
                    px[dy * Size + dx] = s.Color((MailColor)mail, i);
            }
    }
}
