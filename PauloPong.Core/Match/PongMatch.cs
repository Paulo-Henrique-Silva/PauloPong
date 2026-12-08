using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Core.Controllers;
using PauloPong.Core.GameObjects;
using PauloPong.Library;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using PauloPong.Library.Particles;
using PauloPong.Library.Utilities;
using System;
using System.Collections.Generic;

namespace PauloPong.Core.Match
{
    /// <summary>Phases of a match.</summary>
    public enum MatchState
    {
        /// <summary>"3, 2, 1" before a serve. Paddles can already move.</summary>
        Countdown,
        /// <summary>Ball(s) in play.</summary>
        Playing,
        /// <summary>Short pause after the last ball left the arena.</summary>
        Scored,
        /// <summary>Somebody reached the target score.</summary>
        GameOver,
    }

    /// <summary>Sounds used by a match. Any of them may be null.</summary>
    public sealed class MatchSounds
    {
        public SoundEffect Paddle { get; init; }
        public SoundEffect Wall { get; init; }
        public SoundEffect Serve { get; init; }
    }

    /// <summary>Configuration of a match.</summary>
    public sealed class MatchOptions
    {
        public IPaddleController LeftController { get; init; }
        public IPaddleController RightController { get; init; }
        public string LeftName { get; init; } = "PLAYER 1";
        public string RightName { get; init; } = "PLAYER 2";
        public int PointsToWin { get; init; } = 7;
        public bool PowerUpsEnabled { get; init; } = true;

        /// <summary>
        /// Attract mode for the menu background: no sound, no hit-stop, no countdown text,
        /// and the match restarts by itself when it ends.
        /// </summary>
        public bool IsDemo { get; init; }

        public MatchSounds Sounds { get; init; }
    }

    /// <summary>
    /// The whole Pong simulation: paddles, balls, power-ups, score, effects and rendering.
    /// It knows nothing about menus or UI, so the same class runs real matches and the menu demo.
    /// </summary>
    public sealed class PongMatch
    {
        private const float CountdownDuration = 2.4f;
        private const float DemoCountdownDuration = 0.9f;
        private const float ScoredPauseDuration = 1.1f;
        private const int MaxBalls = 5;
        private const int MaxPowerUps = 2;
        private const float PaddleMargin = 70f;

        private readonly MatchOptions _options;
        private readonly StateMachine<MatchState> _state = new(MatchState.Countdown);
        private readonly ParticleSystem _particles = new(3000);
        private readonly List<FloatingText> _texts = new();
        private readonly PixelFont _font = PixelFont.Default;

        private readonly ParticleEmitterSettings _hitSparks = new()
        {
            MinSpeed = 220f, MaxSpeed = 620f, Spread = 1.7f, MinLife = 0.15f, MaxLife = 0.4f,
            MinSize = 4f, MaxSize = 9f, Shape = ParticleShape.Spark, Drag = 4f,
        };

        private readonly ParticleEmitterSettings _wallDust = new()
        {
            MinSpeed = 40f, MaxSpeed = 180f, Spread = 1.8f, MinLife = 0.2f, MaxLife = 0.45f,
            MinSize = 2f, MaxSize = 5f, Shape = ParticleShape.Square, Drag = 3f,
        };

        private readonly ParticleEmitterSettings _explosion = new()
        {
            MinSpeed = 120f, MaxSpeed = 900f, Spread = MathHelper.Pi, MinLife = 0.4f, MaxLife = 1.2f,
            MinSize = 3f, MaxSize = 10f, Shape = ParticleShape.Square, Drag = 2.2f, EndSizeFactor = 0.2f,
        };

        private readonly ParticleEmitterSettings _fireEmbers = new()
        {
            MinSpeed = 10f, MaxSpeed = 70f, MinLife = 0.2f, MaxLife = 0.5f, MinSize = 3f, MaxSize = 7f,
            Shape = ParticleShape.Square, Drag = 1f, Gravity = new Vector2(0f, -120f), SpawnRadius = 6f,
            StartColor = Theme.Fireball, EndColor = new Color(255, 40, 0, 0),
        };

