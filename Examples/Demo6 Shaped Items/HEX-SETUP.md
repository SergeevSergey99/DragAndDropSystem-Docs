# Hexagonal shaped inventories

Demo 6 can run on a hex grid instead of a square one. Placement, rotation, swapping, previews and
the transfer pipeline are unchanged — only the topology behind the slot indices differs, so the same
items, adapters and data binding work in both.

## What changed

| Piece | Where |
| --- | --- |
| `HexGridTopology`, `HexCoordinateUtility`, `HexOffsetLayout` | `Scripts/Core/Models/HexTopology.cs` |
| `HexPlacementShape`, `IHexPlacementShapeProvider` | `Scripts/Core/Models/HexPlacementShape.cs` |
| `Grid Kind` / `Hex Offset Layout` inventory settings | `Scripts/Inventories/UniversalInventory.cs` |
| `HexGridLayoutGroup` (hex counterpart of `GridLayoutGroup`) | `Scripts/UI/HexGridLayoutGroup.cs` |
| Per-item hex footprint | `HexFootprintDefinition.cs` + its inspector in `Editor/` |

## Setting up a hex inventory in the scene

1. Duplicate the existing shaped-items panel (or build a new one the same way: a slot container with
   a `UniversalInventory`, a `PlacementOverlay`, an `InventoryDropArea` and a data binding).
2. On the `UniversalInventory`, under **Placement**:
   - **Use Grid Topology**: on
   - **Grid Topology**: the hex grid's columns and rows
   - **Grid Kind**: `Hexagonal`
   - **Hex Offset Layout**: which line is shifted by half a cell. `OddRow` / `EvenRow` are pointy-top
     hexes in staggered rows, `OddColumn` / `EvenColumn` are flat-top hexes in staggered columns.
3. On the slot container, replace `GridLayoutGroup` with `HexGridLayoutGroup`:
   - leave **Inventory** empty to auto-find the inventory on a parent, or assign it — columns, rows
     and staggering are then read from the inventory so the layout can never drift from the topology
   - set **Cell Size** to the bounding box of the hex slot sprite (the layout applies the
     three-quarter overlap between lines itself)
4. Give the slot prefab a hexagonal sprite. For pixel-accurate hover, enable
   `Read/Write` on the sprite and set `Image.alphaHitTestMinimumThreshold` so the rectangular
   corners of neighbouring slots do not swallow clicks.

Grid placement requires fixed slot management; the inventory enforces that automatically.

## Authoring how an item looks on a hex grid

Every `ShapedItemExampleSO` (and `ComplexShapedItemExampleSO`) has a **Hex Footprint** section:

- **Override Footprint** off: the item reuses its rectangular `Width x Height` read as a hex sheet.
  Good enough for compact items, and the default so nothing has to be re-authored.
- **Override Footprint** on: draw the footprint on a hex sheet by clicking cells, over the item icon.
  **Sheet Layout** should match the inventory's staggering — it decides which drawn cells are
  neighbours. The mask is stored as axial cells, so the footprint itself is independent of where the
  item is later placed.

An item carries both footprints at once; the target inventory's topology picks the one it needs, so
the same asset can be dragged between a square inventory and a hex one.

## Rotation

Hex inventories have six orientations of 60 degrees instead of four of 90. `RotateDragAction` is
unchanged: it rotates by topology steps, so the same binding turns an item 60 degrees on a hex grid
and 90 on a square one. Dragging an item from a square inventory to a hex one keeps its visual
angle, snapped to the nearest hex step.
