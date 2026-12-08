using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Library.Particles;

/// <summary>Visual shape used to draw particles.</summary>
public enum ParticleShape
{
    /// <summary>Solid square (pixel art friendly).</summary>
    Square,
    /// <summary>Anti-aliased filled circle.</summary>
    Circle,
    /// <summary>Soft glow; best drawn with additive blending.</summary>
    Glow,
    /// <summary>A thin streak stretched along the particle velocity.</summary>
    Spark,
}

/// <summary>
/// Describes how particles are emitted. Create one per effect and reuse it.
/// </summary>
public sealed class ParticleEmitterSettings
{
    public float MinSpeed { get; set; } = 60f;
    public float MaxSpeed { get; set; } = 240f;
    /// <summary>Main emission direction in radians (0 = right).</summary>
    public float Direction { get; set; }
    /// <summary>Full spread angle in radians. 2π emits in every direction.</summary>
    public float Spread { get; set; } = MathHelper.TwoPi;
    public float MinLife { get; set; } = 0.3f;
    public float MaxLife { get; set; } = 0.8f;
    public float MinSize { get; set; } = 2f;
    public float MaxSize { get; set; } = 6f;
    /// <summary>Size multiplier reached at the end of the particle life.</summary>
    public float EndSizeFactor { get; set; } = 0f;
    public Color StartColor { get; set; } = Color.White;
    public Color EndColor { get; set; } = Color.Transparent;
    /// <summary>Constant acceleration (e.g. gravity) in px/s².</summary>
    public Vector2 Gravity { get; set; } = Vector2.Zero;
    /// <summary>Velocity damping per second (0 = none, 3 = strong).</summary>
    public float Drag { get; set; } = 1.5f;
    public ParticleShape Shape { get; set; } = ParticleShape.Square;
    /// <summary>Random spawn radius around the emission point.</summary>
    public float SpawnRadius { get; set; }

    /// <summary>Returns a copy, handy to make variations of an effect.</summary>
    public ParticleEmitterSettings Clone() => (ParticleEmitterSettings)MemberwiseClone();
}

/// <summary>
/// A fast, allocation-free particle system with a fixed capacity.
/// </summary>
public sealed class ParticleSystem
{
    private struct Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 Gravity;
        public float Drag;
        public float Life;
        public float MaxLife;
        public float StartSize;
        public float EndSize;
        public Color StartColor;
        public Color EndColor;
        public ParticleShape Shape;
    }

    private readonly Particle[] _particles;
    private int _count;

    /// <summary>Number of particles alive.</summary>
    public int Count => _count;

    /// <summary>Maximum number of particles alive at once. Extra emissions are ignored.</summary>
    public int Capacity => _particles.Length;

    public ParticleSystem(int capacity = 2048)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _particles = new Particle[capacity];
    }

    /// <summary>Emits <paramref name="count"/> particles at a position.</summary>
    public void Emit(Vector2 position, int count, ParticleEmitterSettings settings, Color? colorOverride = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        for (int i = 0; i < count && _count < _particles.Length; i++)
        {
            float angle = settings.Direction + Rng.Range(-0.5f, 0.5f) * settings.Spread;
            float speed = Rng.Range(settings.MinSpeed, settings.MaxSpeed);
            float life = Rng.Range(settings.MinLife, settings.MaxLife);
            float size = Rng.Range(settings.MinSize, settings.MaxSize);
            Color start = colorOverride ?? settings.StartColor;

            _particles[_count++] = new Particle
            {
                Position = position + (settings.SpawnRadius > 0f ? Rng.InsideCircle(settings.SpawnRadius) : Vector2.Zero),
                Velocity = Vector2Extensions.FromAngle(angle) * speed,
                Gravity = settings.Gravity,
                Drag = settings.Drag,
                Life = life,
                MaxLife = life,
                StartSize = size,
                EndSize = size * settings.EndSizeFactor,
                StartColor = start,
                EndColor = colorOverride.HasValue ? start * 0f : settings.EndColor,
                Shape = settings.Shape,
            };
        }
    }

    /// <summary>Removes every particle.</summary>
    public void Clear() => _count = 0;

    /// <summary>Simulates particles.</summary>
    public void Update(float deltaTime)
    {
        for (int i = _count - 1; i >= 0; i--)
        {
            ref Particle p = ref _particles[i];
            p.Life -= deltaTime;

            if (p.Life <= 0f)
            {
                // Swap-remove keeps the array packed without allocations.
                _particles[i] = _particles[--_count];
                continue;
            }

            p.Velocity += p.Gravity * deltaTime;
            if (p.Drag > 0f) p.Velocity *= MathF.Exp(-p.Drag * deltaTime);
            p.Position += p.Velocity * deltaTime;
        }
    }

    /// <summary>Draws particles. Call inside an active <see cref="SpriteBatch.Begin"/>.</summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        for (int i = 0; i < _count; i++)
        {
            ref Particle p = ref _particles[i];
            float t = 1f - p.Life / p.MaxLife;
            float size = MathHelper.Lerp(p.StartSize, p.EndSize, t);
            Color color = Color.Lerp(p.StartColor, p.EndColor, t);

            switch (p.Shape)
            {
                case ParticleShape.Circle:
                    spriteBatch.FillCircle(p.Position, size * 0.5f, color);
                    break;
                case ParticleShape.Glow:
                    spriteBatch.DrawGlow(p.Position, size, color);
                    break;
                case ParticleShape.Spark:
                    float length = Math.Max(size, p.Velocity.Length() * 0.04f);
                    spriteBatch.FillRectangle(p.Position, new Vector2(length, Math.Max(1f, size * 0.35f)), p.Velocity.ToAngle(), color);
                    break;
                default:
                    spriteBatch.FillRectangle(p.Position, new Vector2(size), 0f, color);
                    break;
            }
        }
    }
}
