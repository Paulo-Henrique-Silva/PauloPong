using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PauloPong.Library.Audio;
using PauloPong.Library.Graphics;
using PauloPong.Library.Input;
using PauloPong.Library.Scenes;
using System;

namespace PauloPong.Library;

/// <summary>
/// Base class for a game made with this library. Owns the graphics device, sprite batch, input,
/// audio, timing and scene management, and exposes them statically for convenient access.
/// </summary>
/// <remarks>
/// Frame order: <see cref="Time"/> → input → audio → scene transition → scene timers/tweens → <see cref="Scene.Update"/>.
/// Draw order: <see cref="Scene.Draw"/> → <see cref="DrawUI"/> → <see cref="Scene.DrawOverlay"/> → transition.
/// </remarks>
public class BaseGame : Game
{
    internal static BaseGame s_instance;

    /// <summary>
    /// Gets a reference to the game instance.
    /// </summary>
    public static BaseGame Instance => s_instance;

    /// <summary>
    /// Gets the graphics device manager to control the presentation of graphics.
    /// </summary>
    public static GraphicsDeviceManager Graphics { get; private set; }

    /// <summary>
    /// Gets the graphics device used to create graphical resources and perform primitive rendering.
    /// </summary>
    public static new GraphicsDevice GraphicsDevice { get; private set; }

    /// <summary>
    /// Gets the sprite batch used for all 2D rendering.
    /// </summary>
    public static SpriteBatch SpriteBatch { get; private set; }

    /// <summary>
    /// Gets the content manager used to load global assets.
    /// </summary>
    public static new ContentManager Content { get; private set; }

    /// <summary>
    /// Gets a reference to the input management system.
    /// </summary>
    public static InputManager Input { get; private set; }

    /// <summary>
    /// Gets a reference to the audio control system.
    /// </summary>
    public static AudioController Audio { get; private set; }

    /// <summary>
    /// Gets or Sets a value that indicates if the game should exit when the esc key on the keyboard is pressed.
    /// </summary>
    public static bool ExitOnEscape { get; set; }

    /// <summary>
    /// Gets or Sets a value that indicates if F11 / Alt+Enter toggle full screen.
    /// </summary>
    public static bool FullScreenShortcutEnabled { get; set; } = true;

    /// <summary>
    /// Gets Player Screen Width
    /// </summary>
    public static int ScreenWidth => GraphicsDevice.PresentationParameters.BackBufferWidth;

    /// <summary>
    /// Gets Player Screen Height
    /// </summary>
    public static int ScreenHeight => GraphicsDevice.PresentationParameters.BackBufferHeight;

    /// <summary>
    /// Gets Player Screen Bounds
    /// </summary>
    public static Rectangle ScreenBounds => GraphicsDevice.PresentationParameters.Bounds;

    /// <summary>
    /// Gets the center of the screen.
    /// </summary>
    public static Vector2 ScreenCenter => new(ScreenWidth * 0.5f, ScreenHeight * 0.5f);

    /// <summary>
    /// Gets the scene that is currently running.
    /// </summary>
    public static Scene ActiveScene => s_activeScene;

    /// <summary>
    /// Gets a value that indicates if a scene transition is playing.
    /// </summary>
    public static bool IsTransitioning => s_transition != null;

    // Exit the game at the end of the current frame.
    private static bool s_exitRequested;

    // The scene that is currently active.
    private static Scene s_activeScene;

    // The next scene to switch to, if there is one.
    private static Scene s_nextScene;

    // The transition currently playing, if any.
    private static TransitionRunner s_transition;

    /// <summary>
    /// Creates a new game instance.
    /// </summary>
    /// <param name="title">The title to display in the title bar of the game window.</param>
    /// <param name="width">The initial width, in pixels, of the game window.</param>
    /// <param name="height">The initial height, in pixels, of the game window.</param>
    /// <param name="fullScreen">Indicates if the game should start in fullscreen mode.</param>
    public BaseGame(string title, int width, int height, bool fullScreen)
    {
        // Ensure that multiple games are not created.
        if (s_instance != null)
        {
            throw new InvalidOperationException("Only a single BaseGame instance can be created.");
        }

        // Store reference to engine for global member access.
        s_instance = this;

        // Create a new graphics device manager.
        Graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = width,
            PreferredBackBufferHeight = height,
            IsFullScreen = fullScreen,
            // Keep the back buffer size when going full screen, so game coordinates never change.
            HardwareModeSwitch = true,
            SynchronizeWithVerticalRetrace = true,
        };

        // Apply the graphic presentation changes.
        Graphics.ApplyChanges();

        // Set the window title.
        Window.Title = title;

        // Set the core's content manager to a reference of the base Game's content manager.
        Content = base.Content;
        Content.RootDirectory = "Content";

