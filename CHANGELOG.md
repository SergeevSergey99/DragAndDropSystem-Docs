# Changelog

## 1.1.1 — 2026-12-21

Unity 6.7 support and dragging slots inside a scroll view.

### Fixed

- **Compiles on Unity 6.7.** uGUI 2.6.0 added a `totalMax` parameter to
  `LayoutGroup.SetLayoutInputForAxis` and removed the old overload, which broke
  `HexGridLayoutGroup`. The runtime asmdef raises `UDND_UGUI_LAYOUT_MAX_SIZE` for uGUI 2.6.0 and
  newer, and the layout then leaves its maximum size unbounded, as the built-in layout groups do.
  Covered by `Tests/Editor/UI/HexGridLayoutGroupTests.cs`.
- **`Object.GetInstanceID()`, a compile error on Unity 6.7, is no longer used there.** The demo
  adapters build `ItemId` from `GetEntityId()` on Unity 6.3 and newer, and the inspector keeps
  foldout state per object instead of per instance ID. An adapter copied from the quick-start guide
  has to be updated the same way; the guide shows the new version. Covered by
  `Tests/Editor/Examples/ExampleItemIdTests.cs` and
  `Tests/Editor/Inspector/FoldoutGroupStateCacheTests.cs`.
- **Slots inside a `ScrollRect` can be dragged.** uGUI hands the drag gesture to the nearest
  `IDragHandler` above the pressed object; `SlotInputAdapter` had only `IBeginDragHandler`, so the
  scroll view took the gesture and scrolled while the picked-up item was dropped. The adapter now owns
  the gesture (`IInitializePotentialDragHandler`, `IDragHandler`, `IEndDragHandler`) and passes on to
  the parent only a drag that picked nothing up — an empty or filtered slot — so a list of slots still
  scrolls by dragging. Covered by `Tests/Editor/Core/SlotInputAdapterDragTests.cs`.

### Changed

- APIs deprecated in Unity 6.7 are replaced, so the package compiles there without obsolete-API
  warnings: `FindFirstObjectByType` becomes `FindAnyObjectByType`, and `FindObjectsByType` is called
  without `FindObjectsSortMode` on Unity 6.7 and newer.
- The scene setup check behind `[UDND] Scene setup is incomplete` tests `Debug.isDebugBuild` at
  runtime instead of the `DEVELOPMENT_BUILD` define, which Unity 6.7 deprecates. It still runs only
  in the editor and in development builds.

## 1.1.0 — 2026-09-06

Hexagonal inventories, and the placement pipeline reworked so that the cell shape is something a
project supplies rather than something the package enumerates.

### Requirements

