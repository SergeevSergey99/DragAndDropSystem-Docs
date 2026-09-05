# Grids And Shaped Items

A grid inventory is one where an item can cover more than one slot, can be rotated, and where
a drop is accepted only if every cell it needs is free. Demo6 shows the same items on a square
grid and on a hexagonal one.

Everything on this page is optional. An inventory without grid topology treats every item as
one slot, and nothing here applies to it.

## Turning it on

On `UniversalInventory`, in the **Placement** group:

| Field | What to set |
|---|---|
| **Use Grid Topology** | on |
| **Placement Topology** | pick a lattice from the dropdown: `RectGridPlacementTopology` (square cells, four 90° turns) or `HexGridPlacementTopology` (hex cells, six 60° turns) |
| **Columns**, **Rows** | dimensions — they belong to the lattice, not to the inventory |
| **Offset Layout** (hex only) | which line is shifted by half a cell: `OddRow` / `EvenRow` are pointy-top hexes in staggered rows, `OddColumn` / `EvenColumn` are flat-top hexes in staggered columns |

Grid placement needs a fixed number of slots; the inventory enforces that automatically. Set the
initial slot count to Columns × Rows.

!!! warning The layout must agree with the lattice
    The layout group that arranges your slots is ordinary uGUI and reads nothing from the
    inventory. Slots take their cell from sibling order, so slot `i` is cell `i` **only** if the
    layout's columns — and, for hexes, its staggering — match the lattice. If they disagree, the
    grid still looks right and items land on the wrong cells.

    - square grid: `Grid Layout Group` with `Constraint = Fixed Column Count` and the same
      `Constraint Count` as **Columns**
    - hex grid: `HexGridLayoutGroup` with the same **Columns** and **Offset Layout**, and
      **Cell Size** set to the bounding box of the hex sprite (it applies the three-quarter
      overlap between lines itself)

Use **Placement > Validate Layout** to check the built-in layout settings. It reports possible
mismatches in the Console and does not change anything. Custom layouts, slot hierarchy, artwork
and raycast filters still need manual verification.

## Hex slots need a hit area

Hex cells interlock, so a slot's rectangular bounds overlap the rows above and below it. Without
a hit area, the corners of one slot steal hover and clicks from its neighbours.

Add `HexCellRaycastFilter` to each slot, with the same **Offset Layout** as the grid. The test is
geometric — it needs nothing from the sprite: no Read/Write texture, no alpha threshold.

For a lattice of your own, derive from `CellShapeRaycastFilter` and implement one method that says
whether a local point is inside the cell.

## How big an item is

The footprint comes from the item's adapter, through `IItemPlacementShapeProvider`:

```csharp
public class MyItemAdapter : IItemAdapter, IItemPlacementShapeProvider
{
    public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
        => new RectPlacementShape(_item.Width, _item.Height);
}
```

The target topology is passed in because the same item can cover different cells on different
lattices — a 1×2 rectangle is a pair of hexes leaning south-east — and because the destination is
known before anything is placed. Return whatever shape suits it:

| Shape | Covers |
|---|---|
| `RectPlacementShape(w, h)` | a plain rectangle; a hex grid derives the matching patch of hexes from it |
| `ComplexPlacementShape(cells)` | an arbitrary set of square cells (an L, a T, a ring) |
| `HexPlacementShape(axialCells)` | an arbitrary set of hex cells, in axial coordinates |

Ignore the argument entirely if your items are the same everywhere. Demo6's items instead author
one cell mask per lattice and let the adapter pick — see
[Demo6 Shaped Items](../examples/demo6-shaped-items.md).

## Rotation

Orientation is a step index, not an angle: four steps on a square grid, six on a hex one. The player
rotates through the input action bound in `DragAndDropManager`, and the shape decides which
orientations it supports. Carrying an item from a square inventory into a hex one projects the
orientation by its visual angle, so a half turn stays a half turn.

## Lining artwork up with cells

A footprint that runs diagonally on hexes is still drawn from a sprite that was made for a square
grid, so the artwork can need a correction that must not move the cells. `PlacementSpriteTransform`
carries two, both presentation-only:

- **angle** — degrees to turn the artwork by, on top of the orientation
- **padding** — trims the box the artwork is drawn into, per edge, measured in cells: `0.5` on the
  left starts it at the middle of the leftmost cell, negative values let it spill outward

Padding applies where the artwork is sized from cells — the placement overlay and
`SourceSizedDragVisual`. `DefaultDragVisual` and `FancyDragVisual` draw at a fixed prefab size and
take only the angle.

## Remembering where items were

Grid positions are data. To persist anchors and orientations, back the inventory with
`PlacementInventoryDataBinding`, which reports each placement with its anchor and orientation
instead of a flat list. See [Binding Templates](../architecture/binding-templates.md).

See also:

- [Custom Lattices](../architecture/custom-topologies.md) — triangles and anything else
- [Demo6 Shaped Items](../examples/demo6-shaped-items.md) — the worked example
- [Placement Strategies](../architecture/strategies.md) — how candidate slots are chosen