        private float _serveDirection;
        private float _powerUpTimer;
        private float _flashAlpha;
        private Color _flashColor;
        private float _time;

        /// <summary>Playable area (the screen).</summary>
        public RectangleF Arena { get; }

        public Player Left { get; }
        public Player Right { get; }
        public List<Ball> Balls { get; } = new();
        public List<PowerUp> PowerUps { get; } = new();

        public int LeftScore { get; private set; }
        public int RightScore { get; private set; }
        public int PointsToWin => _options.PointsToWin;

        /// <summary>Paddle hits of the current rally.</summary>
        public int CurrentRally { get; private set; }

        /// <summary>Longest rally of the match.</summary>
        public int LongestRally { get; private set; }

        /// <summary>Winner, once <see cref="State"/> is <see cref="MatchState.GameOver"/>.</summary>
        public Player Winner { get; private set; }

        public MatchState State => _state.Current;
        public bool IsDemo => _options.IsDemo;

        /// <summary>Camera used to draw the match (shakes on impacts).</summary>
        public Camera2D Camera { get; } = new();

        /// <summary>Raised when a point is scored: (scorer, points).</summary>
        public event Action<Player, int> PointScored;

        /// <summary>Raised once when the match ends.</summary>
        public event Action<Player> MatchOver;

        public PongMatch(RectangleF arena, MatchOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            Arena = arena;

            float centerY = arena.Center.Y;
            Left = new Player(PlayerSide.Left, options.LeftController, options.LeftName, arena.Left + PaddleMargin, centerY);
            Right = new Player(PlayerSide.Right, options.RightController, options.RightName, arena.Right - PaddleMargin - Player.PaddleWidth, centerY);

            _serveDirection = Rng.Sign();
            _powerUpTimer = NextPowerUpDelay();

            _state.Configure(MatchState.Countdown, onEnter: EnterCountdown, onUpdate: UpdateCountdown)
                  .Configure(MatchState.Playing, onEnter: EnterPlaying, onUpdate: UpdatePlaying)
                  .Configure(MatchState.Scored, onUpdate: UpdateScored)
                  .Configure(MatchState.GameOver, onEnter: EnterGameOver, onUpdate: UpdateGameOver);
        }

        /// <summary>Seconds left before the serve (only meaningful in <see cref="MatchState.Countdown"/>).</summary>
        public float CountdownRemaining => State == MatchState.Countdown ? Math.Max(0f, CountdownLength - _state.TimeInState) : 0f;

        private float CountdownLength => IsDemo ? DemoCountdownDuration : CountdownDuration;

        public Player OpponentOf(Player p) => p == Left ? Right : Left;

        // =====================================================================
        // Update
        // =====================================================================

        /// <param name="deltaTime">Scaled time (stops during hit-stop).</param>
        /// <param name="unscaledDeltaTime">Real time, used for the camera shake.</param>
        public void Update(float deltaTime, float unscaledDeltaTime)
        {
            _time += deltaTime;
            _state.Update(deltaTime);

            _particles.Update(deltaTime);
            UpdateTexts(deltaTime);
            Camera.Update(unscaledDeltaTime);
            _flashAlpha = Math.Max(0f, _flashAlpha - deltaTime * 2.5f);

            foreach (Ball ball in Balls)
            {
                ball.UpdateVisuals(deltaTime);
                if (ball.IsFireball && deltaTime > 0f && Rng.Chance(0.7f))
                {
                    _particles.Emit(ball.Center, 1, _fireEmbers);
                }
            }
        }

        private void UpdatePaddles(float dt)
        {
            Left.Update(this, dt);
            Right.Update(this, dt);
        }

        // ---- Countdown ----

