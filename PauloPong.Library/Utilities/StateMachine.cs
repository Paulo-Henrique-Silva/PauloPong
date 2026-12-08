using System;
using System.Collections.Generic;

namespace PauloPong.Library.Utilities;

/// <summary>
/// A small finite state machine keyed by an enum (or any value type).
/// </summary>
/// <example>
/// <code>
/// var fsm = new StateMachine&lt;GameState&gt;(GameState.Countdown);
/// fsm.Configure(GameState.Playing, onEnter: StartBall, onUpdate: dt => UpdatePlay(dt));
/// fsm.Update(Time.DeltaTime);
/// </code>
/// </example>
public sealed class StateMachine<TState> where TState : struct
{
    private sealed class StateCallbacks
    {
        public Action OnEnter;
        public Action<float> OnUpdate;
        public Action OnExit;
    }

    private readonly Dictionary<TState, StateCallbacks> _states = new();
    private bool _started;

    /// <summary>The active state.</summary>
    public TState Current { get; private set; }

    /// <summary>The state active before the last transition.</summary>
    public TState Previous { get; private set; }

    /// <summary>Seconds spent in the current state.</summary>
    public float TimeInState { get; private set; }

    /// <summary>Raised after every transition with (from, to).</summary>
    public event Action<TState, TState> StateChanged;

    public StateMachine(TState initial)
    {
        Current = initial;
        Previous = initial;
    }

    /// <summary>Registers callbacks for a state. Calling it again for the same state replaces them.</summary>
    public StateMachine<TState> Configure(TState state, Action onEnter = null, Action<float> onUpdate = null, Action onExit = null)
    {
        _states[state] = new StateCallbacks { OnEnter = onEnter, OnUpdate = onUpdate, OnExit = onExit };
        return this;
    }

    /// <summary>Returns true if the current state equals <paramref name="state"/>.</summary>
    public bool Is(TState state) => EqualityComparer<TState>.Default.Equals(Current, state);

    /// <summary>Changes state, calling OnExit of the old one and OnEnter of the new one.</summary>
    /// <param name="state">The new state.</param>
    /// <param name="allowReenter">When false (default), changing to the current state does nothing.</param>
    public void ChangeState(TState state, bool allowReenter = false)
    {
        if (!allowReenter && _started && Is(state)) return;

        if (_started && _states.TryGetValue(Current, out var old)) old.OnExit?.Invoke();

        Previous = Current;
        Current = state;
        TimeInState = 0f;
        _started = true;

        if (_states.TryGetValue(Current, out var next)) next.OnEnter?.Invoke();
        StateChanged?.Invoke(Previous, Current);
    }

    /// <summary>Updates the current state. The first call enters the initial state.</summary>
    public void Update(float deltaTime)
    {
        if (!_started)
        {
            _started = true;
            if (_states.TryGetValue(Current, out var first)) first.OnEnter?.Invoke();
        }

        TimeInState += deltaTime;
        if (_states.TryGetValue(Current, out var callbacks)) callbacks.OnUpdate?.Invoke(deltaTime);
    }
}
