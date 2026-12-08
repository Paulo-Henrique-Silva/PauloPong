using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using PauloPong.Library.Timers;
using PauloPong.Library.Tweening;
using System;

namespace PauloPong.Library.Scenes
{
    /// <summary>
    /// A self-contained part of the game (menu, level, game over...). Only one scene is active at a time;
    /// switch with <see cref="BaseGame.ChangeScene(Scene, SceneTransition)"/>.
    /// </summary>
    /// <remarks>
    /// Life cycle: <see cref="Initialize"/> (which calls <see cref="LoadContent"/>) → every frame
    /// <see cref="Update"/>, <see cref="Draw"/>, <see cref="DrawOverlay"/> → <see cref="Dispose()"/> (which calls <see cref="UnloadContent"/>).
    /// </remarks>
    public abstract class Scene : IDisposable
    {
        /// <summary>
        /// Gets the ContentManager used for loading scene-specific assets.
        /// </summary>
        /// <remarks>
        /// Assets loaded through this ContentManager will be automatically unloaded when this scene ends.
        /// </remarks>
        protected ContentManager Content { get; }

        /// <summary>
        /// Delayed and repeating actions owned by this scene. Updated automatically before <see cref="Update"/>.
        /// </summary>
        public TimerManager Timers { get; } = new();

        /// <summary>
        /// Tweens owned by this scene. Updated automatically before <see cref="Update"/>.
        /// </summary>
        public TweenManager Tweens { get; } = new();

        /// <summary>
        /// Gets a value that indicates if the scene has been disposed of.
        /// </summary>
        public bool IsDisposed { get; private set; }

        /// <summary>
        /// Creates a new scene instance.
        /// </summary>
        protected Scene()
        {
            // Create a content manager for the scene
            Content = new ContentManager(BaseGame.Content.ServiceProvider)
            {
                // Same root directory as the game's content.
                RootDirectory = BaseGame.Content.RootDirectory
            };
        }

        // Finalizer, called when object is cleaned up by garbage collector.
        ~Scene() => Dispose(false);

        /// <summary>
        /// Initializes the scene.
        /// </summary>
        /// <remarks>
        /// When overriding this in a derived class, ensure that base.Initialize()
        /// still called as this is when LoadContent is called.
        /// </remarks>
        public virtual void Initialize()
        {
            LoadContent();
        }

        /// <summary>
        /// Override to provide logic to load content for the scene.
        /// </summary>
        public virtual void LoadContent() { }

        /// <summary>
        /// Unloads scene-specific content.
        /// </summary>
        public virtual void UnloadContent()
        {
            Content.Unload();
        }

        /// <summary>
        /// Updates this scene.
        /// </summary>
        /// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
        public virtual void Update(GameTime gameTime) { }

        /// <summary>
        /// Draws the world of this scene. Called before the game's UI layer (<see cref="BaseGame.DrawUI"/>).
        /// </summary>
        /// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
        public virtual void Draw(GameTime gameTime) { }

        /// <summary>
        /// Draws on top of everything else, including the game's UI layer. Use for pause screens, popups, fades.
        /// </summary>
        /// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
        public virtual void DrawOverlay(GameTime gameTime) { }

        /// <summary>
        /// Disposes of this scene.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes of this scene.
        /// </summary>
        /// <param name="disposing">
        /// Indicates whether managed resources should be disposed.  This value is only true when called from the main
        /// Dispose method.  When called from the finalizer, this will be false.
        /// </param>
        protected virtual void Dispose(bool disposing)
        {
            if (IsDisposed)
            {
                return;
            }

            if (disposing)
            {
                Timers.Clear();
                Tweens.Clear();
                UnloadContent();
                Content.Dispose();
            }

            IsDisposed = true;
        }
    }
}
