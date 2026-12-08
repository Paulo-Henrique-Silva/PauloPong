# PauloPong.Library

Um mini-framework 2D reutilizável sobre o MonoGame. Nada aqui é específico do Pong.

## Início rápido

```csharp
public class MyGame : BaseGame
{
    public MyGame() : base("My Game", 1280, 720, fullScreen: false) { }

    protected override void Initialize()
    {
        base.Initialize();
        ChangeScene(new TitleScene(), new FadeTransition(Color.Black, 0.4f));
    }

    // Opcional: desenhe uma biblioteca de UI (por exemplo, o Gum) entre a cena e os overlays dela.
    protected override void DrawUI(GameTime gameTime) { }
}
```

## Módulos

| Namespace | O que tem |
|---|---|
| `PauloPong.Library` | `BaseGame` (serviços, cenas, tela cheia com F11/Alt+Enter), `Time` (delta time, `TimeScale`, hit-stop com `Freeze`), `Circle` |
| `.Scenes` | `Scene` (com `Timers`, `Tweens`, `DrawOverlay`), `FadeTransition`, `WipeTransition` |
| `.Input` | `InputManager`, `InputAction` (teclas + gamepad + mouse), `InputAxis` (-1..1 com zona morta) |
| `.Graphics` | `Sprite`, `AnimatedSprite`, `TextureAtlas`, `Tilemap`, `SimplifiedSprite`, `Primitives` (retângulos, linhas, círculos, brilhos), `PixelFont` (fonte embutida, sem arquivos de conteúdo), `Camera2D` (zoom e tremor de tela), `TrailRenderer`, `ColorEx` |
| `.Particles` | `ParticleSystem` sem alocações + `ParticleEmitterSettings` |
| `.Tweening` | `TweenManager`, `Tween` (fluente: delay, loops, yoyo), `Easing` |
| `.Timers` | `TimerManager.After` / `Every` |
| `.Mathematics` | `RectangleF`, `MathEx` (Damp, Remap, Approach...), `Rng`, `Vector2Extensions` |
| `.Utilities` | `StateMachine<TState>`, `ObjectPool<T>` |
| `.Storage` | `JsonStorage`: salvamentos atômicos em JSON na pasta LocalAppData do usuário |
| `.Audio` | `AudioController` (efeitos com variação de tom, música, mudo, pausa) |

## Receitas

```csharp
// Entrada
var jump = new InputAction("Jump").Bind(Keys.Space).Bind(Buttons.A);
var move = new InputAxis("Move").BindKeys(Keys.A, Keys.D).BindStick(GamePadAxis.LeftStickX);

// Impacto
camera.Shake(0.4f);
Time.Freeze(0.05f);
particles.Emit(position, 30, sparks, Color.Orange);

// Animação e tempo (dentro de uma Scene)
Tweens.To(0f, 1f, 0.5f, v => alpha = v).SetEase(Easing.BackOut);
Timers.After(2f, SpawnEnemy);

// Texto sem SpriteFont
PixelFont.Default.DrawString(spriteBatch, "SCORE 10", pos, Color.White, scale: 4f);
```
