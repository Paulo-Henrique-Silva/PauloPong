using Microsoft.Xna.Framework;
using System;

namespace PauloPong.Library.Graphics
{
    /// <summary>
    /// A sprite that plays an <see cref="Animation"/>.
    /// </summary>
    public class AnimatedSprite : Sprite
    {
        private int _currentFrame;

        private TimeSpan _elapsed;

        private Animation _animation;

        /// <summary>
        /// Gets or Sets the animation for this animated sprite. Setting it restarts playback.
        /// </summary>
        public Animation Animation
        {
            get => _animation;
            set
            {
                _animation = value;
                Restart();
            }
        }

        /// <summary>
        /// Gets or Sets whether the animation loops. When false, it stops on the last frame.
        /// </summary>
        public bool IsLooping { get; set; } = true;

        /// <summary>
        /// Gets or Sets whether the animation is playing.
        /// </summary>
        public bool IsPlaying { get; set; } = true;

        /// <summary>
        /// Gets or Sets the playback speed multiplier (1 = normal).
        /// </summary>
        public float Speed { get; set; } = 1f;

        /// <summary>
        /// Gets the index of the frame being shown.
        /// </summary>
        public int CurrentFrame => _currentFrame;

        /// <summary>
        /// Raised when a non-looping animation reaches its last frame, or each time a looping one wraps around.
        /// </summary>
        public event Action AnimationCompleted;

        public AnimatedSprite() { }

        public AnimatedSprite(Animation animation)
        {
            Animation = animation;
        }

        /// <summary>
        /// Restarts the animation from its first frame.
        /// </summary>
        public void Restart()
        {
            _currentFrame = 0;
            _elapsed = TimeSpan.Zero;
            IsPlaying = true;

            if (_animation != null && _animation.Frames.Count > 0)
            {
                Region = _animation.Frames[0];
            }
        }

        /// <summary>
        /// Updates this animated sprite.
        /// </summary>
        /// <param name="gameTime">A snapshot of the game timing values provided by the framework.</param>
        public void Update(GameTime gameTime)
        {
            if (!IsPlaying || _animation == null || _animation.Frames.Count == 0 || _animation.Delay <= TimeSpan.Zero)
            {
                return;
            }

            _elapsed += gameTime.ElapsedGameTime * Speed;

            while (_elapsed >= _animation.Delay)
            {
                _elapsed -= _animation.Delay;
                _currentFrame++;

                if (_currentFrame >= _animation.Frames.Count)
                {
                    if (IsLooping)
                    {
                        _currentFrame = 0;
                        AnimationCompleted?.Invoke();
                    }
                    else
                    {
                        _currentFrame = _animation.Frames.Count - 1;
                        IsPlaying = false;
                        Region = _animation.Frames[_currentFrame];
                        AnimationCompleted?.Invoke();
                        return;
                    }
                }

                Region = _animation.Frames[_currentFrame];
            }
        }
    }
}
