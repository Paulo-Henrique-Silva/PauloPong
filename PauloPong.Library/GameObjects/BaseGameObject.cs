using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;

namespace PauloPong.Library.GameObjects
{
    /// <summary>
    /// Base game object class to represent players, enemies, projectiles, props, etc.
    /// </summary>
    /// <remarks>
    /// <see cref="Position"/> is the top-left corner of the object and <see cref="Size"/> comes from the sprite,
    /// unless a size is set explicitly. <see cref="Position"/> and <see cref="Velocity"/> are fields so their
    /// components can be changed directly (<c>obj.Position.X += 3</c>).
    /// </remarks>
    public abstract class BaseGameObject
    {
        private Vector2? _size;

        /// <summary>
        /// The current top-left position of the object, in pixels.
        /// </summary>
        public Vector2 Position;

        /// <summary>
        /// Velocity in pixels per second. Applied by the default <see cref="Update"/> implementation.
        /// </summary>
        public Vector2 Velocity;

        /// <summary>
        /// Sprite used to represent visual of the entity. May be null for invisible objects.
        /// </summary>
        public Sprite Sprite { get; set; }

        /// <summary>
        /// Inactive objects should not be updated nor collide. Managed by the owner of the object.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Invisible objects are not drawn by <see cref="Draw()"/>.
        /// </summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>
        /// Size of the object. Defaults to the sprite size; assign a value to override it.
        /// </summary>
        public Vector2 Size
        {
            get => _size ?? (Sprite != null ? new Vector2(Sprite.Width, Sprite.Height) : Vector2.Zero);
            set => _size = value;
        }

        /// <summary>Width of the object.</summary>
        public float Width => Size.X;

        /// <summary>Height of the object.</summary>
        public float Height => Size.Y;

        #region Object Position attributes

        /// <summary>Y coordinate of the top edge.</summary>
        public float Top => Position.Y;

        /// <summary>X coordinate of the left edge.</summary>
        public float Left => Position.X;

        /// <summary>Y coordinate of the bottom edge.</summary>
        public float Bottom => Position.Y + Height;

        /// <summary>X coordinate of the right edge.</summary>
        public float Right => Position.X + Width;

        /// <summary>
        /// Center of the object. Setting it moves the object.
        /// </summary>
        public Vector2 Center
        {
            get => Position + Size * 0.5f;
            set => Position = value - Size * 0.5f;
        }

        /// <summary>
        /// Floating-point bounding box of the object.
        /// </summary>
        public RectangleF Bounds => new(Position, Size);

        #endregion

        protected BaseGameObject(Sprite sprite, Vector2 position)
        {
            Sprite = sprite;
            Position = position;
        }

        /// <summary>
        /// Update logic for the game object. The default implementation moves the object by its <see cref="Velocity"/>.
        /// </summary>
        /// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
        public virtual void Update(GameTime gameTime)
        {
            Position += Velocity * Time.DeltaTime;
        }

        /// <summary>
        /// Draws the sprite at the object position using <see cref="BaseGame.SpriteBatch"/>.
        /// </summary>
        public void Draw() => Draw(BaseGame.SpriteBatch);

        /// <summary>
        /// Draws the sprite at the object position. Override for custom rendering.
        /// </summary>
        public virtual void Draw(SpriteBatch spriteBatch)
        {
            if (IsVisible && Sprite != null)
            {
                Sprite.Draw(spriteBatch, Position);
            }
        }

        /// <summary>
        /// Keeps the object inside the given area. Returns true if it had to be moved.
        /// </summary>
        public bool ClampInside(RectangleF area)
        {
            Vector2 clamped = new(
                MathHelper.Clamp(Position.X, area.Left, area.Right - Width),
                MathHelper.Clamp(Position.Y, area.Top, area.Bottom - Height));

            bool moved = clamped != Position;
            Position = clamped;
            return moved;
        }

        /// <summary>
        /// Returns true if this object's bounding box overlaps the other one's.
        /// </summary>
        public bool Overlaps(BaseGameObject other) => Bounds.Intersects(other.Bounds);

        /// <summary>
        /// Returns a Circle value that represents collision bounds of the object.
        /// </summary>
        public Circle GetCircleBounds()
        {
            Vector2 center = Center;
            return new Circle((int)center.X, (int)center.Y, (int)(Width * 0.5f));
        }

        /// <summary>
        /// Returns an integer Rectangle that represents collision bounds of the object.
        /// </summary>
        public Rectangle GetRectangleBounds() => Bounds.ToRectangle();

        /// <summary>
        /// Kept for compatibility. Use <see cref="GetRectangleBounds"/> or <see cref="Bounds"/>.
        /// </summary>
        [System.Obsolete("Use GetRectangleBounds() or Bounds instead.")]
        public Rectangle GetRectagleBounds() => GetRectangleBounds();
    }
}
