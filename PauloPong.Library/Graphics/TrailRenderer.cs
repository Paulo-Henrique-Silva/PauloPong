using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace PauloPong.Library.Graphics;

/// <summary>
/// Records the recent positions of a moving object and draws a fading trail behind it.
/// </summary>
public sealed class TrailRenderer
{
    private readonly Vector2[] _points;
    private int _start;
    private int _count;
    private float _timer;

    /// <summary>Seconds between recorded points.</summary>
    public float SampleInterval { get; set; } = 1f / 120f;

    /// <summary>Trail color at the head.</summary>
    public Color Color { get; set; } = Color.White;

    /// <summary>Size of the head of the trail, in pixels.</summary>
    public float Width { get; set; } = 10f;

    /// <summary>Use circles (true) or squares (false) for the trail.</summary>
    public bool Round { get; set; } = true;

    /// <summary>Maximum number of recorded points.</summary>
    public int Capacity => _points.Length;

    public TrailRenderer(int length = 16)
    {
        if (length < 2) throw new ArgumentOutOfRangeException(nameof(length));
        _points = new Vector2[length];
    }

    /// <summary>Removes all points (call after teleporting the object).</summary>
    public void Clear()
    {
        _count = 0;
        _start = 0;
        _timer = 0f;
    }

    /// <summary>Records the current position of the object.</summary>
    public void Update(Vector2 position, float deltaTime)
    {
        _timer += deltaTime;
        if (_count > 0 && _timer < SampleInterval) return;
        _timer = 0f;

        int index = (_start + _count) % _points.Length;
        _points[index] = position;

        if (_count < _points.Length) _count++;
        else _start = (_start + 1) % _points.Length;
    }

    /// <summary>Draws the trail, from the oldest (faint, thin) to the newest (bright, wide) point.</summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        for (int i = 0; i < _count; i++)
        {
            float t = (i + 1) / (float)_count; // 0 = oldest, 1 = newest
            Vector2 p = _points[(_start + i) % _points.Length];
            float size = Width * MathHelper.Lerp(0.25f, 1f, t);
            Color color = Color * (t * t * 0.6f);

            if (Round) spriteBatch.FillCircle(p, size * 0.5f, color);
            else spriteBatch.FillRectangle(p, new Vector2(size), 0f, color);
        }
    }
}
