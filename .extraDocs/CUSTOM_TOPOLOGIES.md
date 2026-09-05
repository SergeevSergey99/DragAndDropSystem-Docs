# Custom inventory topologies

A lattice can be implemented in a project's own assembly referencing `UDND.Runtime`. No enum,
factory registration or triangle-specific code is needed in the package. Supply a serializable
`PlacementTopologyBase` configuration, a runtime `IInventoryTopology`, and a layout for the slots.
`GridPlacementTopologyBase` is convenient when slots have row-major columns and rows.

## Where the lattice is authored

`UniversalInventory` stores it in a `[SerializeReference] PlacementTopologyBase _placementTopology`
field, shown in the inspector under Placement while Use Grid Topology is on. The lattice carries its
own settings, dimensions included, so a project's type needs no field on the inventory: the
managed-reference picker lists every type derived from `PlacementTopologyBase` through `TypeCache`.

Two rules keep the inspector value and the runtime geometry in sync:

- `Fingerprint` must change whenever any authored value does. `UniversalInventory` rebuilds its
  `PlacementStore` when the fingerprint changes, and `PlacementTopologyBase` rebuilds its cached
  runtime topology from the same string. A settings change that leaves the fingerprint equal leaves
  placements resolved against the old lattice.
- `CreateTopology()` may return a fresh instance on every call; it is invoked only when the
  fingerprint changed.

When rebuilding existing runtime placements, the inventory selects each item's shape for the new
topology and projects its orientation from the old topology, keeping the anchor slot index.
This differs from a DataBinding reload: persisted anchor/orientation data is interpreted in the
current topology and the binding selects the shape afresh. Placements that no longer fit are
warned about and skipped; this is not an automatic repacking or lossless resize operation.
Configuration changes remain supported without a revision counter or explicit invalidation call.

The inventory exposes no lattice-kind flag. Read `PlacementTopology` and type-test it, or read
`GridDimensions` for the authored columns and rows.

### No back-compat with the pre-lattice field

The lattice replaced the older serialized `GridTopology _gridTopology` struct field outright, with no
migration and no legacy key left in the component. A scene or prefab authored against that field
deserializes with no lattice, silently falls back to a 1x1 rectangular grid, and has to have its grid
re-authored. This was decided deliberately while the package had no released users, so that the
component carries one way to describe a lattice instead of two. If a future field has to change
shape after release, add a migration then; do not resurrect this one.

## Local cells and inventory cells

An item's local footprint identifies its occupied cells and how those identities rotate.
It is independent of where the item is placed. Inventory cells identify actual slots. These two
coordinate spaces need not have the same geometry.

| Operation on `IInventoryTopology` | Responsibility |
| --- | --- |
| `GetPlacementOffsets(shape, orientation)` | Oriented local footprint coordinates; the first is zero, identifying the occupied anchor. |
| `GetPlacementCells(anchor, shape, orientation)` | Absolute inventory cells at that particular anchor, in the same order as the local footprint. |
| `GetGrabOffset(anchor, grabbedCell, shape, orientation)` | Local coordinate of the grabbed occupied cell. `InventoryTopologyDefaults.GetGrabOffset` finds it in the projection. |
| `TryResolveAnchorCell(hoveredCell, grabOffset, shape, orientation, out anchor)` | Inverse projection: find the anchor that places the grabbed local cell under the pointer. |
| `RotateOffset` | Rotate a local footprint coordinate, without interpreting it as an inventory displacement. |
| `ProjectGrabOffset` | Map a local grabbed cell between source and target shapes/topologies. `InventoryTopologyDefaults.ProjectGrabOffset` uses relative canonical cell order. |
| `ProjectRelativeCell(cell, sourceOrigin, sourceTopology, targetOrigin)` | Map relative positions for swap displacement into the receiving lattice. |

## Every member is required

`IInventoryTopology` declares each of these and implements none. There are no default interface
members: a lattice that leaves one out does not compile, which is deliberate — a member added to the
interface later must stop every implementation, wrappers included, rather than leave one of them
quietly answering with an inherited body while a project's own lattice is asked properly.

The bodies a lattice whose cells translate can reuse live in `InventoryTopologyDefaults`, one line
per member:

```csharp
public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
    IInventoryTopology sourceTopology, Vector2Int targetOrigin)
    => InventoryTopologyDefaults.ProjectRelativeCell(cell, sourceOrigin, targetOrigin);
```