        private void EnterCountdown()
        {
            Balls.Clear();
            Left.ResetForRound(Arena.Center.Y);
            Right.ResetForRound(Arena.Center.Y);

            var ball = new Ball(Arena.Center);
            ball.Velocity = Vector2.Zero;
            Balls.Add(ball);
            CurrentRally = 0;
        }

        private void UpdateCountdown(float dt)
        {
            UpdatePaddles(dt);
            if (_state.TimeInState >= CountdownLength)
            {
                _state.ChangeState(MatchState.Playing);
            }
        }

        // ---- Playing ----

        private void EnterPlaying()
        {
            if (Balls.Count == 0) Balls.Add(new Ball(Arena.Center));
            Balls[0].Serve(Arena.Center, _serveDirection);

            PlaySound(_options.Sounds?.Serve, 0.6f);
            if (!IsDemo) AddText("GO!", Arena.Center, Theme.Highlight, 9f, 0.6f);
        }

        private void UpdatePlaying(float dt)
        {
            UpdatePaddles(dt);
            UpdatePowerUps(dt);

            for (int i = Balls.Count - 1; i >= 0; i--)
            {
                Ball ball = Balls[i];
                SimulateBall(ball, dt);

                if (CheckGoal(ball))
                {
                    // A winning goal ends the match and clears every ball.
                    if (State != MatchState.Playing) return;
                    Balls.RemoveAt(i);
                }
            }

            CurrentRally = 0;
            foreach (Ball b in Balls) CurrentRally = Math.Max(CurrentRally, b.HitCounter);
            LongestRally = Math.Max(LongestRally, CurrentRally);

            if (State != MatchState.Playing) return; // A goal may already have ended the match.

            if (Balls.Count == 0)
            {
                _state.ChangeState(MatchState.Scored);
            }
        }

        /// <summary>
        /// Moves a ball in small sub-steps so it never passes through a paddle, even at top speed.
        /// </summary>
        private void SimulateBall(Ball ball, float dt)
        {
            float distance = ball.Speed * dt;
            int steps = Math.Max(1, (int)MathF.Ceiling(distance / (Ball.BallSize * 0.5f)));
            float h = dt / steps;

            for (int s = 0; s < steps; s++)
            {
                if (ball.Step(h, Arena))
                {
                    OnWallHit(ball);
                }

                TryPaddleHit(ball, Left);
                TryPaddleHit(ball, Right);
                TryShield(ball, Left);
                TryShield(ball, Right);
                TryCollectPowerUps(ball);
            }
        }

        private void TryPaddleHit(Ball ball, Player paddle)
        {
            bool movingTowards = paddle.Side == PlayerSide.Left ? ball.Velocity.X < 0f : ball.Velocity.X > 0f;
            if (!movingTowards || !ball.Bounds.Intersects(paddle.Bounds)) return;

            // Only count hits on the front face (not a ball already behind the paddle).
            bool inFront = paddle.Side == PlayerSide.Left
                ? ball.Center.X > paddle.Center.X
                : ball.Center.X < paddle.Center.X;
            if (!inFront) return;

            bool wasFireball = ball.IsFireball;
            float intensity = ball.BounceOff(paddle);
            paddle.OnHit(intensity);

            Vector2 contact = new(paddle.Side == PlayerSide.Left ? paddle.Right : paddle.Left, ball.Center.Y);
            _hitSparks.Direction = paddle.Side == PlayerSide.Left ? 0f : MathHelper.Pi;
            _particles.Emit(contact, 10 + (int)(intensity * 22f), _hitSparks, paddle.Color.Brighten(0.3f));

            Camera.Shake(0.1f + intensity * 0.22f);
            if (!IsDemo && intensity > 0.8f) Time.Freeze(0.05f);

            float pitch = MathHelper.Clamp(-0.15f + ball.HitCounter * 0.035f, -0.2f, 0.6f);
            PlaySound(_options.Sounds?.Paddle, 0.8f, pitch, paddle.Side == PlayerSide.Left ? -0.4f : 0.4f);

            if (!wasFireball && ball.IsFireball)
            {
                AddText("FIREBALL!  x2", ball.Center + new Vector2(0f, -40f), Theme.Fireball, 4f, 1.3f);
                _particles.Emit(ball.Center, 40, _explosion, Theme.Fireball);
                Camera.Shake(0.35f);
            }
        }

