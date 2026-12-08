using Microsoft.Xna.Framework;
using System;

namespace PauloPong.Library.Mathematics;

/// <summary>
/// Common math helpers for gameplay code.
/// </summary>
public static class MathEx
{
    /// <summary>Moves <paramref name="current"/> towards <paramref name="target"/> by at most <paramref name="maxDelta"/>, never overshooting.</summary>
    public static float Approach(float current, float target, float maxDelta)
    {
        if (current < target) return Math.Min(current + maxDelta, target);
        return Math.Max(current - maxDelta, target);
    }

    /// <summary>Maps <paramref name="value"/> from the range [inMin, inMax] to [outMin, outMax] (not clamped).</summary>
    public static float Remap(float value, float inMin, float inMax, float outMin, float outMax)
    {
        if (Math.Abs(inMax - inMin) < float.Epsilon) return outMin;
        return outMin + (value - inMin) * (outMax - outMin) / (inMax - inMin);
    }

    /// <summary>Same as <see cref="Remap"/>, but the result is clamped to the output range.</summary>
    public static float RemapClamped(float value, float inMin, float inMax, float outMin, float outMax)
    {
        float t = MathHelper.Clamp(InverseLerp(inMin, inMax, value), 0f, 1f);
        return MathHelper.Lerp(outMin, outMax, t);
    }

    /// <summary>Returns where <paramref name="value"/> lies between a and b as a 0..1 fraction (not clamped).</summary>
    public static float InverseLerp(float a, float b, float value)
    {
        if (Math.Abs(b - a) < float.Epsilon) return 0f;
        return (value - a) / (b - a);
    }

    /// <summary>
    /// Frame-rate independent smoothing. Use instead of <c>Lerp(a, b, 0.1f)</c> every frame.
    /// </summary>
    /// <param name="current">Current value.</param>
    /// <param name="target">Value to move towards.</param>
    /// <param name="smoothing">How fast to converge; higher is faster (roughly "1/seconds").</param>
    /// <param name="deltaTime">Frame delta time in seconds.</param>
    public static float Damp(float current, float target, float smoothing, float deltaTime)
        => MathHelper.Lerp(current, target, 1f - MathF.Exp(-smoothing * deltaTime));

    /// <summary>Frame-rate independent smoothing for vectors. See <see cref="Damp(float,float,float,float)"/>.</summary>
    public static Vector2 Damp(Vector2 current, Vector2 target, float smoothing, float deltaTime)
        => Vector2.Lerp(current, target, 1f - MathF.Exp(-smoothing * deltaTime));

    /// <summary>Wraps a value into the range [min, max).</summary>
    public static float Wrap(float value, float min, float max)
    {
        float range = max - min;
        if (range <= 0f) return min;
        return value - range * MathF.Floor((value - min) / range);
    }

    /// <summary>Wraps an integer into the range [min, max).</summary>
    public static int Wrap(int value, int min, int max)
    {
        int range = max - min;
        if (range <= 0) return min;
        int result = (value - min) % range;
        return (result < 0 ? result + range : result) + min;
    }

    /// <summary>Oscillates between 0 and <paramref name="length"/>.</summary>
    public static float PingPong(float t, float length)
    {
        if (length <= 0f) return 0f;
        t = Wrap(t, 0f, length * 2f);
        return length - Math.Abs(t - length);
    }

    /// <summary>A 0..1 sine wave with the given frequency (Hz) — handy for pulsing effects.</summary>
    public static float Pulse(float time, float frequency = 1f)
        => 0.5f + 0.5f * MathF.Sin(time * MathHelper.TwoPi * frequency);
}
