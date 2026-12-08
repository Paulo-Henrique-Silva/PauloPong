using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace PauloPong.Library.Input
{
    /// <summary>
    /// Tracks the state of the keyboard, the mouse and up to four gamepads.
    /// </summary>
    /// <remarks>
    /// For gameplay code, prefer <see cref="InputAction"/> and <see cref="InputAxis"/>, which can
    /// be bound to several devices at once.
    /// </remarks>
    public class InputManager
    {
        /// <summary>
        /// Number of gamepads tracked by the input manager.
        /// </summary>
        public const int MaxGamePads = 4;

        private static readonly Buttons[] s_anyButtons =
        [
            Buttons.A, Buttons.B, Buttons.X, Buttons.Y, Buttons.Start, Buttons.Back,
            Buttons.LeftShoulder, Buttons.RightShoulder,
        ];

        /// <summary>
        /// Gets the state information of keyboard input.
        /// </summary>
        public KeyboardInfo Keyboard { get; }

        /// <summary>
        /// Gets the state information of mouse input.
        /// </summary>
        public MouseInfo Mouse { get; }

        /// <summary>
        /// Gets the state information of the gamepads, indexed by player.
        /// </summary>
        public GamePadInfo[] GamePads { get; }

        /// <summary>
        /// Creates a new InputManager.
        /// </summary>
        public InputManager()
        {
            Keyboard = new KeyboardInfo();
            Mouse = new MouseInfo();

            GamePads = new GamePadInfo[MaxGamePads];
            for (int i = 0; i < MaxGamePads; i++)
            {
                GamePads[i] = new GamePadInfo((PlayerIndex)i);
            }
        }

        /// <summary>
        /// Updates the state information for the keyboard, mouse, and gamepad inputs.
        /// </summary>
        /// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
        public void Update(GameTime gameTime)
        {
            Keyboard.Update();
            Mouse.Update();

            for (int i = 0; i < MaxGamePads; i++)
            {
                GamePads[i].Update(gameTime);
            }
        }

        /// <summary>
        /// Returns true if any key, gamepad button or mouse button was just pressed. Useful for "press any key" screens.
        /// </summary>
        public bool WasAnythingJustPressed()
        {
            if (Keyboard.WasAnyKeyJustPressed())
            {
                return true;
            }

            if (Mouse.WasButtonJustPressed(MouseButton.Left) || Mouse.WasButtonJustPressed(MouseButton.Right))
            {
                return true;
            }

            foreach (GamePadInfo gamePad in GamePads)
            {
                if (!gamePad.IsConnected)
                {
                    continue;
                }

                foreach (Buttons button in s_anyButtons)
                {
                    if (gamePad.WasButtonJustPressed(button))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
