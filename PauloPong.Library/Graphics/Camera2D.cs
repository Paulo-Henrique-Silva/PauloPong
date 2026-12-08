using Microsoft.Xna.Framework;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Library.Graphics;

/// <summary>
/// A simple 2D camera with zoom, rotation and trauma-based screen shake.
/// </summary>
/// <example>
/// <code>
/// camera.Update(Time.UnscaledDeltaTime);
/// spriteBatch.Begin(transformMatrix: camera.GetTransform());
/// </code>
/// </example>
public class Camera2D
{
    private float _trauma;
    private float _shakeTime;
    private Vector2 _shakeOffset;
    private float _shakeRotation;

    /// <summary>World position shown at the camera <see cref="Origin"/> (by default, the top-left of the screen).</summary>
    public Vector2 Position { get; set; }

    /// <summary>Screen point the camera rotates and zooms around. Usually the screen center.</summary>
    public Vector2 Origin { get; set; }

    /// <summary>Zoom factor (1 = no zoom).</summary>
    public float Zoom { get; set; } = 1f;

    /// <summary>Camera rotation in radians.</summary>
    public float Rotation { get; set; }

    /// <summary>Maximum shake offset in pixels at trauma = 1.</summary>
    public float MaxShakeOffset { get; set; } = 18f;

    /// <summary>Maximum shake rotation in radians at trauma = 1.</summary>
    public float MaxShakeRotation { get; set; } = 0.025f;

    /// <summary>How much trauma is removed per second.</summary>
    public float TraumaDecay { get; set; } = 1.6f;

    /// <summary>Shake frequency; higher values shake faster.</summary>
    public float ShakeFrequency { get; set; } = 28f;

    /// <summary>Current shake intensity (0..1).</summary>
    public float Trauma => _trauma;

    /// <summary>Current shake offset applied to the view.</summary>
    public Vector2 ShakeOffset => _shakeOffset;

    public Camera2D() { }

    public Camera2D(Vector2 origin)
    {
        Origin = origin;
        Position = origin;
    }

    /// <summary>
    /// Adds screen shake. Trauma is clamped to 0..1, and the shake strength is trauma², so small
    /// hits feel subtle and big hits feel strong.
    /// </summary>
    public void Shake(float trauma) => _trauma = MathHelper.Clamp(_trauma + trauma, 0f, 1f);

    /// <summary>Stops all shaking immediately.</summary>
    public void StopShake()
    {
        _trauma = 0f;
        _shakeOffset = Vector2.Zero;
        _shakeRotation = 0f;
    }

    /// <summary>Updates the shake. Pass unscaled delta time if the shake should continue during hit-stop.</summary>
    public void Update(float deltaTime)
    {
        _shakeTime += deltaTime * ShakeFrequency;

        if (_trauma <= 0f)
        {
            _shakeOffset = Vector2.Zero;
            _shakeRotation = 0f;
            return;
        }

        float shake = _trauma * _trauma;

        // Sum of sines gives smooth, noise-like motion without a noise library.
        _shakeOffset = new Vector2(
            Wobble(_shakeTime, 1.0f, 0.0f),
            Wobble(_shakeTime, 1.3f, 17.0f)) * MaxShakeOffset * shake;
        _shakeRotation = Wobble(_shakeTime, 0.8f, 41.0f) * MaxShakeRotation * shake;

        _trauma = Math.Max(0f, _trauma - TraumaDecay * deltaTime);
    }

    private static float Wobble(float t, float frequency, float seed)
        => (MathF.Sin(t * frequency + seed) + MathF.Sin(t * frequency * 2.3f + seed * 1.7f) * 0.5f) / 1.5f;

    /// <summary>The matrix to pass to <c>SpriteBatch.Begin(transformMatrix: ...)</c>.</summary>
    public Matrix GetTransform()
    {
        Vector2 position = Position + _shakeOffset;
        return Matrix.CreateTranslation(-position.X, -position.Y, 0f)
             * Matrix.CreateRotationZ(Rotation + _shakeRotation)
             * Matrix.CreateScale(Zoom, Zoom, 1f)
             * Matrix.CreateTranslation(Origin.X, Origin.Y, 0f);
    }

    /// <summary>Converts a screen point into world coordinates.</summary>
    public Vector2 ScreenToWorld(Vector2 screen) => Vector2.Transform(screen, Matrix.Invert(GetTransform()));

    /// <summary>Converts a world point into screen coordinates.</summary>
    public Vector2 WorldToScreen(Vector2 world) => Vector2.Transform(world, GetTransform());

    /// <summary>Smoothly moves the camera towards a target (frame-rate independent).</summary>
    public void Follow(Vector2 target, float smoothing, float deltaTime)
        => Position = MathEx.Damp(Position, target, smoothing, deltaTime);
}
