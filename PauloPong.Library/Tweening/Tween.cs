using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace PauloPong.Library.Tweening;

/// <summary>
/// Animates a float value over time. Created through <see cref="TweenManager"/>.
/// Configure it fluently: <c>tweens.To(0, 1, 0.5f, v => alpha = v).SetEase(Easing.QuadOut).OnComplete(...)</c>.
/// </summary>
public sealed class Tween
{
    private readonly Action<float> _setter;
    private Func<float, float> _ease = Easing.QuadOut;
    private Action _onComplete;
    private float _delay;
    private int _loops;
    private bool _yoyo;
    private bool _forward = true;

    public float From { get; }
    public float To { get; }
    public float Duration { get; }
    public float Elapsed { get; private set; }

    /// <summary>True when the tween finished or was killed.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>When true, the tween uses unscaled time (keeps running during pause/hit-stop).</summary>
    public bool IgnoreTimeScale { get; private set; }

    internal Tween(float from, float to, float duration, Action<float> setter)
    {
        From = from;
        To = to;
        Duration = Math.Max(0.0001f, duration);
        _setter = setter ?? throw new ArgumentNullException(nameof(setter));
    }

    public Tween SetEase(Func<float, float> ease) { _ease = ease ?? Easing.Linear; return this; }
    public Tween SetDelay(float seconds) { _delay = Math.Max(0f, seconds); return this; }

    /// <summary>Repeats the tween. -1 loops forever. With yoyo, it goes back and forth.</summary>
    public Tween SetLoops(int loops, bool yoyo = false) { _loops = loops; _yoyo = yoyo; return this; }
    public Tween SetUnscaled(bool unscaled = true) { IgnoreTimeScale = unscaled; return this; }
    public Tween OnComplete(Action action) { _onComplete += action; return this; }

    /// <summary>Stops the tween without calling OnComplete.</summary>
    public void Kill() => IsFinished = true;

    /// <summary>Jumps to the end value and calls OnComplete.</summary>
    public void Complete()
    {
        if (IsFinished) return;
        _setter(To);
        IsFinished = true;
        _onComplete?.Invoke();
    }

    internal void Update(float deltaTime)
    {
        if (IsFinished) return;

        if (_delay > 0f)
        {
            _delay -= deltaTime;
            if (_delay > 0f) return;
            deltaTime = -_delay;
            _delay = 0f;
        }

        Elapsed += deltaTime;
        float t = MathHelper.Clamp(Elapsed / Duration, 0f, 1f);
        float eased = _ease(_forward ? t : 1f - t);
        _setter(MathHelper.Lerp(From, To, eased));

        if (t < 1f) return;

        if (_loops != 0)
        {
            if (_loops > 0) _loops--;
            Elapsed = 0f;
            if (_yoyo) _forward = !_forward;
            return;
        }

        IsFinished = true;
        _onComplete?.Invoke();
    }
}

/// <summary>
/// Owns and updates tweens. <see cref="Scenes.Scene"/> exposes one as <c>Tweens</c>.
/// </summary>
public sealed class TweenManager
{
    private readonly List<Tween> _tweens = new();
    private readonly List<Tween> _pending = new();

    /// <summary>Number of running tweens.</summary>
    public int Count => _tweens.Count + _pending.Count;

    /// <summary>Creates a tween that animates from one value to another, calling <paramref name="setter"/> every frame.</summary>
    public Tween To(float from, float to, float duration, Action<float> setter)
    {
        var tween = new Tween(from, to, duration, setter);
        _pending.Add(tween);
        return tween;
    }

    /// <summary>Animates a <see cref="Vector2"/>.</summary>
    public Tween To(Vector2 from, Vector2 to, float duration, Action<Vector2> setter)
        => To(0f, 1f, duration, t => setter(Vector2.Lerp(from, to, t)));

    /// <summary>Animates a <see cref="Color"/>.</summary>
    public Tween To(Color from, Color to, float duration, Action<Color> setter)
        => To(0f, 1f, duration, t => setter(Color.Lerp(from, to, t)));

    /// <summary>Stops every tween.</summary>
    public void Clear()
    {
        _tweens.Clear();
        _pending.Clear();
    }

    /// <summary>Advances all tweens.</summary>
    /// <param name="deltaTime">Scaled delta time.</param>
    /// <param name="unscaledDeltaTime">Real delta time, used by tweens marked with <see cref="Tween.SetUnscaled"/>.</param>
    public void Update(float deltaTime, float unscaledDeltaTime)
    {
        if (_pending.Count > 0)
        {
            _tweens.AddRange(_pending);
            _pending.Clear();
        }

        for (int i = 0; i < _tweens.Count; i++)
        {
            Tween tween = _tweens[i];
            tween.Update(tween.IgnoreTimeScale ? unscaledDeltaTime : deltaTime);
        }

        _tweens.RemoveAll(t => t.IsFinished);
    }
}
