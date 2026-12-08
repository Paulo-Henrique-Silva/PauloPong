using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Library.GameObjects;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Core.GameObjects
{
    /// <summary>
    /// The ball. Moves in pixels per second, can curve (spin), speeds up on every paddle hit and
    /// turns into a fireball (worth double points) during long rallies.
    /// </summary>
    public class Ball : BaseGameObject
    {
        public const float BallSize = 16f;
        public const float ServeSpeed = 480f;
        public const float SpeedPerHit = 32f;
        public const float MaxSpeed = 1450f;

        /// <summary>Paddle hits in a row needed to ignite the ball.</summary>
        public const int FireballRally = 8;

        /// <summary>The steepest angle (from horizontal) the ball can travel at.</summary>
        private static readonly float MaxAngle = MathHelper.ToRadians(60f);

        private readonly TrailRenderer _trail = new(18) { Width = BallSize };
        private float _pulse;

        /// <summary>Curve applied to the path, in radians per second. Decays over time.</summary>
        public float Spin { get; set; }

        /// <summary>Who touched the ball last (null right after a serve).</summary>
        public Player LastHitBy { get; set; }

        /// <summary>Number of paddle hits since this ball was served.</summary>
        public int HitCounter { get; private set; }

        /// <summary>True when the rally is long enough: the ball is on fire and worth 2 points.</summary>
        public bool IsFireball => HitCounter >= FireballRally;

        /// <summary>Current speed in pixels per second.</summary>
        public float Speed => Velocity.Length();

        public Ball(Vector2 center) : base(null, Vector2.Zero)
        {
            Size = new Vector2(BallSize);
            Center = center;
        }

        /// <summary>Main color, depending on the state of the ball.</summary>
        public Color Color => IsFireball ? Theme.Fireball : LastHitBy?.Color.Brighten(0.55f) ?? Theme.Ball;

        /// <summary>Places the ball at a point and launches it towards a side, with a random angle.</summary>
        public void Serve(Vector2 center, float directionX, float speed = ServeSpeed)
        {
            Center = center;
            float angle = Rng.Range(-0.45f, 0.45f);
            Velocity = new Vector2(MathF.Cos(angle) * Math.Sign(directionX), MathF.Sin(angle)) * speed;
            Spin = 0f;
            LastHitBy = null;
            HitCounter = 0;
            _trail.Clear();
        }

        /// <summary>Copies the state of another ball (used by the multi-ball power-up).</summary>
        public void CopyFrom(Ball other, float angleOffset)
        {
            Center = other.Center;
            Velocity = other.Velocity.Rotated(angleOffset);
            Spin = -other.Spin;
            LastHitBy = other.LastHitBy;
            HitCounter = other.HitCounter;
            _trail.Clear();
        }

        /// <summary>
        /// Moves the ball by a small time step and bounces it on the top/bottom walls.
        /// </summary>
        /// <returns>True if the ball bounced on a wall during this step.</returns>
        public bool Step(float dt, RectangleF arena)
        {
            // Curve: rotate the velocity a little every step, and let the spin fade out.
            if (Math.Abs(Spin) > 0.001f)
            {
                Velocity = Velocity.Rotated(Spin * dt);
                Spin *= MathF.Exp(-1.2f * dt);
                Velocity = LimitAngle(Velocity);
            }

            Position += Velocity * dt;

            bool bounced = false;
            if (Top < arena.Top)
            {
                Position.Y = arena.Top;
                Velocity.Y = Math.Abs(Velocity.Y);
                Spin *= -0.5f;
                bounced = true;
            }
            else if (Bottom > arena.Bottom)
            {
                Position.Y = arena.Bottom - Height;
                Velocity.Y = -Math.Abs(Velocity.Y);
                Spin *= -0.5f;
                bounced = true;
            }

            return bounced;
        }

        /// <summary>
        /// Bounces the ball off a paddle. The angle depends on where it hits the paddle (center = straight,
        /// edges = steep) and the paddle movement adds spin.
        /// </summary>
        /// <returns>The hit intensity (0..1) for effects.</returns>
        public float BounceOff(Player paddle)
        {
            float offset = MathHelper.Clamp((Center.Y - paddle.Center.Y) / (paddle.Height * 0.5f), -1f, 1f);
            float angle = offset * MaxAngle * 0.9f;

            float speed = Math.Min(Speed + SpeedPerHit, MaxSpeed);

            // Hitting with the very edge of the paddle is a "power shot".
            bool edgeShot = Math.Abs(offset) > 0.8f;
            if (edgeShot) speed = Math.Min(speed * 1.12f, MaxSpeed);

            Velocity = new Vector2(MathF.Cos(angle) * paddle.Forward, MathF.Sin(angle)) * speed;

            // Moving the paddle while hitting curves the ball in the direction of the movement.
            float paddleMotion = paddle.Velocity.Y / Player.MaxSpeed;
            Spin = Math.Sign(Velocity.X) * paddleMotion * 1.6f;

            // Push the ball out of the paddle so it cannot hit twice.
            Position.X = paddle.Side == PlayerSide.Left ? paddle.Right : paddle.Left - Width;

            LastHitBy = paddle;
            HitCounter++;

            return MathHelper.Clamp(speed / MaxSpeed + (edgeShot ? 0.25f : 0f), 0f, 1f);
        }

        /// <summary>Reflects the ball horizontally, e.g. on a shield.</summary>
        public void ReflectX(float newDirectionX)
        {
            Velocity.X = Math.Abs(Velocity.X) * Math.Sign(newDirectionX);
            Spin = 0f;
        }

        /// <summary>Multiplies the ball speed (e.g. the turbo power-up).</summary>
        public void Boost(float factor) => Velocity = (Velocity * factor).ClampLength(MaxSpeed);

        /// <summary>Visual update (trail, pulse). Uses real frame time so it looks smooth during hit-stop.</summary>
        public void UpdateVisuals(float deltaTime)
        {
            _pulse += deltaTime;
            _trail.Color = Color;
            _trail.Width = IsFireball ? BallSize * 1.5f : BallSize;
            _trail.Update(Center, deltaTime);
        }

        // Prevents near-vertical paths, which make rallies boring.
        private static Vector2 LimitAngle(Vector2 velocity)
        {
            float speed = velocity.Length();
            if (speed < 1f) return velocity;

            float angle = MathF.Atan2(velocity.Y, Math.Abs(velocity.X));
            angle = MathHelper.Clamp(angle, -MaxAngle, MaxAngle);
            float sign = velocity.X < 0f ? -1f : 1f;
            return new Vector2(MathF.Cos(angle) * sign, MathF.Sin(angle)) * speed;
        }

        /// <summary>Additive glow pass.</summary>
        public void DrawGlow(SpriteBatch spriteBatch)
        {
            float radius = IsFireball ? 46f + MathEx.Pulse(_pulse, 6f) * 10f : 30f;
            spriteBatch.DrawGlow(Center, radius, Color * (IsFireball ? 0.8f : 0.5f));
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            _trail.Draw(spriteBatch);

            // Stretch the ball along its direction a bit at high speed (motion "smear").
            float stretch = MathEx.RemapClamped(Speed, ServeSpeed, MaxSpeed, 1f, 1.45f);
            Vector2 size = new(Width * stretch, Height / MathF.Sqrt(stretch));
            spriteBatch.FillRectangle(Center, size, Velocity.ToAngle(), Color);
            spriteBatch.FillRectangle(Center, size * 0.5f, Velocity.ToAngle(), Color.White * 0.8f);
        }
    }
}
