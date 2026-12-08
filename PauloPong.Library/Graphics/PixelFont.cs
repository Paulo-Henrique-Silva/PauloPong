using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PauloPong.Library.Graphics;

/// <summary>
/// A built-in retro 5x7 bitmap font that needs no content pipeline (no .spritefont files).
/// </summary>
/// <remarks>
/// Supports A-Z (lowercase is drawn as uppercase), 0-9, common punctuation and
/// accented latin letters (accents are stripped, e.g. "Ç" becomes "C").
/// Unknown characters are drawn as '?'.
/// </remarks>
public sealed class PixelFont : IDisposable
{
    /// <summary>Width of a glyph in font pixels.</summary>
    public const int GlyphWidth = 5;

    /// <summary>Height of a glyph in font pixels.</summary>
    public const int GlyphHeight = 7;

    private static PixelFont s_default;

    private readonly Texture2D _texture;
    private readonly Dictionary<char, Rectangle> _glyphs = new();

    /// <summary>Horizontal space between glyphs, in font pixels.</summary>
    public int Spacing { get; set; } = 1;

    /// <summary>Vertical space between lines, in font pixels.</summary>
    public int LineSpacing { get; set; } = 3;

    /// <summary>The shared default font, created on first use with <see cref="BaseGame.GraphicsDevice"/>.</summary>
    public static PixelFont Default => s_default ??= new PixelFont(BaseGame.GraphicsDevice);

    /// <summary>Builds the font texture on the given graphics device.</summary>
    public PixelFont(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        int count = GlyphData.Length;
        int textureWidth = count * (GlyphWidth + 1);
        var pixels = new Color[textureWidth * GlyphHeight];

        for (int i = 0; i < count; i++)
        {
            (char c, string[] rows) = GlyphData[i];
            int offsetX = i * (GlyphWidth + 1);

            for (int y = 0; y < GlyphHeight; y++)
            {
                for (int x = 0; x < GlyphWidth; x++)
                {
                    if (rows[y][x] == '#')
                    {
                        pixels[y * textureWidth + offsetX + x] = Color.White;
                    }
                }
            }

            _glyphs[c] = new Rectangle(offsetX, 0, GlyphWidth, GlyphHeight);
        }

        _texture = new Texture2D(device, textureWidth, GlyphHeight);
        _texture.SetData(pixels);
    }

    /// <summary>Returns the size, in screen pixels, of the text at the given scale.</summary>
    public Vector2 MeasureString(string text, float scale = 1f)
    {
        if (string.IsNullOrEmpty(text)) return Vector2.Zero;

        int lines = 1;
        int longest = 0;
        int current = 0;

        foreach (char c in text)
        {
            if (c == '\n')
            {
                lines++;
                longest = Math.Max(longest, current);
                current = 0;
                continue;
            }
            current++;
        }
        longest = Math.Max(longest, current);

        float width = longest == 0 ? 0 : longest * (GlyphWidth + Spacing) - Spacing;
        float height = lines * GlyphHeight + (lines - 1) * LineSpacing;
        return new Vector2(width, height) * scale;
    }

