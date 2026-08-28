using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Inventories
{
    /// <summary>
    /// Inventory state snapshot used for rollback. Restoration reads <see cref="Placements"/>
    /// only — placements are the single source of truth. <see cref="SlotCount"/> records
    /// how many slots existed at capture time so dynamic inventories can shrink/grow back.
    /// </summary>
    public sealed class InventorySnapshot
    {
        public InventorySnapshot(int slotCount, IReadOnlyList<InventoryPlacementState> placements = null)
        {
            SlotCount = slotCount < 0 ? 0 : slotCount;
            Placements = placements == null || placements.Count == 0
                ? System.Array.Empty<InventoryPlacementState>()
                : Copy(placements);
        }

        public int SlotCount { get; }
        public IReadOnlyList<InventoryPlacementState> Placements { get; }

        private static InventoryPlacementState[] Copy(IReadOnlyList<InventoryPlacementState> placements)
        {
            var copy = new InventoryPlacementState[placements.Count];
            for (int i = 0; i < placements.Count; i++)
                copy[i] = placements[i];
            return copy;
        }
    }

    /// <summary>
    /// Snapshot of a placement transaction.
    /// For 1x1 slot inventories this is equivalent to a single occupied slot,
    /// but it also preserves placement metadata needed by grid inventories.
    /// </summary>
    public struct InventoryPlacementState
    {
        public InventoryPlacementState(
            int anchorIndex,
            IReadOnlyList<IItemAdapter> adapters,
            int orientation,
            Vector2Int boundingSize,
            IReadOnlyList<int> coveredIndices = null,
            IReadOnlyList<Vector2Int> coveredOffsets = null,
            IPlacementShape shape = null)
        {
            Shape = shape;
            AnchorIndex = anchorIndex;
            Adapters = adapters == null || adapters.Count == 0
                ? System.Array.Empty<IItemAdapter>()
                : Copy(adapters);
            Orientation = orientation;
            CoveredIndices = coveredIndices == null || coveredIndices.Count == 0
                ? System.Array.Empty<int>()
                : Copy(coveredIndices);
            CoveredOffsets = coveredOffsets == null || coveredOffsets.Count == 0
                ? System.Array.Empty<Vector2Int>()
                : Copy(coveredOffsets);
            BoundingSize = boundingSize.x > 0 && boundingSize.y > 0 ? boundingSize : Vector2Int.one;
        }

        /// <summary>
        /// The footprint the placement was committed with, kept by reference.
        ///
        /// A snapshot lives only as long as the transfer it may have to roll back, so it can hold the
        /// real shape instead of a description of it. That matters: the covered offsets below record
        /// one orientation, and rebuilding a shape from them yields a footprint that cannot be turned
        /// afterwards. Null only for snapshots taken before a shape was known.
        /// </summary>
        public IPlacementShape Shape { get; }
        public int AnchorIndex { get; }
        public IReadOnlyList<IItemAdapter> Adapters { get; }
        public int Orientation { get; }
        public IReadOnlyList<int> CoveredIndices { get; }
        public IReadOnlyList<Vector2Int> CoveredOffsets { get; }
        public Vector2Int BoundingSize { get; }
        public bool IsEmpty => Adapters == null || Adapters.Count <= 0;

        private static T[] Copy<T>(IReadOnlyList<T> items)
        {
            var copy = new T[items.Count];
            for (int i = 0; i < items.Count; i++)
                copy[i] = items[i];
            return copy;
        }
    }

    /// <summary>
    /// Interface for inventories capable of creating state snapshots (for rollback operations).
    /// </summary>
    public interface IInventorySnapshotProvider
    {
        InventorySnapshot CaptureSnapshot();
        void RestoreSnapshot(InventorySnapshot snapshot);
    }
}