        IsMouseVisible = true;
        ExitOnEscape = false;
    }

    protected override void Initialize()
    {
        // The graphics device already exists here, and base.Initialize() calls LoadContent(),
        // so the shared services are created first to be usable from LoadContent.
        GraphicsDevice = base.GraphicsDevice;
        SpriteBatch = new SpriteBatch(GraphicsDevice);
        Primitives.Initialize(GraphicsDevice);
        Input = new InputManager();
        Audio = new AudioController();

        base.Initialize();
    }

    protected override void UnloadContent()
    {
        s_activeScene?.Dispose();
        s_activeScene = null;

        Audio.Dispose();
        Primitives.Dispose();

        base.UnloadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        Time.Update(gameTime);
        Input.Update(gameTime);
        Audio.Update();

        if ((ExitOnEscape && Input.Keyboard.WasKeyJustPressed(Keys.Escape)) || s_exitRequested)
        {
            Exit();
            return;
        }

        if (FullScreenShortcutEnabled && WasFullScreenShortcutPressed())
        {
            ToggleFullScreen();
        }

        UpdateSceneChange();

        if (s_activeScene != null)
        {
            s_activeScene.Timers.Update(Time.DeltaTime, Time.UnscaledDeltaTime);
            s_activeScene.Tweens.Update(Time.DeltaTime, Time.UnscaledDeltaTime);
            s_activeScene.Update(gameTime);
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        s_activeScene?.Draw(gameTime);

        DrawUI(gameTime);

        s_activeScene?.DrawOverlay(gameTime);

        s_transition?.Draw(SpriteBatch, ScreenBounds);

        base.Draw(gameTime);
    }

    /// <summary>
    /// Draws the UI layer (for example, a UI library such as Gum). Called after <see cref="Scene.Draw"/>
    /// and before <see cref="Scene.DrawOverlay"/>, so scene overlays and transitions stay on top of the UI.
    /// </summary>
    protected virtual void DrawUI(GameTime gameTime) { }

    /// <summary>
    /// Requests the game to exit at the start of the next frame.
    /// </summary>
    public static void ExitGame() => s_exitRequested = true;

    /// <summary>
    /// Switches between window and full screen. The back buffer size is kept.
    /// </summary>
    public static void ToggleFullScreen() => Graphics.ToggleFullScreen();

    /// <summary>
    /// Changes the active scene at the start of the next frame, optionally with a visual transition.
    /// </summary>
    /// <param name="next">The scene to switch to.</param>
    /// <param name="transition">Optional transition, for example <see cref="FadeTransition"/>.</param>
    public static void ChangeScene(Scene next, SceneTransition transition = null)
    {
        // Ignore requests to switch to the current scene or while another transition is running.
        if (next == null || s_activeScene == next || s_transition != null)
        {
            return;
        }

        s_nextScene = next;
        s_transition = transition != null ? new TransitionRunner(transition) : null;
    }

    private static void UpdateSceneChange()
    {
        if (s_transition != null)
        {
            if (s_transition.Update(Time.UnscaledDeltaTime))
            {
                SwapScene();
            }

            if (s_transition.IsFinished)
            {
                s_transition = null;
            }

            return;
        }

        if (s_nextScene != null)
        {
            SwapScene();
        }
    }

    private static void SwapScene()
    {
        if (s_nextScene == null)
        {
            return;
        }

        s_activeScene?.Dispose();

        // Scenes can hold many assets: collect now, during the transition, instead of mid-game.
        GC.Collect();

        s_activeScene = s_nextScene;
        s_nextScene = null;

        Time.ResetScale();

        // Initialize also calls Scene.LoadContent.
        s_activeScene.Initialize();
    }

    private static bool WasFullScreenShortcutPressed()
    {
        KeyboardInfo keyboard = Input.Keyboard;
        bool altDown = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        return keyboard.WasKeyJustPressed(Keys.F11) || (altDown && keyboard.WasKeyJustPressed(Keys.Enter));
    }

    /// <summary>
    /// The Y coordinate that centers an object of the given height on the screen.
    /// </summary>
    public static float GetYCenterRelativeToSprite(float spriteHeight) => (ScreenHeight - spriteHeight) * 0.5f;

    /// <summary>
    /// The X coordinate that centers an object of the given width on the screen.
    /// </summary>
    public static float GetXCenterRelativeToSprite(float spriteWidth) => (ScreenWidth - spriteWidth) * 0.5f;

    /// <summary>
    /// The top-left position that centers an object of the given size on the screen.
    /// </summary>
    public static Vector2 GetScreenCenterRelativeToSprite(float spriteWidth, float spriteHeight)
        => new(GetXCenterRelativeToSprite(spriteWidth), GetYCenterRelativeToSprite(spriteHeight));
}
