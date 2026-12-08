using Microsoft.Xna.Framework;
using System;

namespace PauloPong.Library.Graphics;

/// <summary>
/// Color helpers.
/// </summary>
public static class ColorEx
{
    /// <summary>Returns the color with a new alpha (0..1), premultiplied as SpriteBatch expects.</summary>
    public static Color WithAlpha(this Color color, float alpha) => color * MathHelper.Clamp(alpha, 0f, 1f);

    /// <summary>Linear interpolation between two colors.</summary>
    public static Color LerpTo(this Color from, Color to, float t) => Color.Lerp(from, to, MathHelper.Clamp(t, 0f, 1f));

    /// <summary>Makes a color brighter (amount 0..1 mixes towards white).</summary>
    public static Color Brighten(this Color color, float amount) => Color.Lerp(color, Color.White, MathHelper.Clamp(amount, 0f, 1f));

    /// <summary>Makes a color darker (amount 0..1 mixes towards black, alpha is kept).</summary>
    public static Color Darken(this Color color, float amount)
    {
        Color c = Color.Lerp(color, Color.Black, MathHelper.Clamp(amount, 0f, 1f));
        c.A = color.A;
        return c;
    }

    /// <summary>Creates a color from hue (0..360), saturation (0..1) and value (0..1).</summary>
    public static Color FromHsv(float hue, float saturation, float value, float alpha = 1f)
    {
        hue = ((hue % 360f) + 360f) % 360f;
        float c = value * saturation;
        float x = c * (1f - Math.Abs(hue / 60f % 2f - 1f));
        float m = value - c;

        (float r, float g, float b) = (int)(hue / 60f) switch
        {
            0 => (c, x, 0f),
            1 => (x, c, 0f),
            2 => (0f, c, x),
            3 => (0f, x, c),
            4 => (x, 0f, c),
            _ => (c, 0f, x),
        };

        return new Color(r + m, g + m, b + m) * alpha;
    }

    /// <summary>Parses "#RRGGBB" or "#RRGGBBAA".</summary>
    public static Color FromHex(string hex)
    {
        ArgumentException.ThrowIfNullOrEmpty(hex);
        hex = hex.TrimStart('#');
        if (hex.Length != 6 && hex.Length != 8) throw new FormatException($"Invalid hex color '{hex}'.");

        byte r = Convert.ToByte(hex[..2], 16);
        byte g = Convert.ToByte(hex[2..4], 16);
        byte b = Convert.ToByte(hex[4..6], 16);
        byte a = hex.Length == 8 ? Convert.ToByte(hex[6..8], 16) : (byte)255;
        return new Color(r, g, b, a);
    }
}
