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
| `VariantPlacementShape` | `Scripts/Core/Models/PlacementShape.cs` |
| `PlacementSpriteTransform` (draw-time artwork corrections) | `Scripts/Core/Models/PlacementSpriteTransform.cs` |
|  `PlacementTopologyBase` / `HexGridPlacementTopology` | `Scripts/Inventories/PlacementTopology.cs` |
| `HexGridLayoutGroup` (hex counterpart of `GridLayoutGroup`) | `Scripts/UI/HexGridLayoutGroup.cs` |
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

`ComplexShapedItemExampleSO` has two independent masks: **Square Footprint** and **Hex Footprint**.
Each stores Columns, Rows, occupied cells and artwork corrections. New masks cover one cell;
author both masks when the item should cover more. Click cells in each mask's inspector preview.
The hex mask's **Sheet Layout** determines which drawn cells are neighbours. It describes the
authoring sheet, while the inventory's Offset Layout describes the destination grid.

`ShapedItemAdapter` converts square mask cells into `ComplexPlacementShape` and hex mask cells
into axial `HexPlacementShape`, then pairs them in a `VariantPlacementShape` under `rect` and `hex`.
Changing a mask's cells, dimensions or Sheet Layout invalidates the adapter's cached footprint.
Existing placements retain their committed shape; subsequent placements read the updated shape.
The example has no Footprint Variants list or FootprintVariantBase authoring API.

## Lining the artwork up with the cells

Hex footprints often run diagonally. A square-grid 1x2 derives into a pair leaning south-east, which
sits 60 degrees off horizontal, while the sprite was drawn pointing straight down — so the item
covers two cells at an angle but looks upright.

The hex variant carries two corrections for this, both applying on hex grids only, on top of the
orientation, and neither changing which cells are covered. They belong to the variant rather than to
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

Both are authored per mask and travel together as a `PlacementSpriteTransform`. A custom adapter
can also register an artwork-only `PlacementShapeVariant` with a null shape; the runtime supports
that even though this example's SO inspector always authors a mask.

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

## Grab projection and custom lattices

`IInventoryTopology.ProjectGrabOffset` maps a grabbed cell between footprints. Its default
implementation pairs occupied cells by their orientation-zero order, then rotates the result in
the destination. Equal cell counts preserve the grab on a round trip. Different counts use a
relative ordinal as a deterministic fallback. Override this method in a custom runtime topology
when the item needs a particular semantic correspondence. The configuration and slot-count
wrappers forward the override. Converted target shapes are supplied by the placement/preview path.

To add a lattice, provide a serializable `PlacementTopologyBase`, an `IInventoryTopology` runtime
implementation, a layout and any item adapter/shape variants it needs. A `Fingerprint` must change
with all geometry settings and should reuse its value while those settings are unchanged. Built-in
providers cache it by dimensions and, for hex, layout. Inventory cache identity also includes the
provider type and detects replacement of the configuration instance.

The current footprint contract uses constant offsets added to an anchor. It supports
translation-invariant lattices such as rect and axial hex; anchor-dependent triangle adjacency
requires a broader footprint-projection contract. This example's two concrete SO masks are not
a universal authoring format. A project can supply its own SO/adapter and keyed runtime variants.

## Updating from v1.0.4

Inventories read the old `_gridTopology` dimensions when no new Placement Topology is present.
The current topology always wins once authored. Complex item assets migrate their old
`_width`/`_height`/`_cells` into Square Footprint; saving and editing that mask does not repeat the
migration. An existing Square Footprint takes precedence over leftover old fields, including an
explicit 1x1 mask. Hidden legacy fields are compatibility input, not a second authoring UI.

Plain items previously used the concrete `ShapedItemExampleSO` script. Its original MonoScript
GUID now belongs to `LegacyShapedItemExampleSO`, a subclass of `RectShapedItemExampleSO`; the
shared abstract base has a new script GUID. Old item assets keep their own GUIDs/references and
width/height data. Include the compatibility script and its meta file when distributing the update.

EditMode category `TopologyRegression` covers the native legacy imports, migrated data after
save/reload, grab projection, variant rotation, cache invalidation and warmed allocation checks.