        private void TryShield(Ball ball, Player owner)
        {
            if (!owner.HasShield) return;

            bool leftGoal = owner.Side == PlayerSide.Left;
            float shieldX = leftGoal ? Arena.Left + 8f : Arena.Right - 8f;
            bool crossing = leftGoal
                ? ball.Velocity.X < 0f && ball.Left <= shieldX
                : ball.Velocity.X > 0f && ball.Right >= shieldX;
            if (!crossing) return;

            owner.HasShield = false;
            ball.Position.X = leftGoal ? shieldX : shieldX - ball.Width;
            ball.ReflectX(owner.Forward);
            ball.LastHitBy = owner;

            _particles.Emit(new Vector2(shieldX, ball.Center.Y), 45, _hitSparks.Clone().With(s => { s.Spread = MathHelper.Pi; s.Direction = leftGoal ? 0f : MathHelper.Pi; }), Theme.Shield);
            AddText("SAVED!", new Vector2(shieldX + owner.Forward * 90f, ball.Center.Y), Theme.Shield, 4f, 1f);
            Camera.Shake(0.4f);
            PlaySound(_options.Sounds?.Wall, 1f, -0.4f);
        }

        private void OnWallHit(Ball ball)
        {
            bool top = ball.Velocity.Y > 0f; // velocity was already reflected
            Vector2 point = new(ball.Center.X, top ? Arena.Top : Arena.Bottom);
            _wallDust.Direction = top ? MathHelper.PiOver2 : -MathHelper.PiOver2;
            _particles.Emit(point, 8, _wallDust, ball.Color);

            Camera.Shake(0.05f);
            PlaySound(_options.Sounds?.Wall, 0.55f, Rng.Range(-0.1f, 0.1f), MathEx.Remap(ball.Center.X, Arena.Left, Arena.Right, -0.6f, 0.6f));
        }

        /// <returns>True if the ball left the arena.</returns>
        private bool CheckGoal(Ball ball)
        {
            Player scorer;
            if (ball.Right < Arena.Left) scorer = Right;
            else if (ball.Left > Arena.Right) scorer = Left;
            else return false;

            int points = ball.IsFireball ? 2 : 1;
            if (scorer == Left) LeftScore += points;
            else RightScore += points;

            // The player who conceded serves next... towards themselves, like classic Pong.
            _serveDirection = scorer == Left ? 1f : -1f;

            // --- Effects ---
            float goalX = scorer == Left ? Arena.Right : Arena.Left;
            Vector2 burst = new(goalX, MathHelper.Clamp(ball.Center.Y, Arena.Top, Arena.Bottom));
            _explosion.Direction = scorer == Left ? MathHelper.Pi : 0f;
            _particles.Emit(burst, 90, _explosion, scorer.Color);
            _particles.Emit(burst, 30, _explosion, Color.White);

            _flashColor = scorer.Color;
            _flashAlpha = 0.35f;
            Camera.Shake(0.65f);
            if (!IsDemo) Time.Freeze(0.08f);

            AddText(points > 1 ? "+2" : "+1", burst + new Vector2(-scorer.Forward * 90f, 0f), scorer.Color, 6f, 1.1f);
            PlaySound(_options.Sounds?.Wall, 1f, -0.7f);

            PointScored?.Invoke(scorer, points);

            if (LeftScore >= PointsToWin || RightScore >= PointsToWin)
            {
                Winner = LeftScore >= PointsToWin ? Left : Right;
                _state.ChangeState(MatchState.GameOver);
            }

            return true;
        }

