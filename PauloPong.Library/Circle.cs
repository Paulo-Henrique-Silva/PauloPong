using Microsoft.Xna.Framework;
using PauloPong.Library.Graphics;
using System;

namespace PauloPong.Library
{
    public readonly struct Circle : IEquatable<Circle>
    {
        private static readonly Circle s_empty = new Circle();

        /// <summary>
        /// The x-coordinate of the center of this circle.
        /// </summary>
        public readonly int X;

        /// <summary>
        /// The y-coordinate of the center of this circle.
        /// </summary>
        public readonly int Y;

        /// <summary>
        /// The length, in pixels, from the center of this circle to the edge.
        /// </summary>
        public readonly int Radius;

        /// <summary>
        /// Gets the location of the center of this circle.
        /// </summary>
        public readonly Point Location => new Point(X, Y);

        /// <summary>
        /// Gets a circle with X=0, Y=0, and Radius=0.
        /// </summary>
        public static Circle Empty => s_empty;

        /// <summary>
        /// Gets a value that indicates whether this circle has a radius of 0 and a location of (0, 0).
        /// </summary>
        public readonly bool IsEmpty => X == 0 && Y == 0 && Radius == 0;

        /// <summary>
        /// Gets the y-coordinate of the highest point on this circle.
        /// </summary>
        public readonly int Top => Y - Radius;

        /// <summary>
        /// Gets the y-coordinate of the lowest point on this circle.
        /// </summary>
        public readonly int Bottom => Y + Radius;

        /// <summary>
        /// Gets the x-coordinate of the leftmost point on this circle.
        /// </summary>
        public readonly int Left => X - Radius;

        /// <summary>
        /// Gets the x-coordinate of the rightmost point on this circle.
        /// </summary>
        public readonly int Right => X + Radius;

        /// <summary>
        /// Creates a new circle with the specified position and radius.
        /// </summary>
        /// <param name="x">The x-coordinate of the center of the circle.</param>
        /// <param name="y">The y-coordinate of the center of the circle..</param>
        /// <param name="radius">The length from the center of the circle to an edge.</param>
        public Circle(int x, int y, int radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }

        /// <summary>
        /// Creates a new circle with the specified position and radius.
        /// </summary>
        /// <param name="location">The center of the circle.</param>
        /// <param name="radius">The length from the center of the circle to an edge.</param>
        public Circle(Point location, int radius)
        {
            X = location.X;
            Y = location.Y;
            Radius = radius;
        }

        /// <summary>
        /// Returns a value that indicates whether the specified circle intersects with this circle.
        /// </summary>
        /// <param name="other">The other circle to check.</param>
        /// <returns>true if the other circle intersects with this circle; otherwise, false.</returns>
        public bool Intersects(Circle other)
        {
            int radiiSquared = (Radius + other.Radius) * (Radius + other.Radius);
            float distanceSquared = Vector2.DistanceSquared(Location.ToVector2(), other.Location.ToVector2());
            return distanceSquared < radiiSquared;
        }

        /// <summary>
        /// Returns a value that indicates whether the specified rectangle intersects with this circle.
        /// </summary>
        public bool Intersects(Rectangle rectangle)
        {
            float closestX = MathHelper.Clamp(X, rectangle.Left, rectangle.Right);
            float closestY = MathHelper.Clamp(Y, rectangle.Top, rectangle.Bottom);
            float dx = X - closestX;
            float dy = Y - closestY;
            return dx * dx + dy * dy < Radius * Radius;
        }

        /// <summary>
        /// Returns a value that indicates whether the given point is inside this circle.
        /// </summary>
        public bool Contains(Vector2 point) => Vector2.DistanceSquared(Location.ToVector2(), point) < Radius * Radius;

        /// <summary>
        /// Returns a value that indicates whether this circle and the specified object are equal
        /// </summary>
        /// <param name="obj">The object to compare with this circle.</param>
        /// <returns>true if this circle and the specified object are equal; otherwise, false.</returns>
        public override readonly bool Equals(object obj) => obj is Circle other && Equals(other);

        /// <summary>
        /// Returns a value that indicates whether this circle and the specified circle are equal.
        /// </summary>
        /// <param name="other">The circle to compare with this circle.</param>
        /// <returns>true if this circle and the specified circle are equal; otherwise, false.</returns>
        public readonly bool Equals(Circle other) => X == other.X &&
                                                        Y == other.Y &&
                                                        Radius == other.Radius;
        /// <summary>
        /// Returns the hash code for this circle.
        /// </summary>
        /// <returns>The hash code for this circle as a 32-bit signed integer.</returns>
        public override readonly int GetHashCode() => HashCode.Combine(X, Y, Radius);

        /// <summary>
        /// Returns a value that indicates if the circle on the left hand side of the equality operator is equal to the
        /// circle on the right hand side of the equality operator.
        /// </summary>
        /// <param name="lhs">The circle on the left hand side of the equality operator.</param>
        /// <param name="rhs">The circle on the right hand side of the equality operator.</param>
        /// <returns>true if the two circles are equal; otherwise, false.</returns>
        public static bool operator ==(Circle lhs, Circle rhs) => lhs.Equals(rhs);

        /// <summary>
        /// Returns a value that indicates if the circle on the left hand side of the inequality operator is not equal to the
        /// circle on the right hand side of the inequality operator.
        /// </summary>
        /// <param name="lhs">The circle on the left hand side of the inequality operator.</param>
        /// <param name="rhs">The circle on the right hand side fo the inequality operator.</param>
        /// <returns>true if the two circle are not equal; otherwise, false.</returns>
        public static bool operator !=(Circle lhs, Circle rhs) => !lhs.Equals(rhs);

        /// <summary>
        /// Returns the circle bounds of a sprite based in its position. 
        /// </summary>
        /// <param name="position">Position of the sprite in screen</param>
        /// <param name="sprite">Sprite used as reference</param>
        /// <returns></returns>
        public static Circle FromPositionAndSprite(Vector2 position, Sprite sprite) =>
            new Circle((int)(position.X + sprite.Width * 0.5f), (int)(position.Y + sprite.Height * 0.5f), (int)(sprite.Width * 0.5f));
    }
}
