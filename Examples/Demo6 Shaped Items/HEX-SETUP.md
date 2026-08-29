# Hexagonal shaped inventories

Demo 6 runs a hex grid next to the square one. Placement, rotation, swapping, previews and the
transfer pipeline are unchanged — only the topology behind the slot indices differs, so the same
items, adapters and data binding work in both, and items drag freely between them.

## In the scene

`Canvas/Area1` now holds two inventories:

- `Inventory` — the original 8x8 square grid, in the upper 70% of the area
- `HexInventory` — a 7x3 pointy-top hex grid (21 slots, `OddRow`) along the bottom, seeded with
  Metal, Sword and Shield

Making room for it shrank the square grid: its panel band is now `[0.30 .. 1]` of Area1 and its cell
size went from 100 to 71, so the 8x8 grid keeps the same proportion inside its smaller panel.

## What changed

| Piece | Where |
| --- | --- |
| `HexGridTopology`, `HexCoordinateUtility`, `HexOffsetLayout` | `Scripts/Core/Models/HexTopology.cs` |
|  `HexPlacementShape`, `VariantPlacementShape` | `Scripts/Core/Models/HexPlacementShape.cs` |
| `PlacementSpriteTransform` (draw-time artwork corrections) | `Scripts/Core/Models/PlacementSpriteTransform.cs` |
|  `PlacementTopologyBase` / `HexGridPlacementTopology` | `Scripts/Inventories/PlacementTopology.cs` |
| `HexGridLayoutGroup` (hex counterpart of `GridLayoutGroup`) | `Scripts/UI/HexGridLayoutGroup.cs` |
|  Per-item hex footprint variant | `HexFootprintVariant.cs` + its inspector in `Editor/` |
| Hexagon-shaped pointer hit area | `HexSlotAlphaHitArea.cs` |
| Generated hexagon slot sprite | `HexSlot.png` |

## Setting up another hex inventory

1. Duplicate `HexInventory` (or any shaped-items panel: a slot container with a `UniversalInventory`,
   a `PlacementOverlay` and a data binding).
2. On the `UniversalInventory`, under **Placement**:
   - **Use Grid Topology**: on
   - **Placement Topology**: pick `HexGridPlacementTopology` from the type dropdown, then fill in
     its own fields — the lattice carries everything it needs:
     - **Grid**: the hex grid's columns and rows
     - **Offset Layout**: which line is shifted by half a cell. `OddRow` / `EvenRow` are pointy-top
       hexes in staggered rows, `OddColumn` / `EvenColumn` are flat-top hexes in staggered columns.
3. On the slot container, replace `GridLayoutGroup` with `HexGridLayoutGroup`:
   - set **Columns** and **Offset Layout** to the same values as the topology above. The layout is a
     plain uGUI layout group and reads nothing from the inventory, so these are what keep slot index
     `i` and hex cell `i` the same cell — change one and change the other
   - set **Cell Size** to the bounding box of the hex slot sprite (the layout applies the
     three-quarter overlap between lines itself)
4. Give the slots a hexagonal sprite (`HexSlot.png` ships with the demo) and add
   `HexSlotAlphaHitArea` to each one. Hex cells interlock, so a slot's rectangular bounds overlap
   the rows above and below; the component narrows hover and clicks to the visible hexagon. It has
   to be a component because uGUI does not serialize `Image.alphaHitTestMinimumThreshold` — setting
   it from an editor script alone is silently lost on reload. The sprite needs `Read/Write` enabled.

Grid placement requires fixed slot management; the inventory enforces that automatically.

## Authoring how an item looks on a hex grid

Every `ShapedItemExampleSO` (and `ComplexShapedItemExampleSO`) has a **Footprint Variants** list —
one entry per lattice the item has something to say about. Most items need none at all: leave the
list empty and a hex inventory derives the footprint from the item's `Width x Height`, reading it
through *its own* staggering, so the same asset is correct in an `OddRow` inventory and an `EvenRow`
one alike.

Add a **Hex Footprint Variant** when the item needs more than that:

- **Authors Footprint** off: the variant exists only for its artwork corrections below; cells are
  still derived by the inventory.
