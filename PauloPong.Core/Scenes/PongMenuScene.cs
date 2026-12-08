using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameGum;
using PauloPong.Core.Controllers;
using PauloPong.Core.GameObjects;
using PauloPong.Core.Match;
using PauloPong.Library;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using PauloPong.Library.Scenes;
using PauloPong_Core.Components.Controls;
using PauloPong_Core.Screens;
using System;

namespace PauloPong.Core.Scenes
{
    /// <summary>
    /// Game Menu Scene. A computer-vs-computer match plays in the background ("attract mode").
    /// </summary>
    public class PongMenuScene : Scene
    {
        private readonly GameSettings _settings = GameSettings.Current;
        private readonly PixelFont _font = PixelFont.Default;

        private PongMenuScreen _screen;
        private PongMatch _demo;
        private ButtonStandard _btnDifficulty;
        private ButtonStandard _btnPoints;
        private ButtonStandard _btnPowerUps;

        public override void Initialize()
        {
            base.Initialize();

            BaseGame.ExitOnEscape = true;
            BaseGame.Instance.IsMouseVisible = true;

            // Background demo match.
            _demo = new PongMatch(BaseGame.ScreenBounds, new MatchOptions
            {
                LeftController = new AiController(Difficulty.Hard),
                RightController = new AiController(Difficulty.Normal),
                PointsToWin = 5,
                PowerUpsEnabled = true,
                IsDemo = true,
            });

            // UI screen.
            GumService.Default.Root.Children.Clear();
            _screen = new PongMenuScreen();
            _screen.AddToRoot();

            _screen.btnPvC.Click += (s, e) => StartGame(hasPlayer2: false);
            _screen.btnPvP.Click += (s, e) => StartGame(hasPlayer2: true);
            _screen.btnExit.Click += (s, e) => BaseGame.ExitGame();

            AddOptionButtons();
        }

        /// <summary>
        /// Adds the option buttons to the stack panel designed in Gum, keeping "Exit" as the last one.
        /// </summary>
        private void AddOptionButtons()
        {
            var stack = _screen.StackPanelInstance;
            if (stack == null) return;

            // Let the stack grow with its content.
            stack.Visual.HeightUnits = Gum.DataTypes.DimensionUnitType.RelativeToChildren;
            stack.Visual.Height = 0;

            _btnDifficulty = CreateButton(() => { _settings.CycleDifficulty(); _settings.Save(); });
            _btnPoints = CreateButton(() => { _settings.CyclePointsToWin(); _settings.Save(); });
            _btnPowerUps = CreateButton(() => { _settings.PowerUpsEnabled = !_settings.PowerUpsEnabled; _settings.Save(); });

            // Move "Exit" to the end.
            _screen.btnExit.Visual.Parent = null;
            _screen.btnExit.Visual.Parent = stack.Visual;

            RefreshOptionTexts();

            ButtonStandard CreateButton(Action onClick)
            {
                var button = new ButtonStandard();
                button.Visual.Width = 0;
                button.Visual.WidthUnits = Gum.DataTypes.DimensionUnitType.RelativeToParent;
                button.Visual.Height = 33;
                button.Visual.HeightUnits = Gum.DataTypes.DimensionUnitType.Absolute;
                button.Visual.Parent = stack.Visual;
                button.Click += (s, e) =>
                {
                    onClick();
                    RefreshOptionTexts();
                };
                return button;
            }
        }

        private void RefreshOptionTexts()
        {
            if (_btnDifficulty != null) _btnDifficulty.ButtonDisplayText = $"CPU: {_settings.Difficulty}";
            if (_btnPoints != null) _btnPoints.ButtonDisplayText = $"Points to win: {_settings.PointsToWin}";
            if (_btnPowerUps != null) _btnPowerUps.ButtonDisplayText = $"Power-ups: {(_settings.PowerUpsEnabled ? "On" : "Off")}";
        }