        // ---- Power-ups ----

        private void UpdatePowerUps(float dt)
        {
            for (int i = PowerUps.Count - 1; i >= 0; i--)
            {
                PowerUps[i].Update(dt);
                if (PowerUps[i].IsDead) PowerUps.RemoveAt(i);
            }

            if (!_options.PowerUpsEnabled) return;

            _powerUpTimer -= dt;
            if (_powerUpTimer > 0f) return;

            _powerUpTimer = NextPowerUpDelay();
            if (PowerUps.Count >= MaxPowerUps) return;

            float x = Arena.Center.X + Rng.Range(-170f, 170f);
            float y = Rng.Range(Arena.Top + 90f, Arena.Bottom - 90f);
            PowerUps.Add(new PowerUp(PickPowerUpType(), new Vector2(x, y)));
        }

        private static float NextPowerUpDelay() => Rng.Range(5.5f, 10f);

        private PowerUpType PickPowerUpType()
        {
            float multiWeight = Balls.Count >= 3 ? 0f : 0.8f;
            return Rng.PickWeighted<PowerUpType>(
            [
                (PowerUpType.Grow, 1f),
                (PowerUpType.Shrink, 1f),
                (PowerUpType.MultiBall, multiWeight),
                (PowerUpType.Shield, 0.7f),
                (PowerUpType.Turbo, 0.9f),
            ]);
        }

        private void TryCollectPowerUps(Ball ball)
        {
            if (ball.LastHitBy == null) return; // Nobody to give it to (right after a serve).

            foreach (PowerUp powerUp in PowerUps)
            {
                if (powerUp.IsCollected || !powerUp.Touches(ball)) continue;

                powerUp.IsCollected = true;
                ApplyPowerUp(powerUp, ball);
            }
        }

        private void ApplyPowerUp(PowerUp powerUp, Ball ball)
        {
            Player owner = ball.LastHitBy;
            Player opponent = OpponentOf(owner);

            switch (powerUp.Type)
            {
                case PowerUpType.Grow:
                    owner.GrowTime = PowerUp.GrowDuration;
                    owner.ShrinkTime = 0f;
                    break;
                case PowerUpType.Shrink:
                    opponent.ShrinkTime = PowerUp.ShrinkDuration;
                    opponent.GrowTime = 0f;
                    break;
                case PowerUpType.MultiBall:
                    for (int i = 0; i < 2 && Balls.Count < MaxBalls; i++)
                    {
                        var extra = new Ball(ball.Center);
                        extra.CopyFrom(ball, i == 0 ? -0.4f : 0.4f);
                        Balls.Add(extra);
                    }
                    break;
                case PowerUpType.Shield:
                    owner.HasShield = true;
                    break;
                case PowerUpType.Turbo:
                    ball.Boost(1.4f);
                    break;
            }

            _particles.Emit(powerUp.Center, 50, _explosion, powerUp.Color);
            AddText(powerUp.Label, powerUp.Center + new Vector2(0f, -36f), powerUp.Color, 4f, 1.2f);
            Camera.Shake(0.2f);
            PlaySound(_options.Sounds?.Paddle, 0.9f, 0.7f);
        }

        // ---- Scored / Game over ----

        private void UpdateScored(float dt)
        {
            UpdatePaddles(dt);
            if (_state.TimeInState >= ScoredPauseDuration)
            {
                _state.ChangeState(MatchState.Countdown);
            }
        }

        private void EnterGameOver()
        {
            Balls.Clear();
            PowerUps.Clear();
            Left.ClearEffects();
            Right.ClearEffects();

            _particles.Emit(Arena.Center, 160, _explosion.Clone().With(s => s.Spread = MathHelper.TwoPi), Winner.Color);
            MatchOver?.Invoke(Winner);
        }

