using System;
using System.Collections.Generic;
using UDND.Core;
using UnityEngine;

namespace UDND.Inventories
{
    internal static class PlacementSnapshotCodec
    {
        public static InventorySnapshot Capture(int slotCount, IReadOnlyCollection<Placement> placements)
        {
            var placementSnapshot = new List<InventoryPlacementState>(placements?.Count ?? 0);
            if (placements != null)
            {
                foreach (var placement in placements)
                {
                    if (placement == null || placement.MutableStack == null || placement.MutableStack.IsEmpty)
                        continue;

                    placementSnapshot.Add(new InventoryPlacementState(
                        placement.AnchorIndex,
                        placement.MutableStack.Adapters,
                        placement.Orientation,
                        placement.BoundingSize,
                        placement.CoveredIndices,
                        ResolvePlacementOffsets(placement),
                        placement.Shape));
                }
            }

            return new InventorySnapshot(slotCount, placementSnapshot);
        }

        public static bool TryBuildPlacementRequests(
            InventorySnapshot snapshot,
            IInventoryTopology topology,
            out List<PlacementRequest> requests,
            out InventoryPlacementState failedPlacement)
        {
            requests = new List<PlacementRequest>(snapshot?.Placements?.Count ?? 0);
            failedPlacement = default(InventoryPlacementState);
            if (snapshot?.Placements == null)
                return true;

            var snapshotStore = new PlacementStore(topology);
            for (int i = 0; i < snapshot.Placements.Count; i++)
            {
                var placementState = snapshot.Placements[i];
                if (placementState.IsEmpty)
                    continue;

                if (!ItemStack.TryCreate(placementState.Adapters, out var restoredStack))
                {
                    failedPlacement = placementState;
                    return false;
                }

                var request = new PlacementRequest(
                    restoredStack,
                    placementState.AnchorIndex,
                    placementState.Orientation,
                    ResolveShape(placementState));

                if (!snapshotStore.TryPlace(request, out _))
                {
                    failedPlacement = placementState;
                    return false;
                }

                requests.Add(request);
            }

            return true;
        }

        /// <summary>
        /// The footprint a restored placement is rebuilt with.
        ///
        /// The captured shape is preferred whenever there is one, because it is the only form that
        /// still knows every orientation. The offsets below describe the one orientation the
        /// placement happened to sit at, so a shape rebuilt from them cannot be rotated afterwards
        /// and cannot be carried into a topology whose orientation steps differ. They remain the
        /// fallback for snapshots that predate the captured shape.
        /// </summary>
        private static IPlacementShape ResolveShape(InventoryPlacementState placementState)
        {
            if (placementState.Shape != null)
                return placementState.Shape;

            return placementState.CoveredOffsets != null && placementState.CoveredOffsets.Count > 0
                ? new OffsetPlacementShape(placementState.CoveredOffsets, placementState.Orientation)
                : PlacementShapeUtility.FromRectSize(placementState.BoundingSize);
        }

        private static IReadOnlyList<Vector2Int> ResolvePlacementOffsets(Placement placement)
        {
            return placement?.CoveredOffsets ?? Array.Empty<Vector2Int>();
        }
    }
}