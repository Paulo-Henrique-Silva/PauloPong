using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using MonoGameGum;
using PauloPong.Core.Controllers;
using PauloPong.Core.GameObjects;
using PauloPong.Core.Match;
using PauloPong.Library;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using PauloPong.Library.Scenes;
using PauloPong_Core.Screens;

namespace PauloPong.Core.Scenes
{
    /// <summary>
    /// Where the game occurs: runs a <see cref="PongMatch"/> and handles pause, HUD and game over.
    /// </summary>
    public class MainScene : Scene
    {
        private readonly bool _hasPlayer2;
        private readonly GameSettings _settings = GameSettings.Current;
        private readonly PixelFont _font = PixelFont.Default;

        private PongMatch _match;
        private MainGumScreen _screen;
        private bool _isPaused;
        private float _overlayTime;
        private bool _newRecord;

        private int _shownScore1 = -1;
        private int _shownScore2 = -1;

        private SoundEffect _pingSoundEffect;
        private SoundEffect _pongSoundEffect;
        private SoundEffect _gameStartsEffect;

        public MainScene(bool hasPlayer2)
        {
            _hasPlayer2 = hasPlayer2;
        }

        public override void LoadContent()
        {
            base.LoadContent();

            _pingSoundEffect = Content.Load<SoundEffect>("audios/ping-effect");
            _pongSoundEffect = Content.Load<SoundEffect>("audios/pong-effect");
            _gameStartsEffect = Content.Load<SoundEffect>("audios/game-starts-effect");
        }

        public override void Initialize()
        {
            base.Initialize();

            BaseGame.ExitOnEscape = false; // Escape pauses the game instead.
            BaseGame.Instance.IsMouseVisible = false;

            // UI screen (score labels).
            GumService.Default.Root.Children.Clear();
            _screen = new MainGumScreen();
            _screen.AddToRoot();

            // The match draws its own animated center line.
            if (_screen.DividerVerticalWhiteInstance?.Visual != null)
            {
                _screen.DividerVerticalWhiteInstance.Visual.Visible = false;
            }

            // In single player, arrows also move player 1.
            IPaddleController left = _hasPlayer2
                ? new HumanController(GameController.Player1Move)
                : new HumanController(GameController.Player1Move, GameController.Player1MoveAlt);

            IPaddleController right = _hasPlayer2
                ? new HumanController(GameController.Player2Move)
                : new AiController(_settings.Difficulty);

            _match = new PongMatch(BaseGame.ScreenBounds, new MatchOptions
            {
                LeftController = left,
                RightController = right,
                LeftName = _hasPlayer2 ? "PLAYER 1" : "YOU",
                RightName = _hasPlayer2 ? "PLAYER 2" : $"CPU ({_settings.Difficulty})",
                PointsToWin = _settings.PointsToWin,
                PowerUpsEnabled = _settings.PowerUpsEnabled,
                Sounds = new MatchSounds
                {
                    Paddle = _pingSoundEffect,
                    Wall = _pongSoundEffect,
                    Serve = _gameStartsEffect,
                },
            });

            _match.MatchOver += OnMatchOver;
        }

        private void OnMatchOver(Player winner)
        {
            _overlayTime = 0f;
            _settings.MatchesPlayed++;

            if (!_hasPlayer2)
            {
                if (winner == _match.Left) _settings.WinsVsCpu++;
                else _settings.LossesVsCpu++;
            }

            if (_match.LongestRally > _settings.BestRally)
            {
                _settings.BestRally = _match.LongestRally;
                _newRecord = true;
            }

            _settings.Save();
        }

        public override void Update(GameTime gameTime)
        {
            _overlayTime += Time.UnscaledDeltaTime;

            if (GameController.ToggleMute.WasPressed())
            {
                BaseGame.Audio.ToggleMute();
                _settings.IsMuted = BaseGame.Audio.IsMuted;
                _settings.Save();
            }

            if (_match.State == MatchState.GameOver)
            {
                UpdateGameOver();
            }
            else if (_isPaused)
            {
                UpdatePaused();
            }
            else if (GameController.Pause.WasPressed())
            {
                SetPaused(true);
            }

            if (!_isPaused)
            {
                _match.Update(Time.DeltaTime, Time.UnscaledDeltaTime);
            }

            UpdateScoreLabels();

            base.Update(gameTime);
        }

