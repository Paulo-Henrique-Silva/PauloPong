using System;
using System.Collections.Generic;

namespace PauloPong.Library.Utilities;

/// <summary>
/// Reuses objects to avoid garbage collection spikes (bullets, enemies, effects...).
/// </summary>
public sealed class ObjectPool<T> where T : class
{
    private readonly Stack<T> _available = new();
    private readonly Func<T> _factory;
    private readonly Action<T> _onGet;
    private readonly Action<T> _onReturn;

    /// <summary>Objects waiting in the pool.</summary>
    public int AvailableCount => _available.Count;

    /// <param name="factory">Creates a new object when the pool is empty.</param>
    /// <param name="onGet">Optional reset logic when an object leaves the pool.</param>
    /// <param name="onReturn">Optional cleanup logic when an object returns to the pool.</param>
    /// <param name="prewarm">Number of objects to create up front.</param>
    public ObjectPool(Func<T> factory, Action<T> onGet = null, Action<T> onReturn = null, int prewarm = 0)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _onGet = onGet;
        _onReturn = onReturn;

        for (int i = 0; i < prewarm; i++) _available.Push(_factory());
    }

    /// <summary>Takes an object from the pool (or creates one).</summary>
    public T Get()
    {
        T item = _available.Count > 0 ? _available.Pop() : _factory();
        _onGet?.Invoke(item);
        return item;
    }

    /// <summary>Returns an object to the pool.</summary>
    public void Return(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _onReturn?.Invoke(item);
        _available.Push(item);
    }
}
