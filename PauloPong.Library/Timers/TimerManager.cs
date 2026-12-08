using System;
using System.Collections.Generic;

namespace PauloPong.Library.Timers;

/// <summary>
/// A handle to a scheduled action. Call <see cref="Cancel"/> to stop it.
/// </summary>
public sealed class TimerHandle
{
    internal float Remaining;
    internal float Interval;
    internal int RepeatsLeft; // -1 = forever
    internal Action Action;
    internal bool Unscaled;

    /// <summary>True when the timer completed or was cancelled.</summary>
    public bool IsDone { get; internal set; }

    /// <summary>Seconds until the next call.</summary>
    public float TimeLeft => Math.Max(0f, Remaining);

    /// <summary>Stops the timer.</summary>
    public void Cancel() => IsDone = true;
}

/// <summary>
/// Schedules delayed and repeating actions without coroutines.
/// <see cref="Scenes.Scene"/> exposes one as <c>Timers</c>.
/// </summary>
public sealed class TimerManager
{
    private readonly List<TimerHandle> _timers = new();
    private readonly List<TimerHandle> _pending = new();

    /// <summary>Number of active timers.</summary>
    public int Count => _timers.Count + _pending.Count;

    /// <summary>Runs <paramref name="action"/> once after <paramref name="seconds"/>.</summary>
    public TimerHandle After(float seconds, Action action, bool unscaled = false)
        => Add(seconds, seconds, 0, action, unscaled);

    /// <summary>Runs <paramref name="action"/> every <paramref name="seconds"/>. <paramref name="times"/> = -1 repeats forever.</summary>
    public TimerHandle Every(float seconds, Action action, int times = -1, bool unscaled = false)
    {
        if (times == 0) throw new ArgumentOutOfRangeException(nameof(times));
        return Add(seconds, seconds, times < 0 ? -1 : times - 1, action, unscaled);
    }

    private TimerHandle Add(float delay, float interval, int repeats, Action action, bool unscaled)
    {
        ArgumentNullException.ThrowIfNull(action);
        var handle = new TimerHandle
        {
            Remaining = delay,
            Interval = Math.Max(0.0001f, interval),
            RepeatsLeft = repeats,
            Action = action,
            Unscaled = unscaled,
        };
        _pending.Add(handle);
        return handle;
    }

    /// <summary>Cancels every timer.</summary>
    public void Clear()
    {
        foreach (var t in _timers) t.IsDone = true;
        foreach (var t in _pending) t.IsDone = true;
        _timers.Clear();
        _pending.Clear();
    }

    /// <summary>Advances all timers.</summary>
    public void Update(float deltaTime, float unscaledDeltaTime)
    {
        if (_pending.Count > 0)
        {
            _timers.AddRange(_pending);
            _pending.Clear();
        }

        for (int i = 0; i < _timers.Count; i++)
        {
            TimerHandle timer = _timers[i];
            if (timer.IsDone) continue;

            timer.Remaining -= timer.Unscaled ? unscaledDeltaTime : deltaTime;
            if (timer.Remaining > 0f) continue;

            timer.Action();

            if (timer.RepeatsLeft == 0)
            {
                timer.IsDone = true;
            }
            else
            {
                if (timer.RepeatsLeft > 0) timer.RepeatsLeft--;
                timer.Remaining += timer.Interval;
            }
        }

        _timers.RemoveAll(t => t.IsDone);
    }
}
