using Microsoft.Xna.Framework;
using System;

namespace PauloPong.Library;

/// <summary>
/// Global, frame-rate independent time information.
/// </summary>
/// <remarks>
/// Updated once per frame by <see cref="BaseGame"/>. Use <see cref="DeltaTime"/> for gameplay so that
/// slow motion (<see cref="TimeScale"/>) and hit-stop (<see cref="Freeze"/>) affect it, and
/// <see cref="UnscaledDeltaTime"/> for things that must never slow down (menus, UI animations).
/// </remarks>
public static class Time
{
    private static float s_freezeRemaining;

    /// <summary>Seconds elapsed since the last frame, affected by <see cref="TimeScale"/> and <see cref="Freeze"/>.</summary>
    public static float DeltaTime { get; private set; }

    /// <summary>Seconds elapsed since the last frame, ignoring time scale and freezes.</summary>
    public static float UnscaledDeltaTime { get; private set; }

    /// <summary>Total scaled seconds since the game started.</summary>
    public static float TotalTime { get; private set; }

    /// <summary>Total real seconds since the game started.</summary>
    public static float UnscaledTotalTime { get; private set; }

    /// <summary>Number of frames since the game started.</summary>
    public static long FrameCount { get; private set; }

    /// <summary>Multiplier applied to <see cref="DeltaTime"/>. 1 = normal speed, 0.5 = slow motion, 0 = paused.</summary>
    public static float TimeScale { get; set; } = 1f;

    /// <summary>The largest delta time allowed in a single frame. Prevents huge jumps after a hitch or a breakpoint.</summary>
    public static float MaxDeltaTime { get; set; } = 1f / 15f;

    /// <summary>True while a <see cref="Freeze"/> (hit-stop) is active.</summary>
    public static bool IsFrozen => s_freezeRemaining > 0f;

    /// <summary>
    /// Stops scaled time for the given real-time duration. Great for "hit-stop" impact effects.
    /// Calling it while already frozen keeps the longest remaining duration.
    /// </summary>
    public static void Freeze(float seconds) => s_freezeRemaining = Math.Max(s_freezeRemaining, seconds);

    /// <summary>Advances the clock. Called by <see cref="BaseGame"/>; only call it yourself if you run your own loop.</summary>
    public static void Update(GameTime gameTime)
    {
        float raw = (float)gameTime.ElapsedGameTime.TotalSeconds;
        UnscaledDeltaTime = Math.Min(raw, MaxDeltaTime);
        UnscaledTotalTime += UnscaledDeltaTime;
        FrameCount++;

        if (s_freezeRemaining > 0f)
        {
            s_freezeRemaining -= UnscaledDeltaTime;
            DeltaTime = 0f;
            return;
        }

        DeltaTime = UnscaledDeltaTime * Math.Max(0f, TimeScale);
        TotalTime += DeltaTime;
    }

    /// <summary>Resets scale and freeze state (useful when changing scenes).</summary>
    public static void ResetScale()
    {
        TimeScale = 1f;
        s_freezeRemaining = 0f;
    }
}
