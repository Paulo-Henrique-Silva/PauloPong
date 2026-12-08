using Microsoft.Xna.Framework;

namespace PauloPong.Core
{
    /// <summary>
    /// The neon color palette of the game.
    /// </summary>
    public static class Theme
    {
        public static readonly Color Background = new(14, 12, 26);
        public static readonly Color Grid = new(40, 36, 72);
        public static readonly Color CenterLine = new(90, 84, 140);

        public static readonly Color Player1 = new(0, 229, 255);   // cyan
        public static readonly Color Player2 = new(255, 46, 151);  // magenta

        public static readonly Color Ball = Color.White;
        public static readonly Color Fireball = new(255, 140, 30);
        public static readonly Color Shield = new(120, 255, 170);

        public static readonly Color Text = new(235, 235, 255);
        public static readonly Color TextDim = new(150, 145, 190);
        public static readonly Color Highlight = new(255, 220, 60);

        /// <summary>Color of the given side.</summary>
        public static Color For(GameObjects.PlayerSide side) => side == GameObjects.PlayerSide.Left ? Player1 : Player2;
    }
}
