using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PauloPong.Library.Graphics;
using PauloPong.Library.Mathematics;
using PauloPong.Library.Tweening;
using System;

namespace PauloPong.Library.Scenes;

/// <summary>
/// Visual effect played when switching scenes. The transition first covers the screen
/// (<c>progress</c> 0 → 1), the scenes are swapped, then it uncovers the screen (1 → 0).
/// </summary>
public abstract class SceneTransition
{
    /// <summary>Seconds to cover the screen.</summary>
    public float OutDuration { get; init; } = 0.25f;

    /// <summary>Seconds to uncover the screen.</summary>
    public float InDuration { get; init; } = 0.25f;

    /// <summary>Draws the transition. <paramref name="coverage"/> is 0 (invisible) .. 1 (screen fully covered).</summary>
    public abstract void Draw(SpriteBatch spriteBatch, Rectangle screen, float coverage);
}

/// <summary>Fades the screen to a color and back.</summary>
public sealed class FadeTransition : SceneTransition
{
    public Color Color { get; init; } = Color.Black;

    public FadeTransition() { }

    public FadeTransition(Color color, float duration = 0.25f)
    {
        Color = color;
        OutDuration = duration;
        InDuration = duration;
    }

    public override void Draw(SpriteBatch spriteBatch, Rectangle screen, float coverage)
    {
        spriteBatch.Begin();
        spriteBatch.FillRectangle(screen, Color * Easing.SineInOut(coverage));
        spriteBatch.End();
    }
}

/// <summary>Wipes a solid color across the screen horizontally.</summary>
public sealed class WipeTransition : SceneTransition
{
    public Color Color { get; init; } = Color.Black;

    public override void Draw(SpriteBatch spriteBatch, Rectangle screen, float coverage)
    {
        float width = screen.Width * Easing.CubicInOut(coverage);
        spriteBatch.Begin();
        spriteBatch.FillRectangle(new RectangleF(screen.X, screen.Y, width, screen.Height), Color);
        spriteBatch.End();
    }
}

/// <summary>Internal driver for a running transition.</summary>
internal sealed class TransitionRunner
{
    private readonly SceneTransition _transition;
    private float _elapsed;

    public bool HasSwapped { get; private set; }
    public bool IsFinished { get; private set; }

    public TransitionRunner(SceneTransition transition) => _transition = transition ?? throw new ArgumentNullException(nameof(transition));

    /// <summary>Advances the transition. Returns true exactly once, on the frame the scenes must be swapped.</summary>
    public bool Update(float deltaTime)
    {
        _elapsed += deltaTime;

        if (!HasSwapped)
        {
            if (_elapsed < _transition.OutDuration) return false;
            HasSwapped = true;
            _elapsed = 0f;
            return true;
        }

        if (_elapsed >= _transition.InDuration) IsFinished = true;
        return false;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle screen)
    {
        float coverage = HasSwapped
            ? 1f - MathEx.InverseLerp(0f, _transition.InDuration, _elapsed)
            : MathEx.InverseLerp(0f, _transition.OutDuration, _elapsed);

        _transition.Draw(spriteBatch, screen, MathHelper.Clamp(coverage, 0f, 1f));
    }
}
