using Microsoft.Xna.Framework;
using System;

namespace PauloPong.Library.Mathematics;

/// <summary>
/// Extension methods for <see cref="Vector2"/>.
/// </summary>
public static class Vector2Extensions
{
    /// <summary>Returns a copy of the vector rotated by <paramref name="radians"/>.</summary>
    public static Vector2 Rotated(this Vector2 v, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    /// <summary>Angle of the vector in radians (0 = right, positive = clockwise in screen space).</summary>
    public static float ToAngle(this Vector2 v) => MathF.Atan2(v.Y, v.X);

    /// <summary>Unit vector pointing at the given angle in radians.</summary>
    public static Vector2 FromAngle(float radians) => new(MathF.Cos(radians), MathF.Sin(radians));

    /// <summary>Returns a normalized copy, or <see cref="Vector2.Zero"/> if the vector has no length.</summary>
    public static Vector2 SafeNormalize(this Vector2 v)
    {
        float lengthSquared = v.LengthSquared();
        return lengthSquared > 1e-8f ? v / MathF.Sqrt(lengthSquared) : Vector2.Zero;
    }

    /// <summary>Limits the length of the vector to <paramref name="maxLength"/>.</summary>
    public static Vector2 ClampLength(this Vector2 v, float maxLength)
    {
        float lengthSquared = v.LengthSquared();
        if (lengthSquared <= maxLength * maxLength) return v;
        return v / MathF.Sqrt(lengthSquared) * maxLength;
    }

    /// <summary>Returns a copy with a different X.</summary>
    public static Vector2 WithX(this Vector2 v, float x) => new(x, v.Y);

    /// <summary>Returns a copy with a different Y.</summary>
    public static Vector2 WithY(this Vector2 v, float y) => new(v.X, y);

    /// <summary>Vector perpendicular to this one (rotated 90° counter-clockwise in screen space).</summary>
    public static Vector2 Perpendicular(this Vector2 v) => new(-v.Y, v.X);

    /// <summary>Returns a copy with both components rounded — useful for pixel-perfect rendering.</summary>
    public static Vector2 Rounded(this Vector2 v) => new(MathF.Round(v.X), MathF.Round(v.Y));
}
