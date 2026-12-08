using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Media;
using MonoGameGum;
using PauloPong.Core;
using PauloPong.Core.Scenes;
using PauloPong.Library;
using PauloPong.Library.Scenes;

namespace PauloPong
{
    /// <summary>
    /// Desktop (Windows / Linux / macOS) entry point of the game.
    /// Platform specific setup lives here; the game itself is in PauloPong.Core.
    /// </summary>
    public class Game1 : BaseGame
    {
        private const float MusicVolume = 0.35f;

        private Song _themeSong;

        public Game1() : base("Paulo's Pong", 1280, 720, false)
        {
            // A fixed 60 FPS step keeps the physics consistent on every machine.
            IsFixedTimeStep = true;
            TargetElapsedTime = System.TimeSpan.FromSeconds(1d / 60d);
        }

        protected override void Initialize()
        {
            // At the end, the initialize execute LoadContent
            base.Initialize();

            GumService.Default.Initialize(this, "GumProject/PongGumProject.gumx");

            // Audio preferences saved from the last session.
            Audio.SongVolume = MusicVolume;
            Audio.SoundEffectVolume = 0.9f;
            if (GameSettings.Current.IsMuted)
            {
                Audio.MuteAudio();
            }

            if (_themeSong != null)
            {
                Audio.PlaySong(_themeSong);
            }

            ChangeScene(new PongMenuScene(), new FadeTransition(Theme.Background, 0.5f));
        }

        protected override void LoadContent()
        {
            base.LoadContent();

            // Music is optional: the game still runs if the song cannot be loaded on this platform.
            try
            {
                _themeSong = Content.Load<Song>("audios/theme-music");
            }
            catch (System.Exception ex) when (ex is Microsoft.Xna.Framework.Content.ContentLoadException or System.InvalidOperationException)
            {
                _themeSong = null;
            }
        }

        protected override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            GumService.Default.Update(gameTime);
        }

        protected override void DrawUI(GameTime gameTime)
        {
            // Gum is drawn between the scene and the scene overlays (pause / game over / transitions).
            GumService.Default.Draw();
        }
    }
}
