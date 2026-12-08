using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace PauloPong.Library.Input;

/// <summary>
/// A named, rebindable button-like action ("Jump", "Pause", "Confirm") that can be triggered by
/// any number of keys, gamepad buttons or mouse buttons. Gameplay code asks the action, not the device.
/// </summary>
/// <example>
/// <code>
/// var pause = new InputAction("Pause").Bind(Keys.Escape).Bind(Keys.P).Bind(Buttons.Start);
/// if (pause.WasPressed()) TogglePause();
/// </code>
/// </example>
public sealed class InputAction
{
    private readonly List<Keys> _keys = new();
    private readonly List<(Buttons button, int pad)> _buttons = new();
    private readonly List<MouseButton> _mouseButtons = new();

    /// <summary>Display name of the action.</summary>
    public string Name { get; }

    public InputAction(string name) => Name = name;

    private static InputManager Input => BaseGame.Input ?? throw new InvalidOperationException("Input is not available before BaseGame.Initialize.");

    /// <summary>Adds a keyboard key.</summary>
    public InputAction Bind(Keys key) { _keys.Add(key); return this; }

    /// <summary>Adds a gamepad button. <paramref name="gamePadIndex"/> = -1 means any connected gamepad.</summary>
    public InputAction Bind(Buttons button, int gamePadIndex = -1) { _buttons.Add((button, gamePadIndex)); return this; }

    /// <summary>Adds a mouse button.</summary>
    public InputAction Bind(MouseButton button) { _mouseButtons.Add(button); return this; }

    /// <summary>Removes every binding.</summary>
    public InputAction ClearBindings()
    {
        _keys.Clear();
        _buttons.Clear();
        _mouseButtons.Clear();
        return this;
    }

    /// <summary>The keyboard keys bound to this action.</summary>
    public IReadOnlyList<Keys> Keys => _keys;

    /// <summary>True while any binding is held.</summary>
    public bool IsDown() => Check(k => Input.Keyboard.IsKeyDown(k), (b, g) => g.IsButtonDown(b), m => Input.Mouse.IsButtonDown(m));

    /// <summary>True on the frame any binding was pressed.</summary>
    public bool WasPressed() => Check(k => Input.Keyboard.WasKeyJustPressed(k), (b, g) => g.WasButtonJustPressed(b), m => Input.Mouse.WasButtonJustPressed(m));

    /// <summary>True on the frame any binding was released.</summary>
    public bool WasReleased() => Check(k => Input.Keyboard.WasKeyJustReleased(k), (b, g) => g.WasButtonJustReleased(b), m => Input.Mouse.WasButtonJustReleased(m));

    private bool Check(Func<Keys, bool> key, Func<Buttons, GamePadInfo, bool> button, Func<MouseButton, bool> mouse)
    {
        foreach (Keys k in _keys)
        {
            if (key(k)) return true;
        }

        foreach (var (b, pad) in _buttons)
        {
            if (pad >= 0)
            {
                GamePadInfo g = Input.GamePads[pad];
                if (g.IsConnected && button(b, g)) return true;
                continue;
            }

            foreach (GamePadInfo g in Input.GamePads)
            {
                if (g.IsConnected && button(b, g)) return true;
            }
        }

        foreach (MouseButton m in _mouseButtons)
        {
            if (mouse(m)) return true;
        }

        return false;
    }
}

/// <summary>Which analog value of a gamepad an <see cref="InputAxis"/> reads.</summary>
public enum GamePadAxis
{
    LeftStickX,
    LeftStickY,
    RightStickX,
    RightStickY,
    Triggers,
}