        private void UpdatePaused()
        {
            if (GameController.Pause.WasPressed() || GameController.Confirm.WasPressed())
            {
                SetPaused(false);
            }
            else if (GameController.BackToMenu.WasPressed())
            {
                GoToMenu();
            }
        }

        private void UpdateGameOver()
        {
            // Small delay so a key held during the last point does not skip the screen.
            if (_overlayTime < 0.8f) return;

            if (GameController.Confirm.WasPressed())
            {
                BaseGame.ChangeScene(new MainScene(_hasPlayer2), new FadeTransition(Theme.Background, 0.3f));
            }
            else if (GameController.BackToMenu.WasPressed() || GameController.Pause.WasPressed())
            {
                GoToMenu();
            }
        }

        private void SetPaused(bool paused)
        {
            _isPaused = paused;
            _overlayTime = 0f;

            if (paused) BaseGame.Audio.PauseAudio();
            else BaseGame.Audio.ResumeAudio();
        }

        private void GoToMenu()
        {
            if (_isPaused) BaseGame.Audio.ResumeAudio();
            BaseGame.ChangeScene(new PongMenuScene(), new FadeTransition(Theme.Background, 0.3f));
        }

        private void UpdateScoreLabels()
        {
            if (_screen == null) return;

            // Only touch Gum when the value changes (avoids re-layout every frame).
            if (_match.LeftScore != _shownScore1 && _screen.lblScore1 != null)
            {
                _shownScore1 = _match.LeftScore;
                _screen.lblScore1.Text = _shownScore1.ToString();
            }

            if (_match.RightScore != _shownScore2 && _screen.lblScore2 != null)
            {
                _shownScore2 = _match.RightScore;
                _screen.lblScore2.Text = _shownScore2.ToString();
            }
        }

        public override void Draw(GameTime gameTime)
        {
            BaseGame.GraphicsDevice.Clear(Theme.Background);
            _match.Draw(BaseGame.SpriteBatch, showCountdown: true);
            base.Draw(gameTime);
        }

        public override void DrawOverlay(GameTime gameTime)
        {
            SpriteBatch sb = BaseGame.SpriteBatch;
            sb.Begin(samplerState: SamplerState.PointClamp);

            DrawHud(sb);

            if (_match.State == MatchState.GameOver) DrawGameOver(sb);
            else if (_isPaused) DrawPause(sb);

            sb.End();
        }

        private void DrawHud(SpriteBatch sb)
        {
            float w = BaseGame.ScreenWidth;

            // Names under the Gum score labels.
            _font.DrawString(sb, _match.Left.Name, new Vector2(42f, 84f), _match.Left.Color * 0.8f, 2f);
            _font.DrawString(sb, _match.Right.Name.ToUpperInvariant(), new Vector2(w - 42f, 84f), _match.Right.Color * 0.8f, 2f, new Vector2(1f, 0f));

            // Target score and rally counter at the top center.
            _font.DrawString(sb, $"FIRST TO {_match.PointsToWin}", new Vector2(w * 0.5f, 18f), Theme.TextDim, 2f, new Vector2(0.5f, 0f));

            int rally = _match.CurrentRally;
            if (rally >= 2 && _match.State == MatchState.Playing)
            {
                bool hot = rally >= Ball.FireballRally;
                Color color = hot ? Theme.Fireball : Theme.Text;
                float pulse = hot ? 1f + MathEx.Pulse(Time.UnscaledTotalTime, 4f) * 0.15f : 1f;
                _font.DrawString(sb, $"RALLY {rally}", new Vector2(w * 0.5f, 44f), color, 3f * pulse, new Vector2(0.5f, 0f));
            }

            // Match point warning.
            if (_match.State == MatchState.Countdown)
            {
                int need = _match.PointsToWin - 1;
                if (_match.LeftScore >= need || _match.RightScore >= need)
                {
                    float blink = MathEx.Pulse(Time.UnscaledTotalTime, 2f);
                    _font.DrawString(sb, "MATCH POINT", new Vector2(w * 0.5f, BaseGame.ScreenHeight * 0.5f + 90f), Theme.Highlight * (0.5f + blink * 0.5f), 4f, new Vector2(0.5f));
                }

                _font.DrawString(sb, "ESC: PAUSE    M: MUTE    F11: FULL SCREEN", new Vector2(w * 0.5f, BaseGame.ScreenHeight - 20f), Theme.TextDim * 0.8f, 2f, new Vector2(0.5f, 1f));
            }
        }

