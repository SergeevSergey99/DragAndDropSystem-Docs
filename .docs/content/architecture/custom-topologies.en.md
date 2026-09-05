# Custom Lattices

Square and hexagonal grids ship with the asset. A lattice of any other shape — triangles,
isometric diamonds, a board with holes — is written in your own assembly against
`UDND.Runtime`. Nothing is registered in the package: no enum to extend, no factory, no
per-lattice field on the inventory.

You supply three things:

1. a serializable **configuration** deriving from `PlacementTopologyBase` — this is what the
   inspector shows and what carries your settings (`GridPlacementTopologyBase` already holds
   columns and rows if your slots are laid out row-major)
2. a runtime **topology** implementing `IInventoryTopology` — the geometry itself
3. a **layout** for the slots, plus a hit area if the cells are not rectangles (see
   [Grids And Shaped Items](../systems/grids.md))

A working example lives in the test assembly:
`Tests/Editor/Inventories/AnchorDependentTopologyTests.cs` implements a triangular lattice —
alternating up/down triangles, three orientations, single triangles and two-triangle
diamonds — using only public contracts, in about ninety lines.

## Where the configuration is authored

`UniversalInventory` holds it in a `[SerializeReference] PlacementTopologyBase` field, shown
under **Placement** while **Use Grid Topology** is on. The picker lists every type derived
from `PlacementTopologyBase` in the project automatically.

Two rules keep the inspector value and the runtime geometry in sync:

- **`Fingerprint` must change whenever any authored value does.** The inventory rebuilds its
  placement store when the fingerprint changes, and the configuration rebuilds its cached
  topology from the same string. A settings change that leaves the fingerprint equal leaves
  placements resolved against the old lattice. Cache the string while settings are unchanged:
  every geometry query reads it.
- **`CreateTopology()` may return a fresh instance every time.** It is called only when the
  fingerprint changed.

```csharp
[Serializable]
public sealed class TriangleTopologyConfiguration : GridPlacementTopologyBase
{
    public override string Fingerprint => $"triangle {Columns}x{Rows}";
    protected override IInventoryTopology CreateTopology() => new TriangleTopology(Columns, Rows);
}
```

## Changing configuration

Configuration can change at runtime. When the inventory rebuilds its live placements, it keeps
their anchor slot indices, selects each item's shape for the new topology, and projects the old
orientation into the new lattice. A DataBinding reload instead interprets persisted indices and
orientations in the current topology, selecting shapes afresh.

Placements that no longer fit are warned about and skipped. Rebuilding is not automatic repacking;
a binding reload does not remove the unplaced items from the external data source.

## Local cells and inventory cells

An item's **local footprint** identifies the cells it occupies and how those identities rotate.
It says nothing about where the item is placed. **Inventory cells** identify actual slots. The
two coordinate spaces need not have the same geometry — that is precisely what makes a
non-translational lattice possible.

| Member | Responsibility |
| --- | --- |
| `GetPlacementOffsets(shape, orientation)` | Oriented local footprint coordinates; the first is zero and identifies the occupied anchor |
| `GetPlacementCells(anchor, shape, orientation)` | Absolute inventory cells at that anchor, in the same order as the local footprint |
| `GetGrabOffset(anchor, grabbedCell, shape, orientation)` | Local coordinate of the grabbed cell |
| `TryResolveAnchorCell(hoveredCell, grabOffset, shape, orientation, out anchor)` | The inverse: which anchor puts the grabbed local cell under the pointer |
| `RotateOffset(offset, shape, from, to)` | Turn a local coordinate, without treating it as an inventory displacement |
| `ProjectGrabOffset(...)` | Map a grab between source and target shapes or lattices |
| `ProjectRelativeCell(cell, sourceOrigin, sourceTopology, targetOrigin)` | Map a relative position for swap displacement into the receiving lattice |

## Every member is required

`IInventoryTopology` declares each member and implements none — there are no default interface
implementations. That is deliberate: a member added to the interface later must stop every
implementation at compile time, wrappers included, rather than let one of them quietly answer
with an inherited body.