`GetPlacementCells` is shorter still and is written out directly:
`new PlacementCells(anchorCell, GetPlacementOffsets(shape, orientation))`.
Artwork correction is item presentation data, so drawing code obtains it from the selected shape
through `PlacementShapeUtility.GetSpriteTransform(topology, shape, orientation)`.

Rectangular and axial hex grids use exactly those: add the local offsets to the anchor. For
triangles, select offsets according to the anchor's facing and the item's orientation. Implement the
inverse alongside that projection; the shared subtraction only describes a translational grid.

## Projection result

`PlacementCells` is a value view of an origin plus a list of offsets. For example:

```csharp
public PlacementCells GetPlacementCells(Vector2Int anchor, IPlacementShape shape, int orientation)
{
    var offsets = ResolveOffsetsForAnchor(anchor, shape, orientation);
    return new PlacementCells(anchor, offsets);
}
```

`ResolveOffsetsForAnchor` is project-specific geometry. It can return a cached mask selected by
anchor parity. If an algorithm already produces absolute cells, use `Vector2Int.zero` as the origin.
Use `default(PlacementCells)` for an unsupported anchor/orientation.

The result must:

- contain the occupied anchor, corresponding to the first local cell (zero);
- contain each occupied cell once and preserve the local footprint's count and ordering;
- include cells outside the inventory, allowing the core to distinguish clipping from a full fit;
- remain stable while consumed; do not return a scratch buffer overwritten by the next nested query.

The inverse can return an out-of-bounds anchor. A rejected preview still draws its in-bounds cells.
Return false when there is no geometric solution, not merely because the placement overlaps an item.
Occupancy, slot limits, rules and transfer decisions belong to the existing pipeline.

## Integration and swaps

`PlacementTopologyBase` and `SlotCountLimitedTopology` forward the new operations to the runtime
topology. Slot limits are applied after projection. Placement, rejected-drop preview, visual size
measurement and swap containment all consume actual projected cells.

`ProjectRelativeCell` supplies the initial destination of displaced items and subsequent shifts for
overlapping swaps. Its default preserves a coordinate delta. Override it when facing/parity changes
the correspondence, or when the source and destination use different cell spaces. Return a position
hint; the transfer service still checks placement feasibility and the selected swap policy.

Runtime snapshots retain the original `IPlacementShape` and reproject it at the saved anchor.
Their `CoveredOffsets` describe the actual occupied cells relative to that anchor; they are useful
for event consumers, but are not the local coordinates used for grabbing and rotation.

## Item data and authoring

Use any project-owned SO and an `IItemPlacementShapeProvider` adapter. Its
`GetPlacementShape(targetTopology)` method selects one final shape while the destination is known.
Use `InventoryTopologyUtility.TryGet<TTopology>` to recognize a topology through inventory and
configuration wrappers without a string key. The core never needs to know the project's topology or
shape type.

Demo6 stores one mask per sheet in plain serialized fields, and nothing else: the data does not name
a topology, carry a key, or know that placement exists. `ShapedItemAdapter` owns topology selection,
conversion and caching — it recognizes the destination, reads the sheet meant for it and builds the
shape. A project organises its data however it likes and writes its own provider the same way; there
is no extension point to inherit and no runtime change to make. `StyledPlacementShape` attaches the
adapter-owned draw-time
artwork correction to the selected geometry without putting presentation methods on
`IInventoryTopology`.

Include every geometry setting in the configuration's `Fingerprint` and reuse its string until
settings change. Cache local masks and index `PlacementCells` directly in hot paths; enumerating it
through an interface can box the value. The default rect/hex projection does not allocate cell arrays.

## Executable example

[AnchorDependentTopologyTests](../Tests/Editor/Inventories/AnchorDependentTopologyTests.cs) defines
`TriangleTestConfiguration` and `TriangleTestTopology` outside the runtime assembly. It implements
the three neighbours of alternating up/down triangles and demonstrates single triangles and
two-triangle diamonds in three orientations. It is a focused extension example, not a complete
triangle editor or a library of arbitrary triangular item shapes.

Run EditMode category `AnchorDependentTopology`. It checks both anchor facings, local grabs and
rotation, rect/triangle round trips, clipped preview, slot limits, snapshot restoration, all three
partial-overlap swap policies, containment and measurement of the projected slot rectangles.

When implementing a new topology, add equivalent tests for its coordinate systems, shapes and
rotation rules. The full EditMode suite also covers the existing square and hex behavior.