        private void DrawPause(SpriteBatch sb)
        {
            Rectangle screen = BaseGame.ScreenBounds;
            float fade = MathHelper.Clamp(_overlayTime * 6f, 0f, 1f);
            sb.FillRectangle(screen, Color.Black * (0.65f * fade));

            Vector2 center = BaseGame.ScreenCenter;
            _font.DrawStringShadowed(sb, "PAUSED", center + new Vector2(0f, -60f), Theme.Text, Color.Black, 10f, new Vector2(0.5f));
            _font.DrawString(sb, "ENTER / ESC  -  RESUME", center + new Vector2(0f, 40f), Theme.Text, 3f, new Vector2(0.5f));
            _font.DrawString(sb, "Q  -  MAIN MENU", center + new Vector2(0f, 80f), Theme.TextDim, 3f, new Vector2(0.5f));
            _font.DrawString(sb, BaseGame.Audio.IsMuted ? "M  -  UNMUTE" : "M  -  MUTE", center + new Vector2(0f, 120f), Theme.TextDim, 3f, new Vector2(0.5f));
        }

        private void DrawGameOver(SpriteBatch sb)
        {
            Rectangle screen = BaseGame.ScreenBounds;
            float fade = MathHelper.Clamp(_overlayTime * 2f, 0f, 1f);
            sb.FillRectangle(screen, Color.Black * (0.6f * fade));

            Player winner = _match.Winner;
            if (winner == null) return;

            string title = _hasPlayer2
                ? $"{winner.Name} WINS!"
                : winner == _match.Left ? "YOU WIN!" : "CPU WINS!";

            Vector2 center = BaseGame.ScreenCenter;

            // Title drops in with an overshoot.
            float t = MathHelper.Clamp(_overlayTime / 0.6f, 0f, 1f);
            float scale = MathHelper.Lerp(18f, 10f, Library.Tweening.Easing.BackOut(t));
            _font.DrawStringShadowed(sb, title, center + new Vector2(0f, -110f), winner.Color, Color.Black, scale, new Vector2(0.5f));

            _font.DrawString(sb, $"{_match.LeftScore}  -  {_match.RightScore}", center + new Vector2(0f, -20f), Theme.Text * fade, 6f, new Vector2(0.5f));

            string rally = $"LONGEST RALLY: {_match.LongestRally}";
            if (_newRecord) rally += "   NEW RECORD!";
            _font.DrawString(sb, rally, center + new Vector2(0f, 45f), (_newRecord ? Theme.Highlight : Theme.TextDim) * fade, 3f, new Vector2(0.5f));

            if (!_hasPlayer2)
            {
                _font.DrawString(sb, $"RECORD VS CPU: {_settings.WinsVsCpu} W  /  {_settings.LossesVsCpu} L", center + new Vector2(0f, 80f), Theme.TextDim * fade, 2f, new Vector2(0.5f));
            }

            if (_overlayTime > 0.8f)
            {
                float blink = 0.6f + MathEx.Pulse(Time.UnscaledTotalTime, 1.2f) * 0.4f;
                _font.DrawString(sb, "ENTER  -  REMATCH", center + new Vector2(0f, 140f), Theme.Text * blink, 3f, new Vector2(0.5f));
                _font.DrawString(sb, "ESC  -  MAIN MENU", center + new Vector2(0f, 180f), Theme.TextDim, 3f, new Vector2(0.5f));
            }
        }
    }
}