        private void UpdateGameOver(float dt)
        {
            // Keep the paddles alive: the loser can sulk, the winner can dance.
            UpdatePaddles(dt);

            if (IsDemo && _state.TimeInState > 2.5f)
            {
                Restart();
            }
        }

        /// <summary>Resets the scores and starts again (used by the menu demo).</summary>
        public void Restart()
        {
            LeftScore = 0;
            RightScore = 0;
            Winner = null;
            LongestRally = 0;
            PowerUps.Clear();
            Left.ClearEffects();
            Right.ClearEffects();
            _state.ChangeState(MatchState.Countdown, allowReenter: true);
        }

        // =====================================================================
        // Effects helpers
        // =====================================================================

        private void PlaySound(SoundEffect sound, float volume, float pitch = 0f, float pan = 0f)
        {
            if (sound == null || IsDemo) return;
            BaseGame.Audio.PlaySoundEffect(sound, volume, pitch, pan, false);
        }

        private void AddText(string text, Vector2 position, Color color, float scale, float life)
            => _texts.Add(new FloatingText(text, position, color, scale, life));

        private void UpdateTexts(float dt)
        {
            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                FloatingText t = _texts[i];
                t.Life -= dt;
                t.Position.Y -= 45f * dt;
                if (t.Life <= 0f) _texts.RemoveAt(i);
            }
        }

        // =====================================================================
        // Drawing
        // =====================================================================

        /// <summary>Draws the whole match.</summary>
        /// <param name="spriteBatch">A sprite batch that is NOT inside Begin/End.</param>
        /// <param name="showCountdown">Draw the "3, 2, 1" numbers.</param>
        public void Draw(SpriteBatch spriteBatch, bool showCountdown)
        {
            Matrix view = Camera.GetTransform();

            // --- Solid pass ---
            spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: view);

            DrawBackground(spriteBatch);
            DrawShield(spriteBatch, Left);
            DrawShield(spriteBatch, Right);
            _particles.Draw(spriteBatch);

            foreach (PowerUp p in PowerUps) p.Draw(spriteBatch, _font);
            foreach (Ball b in Balls)
            {
                // The idle ball during the countdown blinks.
                if (State == MatchState.Countdown && MathEx.Pulse(_time, 3f) < 0.3f) continue;
                b.Draw(spriteBatch);
            }

            Left.Draw(spriteBatch);
            Right.Draw(spriteBatch);

            foreach (FloatingText t in _texts) t.Draw(spriteBatch, _font);

            if (showCountdown && State == MatchState.Countdown)
            {
                DrawCountdown(spriteBatch);
            }

            spriteBatch.End();

