# Painting

Every panel is a `Panel` laid out in C# and drawn with the engine's `Painter`; there is no Razor
markup and no stylesheet. The engine still does layout (flexbox over a tree of panels, styles set in
code) and hit-testing. The shape is rotaliate-sbox's (`docs/painting.md`, `rotaliate/Code/UI/Paint/`).

## The layer

`Code/UI/Paint/`:

| file | what it is |
| --- | --- |
| `PaintPanel.cs` | A panel that draws itself in `Paint`, with the text helpers (`DrawText`, `Line`, `Measure`, `MeasureWrapped`). `PaintButton` takes the mouse. |
| `PaintComponent.cs` | `PaintComponent`, the `PanelComponent` base; `PaintOverlay`, one surface drawn from live state; `PaintScreen`, an overlay with controls. |
| `Look.cs` | `Skin` and `Look.Theme` (read from `WorldTheme` per draw), the fixed meaning colours, `Look.Style`, `Look.MeasureText`, and the shared shapes: `Box`, `Dot`, `KeyCap`, the walk-up `Prompt`. |
| `PaintText.cs` | A line or paragraph that reports its own size; `PaintDivider`. |
| `Widgets.cs` | The containers and controls screens are built from: `Column`, `Row`, `Spring`, `Centred`, `Card`, `Label`, `Paragraph`, `Drawn`, `Button`, `CloseRow`; `UiButton`, `PaintSlider`. |

Drawings shared between panels sit beside them in `Code/UI/`: `ScoreCard` (the frame grid and the
practice queue), `PinRack` and `AimMeter`. Each takes a record of sizes, so the corner HUD and the
in-world board draw the same thing at their own scale.

## Two kinds of panel

A **`PaintOverlay`** only draws. Its `Paint` reads game state every frame, so there is no render
tree to keep in step: a timer, a fade or a live caret needs nothing special. Every HUD card and every
`WorldPanel` is one.

A **`PaintScreen`** has controls, and a control the player clicks is a real panel. `StateKey()`
names exactly the state the controls are built from; when it changes, `Build` replaces them. Anything
that can be drawn live stays out of the key: a `PaintText` or `UiButton` with `Live` set follows its
text, and a `Widgets.Drawn` panel draws from state. A rebuild while a button is held waits until it
is released, since a click is a press and a release on the same panel and a rebuild replaces every
panel. The walk-up prompt is drawn on the screen's own surface, under the controls.

`Widgets` containers own the gap between their children (`RowGap`/`ColumnGap`); a caller never sets
a margin, and a screen that wants different spacing nests columns.

## Layout pixels

A `Paint` override works in **layout pixels**, the unit `Style` is written in. The engine multiplies
them by `ScaleToScreen` to get device pixels; `PaintPanel.OnDraw` scales the painter by it once.
A `ScreenPanel`'s scale is the viewport height over 1080 under the default strategy. A
`WorldPanel`'s is 2 and never updates [SOURCE: `Systems/UI/WorldPanel/WorldPanel.cs`], so its layout
area is `PanelSize / 2`: the builders' sizes are written against that. `LaneConsole` draws in its own
1200 × 675 panel pixels and scales them to the board.

## Text

Text does not follow the painter's scale: a block is laid out at the style's size times
`ScaleToScreen` and then drawn through the painter's transform, and `painter.MeasureText` answers in
device pixels [SOURCE: `Painter.Textures.cs`]. So text goes through `PaintPanel.DrawText`, which
undoes the scale and converts the rect, and is measured with `Measure`, which divides it back out.

A rect shorter than a line box renders nothing and a narrow one ellipsises, so `DrawText` grows the
rect to the measured text about its alignment before drawing. A wrapped style (`WordWrap`,
`WrapAnywhere`) measures to the rect's width. `MeasureText`'s bound must be positive and finite on
both axes, or it throws; `MeasureWrapped` handles a width not laid out yet.

A panel has no inline text flow, so a coloured word inside a line is its own run, measured and drawn
beside the rest (`Look.Prompt`, the `Value` of a `UiButton`).

## Drawing is not layout

A painted panel has no intrinsic size: what it draws does not size it. `PaintText` and `UiButton`
take their size from `Look.MeasureText` as they are built, and the draw re-measures and corrects it,
so a font fallback cannot leave them wrong. A paragraph takes its parent's width and reports the
height it wraps to, one frame behind a change.

`PaintPanel` is `Position = Relative`, because only a positioned panel lays out its
absolutely-positioned children [SOURCE: `Sandbox.Layout` `FlexLayout`]; a plain `Panel` that holds
one must be too.

## Pointer events

A visible panel with `PointerEvents.All` anywhere in the tree shows the cursor and takes mouselook
away [SOURCE: `Panel.WantsMouseInput`, `UISystem`]. `PaintComponent` makes every component root
`None`, and on the HUD only an open podium screen's controls are `All`, built while its screen is open
and gone when it closes. A HUD overlay shown while bowling must never take the pointer: UI input mode
zeroes `AnalogLook` and freezes the ball camera.

Every HUD panel is a component on `LocalHud`'s one `ScreenPanel`, so they are siblings under one
root; `PaintComponent` positions each root absolutely at full size so they stack as layers rather
than lay out as a row.

## Engine facts

Read off the engine source rather than a published contract:

- `PanelComponent`'s root panel is built by the engine and cannot be subclassed, so the painted
  content is its single child.
- The engine decides a panel draws by finding an `OnDraw` override on its type's bases, so
  `PaintPanel` declaring it covers every subclass.
- A panel without a draw key is recorded every frame (`Panel.Reuse.cs`), so a painted panel redraws
  each frame.
- `TextRendering.Scope.Measure` lays text out without a `Painter`, through the cache a later draw
  reuses.
