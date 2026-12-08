using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Core.Controllers;
using PauloPong.Core.Match;
using PauloPong.Library;
using PauloPong.Library.GameObjects;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Core.GameObjects
{
    /// <summary>Which side of the arena a player defends.</summary>
    public enum PlayerSide
    {
        Left,
        Right,
    }

    /// <summary>
    /// A paddle. Its movement comes from an <see cref="IPaddleController"/> (human or AI),
    /// so the same class is used for every kind of player.
    /// </summary>
    public class Player : BaseGameObject
    {
        public const float BaseHeight = 110f;
        public const float PaddleWidth = 18f;
        public const float MaxSpeed = 900f;

        private const float GrowFactor = 1.55f;
        private const float ShrinkFactor = 0.6f;

        private readonly SimplifiedSprite _sprite;
        private float _flash;
        private float _squash;

        /// <summary>The side this player defends.</summary>
        public PlayerSide Side { get; }

        /// <summary>Who moves this paddle.</summary>
        public IPaddleController Controller { get; set; }

        /// <summary>Display name ("PLAYER 1", "CPU"...).</summary>
        public string Name { get; set; }

        /// <summary>Main color of the paddle.</summary>
        public Color Color { get; }

        /// <summary>Seconds of "grow" power-up left.</summary>
        public float GrowTime { get; set; }

        /// <summary>Seconds of "shrink" power-down left.</summary>
        public float ShrinkTime { get; set; }

        /// <summary>True while a shield protects this player's goal (blocks one goal).</summary>
        public bool HasShield { get; set; }

        /// <summary>Direction the opponent's goal is in: +1 for the left player, -1 for the right one.</summary>
        public float Forward => Side == PlayerSide.Left ? 1f : -1f;

        public Player(PlayerSide side, IPaddleController controller, string name, float x, float centerY)
            : base(null, Vector2.Zero)
        {
            Side = side;
            Controller = controller;
            Name = name;
            Color = Theme.For(side);

            _sprite = new SimplifiedSprite(Color, PaddleWidth, BaseHeight);
            Sprite = _sprite;
            Position = new Vector2(x, centerY - BaseHeight * 0.5f);
        }

        /// <summary>Height the paddle is growing/shrinking towards, according to active effects.</summary>
        public float TargetHeight
        {
            get
            {
                float h = BaseHeight;
                if (GrowTime > 0f) h *= GrowFactor;
                if (ShrinkTime > 0f) h *= ShrinkFactor;
                return h;
            }
        }

        /// <summary>Simulates the paddle for one frame.</summary>
        public void Update(PongMatch match, float deltaTime)
        {
            // --- Effects ---
            GrowTime = Math.Max(0f, GrowTime - deltaTime);
            ShrinkTime = Math.Max(0f, ShrinkTime - deltaTime);

            float oldHeight = _sprite.Size.Y;
            float newHeight = MathEx.Damp(oldHeight, TargetHeight, 12f, deltaTime);
            if (Math.Abs(newHeight - oldHeight) > 0.01f)
            {
                // Grow from the center, not from the top.
                Position.Y -= (newHeight - oldHeight) * 0.5f;
                _sprite.Size = new Vector2(PaddleWidth, newHeight);
            }

            // --- Movement (accelerated, so it feels responsive but not robotic) ---
            float input = Controller?.GetMoveInput(this, match, deltaTime) ?? 0f;
            float targetVelocity = MathHelper.Clamp(input, -1f, 1f) * MaxSpeed;
            Velocity = new Vector2(0f, MathEx.Damp(Velocity.Y, targetVelocity, 22f, deltaTime));
            Position += Velocity * deltaTime;

            if (ClampInside(match.Arena))
            {
                Velocity = Vector2.Zero;
            }

            _flash = Math.Max(0f, _flash - deltaTime * 4f);
            _squash = MathEx.Damp(_squash, 0f, 14f, deltaTime);
        }

        /// <summary>Called when the paddle hits a ball: visual feedback.</summary>
        public void OnHit(float intensity)
        {
            _flash = 1f;
            _squash = MathHelper.Clamp(intensity, 0.3f, 1f);
        }

        /// <summary>Puts the paddle back in the middle and removes temporary effects.</summary>
        public void ResetForRound(float centerY)
        {
            Velocity = Vector2.Zero;
            Position.Y = centerY - Height * 0.5f;
        }

        /// <summary>Removes every power-up/down.</summary>
        public void ClearEffects()
        {
            GrowTime = 0f;
            ShrinkTime = 0f;
            HasShield = false;
        }

        /// <summary>Additive glow pass.</summary>
        public void DrawGlow(SpriteBatch spriteBatch)
        {
            RectangleF glow = Bounds.Inflate(26f, 30f);
            spriteBatch.DrawGlow(glow, Color * (0.35f + _flash * 0.5f));
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            // Squash: when hit, the paddle gets thinner and slightly taller for a moment.
            float squashX = 1f - _squash * 0.45f;
            float squashY = 1f + _squash * 0.12f;
            Vector2 size = new(Width * squashX, Height * squashY);
            Vector2 center = Center + new Vector2(-Forward * _squash * 6f, 0f);

            Color body = Color.Brighten(_flash * 0.8f);
            spriteBatch.FillRectangle(RectangleF.FromCenter(center, size), body);

            // Bright core line for the neon look.
            spriteBatch.FillRectangle(RectangleF.FromCenter(center, new Vector2(Math.Max(2f, size.X * 0.25f), size.Y - 8f)), Color.White * 0.55f);

            // Timers for active effects, drawn as small bars next to the paddle.
            float barX = Side == PlayerSide.Left ? Left - 10f : Right + 6f;
            if (GrowTime > 0f) DrawTimerBar(spriteBatch, barX, GrowTime / PowerUp.GrowDuration, Theme.Shield);
            if (ShrinkTime > 0f) DrawTimerBar(spriteBatch, barX + (Side == PlayerSide.Left ? -6f : 6f), ShrinkTime / PowerUp.ShrinkDuration, Theme.Player2.Darken(0.1f));
        }

        private void DrawTimerBar(SpriteBatch spriteBatch, float x, float fraction, Color color)
        {
            float h = Height * MathHelper.Clamp(fraction, 0f, 1f);
            spriteBatch.FillRectangle(new RectangleF(x, Bottom - h, 4f, h), color * 0.8f);
        }
    }
}
