# PauloPong.Library: documentação

Um mini-framework 2D reutilizável construído sobre o **MonoGame 3.8** (.NET 8). Nada nesta biblioteca é específico do Pong: ela pode ser a base de qualquer jogo 2D.

Este documento explica cada módulo com exemplos curtos. Também mostra como o Pong (`PauloPong.Core`) usa cada um, para servir de guia na manutenção.

---

## Sumário

1. [Visão geral e arquitetura](#1-visão-geral-e-arquitetura)
2. [BaseGame: o núcleo](#2-basegame-o-núcleo)
3. [Time: tempo, câmera lenta e hit-stop](#3-time-tempo-câmera-lenta-e-hit-stop)
4. [Scenes: cenas e transições](#4-scenes-cenas-e-transições)
5. [Input: teclado, mouse, gamepad, ações e eixos](#5-input-teclado-mouse-gamepad-ações-e-eixos)
6. [Graphics: sprites, atlas, animação e tilemap](#6-graphics-sprites-atlas-animação-e-tilemap)
7. [Graphics: Primitives (formas sem textura)](#7-graphics-primitives-formas-sem-textura)
8. [Graphics: PixelFont (texto sem SpriteFont)](#8-graphics-pixelfont-texto-sem-spritefont)
9. [Graphics: Camera2D, TrailRenderer e ColorEx](#9-graphics-camera2d-trailrenderer-e-colorex)
10. [Particles: sistema de partículas](#10-particles-sistema-de-partículas)
11. [Tweening: animação de valores](#11-tweening-animação-de-valores)
12. [Timers: ações atrasadas e repetidas](#12-timers-ações-atrasadas-e-repetidas)
13. [GameObjects: objetos de jogo](#13-gameobjects-objetos-de-jogo)
14. [Mathematics: RectangleF, Circle, MathEx, Rng e vetores](#14-mathematics-rectanglef-circle-mathex-rng-e-vetores)
15. [Utilities: StateMachine e ObjectPool](#15-utilities-statemachine-e-objectpool)
16. [Storage: salvar dados em JSON](#16-storage-salvar-dados-em-json)
17. [Audio: efeitos sonoros e música](#17-audio-efeitos-sonoros-e-música)
18. [Armadilhas comuns](#18-armadilhas-comuns)
19. [Onde cada módulo é usado no Pong](#19-onde-cada-módulo-é-usado-no-pong)

---

## 1. Visão geral e arquitetura

### Estrutura de pastas

```
PauloPong.Library/
├── BaseGame.cs            núcleo: serviços globais, loop, troca de cenas
├── Time.cs                delta time, TimeScale, Freeze (hit-stop)
├── Circle.cs              círculo inteiro para colisões simples
├── Audio/                 AudioController
├── GameObjects/           BaseGameObject, Vector2Helper
├── Graphics/              Sprite, AnimatedSprite, TextureAtlas, Tilemap, Primitives,
│                          PixelFont, Camera2D, TrailRenderer, ColorEx...
├── Input/                 InputManager, KeyboardInfo, MouseInfo, GamePadInfo,
│                          InputAction, InputAxis
├── Mathematics/           RectangleF, MathEx, Rng, Vector2Extensions
├── Particles/             ParticleSystem, ParticleEmitterSettings
├── Scenes/                Scene, SceneTransition, FadeTransition, WipeTransition
├── Storage/               JsonStorage
├── Timers/                TimerManager, TimerHandle
├── Tweening/              TweenManager, Tween, Easing
└── Utilities/             StateMachine<T>, ObjectPool<T>
```

### O fluxo de um frame

O `BaseGame` chama tudo nesta ordem, uma vez por frame:

```
Update:
  1. Time.Update          → calcula DeltaTime (respeitando TimeScale e Freeze)
  2. Input.Update         → lê teclado, mouse e gamepads
  3. Audio.Update         → libera sons que terminaram
  4. Esc / F11            → sair do jogo / tela cheia
  5. troca de cena        → aplica ChangeScene (com ou sem transição)
  6. cena.Timers.Update
  7. cena.Tweens.Update
  8. cena.Update(gameTime)

Draw:
  1. cena.Draw            → mundo do jogo
  2. DrawUI               → camada de UI (no Pong: o Gum)
  3. cena.DrawOverlay     → pausa, game over, popups (fica acima da UI)
  4. transição            → fade/wipe por cima de tudo
```

### Usar em outro projeto

Adicione uma referência ao projeto:

```xml
<ProjectReference Include="..\PauloPong.Library\PauloPong.Library.csproj" />
```

O `.csproj` já tem metadados de NuGet. Para gerar um pacote, rode `dotnet pack -c Release`.

---

## 2. BaseGame: o núcleo

`BaseGame` herda de `Game` do MonoGame e expõe os serviços como **propriedades estáticas**, acessíveis de qualquer lugar:

| Membro | O que é |
|---|---|
| `BaseGame.Instance` | a instância do jogo |
| `BaseGame.Graphics` | `GraphicsDeviceManager` |
| `BaseGame.GraphicsDevice` | `GraphicsDevice` |
| `BaseGame.SpriteBatch` | `SpriteBatch` compartilhado |
| `BaseGame.Content` | `ContentManager` global |
| `BaseGame.Input` | `InputManager` |
| `BaseGame.Audio` | `AudioController` |
| `BaseGame.ScreenWidth` / `ScreenHeight` / `ScreenBounds` / `ScreenCenter` | tamanho da tela |
| `BaseGame.ActiveScene` / `IsTransitioning` | cena atual e se há transição em andamento |
| `BaseGame.ExitOnEscape` | se `true`, Esc fecha o jogo |
| `BaseGame.FullScreenShortcutEnabled` | F11 e Alt+Enter alternam tela cheia (padrão: `true`) |
| `BaseGame.ChangeScene(cena, transição?)` | troca de cena |
| `BaseGame.ExitGame()` | fecha o jogo no próximo frame |
| `BaseGame.ToggleFullScreen()` | janela ↔ tela cheia, mantendo o tamanho do back buffer |
| `GetScreenCenterRelativeToSprite(w, h)` | posição do canto superior esquerdo que centraliza algo de tamanho `w`×`h` |

Só pode existir **uma** instância de `BaseGame`. Criar uma segunda lança exceção.

### Exemplo mínimo

```csharp
public class MyGame : BaseGame
{
    public MyGame() : base("Meu Jogo", 1280, 720, fullScreen: false) { }

    protected override void Initialize()
    {
        base.Initialize(); // cria SpriteBatch, Input, Audio, Primitives e chama LoadContent
        ChangeScene(new TitleScene(), new FadeTransition(Color.Black, 0.4f));
    }

    // Opcional: desenhe aqui uma biblioteca de UI.
    protected override void DrawUI(GameTime gameTime)
    {
        // GumService.Default.Draw();
    }
}

// Program.cs
using var game = new MyGame();
game.Run();
```

> `SpriteBatch`, `Input`, `Audio` e `Primitives` são criados **antes** de `LoadContent`, então já podem ser usados nele.

---

## 3. Time: tempo, câmera lenta e hit-stop

Classe estática atualizada pelo `BaseGame` no início de cada frame.

| Membro | Descrição |
|---|---|
| `Time.DeltaTime` | segundos desde o último frame, **afetado** por `TimeScale` e `Freeze`. Use para gameplay. |
| `Time.UnscaledDeltaTime` | segundos reais. Use para menus, UI e tremor de câmera. |
| `Time.TotalTime` / `UnscaledTotalTime` | tempo acumulado |
| `Time.FrameCount` | número de frames desde o início |
| `Time.TimeScale` | 1 = normal, 0.5 = câmera lenta, 0 = pausado |
| `Time.MaxDeltaTime` | limite de delta por frame (padrão 1/15 s), para evitar "saltos" após travadas |
| `Time.Freeze(segundos)` | congela o tempo escalado por um tempo **real** (hit-stop) |
| `Time.IsFrozen` | se há um freeze ativo |
| `Time.ResetScale()` | volta `TimeScale` para 1 e cancela o freeze. É chamado em toda troca de cena. |

### Exemplos

```csharp
// Movimento independente de FPS: 300 pixels por segundo
position.X += 300f * Time.DeltaTime;

// Câmera lenta por 1 segundo
Time.TimeScale = 0.3f;
Timers.After(1f, () => Time.TimeScale = 1f, unscaled: true);

// Impacto forte: para tudo por 50 ms
Time.Freeze(0.05f);

// Uma animação de UI que continua mesmo com o jogo pausado
_pulse += Time.UnscaledDeltaTime;
```

> Regra prática: **gameplay** usa `DeltaTime`; **UI e efeitos de câmera** usam `UnscaledDeltaTime`.

---

## 4. Scenes: cenas e transições

Uma `Scene` é uma parte isolada do jogo (menu, fase, tela de game over). Só uma fica ativa por vez.

### Ciclo de vida

```
ChangeScene(nova) → [transição cobre a tela] → antiga.Dispose() → nova.Initialize()
                                                                     └─ LoadContent()
cada frame: Timers → Tweens → Update → Draw → (DrawUI do jogo) → DrawOverlay
ao sair: Dispose() → UnloadContent() (descarrega o Content da cena)
```

| Membro | Descrição |
|---|---|
| `Content` | `ContentManager` **da cena**. Tudo carregado nele é descarregado quando a cena sai. |
| `Timers` | `TimerManager` da cena, atualizado automaticamente |
| `Tweens` | `TweenManager` da cena, atualizado automaticamente |
| `Initialize()` | sobrescreva e **chame `base.Initialize()`**, que chama `LoadContent()` |
| `LoadContent()` / `UnloadContent()` | carregar e descarregar assets |
| `Update(gameTime)` | lógica |
| `Draw(gameTime)` | desenha o mundo (abaixo da UI) |
| `DrawOverlay(gameTime)` | desenha por cima da UI (pausa, popups) |

### Exemplo de cena

```csharp
public class TitleScene : Scene
{
    private Texture2D _logo;
    private float _alpha;

    public override void LoadContent()
    {
        _logo = Content.Load<Texture2D>("images/logo"); // descarregado ao sair da cena
    }

    public override void Initialize()
    {
        base.Initialize(); // chama LoadContent
        Tweens.To(0f, 1f, 1.2f, v => _alpha = v).SetEase(Easing.QuadOut);
    }

    public override void Update(GameTime gameTime)
    {
        if (BaseGame.Input.WasAnythingJustPressed())
            BaseGame.ChangeScene(new GameplayScene(), new FadeTransition(Color.Black, 0.3f));
    }

    public override void Draw(GameTime gameTime)
    {
        BaseGame.GraphicsDevice.Clear(Color.Black);
        BaseGame.SpriteBatch.Begin();
        BaseGame.SpriteBatch.Draw(_logo, BaseGame.ScreenCenter, null, Color.White * _alpha,
            0f, new Vector2(_logo.Width, _logo.Height) / 2f, 1f, SpriteEffects.None, 0f);
        BaseGame.SpriteBatch.End();
    }
}
```

### Transições

```csharp
BaseGame.ChangeScene(new MenuScene());                                     // instantânea
BaseGame.ChangeScene(new MenuScene(), new FadeTransition(Color.Black, 0.3f));
BaseGame.ChangeScene(new MenuScene(), new WipeTransition { Color = Color.White, OutDuration = 0.4f, InDuration = 0.4f });
```

- `ChangeScene` é **ignorado** se já houver uma transição em andamento ou se a cena pedida for a atual.
- A troca acontece no meio da transição, com a tela coberta.

### Criar uma transição própria

Herde de `SceneTransition`. `coverage` vai de 0 (invisível) a 1 (tela coberta):

```csharp
public sealed class CircleTransition : SceneTransition
{
    public override void Draw(SpriteBatch sb, Rectangle screen, float coverage)
    {
        sb.Begin();
        float radius = coverage * screen.Width;
        sb.FillCircle(screen.Center.ToVector2(), radius, Color.Black);
        sb.End();
    }
}
```

---

## 5. Input: teclado, mouse, gamepad, ações e eixos

### 5.1 Acesso direto aos dispositivos

Tudo fica em `BaseGame.Input`:

```csharp
KeyboardInfo kb = BaseGame.Input.Keyboard;
kb.IsKeyDown(Keys.Space);          // segurando
kb.WasKeyJustPressed(Keys.Space);  // apertou neste frame
kb.WasKeyJustReleased(Keys.Space); // soltou neste frame
kb.WasAnyKeyJustPressed();         // qualquer tecla

MouseInfo mouse = BaseGame.Input.Mouse;
Point p = mouse.Position;                         // também: X, Y
mouse.WasButtonJustPressed(MouseButton.Left);     // Left, Middle, Right, XButton1, XButton2
mouse.ScrollWheelDelta;                           // rolagem neste frame
mouse.WasMoved;                                   // mexeu desde o frame anterior
mouse.SetPosition(640, 360);

GamePadInfo pad = BaseGame.Input.GamePads[0];     // 0 a 3 (InputManager.MaxGamePads = 4)
if (pad.IsConnected)
{
    Vector2 stick = pad.LeftThumbStick;           // Y positivo = para CIMA
    pad.WasButtonJustPressed(Buttons.A);
    float rt = pad.RightTrigger;
    pad.SetVibration(0.8f, TimeSpan.FromMilliseconds(200)); // para sozinho depois do tempo
}

BaseGame.Input.WasAnythingJustPressed(); // tecla, clique ou botão de gamepad ("press any key")
```

### 5.2 InputAction: botões com nome

Uma ação junta **várias teclas e botões**. O código do jogo pergunta pela ação, não pela tecla.

```csharp
var jump = new InputAction("Jump")
    .Bind(Keys.Space)
    .Bind(Keys.W)
    .Bind(Buttons.A)              // qualquer gamepad
    .Bind(Buttons.Y, 0)           // só o gamepad 1
    .Bind(MouseButton.Left);

if (jump.WasPressed()) Jump();    // também: IsDown(), WasReleased()

jump.ClearBindings().Bind(Keys.J); // trocar os controles (remapeamento)
```

### 5.3 InputAxis: eixo de -1 a 1

Junta pares de teclas, pares de botões e analógicos. **Vence a entrada de maior intensidade**, então teclado e gamepad funcionam juntos.

```csharp
var horizontal = new InputAxis("Horizontal")
    .BindKeys(Keys.A, Keys.D)                          // (negativo, positivo)
    .BindKeys(Keys.Left, Keys.Right)
    .BindButtons(Buttons.DPadLeft, Buttons.DPadRight)  // qualquer gamepad
    .BindStick(GamePadAxis.LeftStickX);

var vertical = new InputAxis("Vertical")
    .BindKeys(Keys.W, Keys.S)                          // -1 = cima, +1 = baixo
    .BindStick(GamePadAxis.LeftStickY, 0, invert: true); // no gamepad, cima é positivo: inverta

vertical.DeadZone = 0.25f; // padrão 0.2

player.Velocity = new Vector2(horizontal.Value, vertical.Value) * 250f;
```

Eixos analógicos disponíveis: `LeftStickX`, `LeftStickY`, `RightStickX`, `RightStickY`, `Triggers` (gatilho direito − esquerdo).

> Dica: centralize todos os controles numa classe estática, como faz o `GameController` do Pong.

---

## 6. Graphics: sprites, atlas, animação e tilemap

### TextureRegion

Um retângulo dentro de uma textura:

```csharp
var region = new TextureRegion(texture, x: 0, y: 0, width: 32, height: 32);
region.Draw(spriteBatch, new Vector2(100, 100), Color.White);
```

### Sprite

Uma região com cor, escala, rotação, origem, efeitos e profundidade:

```csharp
var sprite = new Sprite(region)
{
    Color = Color.LightBlue,
    Scale = new Vector2(2f),
    Rotation = MathHelper.PiOver4,
    Effects = SpriteEffects.FlipHorizontally,
};
sprite.CenterOrigin();                    // gira e escala em torno do centro
float w = sprite.Width;                   // largura já com a escala aplicada

spriteBatch.Begin();
sprite.Draw(spriteBatch, new Vector2(200, 150));
spriteBatch.End();
```

### SimplifiedSprite

Retângulo de cor sólida, sem arquivo de imagem (ótimo para protótipos). Todas as instâncias compartilham a mesma textura de 1×1:

```csharp
var paddle = new SimplifiedSprite(Color.White, width: 18, height: 110);
paddle.Size = new Vector2(18, 160); // muda o tamanho
```

### TextureAtlas e Animation

Uma spritesheet descrita em XML (caminho relativo à pasta `Content`):

```xml
<TextureAtlas>
  <Texture>images/atlas</Texture>
  <Regions>
    <Region name="bat-1" x="0"  y="0" width="32" height="32" />
    <Region name="bat-2" x="32" y="0" width="32" height="32" />
  </Regions>
  <Animations>
    <Animation name="bat-fly" delay="120">
      <Frame region="bat-1" />
      <Frame region="bat-2" />
    </Animation>
  </Animations>
</TextureAtlas>
```

```csharp
TextureAtlas atlas = TextureAtlas.FromFile(Content, "images/atlas-definition.xml");

Sprite slime = atlas.CreateSprite("slime");
AnimatedSprite bat = atlas.CreateAnimatedSprite("bat-fly");

// Também dá para montar o atlas por código:
var atlas2 = new TextureAtlas(texture);
atlas2.AddRegion("coin", 0, 0, 16, 16);
```

### AnimatedSprite

```csharp
bat.IsLooping = false;                    // para no último frame
bat.Speed = 1.5f;                         // 50% mais rápido
bat.AnimationCompleted += () => Console.WriteLine("fim");

// em Update:
bat.Update(gameTime);
// em Draw:
bat.Draw(spriteBatch, position);

bat.Restart();
bat.IsPlaying = false;                    // pausa
```

### Tileset e Tilemap

```xml
<Tilemap>
  <Tileset region="0 0 100 80" tileWidth="20" tileHeight="20">images/atlas</Tileset>
  <Tiles>
    00 01 02 01 03
    04 05 06 05 07
  </Tiles>
</Tilemap>
```

```csharp
Tilemap map = Tilemap.FromFile(Content, "maps/level1.xml");
map.Scale = new Vector2(4f);
map.SetTile(column: 2, row: 1, tilesetID: 5);

spriteBatch.Begin(samplerState: SamplerState.PointClamp);
map.Draw(spriteBatch);
spriteBatch.End();
```

---

## 7. Graphics: Primitives (formas sem textura)

`Primitives` desenha formas usando texturas geradas em tempo de execução. O `BaseGame` chama `Primitives.Initialize()` automaticamente. Os métodos são **extensões de `SpriteBatch`** e devem ser chamados entre `Begin()` e `End()`.

| Método | Desenha |
|---|---|
| `FillRectangle(RectangleF, cor)` | retângulo cheio |
| `FillRectangle(centro, tamanho, rotação, cor)` | retângulo girado em torno do centro |
| `DrawRectangle(RectangleF, cor, espessura)` | contorno |
| `DrawLine(a, b, cor, espessura)` | linha |
| `DrawDashedLine(a, b, cor, traço, espaço, espessura)` | linha tracejada |
| `FillCircle(centro, raio, cor)` | círculo cheio com antisserrilhado |
| `DrawCircle(centro, raio, cor, espessura, segmentos)` | contorno de círculo |
| `DrawGlow(centro, raio, cor)` / `DrawGlow(RectangleF, cor)` | brilho radial suave |

Texturas disponíveis: `Primitives.Pixel` (branco 1×1), `Primitives.Circle` e `Primitives.SoftCircle`.

```csharp
var sb = BaseGame.SpriteBatch;

sb.Begin();
sb.FillRectangle(new RectangleF(20, 20, 200, 40), Color.DarkSlateBlue);
sb.DrawRectangle(new RectangleF(20, 20, 200, 40), Color.White, thickness: 2f);
sb.DrawLine(new Vector2(0, 100), new Vector2(300, 180), Color.Red, 3f);
sb.DrawDashedLine(new Vector2(640, 0), new Vector2(640, 720), Color.Gray, 18f, 14f, 4f);
sb.FillCircle(new Vector2(400, 300), 25f, Color.Yellow);
sb.DrawCircle(new Vector2(400, 300), 40f, Color.Orange, 2f);
sb.End();

// Efeito neon: desenhe os brilhos numa segunda passada com blend aditivo
sb.Begin(blendState: BlendState.Additive);
sb.DrawGlow(new Vector2(400, 300), 80f, Color.Yellow * 0.6f);
sb.End();
```

> Se usar `Primitives` **sem** `BaseGame`, chame `Primitives.Initialize(graphicsDevice)` antes.

---

## 8. Graphics: PixelFont (texto sem SpriteFont)

Fonte bitmap retrô de 5×7 pixels, embutida no código. Não precisa de `.spritefont` nem do Content Pipeline.

- Suporta **A–Z**, **0–9** e `. , ! ? : ; - + = _ / ' " % ( ) [ ] * < > #`.
- Minúsculas são desenhadas como maiúsculas. Acentos são removidos (`"Ação"` vira `"ACAO"`).
- Caracteres desconhecidos aparecem como `?`. `\n` quebra a linha.

```csharp
PixelFont font = PixelFont.Default;  // instância compartilhada

sb.Begin(samplerState: SamplerState.PointClamp); // PointClamp mantém o pixel nítido

// scale = tamanho de 1 "pixel da fonte" na tela
font.DrawString(sb, "SCORE 120", new Vector2(20, 20), Color.White, scale: 3f);

// anchor: (0,0) canto superior esquerdo, (0.5,0.5) centro, (1,0) canto superior direito
font.DrawString(sb, "PAUSADO", BaseGame.ScreenCenter, Color.White, 8f, new Vector2(0.5f));
font.DrawStringCentered(sb, "GAME OVER", BaseGame.ScreenCenter, Color.Red, 6f);
font.DrawString(sb, "P2", new Vector2(1260, 20), Color.Pink, 3f, new Vector2(1f, 0f)); // alinhado à direita

// Sombra deixa o texto legível em qualquer fundo
font.DrawStringShadowed(sb, "+2", pos, Color.Orange, Color.Black, 5f, new Vector2(0.5f));

sb.End();

Vector2 size = font.MeasureString("LINHA 1\nLINHA 2", scale: 3f);
font.Spacing = 2;       // espaço entre letras (pixels da fonte)
font.LineSpacing = 4;   // espaço entre linhas
```

**Adicionar um caractere:** inclua uma linha no array `GlyphData` em `Graphics/PixelFont.cs`, com 7 strings de 5 colunas (`#` = pixel aceso):

```csharp
('@', [".###.", "#...#", "#.###", "#.#.#", "#.###", "#....", ".###."]),
```

---

## 9. Graphics: Camera2D, TrailRenderer e ColorEx

### Camera2D

Câmera com posição, zoom, rotação e **tremor de tela por "trauma"**: a intensidade do tremor é trauma², então batidas leves são sutis e batidas fortes são intensas.

```csharp
var camera = new Camera2D();                  // padrão: mundo = tela

// Câmera que segue o jogador, com o ponto de foco no centro da tela
var follow = new Camera2D(BaseGame.ScreenCenter) { Zoom = 1.5f };

// Update: use tempo real para o tremor continuar durante o hit-stop
camera.Update(Time.UnscaledDeltaTime);
follow.Follow(player.Center, smoothing: 8f, Time.DeltaTime);

// Impactos
camera.Shake(0.15f); // leve
camera.Shake(0.6f);  // forte (acumula, até no máximo 1)

// Draw
sb.Begin(transformMatrix: camera.GetTransform());
// ... desenha o mundo ...
sb.End();

// Conversões (ex.: clique do mouse para coordenada do mundo)
Vector2 world = camera.ScreenToWorld(BaseGame.Input.Mouse.Position.ToVector2());
```

Ajustes: `MaxShakeOffset` (px), `MaxShakeRotation` (rad), `TraumaDecay` (por segundo), `ShakeFrequency`, `StopShake()`.

### TrailRenderer

Rastro que vai sumindo atrás de um objeto:

```csharp
var trail = new TrailRenderer(length: 18) { Color = Color.Cyan, Width = 16f, Round = true };

// Update
trail.Update(ball.Center, Time.DeltaTime);
// Ao teleportar o objeto (para não desenhar uma linha até a nova posição):
trail.Clear();

// Draw (antes do objeto, para o rastro ficar atrás)
trail.Draw(sb);
```

### ColorEx

```csharp
Color c1 = Color.Red.WithAlpha(0.5f);          // pré-multiplicado, como o SpriteBatch espera
Color c2 = Color.Blue.Brighten(0.3f);          // mistura com branco
Color c3 = Color.Blue.Darken(0.3f);            // mistura com preto
Color c4 = Color.Red.LerpTo(Color.Yellow, 0.5f);
Color c5 = ColorEx.FromHsv(hue: 200f, saturation: 0.8f, value: 1f);
Color c6 = ColorEx.FromHex("#FF2E97");         // também aceita "#RRGGBBAA"

// Cor arco-íris animada
Color rainbow = ColorEx.FromHsv(Time.UnscaledTotalTime * 60f, 0.7f, 1f);
```

---

## 10. Particles: sistema de partículas

`ParticleSystem` guarda as partículas num array fixo, **sem alocar memória** durante o jogo. Cada efeito é descrito por um `ParticleEmitterSettings`, que você cria uma vez e reutiliza.

```csharp
var particles = new ParticleSystem(capacity: 2000);

var sparks = new ParticleEmitterSettings
{
    MinSpeed = 200f, MaxSpeed = 600f,
    Direction = 0f,                 // radianos; 0 = direita, π = esquerda
    Spread = MathHelper.PiOver2,    // abertura total; 2π = todas as direções
    MinLife = 0.2f, MaxLife = 0.5f,
    MinSize = 3f, MaxSize = 8f,
    EndSizeFactor = 0f,             // encolhe até sumir
    StartColor = Color.Yellow,
    EndColor = Color.Transparent,
    Gravity = new Vector2(0, 400),  // px/s²
    Drag = 2f,                      // freio por segundo
    Shape = ParticleShape.Spark,    // Square, Circle, Glow, Spark
    SpawnRadius = 4f,
};

// Ao acontecer algo:
particles.Emit(position, count: 25, sparks);
particles.Emit(position, 25, sparks, colorOverride: Color.Cyan); // mesma forma, outra cor

// Variação de um efeito existente:
var bigSparks = sparks.Clone();
bigSparks.MaxSize = 14f;

// Update / Draw
particles.Update(Time.DeltaTime);
sb.Begin();
particles.Draw(sb);
sb.End();

particles.Clear();
int alive = particles.Count;
```

> Formas `Glow` ficam melhores num `Begin(blendState: BlendState.Additive)`.

---

## 11. Tweening: animação de valores

Um tween anima um número (ou `Vector2`/`Color`) ao longo do tempo, chamando um *setter* a cada frame. Toda cena tem um `Tweens`, atualizado automaticamente.

```csharp
// float
Tweens.To(0f, 1f, 0.5f, v => _alpha = v);

// Vector2 e Color
Tweens.To(start, end, 0.8f, (Vector2 p) => _logoPos = p).SetEase(Easing.BackOut);
Tweens.To(Color.White, Color.Red, 0.3f, (Color c) => _tint = c);

// Configuração fluente
Tween t = Tweens.To(1f, 1.2f, 0.4f, s => _scale = s)
    .SetEase(Easing.SineInOut)
    .SetDelay(0.2f)
    .SetLoops(-1, yoyo: true)   // -1 = para sempre; yoyo = vai e volta
    .SetUnscaled()              // continua com o jogo pausado (TimeScale = 0)
    .OnComplete(() => Console.WriteLine("acabou"));

t.Kill();      // para sem chamar OnComplete
t.Complete();  // pula para o fim e chama OnComplete
```

**Funções de easing** (`Easing.X`): `Linear`, `QuadIn/Out/InOut`, `CubicIn/Out/InOut`, `SineIn/Out/InOut`, `ExpoOut`, `BackIn`, `BackOut` (passa do ponto e volta), `ElasticOut`, `BounceIn`, `BounceOut`.

Também dá para usá-las diretamente:

```csharp
float scale = MathHelper.Lerp(18f, 10f, Easing.BackOut(t)); // t entre 0 e 1
```

Fora de uma cena, crie um `TweenManager` e chame `manager.Update(Time.DeltaTime, Time.UnscaledDeltaTime)`.

---

## 12. Timers: ações atrasadas e repetidas

Toda cena tem um `Timers`, atualizado automaticamente.

```csharp
// Uma vez, daqui a 2 segundos
Timers.After(2f, SpawnBoss);

// A cada 0.5 s, para sempre
TimerHandle blink = Timers.Every(0.5f, () => _visible = !_visible);

// 3 vezes
Timers.Every(1f, () => _countdown--, times: 3);

// Tempo real (não para no pause nem no hit-stop)
Timers.After(1f, () => Time.TimeScale = 1f, unscaled: true);

blink.Cancel();
bool acabou = blink.IsDone;
float falta = blink.TimeLeft;
```

Ao sair da cena, todos os timers e tweens dela são cancelados.

---

## 13. GameObjects: objetos de jogo

`BaseGameObject` é a base para jogadores, inimigos, projéteis etc.

| Membro | Descrição |
|---|---|
| `Position` (campo) | canto superior esquerdo, em pixels |
| `Velocity` (campo) | pixels por segundo |
| `Sprite` | sprite desenhado (pode ser `null`) |
| `Size` / `Width` / `Height` | vêm do sprite, a menos que você defina `Size` |
| `Top`, `Bottom`, `Left`, `Right` | bordas |
| `Center` | centro (atribuir move o objeto) |
| `Bounds` | `RectangleF` de colisão |
| `IsActive`, `IsVisible` | flags de controle |
| `Update(gameTime)` | padrão: `Position += Velocity * Time.DeltaTime` |
| `Draw()` / `Draw(spriteBatch)` | desenha o sprite na posição |
| `ClampInside(área)` | mantém o objeto dentro da área; retorna `true` se precisou mover |
| `Overlaps(outro)` | colisão de retângulos |
| `GetRectangleBounds()` / `GetCircleBounds()` | `Rectangle` inteiro / `Circle` |

`Position` e `Velocity` são **campos**, então dá para mudar só um componente: `Position.X += 5`.

```csharp
public class Enemy : BaseGameObject
{
    public Enemy(Vector2 pos) : base(new SimplifiedSprite(Color.Red, 32, 32), pos)
    {
        Velocity = new Vector2(120f, 0f);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime); // aplica Velocity

        if (ClampInside(BaseGame.ScreenBounds))
            Velocity.X = -Velocity.X; // bateu na borda: inverte
    }
}

// Uso
enemy.Update(gameTime);
if (enemy.Overlaps(player)) player.TakeDamage();

sb.Begin();
enemy.Draw(sb);
sb.End();
```

`Vector2Helper` tem direções prontas: `Vector2Helper.Up`, `Down`, `Left` e `Right` (com Y para baixo, como na tela).

---

## 14. Mathematics: RectangleF, Circle, MathEx, Rng e vetores

### RectangleF

Retângulo de ponto flutuante (o `Rectangle` do MonoGame é inteiro e perde precisão em movimento suave).

```csharp
var a = new RectangleF(10, 10, 50, 20);
var b = RectangleF.FromCenter(new Vector2(40, 20), new Vector2(30, 30));

a.Intersects(b);
a.Contains(new Vector2(15, 15));
a.Center; a.Size; a.Left; a.Bottom; a.IsEmpty;

if (a.TryGetPenetration(b, out Vector2 push))
    position += push; // menor deslocamento que tira `a` de dentro de `b`

RectangleF bigger = a.Inflate(10, 10);
RectangleF moved = a.Offset(new Vector2(5, 0));
Vector2 inside = a.ClampPoint(mousePos);
Rectangle r = a.ToRectangle();
RectangleF fromInt = BaseGame.ScreenBounds; // conversão implícita de Rectangle
```

### Circle

Círculo com coordenadas inteiras:

```csharp
var c = new Circle(x: 100, y: 100, radius: 20);
c.Intersects(otherCircle);
c.Intersects(new Rectangle(90, 90, 40, 40));
c.Contains(new Vector2(105, 98));
```

### MathEx

```csharp
// Suavização independente de FPS (use no lugar de Lerp(a, b, 0.1f) a cada frame)
cameraX = MathEx.Damp(cameraX, targetX, smoothing: 10f, Time.DeltaTime);

speed  = MathEx.Approach(speed, maxSpeed, accel * Time.DeltaTime); // avança sem ultrapassar
volume = MathEx.Remap(distance, 0f, 500f, 1f, 0f);                 // muda de faixa
volume = MathEx.RemapClamped(distance, 0f, 500f, 1f, 0f);           // idem, limitado
float t = MathEx.InverseLerp(10f, 20f, 15f);                       // 0.5
float angle = MathEx.Wrap(angle, 0f, MathHelper.TwoPi);
int index = MathEx.Wrap(index + 1, 0, items.Count);                // gira a lista
float y = MathEx.PingPong(Time.TotalTime, 1f);                     // 0→1→0→1...
float glow = MathEx.Pulse(Time.TotalTime, frequency: 2f);          // onda de 0 a 1
```

### Rng (aleatório)

Usa um único `Random` compartilhado. Para testes reproduzíveis, troque por `Rng.Random = new Random(42);`.

```csharp
float f = Rng.Value;                       // [0, 1)
float s = Rng.Range(100f, 200f);
int   i = Rng.Range(0, 10);                // 10 não incluso
bool  crit = Rng.Chance(0.15f);            // 15%
int   side = Rng.Sign();                   // -1 ou 1
Vector2 dir = Rng.OnUnitCircle();
Vector2 offset = Rng.InsideCircle(30f);
string name = Rng.Pick(names);
Color color = Rng.Color();

var loot = Rng.PickWeighted<string>([("comum", 70f), ("raro", 25f), ("lendário", 5f)]);
```

### Vector2Extensions

```csharp
Vector2 v2 = v.Rotated(MathHelper.PiOver2);  // ATENÇÃO: "Rotated", não "Rotate" (ver seção 18)
float ang  = v.ToAngle();
Vector2 dir = Vector2Extensions.FromAngle(ang);
Vector2 n  = v.SafeNormalize();              // Vector2.Zero se o comprimento for 0 (Normalize daria NaN)
Vector2 lim = v.ClampLength(500f);
Vector2 a  = v.WithX(0f);  Vector2 b = v.WithY(10f);
Vector2 p  = v.Perpendicular();
Vector2 px = v.Rounded();                    // posição alinhada ao pixel ("Rounded", não "Round")
```

---

## 15. Utilities: StateMachine e ObjectPool

### StateMachine\<TState>

Máquina de estados baseada num enum. Cada estado pode ter `onEnter`, `onUpdate` e `onExit`.

```csharp
enum EnemyState { Patrol, Chase, Dead }

var fsm = new StateMachine<EnemyState>(EnemyState.Patrol);

fsm.Configure(EnemyState.Patrol,
        onEnter: () => speed = 60f,
        onUpdate: dt => { Patrol(dt); if (SeesPlayer()) fsm.ChangeState(EnemyState.Chase); })
   .Configure(EnemyState.Chase,
        onEnter: () => speed = 140f,
        onUpdate: dt => { if (fsm.TimeInState > 5f) fsm.ChangeState(EnemyState.Patrol); })
   .Configure(EnemyState.Dead, onEnter: PlayDeathAnimation);

fsm.StateChanged += (from, to) => Console.WriteLine($"{from} -> {to}");

// Update (a 1ª chamada executa o onEnter do estado inicial)
fsm.Update(Time.DeltaTime);

fsm.Current; fsm.Previous; fsm.Is(EnemyState.Dead);
fsm.ChangeState(EnemyState.Patrol, allowReenter: true); // reinicia o estado atual
```

### ObjectPool\<T>

Reutiliza objetos para evitar picos do coletor de lixo (balas, inimigos, efeitos).

```csharp
var bullets = new ObjectPool<Bullet>(
    factory: () => new Bullet(),
    onGet: b => b.IsActive = true,
    onReturn: b => b.IsActive = false,
    prewarm: 50);

Bullet b = bullets.Get();
b.Position = gunTip;
// ... quando sair da tela:
bullets.Return(b);
```

---

## 16. Storage: salvar dados em JSON

`JsonStorage` salva objetos simples como JSON na pasta de dados do usuário:

- Windows: `%LocalAppData%\<nomeDoJogo>\<chave>.json`
- Linux: `~/.local/share/<nomeDoJogo>/`

A gravação é **atômica**: escreve num arquivo temporário e depois troca. Um crash nunca deixa um save corrompido pela metade.

```csharp
public class SaveData            // precisa de construtor sem parâmetros e propriedades públicas
{
    public int Level { get; set; } = 1;
    public int HighScore { get; set; }
    public List<string> Unlocked { get; set; } = new();
}

var storage = new JsonStorage("MeuJogo");

SaveData data = storage.Load<SaveData>("save1"); // devolve new SaveData() se não existir ou estiver corrompido
data.HighScore = Math.Max(data.HighScore, score);
bool ok = storage.Save("save1", data);            // false se falhou (disco cheio, sem permissão...)

if (storage.TryLoad("options", out Options opt)) { /* ... */ }
storage.Exists("save1");
storage.Delete("save1");
string pasta = storage.Directory;
```

> Só **propriedades públicas** são salvas (campos não).

---

## 17. Audio: efeitos sonoros e música

Fica em `BaseGame.Audio`. Os sons que terminam são liberados automaticamente.

```csharp
SoundEffect hit = Content.Load<SoundEffect>("audios/hit");
Song theme      = Content.Load<Song>("audios/theme");

// Efeitos
BaseGame.Audio.PlaySoundEffect(hit);                         // volume 1, tom original
BaseGame.Audio.PlaySoundEffect(hit, volume: 0.7f, pitch: 0.2f, pan: -0.5f, isLooped: false);
BaseGame.Audio.PlaySoundEffectVaried(hit, volume: 0.8f);     // tom levemente aleatório (evita repetição)

// pitch: -1 (uma oitava abaixo) .. 0 (original) .. 1 (uma oitava acima)
// pan:   -1 (esquerda) .. 0 (centro) .. 1 (direita)

// Loop controlável
SoundEffectInstance engine = BaseGame.Audio.PlaySoundEffect(engineSfx, 0.5f, 0f, 0f, isLooped: true);
engine.Stop();

// Música
BaseGame.Audio.PlaySong(theme);              // repete por padrão
BaseGame.Audio.StopSong();

// Volumes globais (0 a 1)
BaseGame.Audio.SongVolume = 0.35f;
BaseGame.Audio.SoundEffectVolume = 0.9f;

// Pausa, mudo e parar tudo
BaseGame.Audio.PauseAudio();   BaseGame.Audio.ResumeAudio();
BaseGame.Audio.ToggleMute();   bool mudo = BaseGame.Audio.IsMuted;
BaseGame.Audio.StopAllSoundEffects();
```

> Com o áudio no mudo, as propriedades de volume retornam 0 e **ignoram** novas atribuições. Defina os volumes antes de chamar `MuteAudio()`.

---

## 18. Armadilhas comuns

| Problema | Causa e solução |
|---|---|
| `v.Rotate(...)` ou `v.Round()` "não retornam nada" | O MonoGame 3.8.4 já tem métodos de instância `void Rotate()` e `void Round()` que modificam o próprio vetor e escondem extensões com o mesmo nome. Use as extensões **`Rotated()`** e **`Rounded()`**. |
| `obj.Center.X = 5` não compila | `Center` é propriedade. Faça `obj.Center = new Vector2(5, obj.Center.Y)` ou use `obj.Position.X`. |
| Movimento rápido demais em PCs potentes | Multiplique por `Time.DeltaTime`; nunca some valores fixos por frame. |
| Algo para durante o hit-stop ou a pausa e não deveria | Use `Time.UnscaledDeltaTime`, `SetUnscaled()` nos tweens ou `unscaled: true` nos timers. |
| Objetos rápidos atravessam paredes | Mova em sub-passos menores que o objeto (veja `SimulateBall` em `PongMatch`). |
| Texto do `PixelFont` borrado | Use `SamplerState.PointClamp` no `Begin`. |
| `Primitives was not initialized` | Fora do `BaseGame`, chame `Primitives.Initialize(graphicsDevice)`. |
| `ChangeScene` não fez nada | Já havia uma transição em andamento, ou a cena pedida é a atual. |
| `Initialize` da cena não carrega nada | Faltou `base.Initialize()`, que é quem chama `LoadContent()`. |
| Esc fecha o jogo | `BaseGame.ExitOnEscape = true`. No Pong, ele é `true` só no menu. |
| Asset some ao trocar de cena | Foi carregado com o `Content` **da cena**. Para assets globais, use `BaseGame.Content`. |
| Esqueceu `Begin`/`End` | Todos os métodos de desenho (`Primitives`, `PixelFont`, partículas, sprites) exigem um `SpriteBatch` entre `Begin()` e `End()`. |

---

## 19. Onde cada módulo é usado no Pong

| Módulo | Arquivo no `PauloPong.Core` / `PauloPong` | Para quê |
|---|---|---|
| `BaseGame`, `DrawUI` | `PauloPong/Game1.cs` | janela 1280×720, 60 FPS fixos, Gum desenhado como camada de UI, música |
| `Scene`, `FadeTransition` | `Scenes/PongMenuScene.cs`, `Scenes/MainScene.cs` | menu e partida, com fade entre eles |
| `DrawOverlay` | `MainScene` | HUD, pausa e tela de fim de jogo por cima das labels do Gum |
| `InputAxis`, `InputAction` | `GameController.cs` | W/S, setas, gamepads, pausa, confirmar, menu, mudo |
| `Time.DeltaTime`, `Time.Freeze` | `Match/PongMatch.cs` | física em px/s e hit-stop em batidas fortes e gols |
| `StateMachine` | `PongMatch` | `Countdown → Playing → Scored → GameOver` |
| `ParticleSystem` | `PongMatch` | faíscas na raquete, poeira na parede, explosão no gol, brasas da fireball |
| `Camera2D.Shake` | `PongMatch` | tremor proporcional à força da batida |
| `TrailRenderer` | `GameObjects/Ball.cs` | rastro da bola |
| `Primitives` (`FillRectangle`, `DrawGlow`, `DrawDashedLine`) | `Ball`, `Player`, `PowerUp`, `PongMatch` | todo o visual neon, sem nenhuma imagem |
| `PixelFont` | `PowerUp`, `PongMatch`, `MainScene`, `PongMenuScene` | contagem, textos flutuantes, HUD, legenda |
| `BaseGameObject`, `SimplifiedSprite` | `Player`, `Ball` | raquetes e bola |
| `RectangleF` | colisões em toda a partida | arena, raquetes, bola, power-ups |
| `MathEx.Damp`, `Wrap`, `Pulse`, `Remap` | `Player`, `PaddleControllers`, `Ball` | aceleração suave, previsão da IA com reflexo nas paredes, pulsação |
| `Rng` (incluindo `PickWeighted`) | `PongMatch`, `Ball`, `AiController` | ângulo do saque, sorteio de power-ups, erro da IA |
| `JsonStorage` | `GameSettings.cs` | dificuldade, pontos, power-ups, mudo e estatísticas |
| `AudioController` | `PongMatch`, `MainScene`, `Game1` | sons com pan e tom variável, pausa, mudo, música |

### Tarefas de manutenção frequentes

- **Ajustar a dificuldade da IA:** tupla em `AiController` (`Controllers/PaddleControllers.cs`). Os valores são tempo de reação, fator de velocidade, erro em px, se prevê quiques e se mira ângulos.
- **Velocidade da bola e fireball:** constantes no topo de `GameObjects/Ball.cs` (`ServeSpeed`, `SpeedPerHit`, `MaxSpeed`, `FireballRally`).
- **Tamanho e velocidade da raquete:** constantes no topo de `GameObjects/Player.cs`.
- **Novo power-up:**
  1. Adicione um valor em `PowerUpType` e preencha `Symbol`, `Label` e `ColorOf` (`GameObjects/PowerUp.cs`).
  2. Adicione o efeito em `ApplyPowerUp` e o peso do sorteio em `PickPowerUpType` (`Match/PongMatch.cs`).
  3. Adicione a linha na legenda do menu, em `PongMenuScene.DrawLegend`.
- **Cores:** todas em `Theme.cs`.
- **Novos controles:** só em `GameController.cs`.
- **Nova opção salva:** adicione uma propriedade em `GameSettings` e chame `Save()` após mudar.