    /// <summary>
    /// Draws text.
    /// </summary>
    /// <param name="spriteBatch">An active sprite batch.</param>
    /// <param name="text">Text to draw. Supports '\n'.</param>
    /// <param name="position">Where the <paramref name="anchor"/> point of the text block is placed.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size of one font pixel in screen pixels.</param>
    /// <param name="anchor">
    /// Normalized anchor of the text block: (0,0) top-left, (0.5,0.5) center, (1,1) bottom-right.
    /// Each line is also aligned horizontally using <c>anchor.X</c>.
    /// </param>
    /// <param name="layerDepth">Sprite layer depth.</param>
    public void DrawString(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale = 1f, Vector2? anchor = null, float layerDepth = 0f)
    {
        if (string.IsNullOrEmpty(text)) return;

        Vector2 a = anchor ?? Vector2.Zero;
        Vector2 blockSize = MeasureString(text, scale);
        float top = position.Y - blockSize.Y * a.Y;

        string[] lines = text.Split('\n');
        for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            string line = lines[lineIndex];
            float lineWidth = MeasureString(line, scale).X;
            float x = position.X - lineWidth * a.X;
            float y = top + lineIndex * (GlyphHeight + LineSpacing) * scale;

            foreach (char raw in line)
            {
                char c = Normalize(raw);
                if (c != ' ')
                {
                    if (!_glyphs.TryGetValue(c, out Rectangle source)) source = _glyphs['?'];
                    spriteBatch.Draw(_texture, new Vector2(x, y), source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, layerDepth);
                }
                x += (GlyphWidth + Spacing) * scale;
            }
        }
    }

    /// <summary>Draws text centered on <paramref name="center"/>.</summary>
    public void DrawStringCentered(SpriteBatch spriteBatch, string text, Vector2 center, Color color, float scale = 1f)
        => DrawString(spriteBatch, text, center, color, scale, new Vector2(0.5f));

    /// <summary>Draws text with a drop shadow, which keeps it readable on any background.</summary>
    public void DrawStringShadowed(SpriteBatch spriteBatch, string text, Vector2 position, Color color, Color shadowColor, float scale = 1f, Vector2? anchor = null)
    {
        DrawString(spriteBatch, text, position + new Vector2(scale), shadowColor, scale, anchor);
        DrawString(spriteBatch, text, position, color, scale, anchor);
    }

    public void Dispose() => _texture.Dispose();

    private static char Normalize(char c)
    {
        if (c is >= 'a' and <= 'z') return char.ToUpperInvariant(c);
        if (c < 128) return c;

        // Strip accents: "ã" -> "a" -> "A"
        string decomposed = c.ToString().Normalize(NormalizationForm.FormD);
        foreach (char d in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(d) != UnicodeCategory.NonSpacingMark)
            {
                return char.ToUpperInvariant(d);
            }
        }
        return '?';
    }

    // 5x7 glyph definitions: '#' = lit pixel.
    private static readonly (char, string[])[] GlyphData =
    [
        ('A', [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"]),
        ('B', ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."]),
        ('C', [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."]),
        ('D', ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."]),
        ('E', ["#####", "#....", "#....", "####.", "#....", "#....", "#####"]),
        ('F', ["#####", "#....", "#....", "####.", "#....", "#....", "#...."]),
        ('G', [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####"]),
        ('H', ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"]),
        ('I', [".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###."]),
        ('J', ["..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.."]),
        ('K', ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"]),
        ('L', ["#....", "#....", "#....", "#....", "#....", "#....", "#####"]),
        ('M', ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"]),
        ('N', ["#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#"]),
        ('O', [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."]),
        ('P', ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."]),
        ('Q', [".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#"]),
        ('R', ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"]),
        ('S', [".####", "#....", "#....", ".###.", "....#", "....#", "####."]),
        ('T', ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."]),
        ('U', ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."]),
        ('V', ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."]),
        ('W', ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#."]),
        ('X', ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"]),
        ('Y', ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."]),
        ('Z', ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"]),
        ('0', [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."]),
        ('1', ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."]),
        ('2', [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"]),
        ('3', ["####.", "....#", "....#", ".###.", "....#", "....#", "####."]),
        ('4', ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."]),
        ('5', ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."]),
        ('6', ["..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###."]),
        ('7', ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."]),
        ('8', [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."]),
        ('9', [".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.."]),
        ('.', [".....", ".....", ".....", ".....", ".....", ".##..", ".##.."]),
        (',', [".....", ".....", ".....", ".....", ".##..", "..#..", ".#..."]),
        ('!', ["..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.."]),
        ('?', [".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.."]),
        (':', [".....", ".##..", ".##..", ".....", ".##..", ".##..", "....."]),
        (';', [".....", ".##..", ".##..", ".....", ".##..", "..#..", ".#..."]),
        ('-', [".....", ".....", ".....", "#####", ".....", ".....", "....."]),
        ('+', [".....", "..#..", "..#..", "#####", "..#..", "..#..", "....."]),
        ('=', [".....", ".....", "#####", ".....", "#####", ".....", "....."]),
        ('_', [".....", ".....", ".....", ".....", ".....", ".....", "#####"]),
        ('/', ["....#", "....#", "...#.", "..#..", ".#...", "#....", "#...."]),
        ('\'', ["..#..", "..#..", ".#...", ".....", ".....", ".....", "....."]),
        ('"', [".#.#.", ".#.#.", ".....", ".....", ".....", ".....", "....."]),
        ('%', ["##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##"]),
        ('(', ["...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#."]),
        (')', [".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..."]),
        ('[', [".###.", ".#...", ".#...", ".#...", ".#...", ".#...", ".###."]),
        (']', [".###.", "...#.", "...#.", "...#.", "...#.", "...#.", ".###."]),
        ('*', [".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....."]),
        ('<', ["...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#."]),
        ('>', [".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..."]),
        ('#', [".#.#.", "#####", ".#.#.", ".#.#.", ".#.#.", "#####", ".#.#."]),
    ];
}
