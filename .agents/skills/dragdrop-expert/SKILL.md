---
name: dragdrop-expert
description: Expert guidance for reviewing and extending UniversalDragAndDrop with its policy-driven JIT transfer architecture.
---
# DragAndDrop Expert Guide

**Last Updated**: 2026-09-04
**Version**: 3.2

## Expert Baseline

1. Keep drag state in `DragContext`; avoid ad-hoc lock flags.
2. Keep behavior policy-driven (`DropRequestPolicy` / `DropPolicySettings` / `ResolvedDropPolicy`).
3. Keep regular transfer decisions just-in-time. Atomic multi-swap may resolve only its bounded
   displacement set before mutation; do not introduce a transfer-wide planner or virtual inventory.
4. Keep explicit-target validation in `IStrategy.TryGetCandidate(...)`.
5. Use `IStrategy.GetCandidates(...)` plus an orderer only for automatic distribution.
6. Keep swap in the main transfer service, not parallel resolver/strategy branches.
7. Preserve per-entry rollback and partial-stack return semantics.
8. Preserve target-aware preview conversion and acceptance requests before mutation.
9. Keep UI layout concerns separate from transfer semantics.
10. Treat `IPlacementInventory.Topology` as authoritative; do not branch shared placement code on
    `GridTopology` or an `is grid` flag. The authored lattice lives in the inventory's
    `[SerializeReference] PlacementTopologyBase`; presentation code that must mirror the cell shape
    type-tests `PlacementTopology`, and the inventory carries no lattice-kind flag of its own.
11. Keep `IAsyncTransferDomainHandler` optional and transfer-wide; invoke it once before any
    mutation through the asynchronous execution path.
12. Keep orientation topology-defined; manager, UI, snapshots, and placement code must not assume
    four 90-degree rotations. `HexGridTopology` has six 60-degree steps.
13. Let `RuleEvaluationService.ValidateEntryDrop` own the adapter-domain boundary. Drop rules receive
    the target-domain entry; never call a converter from a rule or a binding check.
14. Resolve adapters through the drag's `TransferConversionSession` so preview and commit share one
    object; keep `IItemAdapterConverter` implementations pure.
15. Slice stacks from the tail, matching `ItemStack.Split`; preview slices the tail of the remainder.
16. Keep drop feedback on one probe: read `DropVerdict`, never probe from a slot.
17. Project cross-topology grabs through `ProjectGrabOffset`, passing the converted target shape.
    Check every grabbed cell and a reverse transfer, not only the item anchor.

## Review Priorities

- Correct policy resolution (`override -> inventory/context default`).
- Candidate validity against current inventory state.
- Preview correctness (`InventoryAcceptanceRequest`, target-side conversion).
- Per-entry rollback and best-effort batch continuation.
- Bidirectional rule checks for swap, in `Probe` as well as execution.
- Adapter-domain boundary: start rules source-side, drop rules target-side, one conversion point.
- Instance identity: the adapter the preview validated is the adapter that gets committed.
- Stack slicing follows the tail convention on every partial-transfer path.
- Same-inventory area-drop behavior: source slot is excluded, dynamic inventories create a new target slot during execution.
- No duplicate or premature event emission.
- Async transfer-wide veto is not bypassed by a synchronous execution path.
- Orientation is normalized and projected by the active topology.
- Footprint offsets stay in the topology's own cell space (axial for hex), never screen or staggered coordinates.
- Providers select one final shape through `GetPlacementShape(targetTopology)`; use `InventoryTopologyUtility.TryGet<TTopology>` through wrappers instead of topology string keys.
- Artwork corrections travel on `StyledPlacementShape` and drawing code composes them through `PlacementShapeUtility.GetSpriteTransform`; `GetVisualAngleDegrees` stays the orientation step used for cross-topology projection.
- Warmed coordinate queries through configured topologies must not allocate; see `TopologyRegression` tests.
- Custom SOs/adapters select target-aware local shapes; anchor-dependent topology projection supplies
  the actual occupied cells. Test both anchor facings, inverse grabs, clipped preview and swap displacement.
- `AnchorDependentTopologyTests` supplies a triangle topology from another assembly using public APIs.

## Critical Files

- `Scripts/Core/Drop/DropPolicy.cs`
- `Scripts/Core/Models/DragContext.cs`
- `Scripts/Inventories/InventoryDropProcessor.cs`
- `Scripts/Inventories/InventoryTransferEngine.cs`
- `Scripts/Inventories/Strategies/IStrategy.cs`
- `Scripts/Inventories/PlacementCandidate.cs`
- `Scripts/Inventories/PlacementCandidateOrderer.cs`
- `Scripts/Inventories/InventoryAcceptanceRequest.cs`
- `Scripts/Inventories/TransferItemConversionUtility.cs`
- `Scripts/Inventories/TransferConversionSession.cs`
- `Scripts/Inventories/DropVerdict.cs`
- `Scripts/Inventories/DropPreviewController.cs`
- `Scripts/Rules/RuleEvaluationService.cs`
- `Scripts/Inventories/IAsyncTransferDomainHandler.cs`
- `Scripts/DragAndDropManager.cs`

## Checklists and Deep Dives

- Anti-patterns: `ANTIPATTERNS.md`
- Best practices: `BEST_PRACTICES.md`
- Testing matrix: `TESTING.md`
- Mandatory compilation and Unity test commands: `../VERIFICATION.md`
