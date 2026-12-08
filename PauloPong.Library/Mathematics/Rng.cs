using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace PauloPong.Library.Mathematics;

/// <summary>
/// Shared random helpers. Avoids creating a new <see cref="Random"/> every call (which produces
/// repeated values when called in quick succession).
/// </summary>
public static class Rng
{
    /// <summary>The underlying random generator. Replace it with a seeded instance for deterministic runs.</summary>
    public static Random Random { get; set; } = Random.Shared;

    /// <summary>Random float in [0, 1).</summary>
    public static float Value => (float)Random.NextDouble();

    /// <summary>Random float in [min, max).</summary>
    public static float Range(float min, float max) => min + (float)Random.NextDouble() * (max - min);

    /// <summary>Random int in [min, max) — max is exclusive.</summary>
    public static int Range(int min, int max) => Random.Next(min, max);

    /// <summary>Returns true with the given probability (0..1).</summary>
    public static bool Chance(float probability) => Random.NextDouble() < probability;

    /// <summary>Returns -1 or 1.</summary>
    public static int Sign() => Random.Next(2) == 0 ? -1 : 1;

    /// <summary>Random angle in radians, [0, 2π).</summary>
    public static float Angle() => Range(0f, MathHelper.TwoPi);

    /// <summary>Random unit vector.</summary>
    public static Vector2 OnUnitCircle()
    {
        float a = Angle();
        return new Vector2(MathF.Cos(a), MathF.Sin(a));
    }

    /// <summary>Random point inside a circle of the given radius.</summary>
    public static Vector2 InsideCircle(float radius) => OnUnitCircle() * radius * MathF.Sqrt(Value);

    /// <summary>Picks a random element of a list.</summary>
    public static T Pick<T>(IReadOnlyList<T> items)
    {
        if (items.Count == 0) throw new ArgumentException("Cannot pick from an empty list.", nameof(items));
        return items[Random.Next(items.Count)];
    }

    /// <summary>Picks a random element using relative weights.</summary>
    public static T PickWeighted<T>(IReadOnlyList<(T item, float weight)> items)
    {
        float total = 0f;
        foreach (var (_, w) in items) total += Math.Max(0f, w);
        if (total <= 0f) return Pick(items).item;

        float roll = Value * total;
        foreach (var (item, w) in items)
        {
            roll -= Math.Max(0f, w);
            if (roll < 0f) return item;
        }
        return items[^1].item;
    }

    /// <summary>Random color with the given saturation/value (vivid by default).</summary>
    public static Color Color(float saturation = 0.85f, float value = 1f)
        => Graphics.ColorEx.FromHsv(Range(0f, 360f), saturation, value);
}
