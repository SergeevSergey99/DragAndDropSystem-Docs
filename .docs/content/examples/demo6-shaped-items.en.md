# Demo6 Shaped Items

<div class="showcase-video">
    <iframe
    src="https://www.youtube.com/embed/r6hML-y5wLg"
    title="Project showcase video"
    allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
    allowfullscreen>
    </iframe>
</div>

`Examples/Demo6 Shaped Items/Shaped Items.unity`

This example shows items that occupy not one slot, but a footprint of several cells in
a grid inventory — on a square grid and on a hexagonal one, with the same items in both.

## What The Demo Shows

- rectangular items such as sword and shield
- complex shapes through an occupied-cell mask, such as axe and scythe
- a hex inventory beside the square one, with per-lattice footprints for the same item
- `PlacementInventoryDataBinding` for item + anchor + orientation data
- `IItemPlacementShapeProvider` on the item adapter
- item rotation during drag through `RotateDragAction`
- occupied-cell preview and placement checks through topology
- drawing items over slots
- compatibility with regular inventories and strategies
- artwork corrections that turn and trim a sprite over the cells it covers
- bonus: an inspector for drawing item masks, square and hexagonal

## How It Is Structured

Item data:

- `ShapedItemExampleSO.cs` — name and icon, common to both kinds of item
- `RectShapedItemExampleSO.cs` — an item that is a plain `Width` × `Height` rectangle
- `ComplexShapedItemExampleSO.cs` — an item that carries one cell mask per lattice
- `FootprintMask.cs` — the mask itself: columns, rows, occupied cells, artwork corrections
- `SO/RectShapes/*`, `SO/ComplexShapes/*`

Binding and adapter:

- `Adapters/ShapedItemAdapter.cs`
- `DataBindings/ShapedItemsInventoryDataBinding.cs`

Editor utilities:

- `Editor/FootprintMaskDrawer.cs` and its square/hex subclasses — the clickable cell sheet

## How It Works

Transfer and rotation:

1. During transfer, the system stores shape, anchor slot, and orientation in `DragEntry`.
2. `Q` and `E` in the demo profile call `RotateDragAction` with steps `-1` and `1`. A step is
   whatever the destination lattice says it is: 90 degrees on the square grid, 60 on the hex one.
3. After a successful transfer, the binding writes item, anchor, and orientation back into the list.

## Rectangular And Complex Shapes

`RectShapedItemExampleSO` is a plain `Width` × `Height` rectangle. It needs nothing per
lattice: the hex inventory derives the matching patch of hexes from it through its own
staggering.

`ComplexShapedItemExampleSO` carries one mask per lattice — **Square Footprint** and
**Hex Footprint** — for L-, T-, cross- and other shapes where some cells inside the bounding
box are empty, and for footprints that lean differently on hexes than on squares. Each mask
also carries the artwork corrections for that lattice: a **Sprite Angle** and per-edge
**Sprite Padding**, which turn and trim the drawn sprite without moving the cells it covers.

The item data is only data. `ShapedItemAdapter.GetPlacementShape(targetTopology)` is what
recognizes the destination, reads the mask meant for it, builds the footprint and caches it —
which is the seam any project writes for its own item data.

The mask drawer paints a clickable cell sheet over the item icon: enabled cells are occupied,
disabled cells are empty. The hex sheet draws interlocking hexagons and hit-tests them
accordingly, so what you click is what the item covers.

## When To Use This Example

- items must occupy several cells in an inventory grid
- you need to store item position and orientation in your data
- you need item rotation during drag
- you need custom shapes, not only rectangles
- your grid is hexagonal, or a shape of your own

See also:

- [Grids And Shaped Items](../systems/grids.md) — setting one up in your own scene
- [Custom Lattices](../architecture/custom-topologies.md) — triangles and other cell shapes
