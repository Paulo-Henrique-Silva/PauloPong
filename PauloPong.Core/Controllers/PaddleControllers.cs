using Microsoft.Xna.Framework;
using PauloPong.Core.GameObjects;
using PauloPong.Core.Match;
using PauloPong.Library.Input;
using PauloPong.Library.Mathematics;
using System;

namespace PauloPong.Core.Controllers
{
    /// <summary>
    /// Decides how a paddle moves. Implemented by humans (input) and the computer (AI).
    /// </summary>
    public interface IPaddleController
    {
        /// <summary>True for human players.</summary>
        bool IsHuman { get; }

        /// <summary>Returns the desired movement: -1 = full speed up, +1 = full speed down.</summary>
        float GetMoveInput(Player paddle, PongMatch match, float deltaTime);
    }

    /// <summary>
    /// Moves the paddle with one or more input axes (keyboard and/or gamepad).
    /// </summary>
    public sealed class HumanController : IPaddleController
    {
        private readonly InputAxis[] _axes;

        public HumanController(params InputAxis[] axes)
        {
            if (axes == null || axes.Length == 0) throw new ArgumentException("At least one axis is required.", nameof(axes));
            _axes = axes;
        }

        public bool IsHuman => true;

        public float GetMoveInput(Player paddle, PongMatch match, float deltaTime)
        {
            float best = 0f;
            foreach (InputAxis axis in _axes)
            {
                float v = axis.Value;
                if (Math.Abs(v) > Math.Abs(best)) best = v;
            }
            return best;
        }
    }

    /// <summary>
    /// Computer player. It predicts where the ball will cross its goal line (including wall bounces),
    /// reacts with a delay and makes mistakes depending on the <see cref="Difficulty"/>.
    /// </summary>
    public sealed class AiController : IPaddleController
    {
        private readonly float _reactionTime;
        private readonly float _speedFactor;
        private readonly float _aimError;
        private readonly bool _predictsBounces;
        private readonly bool _aimsForAngles;

        private float _thinkTimer;
        private float _targetY;
        private Ball _trackedBall;
        private float _errorForTrackedBall;
        private float _aimOffset;

        public AiController(Difficulty difficulty)
        {
            (_reactionTime, _speedFactor, _aimError, _predictsBounces, _aimsForAngles) = difficulty switch
            {
                Difficulty.Easy => (0.32f, 0.55f, 85f, false, false),
                Difficulty.Normal => (0.18f, 0.74f, 42f, true, false),
                Difficulty.Hard => (0.09f, 0.9f, 16f, true, true),
                _ => (0.03f, 1.0f, 4f, true, true),
            };
        }

        public bool IsHuman => false;

        public float GetMoveInput(Player paddle, PongMatch match, float deltaTime)
        {
            _thinkTimer -= deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = _reactionTime;
                Think(paddle, match);
            }

            float distance = _targetY - paddle.Center.Y;

            // Small dead band avoids shaking around the target.
            const float deadBand = 6f;
            if (Math.Abs(distance) < deadBand) return 0f;

            // Slow down when close to the target so the paddle does not overshoot.
            float input = MathHelper.Clamp(distance / 60f, -1f, 1f);
            return input * _speedFactor;
        }

        private void Think(Player paddle, PongMatch match)
        {
            Ball threat = FindThreat(paddle, match);

            if (threat == null)
            {
                // Nothing coming: drift back towards the middle (or follow the ball lazily).
                _trackedBall = null;
                Ball any = match.Balls.Count > 0 ? match.Balls[0] : null;
                float idle = match.Arena.Center.Y;
                if (any != null) idle = MathHelper.Lerp(idle, any.Center.Y, 0.35f);
                _targetY = idle;
                return;
            }

            // Roll a new mistake once per incoming ball, not every think tick (that would just jitter).
            if (threat != _trackedBall || threat.HitCounter != _lastHitCounter)
            {
                _trackedBall = threat;
                _lastHitCounter = threat.HitCounter;
                _errorForTrackedBall = Rng.Range(-_aimError, _aimError);
                _aimOffset = _aimsForAngles ? Rng.Range(-0.38f, 0.38f) * paddle.Height : 0f;
            }

            float faceX = paddle.Side == PlayerSide.Left ? paddle.Right : paddle.Left;
            float predicted = PredictY(threat, faceX, match.Arena, _predictsBounces);
            _targetY = predicted + _errorForTrackedBall + _aimOffset;
        }

        private int _lastHitCounter = -1;

        private static Ball FindThreat(Player paddle, PongMatch match)
        {
            Ball best = null;
            float bestTime = float.MaxValue;
            float faceX = paddle.Side == PlayerSide.Left ? paddle.Right : paddle.Left;

            foreach (Ball ball in match.Balls)
            {
                float vx = ball.Velocity.X;
                bool approaching = paddle.Side == PlayerSide.Left ? vx < 0f : vx > 0f;
                if (!approaching || Math.Abs(vx) < 1f) continue;

                float time = (faceX - ball.Center.X) / vx;
                if (time >= 0f && time < bestTime)
                {
                    bestTime = time;
                    best = ball;
                }
            }

            return best;
        }

        /// <summary>
        /// Where (Y) the ball center will be when it reaches <paramref name="x"/>, folding the path
        /// against the top and bottom walls like a mirror.
        /// </summary>
        private static float PredictY(Ball ball, float x, RectangleF arena, bool withBounces)
        {
            Vector2 c = ball.Center;
            float vx = ball.Velocity.X;
            if (Math.Abs(vx) < 1f) return c.Y;

            float time = (x - c.X) / vx;
            float y = c.Y + ball.Velocity.Y * time;

            float top = arena.Top + ball.Height * 0.5f;
            float bottom = arena.Bottom - ball.Height * 0.5f;
            if (!withBounces) return MathHelper.Clamp(y, top, bottom);

            float span = bottom - top;
            if (span <= 0f) return arena.Center.Y;

            float folded = MathEx.Wrap(y - top, 0f, span * 2f);
            if (folded > span) folded = span * 2f - folded;
            return top + folded;
        }
    }
}
