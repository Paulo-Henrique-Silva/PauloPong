using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Library.Graphics;

/// <summary>
/// Shape drawing on top of <see cref="SpriteBatch"/> without any content files.
/// </summary>
/// <remarks>
/// Textures are created lazily the first time they are needed, using <see cref="BaseGame.GraphicsDevice"/>,
/// or explicitly with <see cref="Initialize"/>.
/// </remarks>
public static class Primitives
{
    private const int CircleTextureSize = 128;

    private static Texture2D s_pixel;
    private static Texture2D s_circle;
    private static Texture2D s_softCircle;

    /// <summary>A 1x1 white texture. Tint it with any color.</summary>
    public static Texture2D Pixel => s_pixel ?? throw NotInitialized();

    /// <summary>A white anti-aliased filled circle texture (128x128).</summary>
    public static Texture2D Circle => s_circle ?? throw NotInitialized();

    /// <summary>A white radial gradient ("glow") texture (128x128), opaque at the center and transparent at the edges.</summary>
    public static Texture2D SoftCircle => s_softCircle ?? throw NotInitialized();

    /// <summary>True after <see cref="Initialize"/> was called.</summary>
    public static bool IsInitialized => s_pixel != null;

    /// <summary>Creates the shared textures. Called automatically by <see cref="BaseGame"/>.</summary>
    public static void Initialize(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        if (IsInitialized) return;

        s_pixel = new Texture2D(device, 1, 1);
        s_pixel.SetData([Color.White]);

        s_circle = CreateCircleTexture(device, CircleTextureSize, soft: false);
        s_softCircle = CreateCircleTexture(device, CircleTextureSize, soft: true);
    }

    /// <summary>Releases the shared textures.</summary>
    public static void Dispose()
    {
        s_pixel?.Dispose();
        s_circle?.Dispose();
        s_softCircle?.Dispose();
        s_pixel = s_circle = s_softCircle = null;
    }

    private static Exception NotInitialized()
        => new InvalidOperationException("Primitives were not initialized. Call Primitives.Initialize(GraphicsDevice) or use BaseGame.");

    private static Texture2D CreateCircleTexture(GraphicsDevice device, int size, bool soft)
    {
        var data = new Color[size * size];
        float radius = size * 0.5f;
        var center = new Vector2(radius - 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = soft
                    ? MathF.Pow(MathHelper.Clamp(1f - distance, 0f, 1f), 2f)
                    : MathHelper.Clamp((1f - distance) * radius, 0f, 1f); // ~1px anti-aliased edge

                data[y * size + x] = Color.White * alpha;
            }
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(data);
        return texture;
    }

    /// <summary>Draws a filled rectangle.</summary>
    public static void FillRectangle(this SpriteBatch spriteBatch, RectangleF rectangle, Color color, float layerDepth = 0f)
        => spriteBatch.Draw(Pixel, rectangle.Position, null, color, 0f, Vector2.Zero, rectangle.Size, SpriteEffects.None, layerDepth);

    /// <summary>Draws a filled rectangle rotated around its center.</summary>
    public static void FillRectangle(this SpriteBatch spriteBatch, Vector2 center, Vector2 size, float rotation, Color color, float layerDepth = 0f)
        => spriteBatch.Draw(Pixel, center, null, color, rotation, new Vector2(0.5f), size, SpriteEffects.None, layerDepth);

    /// <summary>Draws the outline of a rectangle.</summary>
    public static void DrawRectangle(this SpriteBatch spriteBatch, RectangleF rectangle, Color color, float thickness = 1f, float layerDepth = 0f)
    {
        float t = thickness;
        spriteBatch.FillRectangle(new RectangleF(rectangle.X, rectangle.Y, rectangle.Width, t), color, layerDepth);
        spriteBatch.FillRectangle(new RectangleF(rectangle.X, rectangle.Bottom - t, rectangle.Width, t), color, layerDepth);
        spriteBatch.FillRectangle(new RectangleF(rectangle.X, rectangle.Y + t, t, rectangle.Height - t * 2f), color, layerDepth);
        spriteBatch.FillRectangle(new RectangleF(rectangle.Right - t, rectangle.Y + t, t, rectangle.Height - t * 2f), color, layerDepth);
    }

    /// <summary>Draws a line segment.</summary>
    public static void DrawLine(this SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness = 1f, float layerDepth = 0f)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length < 0.0001f) return;

        spriteBatch.Draw(Pixel, start, null, color, delta.ToAngle(), new Vector2(0f, 0.5f), new Vector2(length, thickness), SpriteEffects.None, layerDepth);
    }

    /// <summary>Draws a dashed line segment.</summary>
    public static void DrawDashedLine(this SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float dashLength, float gapLength, float thickness = 1f, float layerDepth = 0f)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length < 0.0001f || dashLength <= 0f) return;

        Vector2 direction = delta / length;
        for (float d = 0f; d < length; d += dashLength + gapLength)
        {
            float segment = Math.Min(dashLength, length - d);
            spriteBatch.DrawLine(start + direction * d, start + direction * (d + segment), color, thickness, layerDepth);
        }
    }

    /// <summary>Draws a filled, anti-aliased circle.</summary>
    public static void FillCircle(this SpriteBatch spriteBatch, Vector2 center, float radius, Color color, float layerDepth = 0f)
    {
        float scale = radius * 2f / CircleTextureSize;
        spriteBatch.Draw(Circle, center, null, color, 0f, new Vector2(CircleTextureSize * 0.5f), scale, SpriteEffects.None, layerDepth);
    }

    /// <summary>Draws a soft radial glow. Looks best with <see cref="BlendState.Additive"/>.</summary>
    public static void DrawGlow(this SpriteBatch spriteBatch, Vector2 center, float radius, Color color, float layerDepth = 0f)
    {
        float scale = radius * 2f / CircleTextureSize;
        spriteBatch.Draw(SoftCircle, center, null, color, 0f, new Vector2(CircleTextureSize * 0.5f), scale, SpriteEffects.None, layerDepth);
    }

    /// <summary>Draws a soft glow stretched over a rectangle. Looks best with <see cref="BlendState.Additive"/>.</summary>
    public static void DrawGlow(this SpriteBatch spriteBatch, RectangleF area, Color color, float layerDepth = 0f)
    {
        var scale = new Vector2(area.Width / CircleTextureSize, area.Height / CircleTextureSize);
        spriteBatch.Draw(SoftCircle, area.Position, null, color, 0f, Vector2.Zero, scale, SpriteEffects.None, layerDepth);
    }

    /// <summary>Draws a circle outline made of line segments.</summary>
    public static void DrawCircle(this SpriteBatch spriteBatch, Vector2 center, float radius, Color color, float thickness = 1f, int segments = 32, float layerDepth = 0f)
    {
        segments = Math.Max(3, segments);
        Vector2 previous = center + new Vector2(radius, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float angle = MathHelper.TwoPi * i / segments;
            Vector2 next = center + Vector2Extensions.FromAngle(angle) * radius;
            spriteBatch.DrawLine(previous, next, color, thickness, layerDepth);
            previous = next;
        }
    }
}