        private static void StartGame(bool hasPlayer2)
        {
            BaseGame.ChangeScene(new MainScene(hasPlayer2), new FadeTransition(Theme.Background, 0.35f));
        }

        public override void Update(GameTime gameTime)
        {
            _demo.Update(Time.DeltaTime, Time.UnscaledDeltaTime);

            // Keyboard / gamepad shortcuts.
            if (GameController.Confirm.WasPressed())
            {
                StartGame(hasPlayer2: false);
            }

            if (GameController.ToggleMute.WasPressed())
            {
                BaseGame.Audio.ToggleMute();
                _settings.IsMuted = BaseGame.Audio.IsMuted;
                _settings.Save();
            }

            base.Update(gameTime);
        }

        public override void Draw(GameTime gameTime)
        {
            BaseGame.GraphicsDevice.Clear(Theme.Background);

            _demo.Draw(BaseGame.SpriteBatch, showCountdown: false);

            // Dim the demo so the menu stays readable.
            SpriteBatch sb = BaseGame.SpriteBatch;
            sb.Begin();
            sb.FillRectangle(BaseGame.ScreenBounds, Theme.Background * 0.6f);
            sb.End();

            base.Draw(gameTime);
        }

        public override void DrawOverlay(GameTime gameTime)
        {
            SpriteBatch sb = BaseGame.SpriteBatch;
            sb.Begin(samplerState: SamplerState.PointClamp);

            float w = BaseGame.ScreenWidth;
            float h = BaseGame.ScreenHeight;

            // Neon subtitle under the Gum title.
            float hue = Time.UnscaledTotalTime * 40f;
            Color subtitle = ColorEx.FromHsv(hue, 0.7f, 1f);
            _font.DrawString(sb, "NEON EDITION", new Vector2(w * 0.5f, h * 0.5f - 150f), subtitle, 3f, new Vector2(0.5f));

            // Statistics.
            string stats = $"BEST RALLY {_settings.BestRally}     VS CPU {_settings.WinsVsCpu}W - {_settings.LossesVsCpu}L     MATCHES {_settings.MatchesPlayed}";
            _font.DrawString(sb, stats, new Vector2(w * 0.5f, h - 58f), Theme.TextDim, 2f, new Vector2(0.5f, 1f));

            // Controls.
            _font.DrawString(sb, "P1: W/S    P2: ARROWS    GAMEPADS SUPPORTED    ENTER: QUICK PLAY    M: MUTE    F11: FULL SCREEN",
                new Vector2(w * 0.5f, h - 24f), Theme.TextDim * 0.7f, 2f, new Vector2(0.5f, 1f));

            // Power-up legend on the left.
            DrawLegend(sb, new Vector2(40f, h * 0.5f - 70f));

            sb.End();
        }

        private void DrawLegend(SpriteBatch sb, Vector2 origin)
        {
            if (!_settings.PowerUpsEnabled) return;

            _font.DrawString(sb, "POWER-UPS", origin, Theme.Text, 2f);
            (PowerUpType type, string text)[] items =
            [
                (PowerUpType.Grow, "+  BIG PADDLE"),
                (PowerUpType.Shrink, "-  SHRINK RIVAL"),
                (PowerUpType.MultiBall, "3  MULTI BALL"),
                (PowerUpType.Shield, "S  GOAL SHIELD"),
                (PowerUpType.Turbo, ">  TURBO BALL"),
            ];

            for (int i = 0; i < items.Length; i++)
            {
                Vector2 p = origin + new Vector2(0f, 28f + i * 22f);
                _font.DrawString(sb, items[i].text, p, PowerUp.ColorOf(items[i].type), 2f);
            }

            _font.DrawString(sb, $"RALLY {Ball.FireballRally}+ = FIREBALL (x2)", origin + new Vector2(0f, 28f + items.Length * 22f + 8f), Theme.Fireball, 2f);
        }
    }
}
