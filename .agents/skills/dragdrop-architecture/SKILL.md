---
name: dragdrop-architecture
description: Architecture reference for UniversalDragAndDrop with a policy-driven JIT transfer and topology-aware placement pipeline.
---
# DragDrop Architecture

**Version**: 3.2
**Last Updated**: 2026-09-04

## Architectural Baseline

Transfer architecture is centered on:
- `DropRequestPolicy`, `DropPolicySettings`, `ResolvedDropPolicy` (behavior resolution)
- `InventoryDropProcessor` (drop boundary and the only owner of the effective policy)
- `InventoryTransferService` (sequential JIT validation and mutation)
- `RuleEvaluationService` (adapter-domain boundary: converts, then validates drop rules)
- `IStrategy` (explicit-target checks and lazy placement candidates)
- `PlacementCandidateOrderer` (automatic candidate ordering only)
- `IPlacementGeometry` and inventory topology (footprint projection and occupancy)
- `InventoryAcceptanceRequest` (context-aware preview request)
- `TransferItemConversionUtility` (conversion helper) and `TransferConversionSession`
  (drag-scoped conversion identity)
- `DropVerdict` (single drop decision shared by preview and feedback visuals)
- runtime capabilities such as `IDynamicSlotLifecycle` (dynamic slot creation/removal without UI coupling)

## Core Documents

- [UNIFIED_PLACEMENT_PLANNING_PLAN.md](../../../.extraDocs/UNIFIED_PLACEMENT_PLANNING_PLAN.md) - current refactor contract and edge cases
- [VERIFICATION.md](../VERIFICATION.md) - mandatory compilation and Unity test procedure
- [PERFORMANCE.md](./PERFORMANCE.md) - optimization guidance
- [FUTURE_REFACTORING_ROADMAP.md](./FUTURE_REFACTORING_ROADMAP.md) - planned architectural changes

## Current Design Rules

1. Do not precompute a transfer-wide plan; process entries sequentially against current state.
   Atomic multi-swap is the bounded exception and resolves only its displacement set before mutation.
2. Keep drop behavior policy-driven.
3. Keep swap execution in the same pipeline as regular transfers.
4. Keep rollback scoped to the current failed entry; batch is best-effort.
5. Keep UI target code thin (`InventoryDropProcessor` as boundary).
6. Keep DataBinding notification direct for add/remove; events only for external subscribers and swap.
7. Keep `TryAddToSlot` as pure mutation with no internal event emission.
8. Keep preview conversion target-aware and non-mutating before execution.
9. Keep slot-domain code on `BaseSlot`; `ISlot` is only for filter/sorter contracts.
10. Keep layout components out of transfer semantics; layouts may react to slot lifecycle events but must not own item mutation.
11. Keep footprint projection topology-owned: `SlotTopology` maps every item to one anchor slot,
    spatial topologies project local footprint cells at an anchor, and `PlacementStore` validates bounds/occupancy.
12. Validate an explicit target directly; enumerate and order candidates only for automatic placement.
13. Keep `IPlacementInventory` topology-neutral: expose `IInventoryTopology`, never a grid-specific
    flag or nullable `GridTopology` through the shared contract. The concrete lattice is authored as
    a `[SerializeReference] PlacementTopologyBase` and read back through
    `UniversalInventory.PlacementTopology`; do not add `UsesHexGrid`-style convenience flags, and do
    not reintroduce a legacy serialized grid field for back-compat.
14. Treat orientation as a topology-defined discrete step. Shared code must not assume four
    directions or multiply orientation values by 90 degrees.
15. Keep the adapter-domain boundary in one place: start rules see the source domain, drop rules see
    the target domain, and `RuleEvaluationService.ValidateEntryDrop` is the only converter caller in
    the rule path. A failed conversion is a rule failure with a reason, not a late mutation error.
16. Keep conversion identity drag-scoped. Resolve adapters through `TransferConversionSession` so
    probe, preview, and mutation share one object; require converters to be pure factories; consume
    cache entries on commit.
17. Keep the tail-slice convention. `ItemStack.Split`/`CreateCopy` take the last N adapters, so every
    predictor of a transfer (drag start, auto-transfer, preview slices) must slice from the tail —
    preview slices from the tail of the *remainder* (`[DesiredCount - count, DesiredCount)`).
18. Keep one probe per hover. Only `InventoryDropProcessor` knows the effective policy; drop feedback
    reads the resulting `DropVerdict` and never probes on its own.
19. Validate both directions of a swap. The counterpart must be allowed to leave its slot and to land
    in the source slot, in `Probe` as well as in execution.
20. Keep cell coordinates topology-private. `GetPlacementOffsets` gives oriented local footprint
    coordinates; `GetPlacementCells(anchor, shape, orientation)` gives absolute inventory cells.
    Shared occupancy, preview and swap code must use the latter, never add local offsets to anchors.
    `GetGrabOffset` and `TryResolveAnchorCell` connect grabbed cells and anchors through the topology.
21. The lattice is a polymorphic object, not a setting. `UniversalInventory` holds one
    `[SerializeReference] PlacementTopologyBase`, which *is* the `IInventoryTopology` and carries its
    own configuration — dimensions included. A project adds a lattice by deriving from it in its own
    assembly and providing its runtime topology/layout. Anchor-dependent footprints override projection
    and inverse projection. Never introduce a cell-shape enum, a factory, or a lattice setting
    stored on the inventory: if a value only means something to one lattice, it belongs on it.
22. Items select one final shape at the target boundary through
    `IItemPlacementShapeProvider.GetPlacementShape(targetTopology)`. Project-owned providers use
    `InventoryTopologyUtility.TryGet<TTopology>` to recognize concrete topologies through wrappers.
    Adding a lattice needs no key, registry, core interface, or field on every item asset. Demo6
    keeps polymorphic `PlacementFootprintData` records in the SO; its adapter owns selection,
    conversion and caching and can be derived for project-owned data/topologies.
23. Snapshots carry the real `IPlacementShape`, not a description of it. Covered offsets record one
    orientation, so a shape rebuilt from them cannot be turned afterwards; on a hex grid that used to
    collapse a rolled-back item to a single cell, which places successfully and frees the rest.
24. Cross-topology grabs use `IInventoryTopology.ProjectGrabOffset`, not raw coordinate reuse.
    The default pairs orientation-zero occupied cells by relative ordinal, then rotates in the target.
    A runtime topology can override the correspondence; configuration and slot-count wrappers forward it.
25. Cache `PlacementTopologyBase.Fingerprint` while settings are unchanged: every geometry query reads it.
    Inventory cache identity includes the provider type and detects configuration instance replacement.
26. Swap displacement uses `ProjectRelativeCell`; partial-overlap containment reprojects the
    displaced shape at candidate anchors inside the incoming footprint. Snapshot CoveredOffsets
    describe actual covered cells; keep the original Shape for restoration and future rotation.
27. `PlacementCells` is a value view over an origin and cached offsets. Use indexed access in hot
    paths to avoid enumerator/interface boxing. See `.extraDocs/CUSTOM_TOPOLOGIES.md` for the contract.