            // --- Glow pass (additive blending makes overlapping lights add up, like neon) ---
            spriteBatch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: view);
            Left.DrawGlow(spriteBatch);
            Right.DrawGlow(spriteBatch);
            foreach (Ball b in Balls) b.DrawGlow(spriteBatch);
            foreach (PowerUp p in PowerUps) p.DrawGlow(spriteBatch);
            DrawShieldGlow(spriteBatch, Left);
            DrawShieldGlow(spriteBatch, Right);
            spriteBatch.End();
        }

        private void DrawBackground(SpriteBatch spriteBatch)
        {
            // Bigger than the arena so camera shake never shows the edges.
            RectangleF area = Arena.Inflate(60f, 60f);
            spriteBatch.FillRectangle(area, Theme.Background);

            const float cell = 40f;
            Color grid = Theme.Grid * 0.55f;
            for (float x = Arena.Left; x <= Arena.Right; x += cell)
                spriteBatch.FillRectangle(new RectangleF(x, area.Top, 1f, area.Height), grid);
            for (float y = Arena.Top; y <= Arena.Bottom; y += cell)
                spriteBatch.FillRectangle(new RectangleF(area.Left, y, area.Width, 1f), grid);

            // Center net.
            spriteBatch.DrawDashedLine(new Vector2(Arena.Center.X, Arena.Top + 6f), new Vector2(Arena.Center.X, Arena.Bottom), Theme.CenterLine, 18f, 14f, 4f);

            // Top and bottom walls light up in the color of the player who is ahead.
            Color wall = LeftScore == RightScore ? Theme.CenterLine : (LeftScore > RightScore ? Left.Color : Right.Color) * 0.7f;
            spriteBatch.FillRectangle(new RectangleF(area.Left, Arena.Top - 4f, area.Width, 4f), wall);
            spriteBatch.FillRectangle(new RectangleF(area.Left, Arena.Bottom, area.Width, 4f), wall);

            if (_flashAlpha > 0f)
            {
                spriteBatch.FillRectangle(area, _flashColor * _flashAlpha);
            }
        }

        private void DrawShield(SpriteBatch spriteBatch, Player owner)
        {
            if (!owner.HasShield) return;
            float x = owner.Side == PlayerSide.Left ? Arena.Left + 4f : Arena.Right - 8f;
            float alpha = 0.6f + MathEx.Pulse(_time, 2f) * 0.4f;
            spriteBatch.FillRectangle(new RectangleF(x, Arena.Top, 4f, Arena.Height), Theme.Shield * alpha);
        }

        private void DrawShieldGlow(SpriteBatch spriteBatch, Player owner)
        {
            if (!owner.HasShield) return;
            float x = owner.Side == PlayerSide.Left ? Arena.Left - 30f : Arena.Right - 30f;
            spriteBatch.DrawGlow(new RectangleF(x, Arena.Top - 40f, 60f, Arena.Height + 80f), Theme.Shield * 0.35f);
        }

        private void DrawCountdown(SpriteBatch spriteBatch)
        {
            float remaining = CountdownRemaining;
            float step = CountdownLength / 3f;
            int number = Math.Clamp((int)MathF.Ceiling(remaining / step), 1, 3);

            // Each number pops in big and shrinks.
            float local = 1f - (remaining - (number - 1) * step) / step;
            float scale = MathHelper.Lerp(16f, 10f, Math.Clamp(local * 2.5f, 0f, 1f));
            Color color = Theme.Text * (1f - local * 0.6f);

            Vector2 pos = Arena.Center + new Vector2(0f, -110f);
            _font.DrawString(spriteBatch, number.ToString(), pos, color, scale, new Vector2(0.5f));

            // Arrow showing who receives the serve.
            string arrow = _serveDirection < 0f ? "<<" : ">>";
            _font.DrawString(spriteBatch, arrow, Arena.Center + new Vector2(_serveDirection * 60f, 0f), Theme.TextDim, 3f, new Vector2(0.5f));
        }

        private sealed class FloatingText
        {
            public readonly string Text;
            public readonly Color Color;
            public readonly float Scale;
            public readonly float MaxLife;
            public Vector2 Position;
            public float Life;

            public FloatingText(string text, Vector2 position, Color color, float scale, float life)
            {
                Text = text;
                Position = position;
                Color = color;
                Scale = scale;
                Life = MaxLife = life;
            }

            public void Draw(SpriteBatch spriteBatch, PixelFont font)
            {
                float t = 1f - Life / MaxLife;
                float pop = t < 0.15f ? MathHelper.Lerp(1.6f, 1f, t / 0.15f) : 1f;
                float alpha = t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f;
                font.DrawStringShadowed(spriteBatch, Text, Position, Color * alpha, Color.Black * (alpha * 0.6f), Scale * pop, new Vector2(0.5f));
            }
        }
    }

    internal static class EmitterSettingsExtensions
    {
        /// <summary>Small helper to tweak a cloned settings object inline.</summary>
        public static ParticleEmitterSettings With(this ParticleEmitterSettings settings, Action<ParticleEmitterSettings> change)
        {
            change(settings);
            return settings;
        }
    }
}