- Unity 2021.3 LTS or newer (the package uses C# 9).

### Added

- **Hex grid inventories.** `HexGridTopology` places on a staggered hex grid in six 60-degree
  orientation steps, in all four staggerings (odd/even row, odd/even column). Its cell space is
  axial, so a footprint is added to an anchor without caring about the row stagger.
- **The lattice is an authored object.** `UniversalInventory` holds a
  `[SerializeReference] PlacementTopologyBase` that carries its own settings, dimensions included.
  `RectGridPlacementTopology` and `HexGridPlacementTopology` ship with it; a project adds its own by
  deriving in its own assembly — no enum, factory, registry or field on the inventory. The inspector
  picker lists derived types automatically.
- **Anchor-dependent lattices are supported.** `GetPlacementCells`, `TryResolveAnchorCell`,
  `GetGrabOffset`, `ProjectGrabOffset` and `ProjectRelativeCell` let a lattice whose footprint
  depends on the anchor (triangles, for one) drive placement, preview, grabbing and swaps.
  `Tests/Editor/Inventories/AnchorDependentTopologyTests.cs` implements such a lattice using only
  public contracts, as a worked example.
- **Per-lattice item footprints.** `IItemPlacementShapeProvider.GetPlacementShape(targetTopology)`
  lets an item cover different cells on different lattices; the shape is selected once the
  destination is known. `InventoryTopologyUtility.TryGet<TTopology>` recognizes a concrete topology
  through inventory and configuration wrappers.
- **Artwork corrections.** `PlacementSpriteTransform` and `PlacementSpritePadding` turn and trim an
  item's sprite for the cells it covers without moving the cells, and are read on every draw, so
  re-authoring an item updates what is already on screen. `StyledPlacementShape` carries the
  correction with the selected geometry.
- `HexGridLayoutGroup` — hexagonal counterpart of `GridLayoutGroup`, positioning children on a
  staggered grid. Like any layout group it reads no inventory and no topology.
- `CellShapeRaycastFilter` / `HexCellRaycastFilter` — pointer hit area limited to the drawn cell.
  Interlocking cells otherwise steal hover and clicks from their neighbours through the corners of
  their rects. The test is geometric: no Read/Write texture and no alpha threshold.
- `StackedListInventoryDataBinding` for list-shaped inventory data.
- `UDNDEvents.OnDragTargetChanged`, raised after the drag's target changes, for presentation that
  needs the state after the change rather than the target being left.
- **TextMeshPro support.** With TMP installed the asmdefs raise `UDND_TMP` and every UI component
  exposes a TMP label field beside its `Text` field; assign either or both.
- Demo6 shows the same items on a square and a hex inventory, with footprints authored per lattice.

### Changed

- `Placement.CoveredOffsets` now records the cells a placement actually covers, relative to its
  anchor, rather than the footprint's canonical local coordinates. The two are the same on a square
  grid and differ wherever projection depends on the anchor. Local coordinates come from
  `IInventoryTopology.GetPlacementOffsets`.
- Placement snapshots keep the real `IPlacementShape`. Rebuilding one from covered offsets yields a
  footprint locked to a single orientation, which on a hex grid could collapse a rolled-back item to
  one cell — and a one-cell placement succeeds, silently freeing the rest.
- Orientation projection between topologies breaks half-step ties towards the next step, so
  projecting an orientation commutes with turning it. A quarter turn is exactly half a hex step.
- Swap displacement maps positions through `ProjectRelativeCell` instead of translating coordinates,
  and partial-overlap containment reprojects the displaced footprint at each candidate anchor.
- Drag visuals and the placement overlay measure a footprint from the inventory's real slot rects,
  so a staggered footprint is no longer mistaken for a columns-by-rows rectangle.
- Performance: footprint projection during probing writes into a reused buffer instead of allocating
  a list per candidate anchor; the overlay skips re-measuring unrotated placements; the placement
  store resolves a request's shape once.

### Breaking

- **Grid dimensions must be re-authored.** The serialized `GridTopology _gridTopology` field is
  replaced by the lattice object. There is no migration: an inventory authored before this release
  loads with no lattice and falls back to a 1x1 rectangular grid.
- `IInventoryTopology` gained the members listed above and declares every member without a default
  implementation, so an existing custom topology has to implement them. Shared bodies for a lattice
  whose cells translate are in `InventoryTopologyDefaults`; wrappers must forward each member.
- `IItemPlacementShapeProvider.PlacementShape` is replaced by
  `GetPlacementShape(IInventoryTopology targetTopology)`. The topology may be null when there is no
  target yet.
- `PlacementShapeVariant`, `IPlacementShapeVariants` and `VariantPlacementShape` are removed. Items
  select a shape for the destination instead of registering variants under string keys.
- `PlacementGrabUtility` and `PlacementProjectionUtility` are merged into
  `InventoryTopologyDefaults`.
- `UniversalInventory.UsesHexGridTopology` and `HexOffsetLayout` are removed; read the lattice
  through `PlacementTopology` and its type, or `GridDimensions` for the authored columns and rows.

### Fixed

- Rebuilding live placements after a topology configuration change selects the destination shape
  again and projects the old orientation. DataBinding reload still interprets stored orientations
  in the current topology.
- Managed-reference drawers no longer share mutable state across fields/inspectors or overwrite
  their first row with picker controls. Inheritance respects each CustomPropertyDrawer registration.
- `Placement > Validate Layout` reports possible square/hex layout configuration mismatches
  without modifying authored settings.
- Rotating an item no longer loses the grab point when the footprint's first occupied cell changes
  with the orientation.
- A drop refused for overlapping now reports rejection only where a clean exchange was actually
  achievable, instead of banning every small-onto-large swap.
- A hex slot's rect no longer steals hover and clicks from the cells above and below it (see
  `HexCellRaycastFilter`).
