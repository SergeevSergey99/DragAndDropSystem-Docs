# Upgrading

## To 1.1 from 1.0.x

Version 1.1 makes the cell shape of a grid inventory something a project supplies, which
changed a few contracts. Most projects are affected only by the first item.

### Grid dimensions have to be re-authored

A grid inventory used to store its dimensions in a `Grid Topology` field on
`UniversalInventory`. It now holds a **Placement Topology** — an object that is the lattice
and carries its own settings, dimensions included.

There is no automatic migration. An inventory authored in 1.0.x loads with no lattice and
falls back to a 1×1 rectangular grid, so items stop fitting.

**What to do:** open each scene and prefab with **Use Grid Topology** enabled, pick
`RectGridPlacementTopology` in the **Placement Topology** dropdown, and set **Columns** and
**Rows** to what they were. See [Grids And Shaped Items](../systems/grids.md).

### Item footprints are chosen per lattice

`IItemPlacementShapeProvider.PlacementShape` became a method:

```csharp
// 1.0.x
public IPlacementShape PlacementShape => new RectPlacementShape(2, 3);

// 1.1
public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
    => new RectPlacementShape(2, 3);
```

Ignore the argument if your items are the same shape everywhere. It is there so an item can
cover different cells on different lattices; it can be null when there is no target yet.

`PlacementShapeVariant`, `IPlacementShapeVariants` and `VariantPlacementShape` are gone —
items select a shape for the destination instead of registering variants under string keys.

### Custom topologies implement more members

`IInventoryTopology` gained the members that let a lattice project footprints per anchor
(`GetPlacementCells`, `TryResolveAnchorCell`, `GetGrabOffset`, `ProjectGrabOffset`,
`ProjectRelativeCell`) and declares every member without a default implementation, so an
existing custom topology will not compile until it implements them.

For a lattice whose cells translate, each one is a single forwarding line to
`InventoryTopologyDefaults`. See [Custom Lattices](../architecture/custom-topologies.md).

`PlacementGrabUtility` and `PlacementProjectionUtility` were merged into
`InventoryTopologyDefaults`.

### Covered offsets describe the actual placement

`Placement.CoveredOffsets` now records the cells a placement actually covers, relative to its
anchor, rather than the footprint's canonical local coordinates. The two are identical on a
square grid; they differ where projection depends on the anchor. If you need local footprint
coordinates, read them from `IInventoryTopology.GetPlacementOffsets`.

### Removed convenience members

`UniversalInventory.UsesHexGridTopology` and `UniversalInventory.HexOffsetLayout` are gone.
Read the lattice through `PlacementTopology` and test its type, or read `GridDimensions` for
the authored columns and rows.

### Requirements

The asset now requires **Unity 2021.3 LTS or newer** (it uses C# 9).

A full list of changes is in `CHANGELOG.md` at the root of the package.
