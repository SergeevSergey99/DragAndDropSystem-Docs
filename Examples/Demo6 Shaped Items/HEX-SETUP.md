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
| `HexPlacementShape` | `Scripts/Core/Models/HexPlacementShape.cs` |
| `StyledPlacementShape`, topology-aware provider API | `Scripts/Core/Models/PlacementShape.cs` |
| `PlacementSpriteTransform` (draw-time artwork corrections) | `Scripts/Core/Models/PlacementSpriteTransform.cs` |
|  `PlacementTopologyBase` / `HexGridPlacementTopology` | `Scripts/Inventories/PlacementTopology.cs` |
| `HexGridLayoutGroup` (hex counterpart of `GridLayoutGroup`) | `Scripts/UI/HexGridLayoutGroup.cs` |
| Polymorphic per-topology item data | `PlacementFootprintData.cs` |
| Per-item masks | `FootprintMask.cs` + their drawers in `Editor/` |
| Hexagon-shaped pointer hit area | `HexSlotAlphaHitArea.cs` |
| Generated hexagon slot sprite | `HexSlot.png` |

## Setting up another hex inventory

1. Duplicate `HexInventory` (or any shaped-items panel: a slot container with a `UniversalInventory`,
   a `PlacementOverlay` and a data binding).
2. On the `UniversalInventory`, under **Placement**:
   - **Use Grid Topology**: on
   - **Placement Topology**: pick `HexGridPlacementTopology` from the type dropdown, then fill in
     its own fields — the lattice carries everything it needs:
     - **Columns** and **Rows**: the hex grid's dimensions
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
Set the initial slot count to Columns times Rows. The layout and topology are independent;
their columns and staggering must agree.

## Authoring how an item looks on a hex grid

`RectShapedItemExampleSO` has Width and Height. Hex inventories derive its footprint through
their own staggering; no per-lattice data is required for these plain rectangles.

`ComplexShapedItemExampleSO` has a polymorphic **Footprints** list. Its default entries are square
and hex data records. Each stores a mask: Columns, Rows, occupied cells and artwork corrections.
New masks cover one cell; author each record when the item should cover more. Click cells in each
mask's inspector preview. The hex mask's **Sheet Layout** determines which drawn cells are neighbours.
It describes the authoring sheet, while the inventory's Offset Layout describes the destination grid.

The SO only stores data. `ShapedItemAdapter.GetPlacementShape(targetTopology)` selects the matching
record, builds `ComplexPlacementShape` for square data or axial `HexPlacementShape` for hex data,
and owns the cache and artwork wrapper. Changing a mask's cells, dimensions or Sheet Layout
invalidates the adapter's cached footprint. Existing
placements retain their committed shape; subsequent placements read the updated shape.
Square data is also the explicit fallback when no record matches a topology; without it,
the adapter falls back to a single cell.

## Lining the artwork up with the cells

Hex footprints often run diagonally. A square-grid 1x2 derives into a pair leaning south-east, which
sits 60 degrees off horizontal, while the sprite was drawn pointing straight down — so the item
covers two cells at an angle but looks upright.

The hex data carries two corrections for this, both applying on hex grids only, on top of the
orientation, and neither changing which cells are covered. They belong to the topology-specific source rather than to
the item, because a turn that lines artwork up with hexes would be plain wrong on the square grid the
sprite was drawn for:

- **Sprite Angle** — degrees to turn the artwork by. Positive turns counter-clockwise,
  matching Unity's Z rotation.
- **Sprite Padding** — trims the box the artwork is drawn into, one edge at a time, as two pairs:
  **Horizontal** is `(left, right)` and **Vertical** is `(top, bottom)`. That box is otherwise the
  bounding box of the covered slots, taken from their *outer* edges, which on a hex grid reaches well
  past the hexes themselves. `Horizontal.x = 0.5` starts the artwork at the middle of the leftmost
  cell; negative values let it spill outward. Measured in cells, so `1` is always one slot whatever
  the slot's pixel size, and unlike a screen-space nudge the insets change the drawn size, not just
  the position.

Both are authored per source and travel with its final geometry in a `StyledPlacementShape` as a
`PlacementSpriteTransform`.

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

Under the hood drawing code calls
`PlacementShapeUtility.GetSpriteTransform(topology, selectedShape, orientation)`.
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

## Grab projection and custom lattices

`IInventoryTopology.ProjectGrabOffset` maps a grabbed cell between footprints. Its default
implementation pairs occupied cells by their orientation-zero order, then rotates the result in
the destination. Equal cell counts preserve the grab on a round trip. Different counts use a
relative ordinal as a deterministic fallback. Override this method in a custom runtime topology
when the item needs a particular semantic correspondence. The configuration and slot-count
wrappers forward the override. Converted target shapes are supplied by the placement/preview path.

To add a lattice, provide a serializable `PlacementTopologyBase`, an `IInventoryTopology` runtime
implementation, a layout and a data-only `PlacementFootprintData` subtype when the item needs custom
authoring. A project adapter overrides `TryResolveCustomFootprint`, recognizes the destination through
`InventoryTopologyUtility.TryGet<TTopology>`, and creates the shape. No core registration or string
key is required. A `Fingerprint` must change
with all geometry settings and should reuse its value while those settings are unchanged. Built-in
providers cache it by dimensions and, for hex, layout. Inventory cache identity also includes the
provider type and detects replacement of the configuration instance.

`GetPlacementOffsets` defines local cells inside an item. `GetPlacementCells(anchor, shape, orientation)`
projects them onto the inventory, so a triangle topology can account for the facing of its anchor.
Override `TryResolveAnchorCell` for the inverse, and `ProjectRelativeCell` for lattice-specific swap
displacement. This example's masks are not a universal authoring format: a project can supply its
own data record and adapter or its own SO/adapter. See [Custom topologies](../../.extraDocs/CUSTOM_TOPOLOGIES.md).

## Regression tests

EditMode category `TopologyRegression` covers grab projection, shape rotation, cache invalidation
and warmed allocation checks. Run it in Unity Test Runner, or use batchmode with
`-runTests -testPlatform EditMode -testCategory TopologyRegression` and an explicit `-testResults`
XML path. Do not combine `-quit` with `-runTests`.

Category `AnchorDependentTopology` tests a triangle implementation in the test assembly: projection
and inverse grabs at both facings, rotations, clipping, rect/triangle transfers, snapshots, swaps,
slot-count bounds and visual measurement. The runtime contains no triangle-specific branches.
