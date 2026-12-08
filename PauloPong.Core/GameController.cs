using Microsoft.Xna.Framework.Input;
using PauloPong.Library.Input;

namespace PauloPong.Core
{
    /// <summary>
    /// All the game controls in one place. Gameplay code asks for actions ("pause", "move"),
    /// never for specific keys, so keyboard and gamepads work at the same time.
    /// </summary>
    public static class GameController
    {
        /// <summary>
        /// Player 1 vertical movement: W/S, gamepad 1 left stick or D-pad. -1 = up, +1 = down.
        /// In single player mode the arrow keys also move player 1.
        /// </summary>
        public static InputAxis Player1Move { get; } = new InputAxis("Player 1")
            .BindKeys(Keys.W, Keys.S)
            .BindButtons(Buttons.DPadUp, Buttons.DPadDown, 0)
            .BindStick(GamePadAxis.LeftStickY, 0, invert: true);

        /// <summary>
        /// Player 1 alternative keys, used only when there is no human player 2.
        /// </summary>
        public static InputAxis Player1MoveAlt { get; } = new InputAxis("Player 1 (arrows)")
            .BindKeys(Keys.Up, Keys.Down);

        /// <summary>
        /// Player 2 vertical movement: arrow keys, gamepad 2 left stick or D-pad.
        /// </summary>
        public static InputAxis Player2Move { get; } = new InputAxis("Player 2")
            .BindKeys(Keys.Up, Keys.Down)
            .BindButtons(Buttons.DPadUp, Buttons.DPadDown, 1)
            .BindStick(GamePadAxis.LeftStickY, 1, invert: true);

        /// <summary>Pause / resume the match.</summary>
        public static InputAction Pause { get; } = new InputAction("Pause")
            .Bind(Keys.Escape)
            .Bind(Keys.P)
            .Bind(Buttons.Start);

        /// <summary>Confirm (rematch, resume...).</summary>
        public static InputAction Confirm { get; } = new InputAction("Confirm")
            .Bind(Keys.Enter)
            .Bind(Keys.Space)
            .Bind(Buttons.A);

        /// <summary>Go back to the main menu.</summary>
        public static InputAction BackToMenu { get; } = new InputAction("Menu")
            .Bind(Keys.Q)
            .Bind(Keys.Back)
            .Bind(Buttons.Back)
            .Bind(Buttons.B);

        /// <summary>Mute / unmute all audio.</summary>
        public static InputAction ToggleMute { get; } = new InputAction("Mute")
            .Bind(Keys.M);
    }
}
