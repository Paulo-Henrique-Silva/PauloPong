using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Core.GameObjects
{
    /// <summary>Kinds of power-up. They are collected by hitting them with the ball.</summary>
    public enum PowerUpType
    {
        /// <summary>The player who last hit the ball gets a bigger paddle.</summary>
        Grow,
        /// <summary>The opponent's paddle shrinks.</summary>
        Shrink,
        /// <summary>The ball splits into three.</summary>
        MultiBall,
        /// <summary>A barrier protects the goal of the player who last hit the ball, once.</summary>
        Shield,
        /// <summary>The ball gets much faster.</summary>
        Turbo,
    }

    /// <summary>
    /// A collectible that floats in the middle of the arena.
    /// </summary>
    public class PowerUp
    {
        public const float GrowDuration = 10f;
        public const float ShrinkDuration = 8f;
        public const float Lifetime = 11f;
        public const float Radius = 20f;

        private float _age;

        public PowerUpType Type { get; }
        public Vector2 Center { get; private set; }
        public bool IsCollected { get; set; }

        /// <summary>True when it should be removed (collected or expired).</summary>
        public bool IsDead => IsCollected || _age >= Lifetime;

        public PowerUp(PowerUpType type, Vector2 center)
        {
            Type = type;
            Center = center;
        }

        /// <summary>Color that identifies the type.</summary>
        public Color Color => ColorOf(Type);

        /// <summary>One or two letters drawn inside the power-up.</summary>
        public string Symbol => Type switch
        {
            PowerUpType.Grow => "+",
            PowerUpType.Shrink => "-",
            PowerUpType.MultiBall => "3",
            PowerUpType.Shield => "S",
            PowerUpType.Turbo => ">",
            _ => "?",
        };

        /// <summary>Text shown when collected.</summary>
        public string Label => Type switch
        {
            PowerUpType.Grow => "BIG PADDLE!",
            PowerUpType.Shrink => "SHRINK!",
            PowerUpType.MultiBall => "MULTI BALL!",
            PowerUpType.Shield => "SHIELD!",
            PowerUpType.Turbo => "TURBO!",
            _ => "",
        };

        public static Color ColorOf(PowerUpType type) => type switch
        {
            PowerUpType.Grow => new Color(90, 255, 120),
            PowerUpType.Shrink => new Color(255, 80, 80),
            PowerUpType.MultiBall => new Color(255, 220, 60),
            PowerUpType.Shield => Theme.Shield,
            PowerUpType.Turbo => new Color(170, 110, 255),
            _ => Color.White,
        };

        public void Update(float deltaTime)
        {
            _age += deltaTime;

            // Gentle floating motion.
            Center += new Vector2(0f, MathF.Sin(_age * 2.2f) * 12f * deltaTime);
        }

        /// <summary>True if the ball touches the power-up (circle vs. rectangle).</summary>
        public bool Touches(Ball ball)
        {
            RectangleF b = ball.Bounds;
            Vector2 closest = b.ClampPoint(Center);
            return Vector2.DistanceSquared(closest, Center) < Radius * Radius;
        }

        // Spawn pop-in and blink before expiring.
        private float VisibleScale => Math.Min(1f, _age * 5f);
        private bool IsBlinkingOff => Lifetime - _age < 2.5f && MathF.Sin(_age * 30f) < 0f;

        public void DrawGlow(SpriteBatch spriteBatch)
        {
            if (IsBlinkingOff) return;
            float pulse = MathEx.Pulse(_age, 1.5f);
            spriteBatch.DrawGlow(Center, Radius * (2.4f + pulse * 0.6f) * VisibleScale, Color * 0.55f);
        }

        public void Draw(SpriteBatch spriteBatch, PixelFont font)
        {
            if (IsBlinkingOff) return;

            float scale = VisibleScale * (1f + MathEx.Pulse(_age, 1.5f) * 0.08f);
            float rotation = _age * 1.5f;

            // Rotating diamond frame + inner core.
            spriteBatch.FillRectangle(Center, new Vector2(Radius * 1.55f * scale), rotation, Color);
            spriteBatch.FillRectangle(Center, new Vector2(Radius * 1.25f * scale), rotation, Theme.Background);
            spriteBatch.FillCircle(Center, Radius * 0.62f * scale, Color * 0.25f);

            font.DrawString(spriteBatch, Symbol, Center, Color.White, 3f * scale, new Vector2(0.5f));
        }
    }
}