The bodies a lattice whose cells simply translate can reuse live in
`InventoryTopologyDefaults`, one forwarding line each:

```csharp
public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
    IInventoryTopology sourceTopology, Vector2Int targetOrigin)
    => InventoryTopologyDefaults.ProjectRelativeCell(cell, sourceOrigin, targetOrigin);
```

`GetPlacementCells` is shorter still and is written out directly:

```csharp
public PlacementCells GetPlacementCells(Vector2Int anchorCell, IPlacementShape shape, int orientation)
    => new PlacementCells(anchorCell, GetPlacementOffsets(shape, orientation));
```

Square and hex grids use exactly those — add the local offsets to the anchor. A triangular
lattice instead selects offsets by the anchor's facing and the item's orientation, and then
**must** implement `TryResolveAnchorCell` alongside: the shared body only describes a grid
where footprints translate, and a projection without its inverse makes the preview jump under
the pointer.

## Returning projected cells

`PlacementCells` is a value view over an origin plus a list of offsets:

```csharp
public PlacementCells GetPlacementCells(Vector2Int anchor, IPlacementShape shape, int orientation)
{
    var offsets = ResolveOffsetsForAnchor(anchor, shape, orientation);
    return new PlacementCells(anchor, offsets);
}
```

`ResolveOffsetsForAnchor` is your geometry — typically a cached mask chosen by anchor parity.
If your algorithm already produces absolute cells, pass `Vector2Int.zero` as the origin. Return
`default(PlacementCells)` for an anchor or orientation the footprint cannot occupy.

The result must:

- contain the anchor itself, as the first cell, matching local coordinate zero
- contain each occupied cell once, preserving the local footprint's count and order
- include cells that fall outside the inventory, so the core can tell clipping from a fit
- stay stable while it is being read — never a scratch buffer that the next nested query
  overwrites

`TryResolveAnchorCell` may return an out-of-bounds anchor: a rejected preview still draws its
in-bounds cells. Return false only when there is no geometric solution, not because the
placement overlaps an item — occupancy, slot limits, rules and transfer decisions are the
pipeline's job, not yours.

## Swaps

`ProjectRelativeCell` supplies the initial destination of a displaced item and the subsequent
shifts when footprints overlap. The shared body preserves a coordinate delta; implement your
own when facing or parity changes the correspondence, or when source and destination use
different cell spaces. What you return is a position hint — the transfer service still checks
feasibility and the active swap policy.

## Items on your lattice

An item picks its footprint through `IItemPlacementShapeProvider.GetPlacementShape(targetTopology)`,
with the destination already known. Recognize your lattice with
`InventoryTopologyUtility.TryGet<TTopology>`, which sees through the wrappers the inventory puts
around it:

```csharp
public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
    => InventoryTopologyUtility.TryGet<TriangleTopology>(targetTopology, out _)
        ? BuildTriangleShape()
        : BuildSquareShape();
```

Decide what an item that says nothing about your lattice should do. A hex grid can derive a
footprint from a rectangle by reading it through its own staggering; a triangular one usually
cannot, so treating such items as single-cell is often the honest answer.

Your item data itself stays plain data — it does not need to name a topology or know that
placement exists. Demo6 stores one cell mask per lattice in ordinary serialized fields and lets
its adapter do the selecting.

## Performance notes

Cache your local masks. Index `PlacementCells` directly in hot paths rather than enumerating it
through the interface, which boxes the value. The built-in square and hex projections allocate
no cell arrays; if yours can do the same, probing stays allocation-free.

## Testing a new lattice

Run the EditMode category `AnchorDependentTopology` to see what the triangular example covers,
and write the equivalents for your own geometry:

- both anchor facings or parities
- local grab and rotation around the grabbed cell
- round trips between your lattice and a rectangular one
- clipped preview at the border, and slot-count limits
- snapshot restoration
- all three partial-overlap swap policies
- measurement of the projected slot rectangles