/// <summary>
/// A one-dimensional input in the range -1..1, combining digital keys/buttons and analog sticks.
/// Typical uses: horizontal movement, vertical movement, steering.
/// </summary>
/// <example>
/// <code>
/// var vertical = new InputAxis("Vertical")
///     .BindKeys(Keys.W, Keys.S)                       // negative, positive
///     .BindButtons(Buttons.DPadUp, Buttons.DPadDown, 0)
///     .BindStick(GamePadAxis.LeftStickY, 0, invert: true);
/// float move = vertical.Value; // -1 = up, +1 = down
/// </code>
/// </example>
public sealed class InputAxis
{
    private readonly List<(Keys negative, Keys positive)> _keys = new();
    private readonly List<(Buttons negative, Buttons positive, int pad)> _buttons = new();
    private readonly List<(GamePadAxis axis, int pad, bool invert)> _sticks = new();

    public string Name { get; }

    /// <summary>Analog values below this magnitude are ignored.</summary>
    public float DeadZone { get; set; } = 0.2f;

    public InputAxis(string name) => Name = name;

    private static InputManager Input => BaseGame.Input ?? throw new InvalidOperationException("Input is not available before BaseGame.Initialize.");

    /// <summary>Adds a pair of keys: one pushes towards -1, the other towards +1.</summary>
    public InputAxis BindKeys(Keys negative, Keys positive) { _keys.Add((negative, positive)); return this; }

    /// <summary>Adds a pair of gamepad buttons. <paramref name="gamePadIndex"/> = -1 means any gamepad.</summary>
    public InputAxis BindButtons(Buttons negative, Buttons positive, int gamePadIndex = -1) { _buttons.Add((negative, positive, gamePadIndex)); return this; }

    /// <summary>Adds an analog axis. Use <paramref name="invert"/> for stick Y (up is positive on gamepads).</summary>
    public InputAxis BindStick(GamePadAxis axis, int gamePadIndex = -1, bool invert = false) { _sticks.Add((axis, gamePadIndex, invert)); return this; }

    /// <summary>
    /// The current value in -1..1. The input with the largest magnitude wins, so a keyboard
    /// and a gamepad can be used at the same time.
    /// </summary>
    public float Value
    {
        get
        {
            float best = 0f;

            foreach (var (neg, pos) in _keys)
            {
                float v = (Input.Keyboard.IsKeyDown(pos) ? 1f : 0f) - (Input.Keyboard.IsKeyDown(neg) ? 1f : 0f);
                best = Strongest(best, v);
            }

            foreach (var (neg, pos, pad) in _buttons)
            {
                foreach (GamePadInfo g in Pads(pad))
                {
                    float v = (g.IsButtonDown(pos) ? 1f : 0f) - (g.IsButtonDown(neg) ? 1f : 0f);
                    best = Strongest(best, v);
                }
            }

            foreach (var (axis, pad, invert) in _sticks)
            {
                foreach (GamePadInfo g in Pads(pad))
                {
                    float v = Read(g, axis);
                    if (Math.Abs(v) < DeadZone) continue;

                    // Rescale so the value starts at 0 right after the dead zone.
                    v = Math.Sign(v) * (Math.Abs(v) - DeadZone) / (1f - DeadZone);
                    best = Strongest(best, invert ? -v : v);
                }
            }

            return MathHelper.Clamp(best, -1f, 1f);
        }
    }

    private static float Strongest(float a, float b) => Math.Abs(b) > Math.Abs(a) ? b : a;

    private static IEnumerable<GamePadInfo> Pads(int index)
    {
        if (index >= 0)
        {
            GamePadInfo g = Input.GamePads[index];
            if (g.IsConnected) yield return g;
            yield break;
        }

        foreach (GamePadInfo g in Input.GamePads)
        {
            if (g.IsConnected) yield return g;
        }
    }

    private static float Read(GamePadInfo g, GamePadAxis axis) => axis switch
    {
        GamePadAxis.LeftStickX => g.LeftThumbStick.X,
        GamePadAxis.LeftStickY => g.LeftThumbStick.Y,
        GamePadAxis.RightStickX => g.RightThumbStick.X,
        GamePadAxis.RightStickY => g.RightThumbStick.Y,
        GamePadAxis.Triggers => g.RightTrigger - g.LeftTrigger,
        _ => 0f,
    };
}