- **Authors Footprint** on: draw the footprint on a hex sheet by clicking cells, over the item icon.
  **Sheet Layout** decides which drawn cells are neighbours while authoring. The mask is stored as
  axial cells, so the footprint itself is independent of where the item is later placed.

The rectangular footprint stays the item's base shape and the variants ride alongside it on one
`VariantPlacementShape`; the target inventory's topology picks what it needs, so the same asset can
be dragged between a square inventory and a hex one.

Adding a lattice of your own means adding one variant type, never another field on every item asset:
derive from `FootprintVariantBase`, return your topology's `ShapeVariantKey` from `VariantKey`, and
it shows up in the list's type dropdown.

## Lining the artwork up with the cells

Hex footprints often run diagonally. A square-grid 1x2 derives into a pair leaning south-east, which
sits 60 degrees off horizontal, while the sprite was drawn pointing straight down — so the item
covers two cells at an angle but looks upright.

The hex variant carries two corrections for this, both applying on hex grids only, on top of the
orientation, and neither changing which cells are covered. They belong to the variant rather than to
the item, because a turn that lines artwork up with hexes would be plain wrong on the square grid the
sprite was drawn for:

- **Sprite Angle Offset** — degrees to turn the artwork by. Positive turns counter-clockwise,
  matching Unity's Z rotation.
- **Sprite Insets** — trims the box the artwork is drawn into, one edge at a time, as two pairs:
  **Horizontal** is `(left, right)` and **Vertical** is `(top, bottom)`. That box is otherwise the
  bounding box of the covered slots, taken from their *outer* edges, which on a hex grid reaches well
  past the hexes themselves. `Horizontal.x = 0.5` starts the artwork at the middle of the leftmost
  cell; negative values let it spill outward. Measured in cells, so `1` is always one slot whatever
  the slot's pixel size, and unlike a screen-space nudge the insets change the drawn size, not just
  the position.

Both apply to derived footprints as well as authored ones, which is why they sit outside the
**Authors Footprint** toggle. They travel together as a `PlacementSpriteTransform`, so a further
correction can be added later without changing any draw site's signature.

Insets apply where the artwork is sized from cells: the placement overlay and `SourceSizedDragVisual`.
`DefaultDragVisual` and `FancyDragVisual` draw at a fixed prefab size, so they take only the angle.

Angles for pointy-top (`Row`) layouts:

| Artwork | Footprint runs | Sprite Angle Offset |
| --- | --- | --- |
| upright (a 1xN rectangle) | south-east, 60 degrees | `30` |
| horizontal (an Nx1 rectangle) | east, 0 degrees | `0` |
| single cell or symmetric | no direction | `0` |

The demo's Sword uses `30` and no insets. The angle follows the item as it turns, so one value
covers all six orientations; insets describe the artwork's own box and stay put.

The inspector previews the result either way: the hex cells stay put and the icon turns over them,
the same way slots sit on the lattice while the sprite is trimmed and turned over them. Dial the
angle and the insets until the artwork covers the cells.

With **Authors Footprint** off the preview is read-only and shows the derived footprint — the
rectangle laid onto the hex sheet, which is where the diagonal comes from. With it on the cells
become clickable.

**Sheet Layout** stays visible in both modes, but it only ever describes this sheet: with a mask it
says which drawn cells are neighbours, and without one it just picks the staggering the preview is
drawn in. Where the item actually lands is the inventory's call, not the asset's.

Under the hood this is `IInventoryTopology.GetSpriteTransform`, which only drawing code calls.
`GetVisualAngleDegrees` stays untouched because orientations are projected between topologies by it,
and artwork corrections must not leak into that.

## Rotation

Hex inventories have six orientations of 60 degrees instead of four of 90. `RotateDragAction` is
unchanged: it rotates by topology steps, so the same binding turns an item 60 degrees on a hex grid
and 90 on a square one. Dragging an item from a square inventory to a hex one keeps its visual
angle, snapped to the nearest hex step.

Every quarter turn lands exactly halfway between two hex steps, so those projections are ties: 90
degrees sits between steps 1 and 2, 270 between 4 and 5. Ties go to the next step — 0, 2, 3, 5 — so
that projecting and then turning gives the same answer as turning and then projecting. Rounding them
to the nearer even step instead would send 90 to 2 but 270 to 4 and lose a step on the way back.
