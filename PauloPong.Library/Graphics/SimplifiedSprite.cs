using Microsoft.Xna.Framework;

namespace PauloPong.Library.Graphics
{
    /// <summary>
    /// A solid colored rectangle sprite. Useful for prototypes and minimalist games
    /// (no texture files needed). All instances share one 1x1 white texture.
    /// </summary>
    public class SimplifiedSprite : Sprite
    {
        /// <summary>
        /// Creates a solid rectangle sprite.
        /// </summary>
        /// <param name="color">Fill color.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        public SimplifiedSprite(Color color, float width, float height)
            : base(new TextureRegion(Primitives.Pixel, 0, 0, 1, 1))
        {
            Color = color;
            Size = new Vector2(width, height);
        }

        /// <summary>
        /// Gets or Sets the size of the rectangle in pixels. (Implemented through <see cref="Sprite.Scale"/>.)
        /// </summary>
        public Vector2 Size
        {
            get => Scale;
            set => Scale = value;
        }
    }
}
