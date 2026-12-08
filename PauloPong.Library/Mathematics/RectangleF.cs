using Microsoft.Xna.Framework;
using System;

namespace PauloPong.Library.Mathematics;

/// <summary>
/// A floating-point axis-aligned rectangle. MonoGame's <see cref="Rectangle"/> uses integers, which
/// loses precision for smooth, delta-time based movement.
/// </summary>
public readonly struct RectangleF : IEquatable<RectangleF>
{
    public readonly float X;
    public readonly float Y;
    public readonly float Width;
    public readonly float Height;

    public RectangleF(float x, float y, float width, float height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public RectangleF(Vector2 position, Vector2 size) : this(position.X, position.Y, size.X, size.Y) { }

    public static RectangleF Empty => default;

    public float Left => X;
    public float Right => X + Width;
    public float Top => Y;
    public float Bottom => Y + Height;
    public Vector2 Position => new(X, Y);
    public Vector2 Size => new(Width, Height);
    public Vector2 Center => new(X + Width * 0.5f, Y + Height * 0.5f);
    public bool IsEmpty => Width <= 0f || Height <= 0f;

    /// <summary>Creates a rectangle from its center point and size.</summary>
    public static RectangleF FromCenter(Vector2 center, Vector2 size)
        => new(center.X - size.X * 0.5f, center.Y - size.Y * 0.5f, size.X, size.Y);

    public bool Contains(Vector2 point)
        => point.X >= X && point.X < Right && point.Y >= Y && point.Y < Bottom;

    public bool Intersects(RectangleF other)
        => other.Left < Right && Left < other.Right && other.Top < Bottom && Top < other.Bottom;

    /// <summary>
    /// If the rectangles overlap, returns the smallest vector that pushes <c>this</c> out of <paramref name="other"/>.
    /// </summary>
    public bool TryGetPenetration(RectangleF other, out Vector2 push)
    {
        push = Vector2.Zero;
        if (!Intersects(other)) return false;

        float pushLeft = other.Left - Right;   // negative
        float pushRight = other.Right - Left;  // positive
        float pushUp = other.Top - Bottom;     // negative
        float pushDown = other.Bottom - Top;   // positive

        float px = Math.Abs(pushLeft) < pushRight ? pushLeft : pushRight;
        float py = Math.Abs(pushUp) < pushDown ? pushUp : pushDown;

        push = Math.Abs(px) < Math.Abs(py) ? new Vector2(px, 0f) : new Vector2(0f, py);
        return true;
    }

    /// <summary>Returns a rectangle grown by the given amount on every side.</summary>
    public RectangleF Inflate(float horizontal, float vertical)
        => new(X - horizontal, Y - vertical, Width + horizontal * 2f, Height + vertical * 2f);

    public RectangleF Offset(Vector2 amount) => new(X + amount.X, Y + amount.Y, Width, Height);

    /// <summary>Clamps a point so it lies inside this rectangle.</summary>
    public Vector2 ClampPoint(Vector2 point)
        => new(MathHelper.Clamp(point.X, Left, Right), MathHelper.Clamp(point.Y, Top, Bottom));

    public Rectangle ToRectangle() => new((int)MathF.Round(X), (int)MathF.Round(Y), (int)MathF.Round(Width), (int)MathF.Round(Height));

    public static implicit operator RectangleF(Rectangle r) => new(r.X, r.Y, r.Width, r.Height);

    public bool Equals(RectangleF other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
    public override bool Equals(object obj) => obj is RectangleF other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
    public static bool operator ==(RectangleF a, RectangleF b) => a.Equals(b);
    public static bool operator !=(RectangleF a, RectangleF b) => !a.Equals(b);
    public override string ToString() => $"{{X:{X} Y:{Y} W:{Width} H:{Height}}}";
}
