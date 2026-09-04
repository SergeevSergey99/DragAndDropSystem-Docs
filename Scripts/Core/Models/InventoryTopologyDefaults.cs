using System;
using System.Collections.Generic;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// Bodies a lattice whose cells translate can hand its <see cref="IInventoryTopology"/> members.
    ///
    /// The interface declares every member and implements none, so that adding one to it stops each
    /// implementation at compile time rather than letting a wrapper silently answer for itself. The
    /// shared answers still have to live somewhere, and this is that place: an implementation writes
    /// a one-line member forwarding here, and the ones that are genuinely one line — projecting a
    /// footprint at an anchor, turning an angle into a sprite transform — are spelled out in the
    /// member docs on the interface instead of being wrapped again here.
    /// </summary>
    public static class InventoryTopologyDefaults
    {
        /// <summary>
        /// Inverse footprint projection for a lattice whose footprints translate: the anchor is the
        /// hovered cell less the grab. Always succeeds, including out of bounds, which is what lets a
        /// clipped placement still draw a rejection preview.
        /// </summary>
        public static bool TryResolveAnchorCell(
            Vector2Int hoveredCell,
            Vector2Int grabOffset,
            out Vector2Int anchorCell)
        {
            anchorCell = hoveredCell - grabOffset;
            return true;
        }

        /// <summary>Relative position preserved as a coordinate delta.</summary>
        public static Vector2Int ProjectRelativeCell(
            Vector2Int cell,
            Vector2Int sourceOrigin,
            Vector2Int targetOrigin)
            => targetOrigin + (cell - sourceOrigin);

        /// <summary>
        /// The local footprint coordinate of a grabbed cell, found by pairing the topology's own
        /// projection with the local coordinates it came from. Correct for any lattice, translational
        /// or not, as long as the two lists correspond — which
        /// <see cref="IInventoryTopology.GetPlacementCells"/> requires.
        /// </summary>
        public static Vector2Int GetGrabOffset(
            IReadOnlyList<Vector2Int> offsets,
            PlacementCells cells,
            Vector2Int grabbedCell)
        {
            if (offsets == null)
                return Vector2Int.zero;

            int count = Math.Min(offsets.Count, cells.Count);
            for (int i = 0; i < count; i++)
            {
                if (cells[i] == grabbedCell)
                    return offsets[i];
            }

            return Vector2Int.zero;
        }

        /// <summary>
        /// Occupied-cell correspondence for a grab that crosses cell coordinate systems, and possibly
        /// topology-selected item shapes.
        ///
        /// Never reinterprets Cartesian numbers as axial coordinates: canonical occupied cells are
        /// paired instead. Equal-sized footprints map bijectively, so a round trip retains the grab.
        /// Different shapes use the relative occupied-cell ordinal as a deterministic fallback;
        /// a lattice needing a semantic mapping implements ProjectGrabOffset itself.
        /// </summary>
        public static Vector2Int ProjectGrabOffset(
            Vector2Int offset,
            IPlacementShape sourceShape,
            int sourceOrientation,
            IInventoryTopology sourceTopology,
            IPlacementShape targetShape,
            int targetOrientation,
            IInventoryTopology targetTopology)
        {
            var targetOffsets = targetTopology.GetPlacementOffsets(targetShape, 0);
            if (targetOffsets == null || targetOffsets.Count == 0)
            {
                // An orientation-locked footprint may have no orientation zero.
                var oriented = targetTopology.GetPlacementOffsets(targetShape, targetOrientation);
                return oriented != null && oriented.Count > 0 ? oriented[0] : Vector2Int.zero;
            }

            var sourceOffsets = sourceTopology?.GetPlacementOffsets(sourceShape, 0);
            var sourceOffset = sourceTopology != null
                ? sourceTopology.RotateOffset(offset, sourceShape, sourceOrientation, 0)
                : offset;
            int sourceIndex = 0;
            if (sourceOffsets != null)
            {
                for (int i = 0; i < sourceOffsets.Count; i++)
                {
                    if (sourceOffsets[i] != sourceOffset)
                        continue;
                    sourceIndex = i;
                    break;
                }
            }

            int targetIndex = sourceOffsets != null && sourceOffsets.Count > 1
                ? Mathf.RoundToInt(sourceIndex * (targetOffsets.Count - 1f) / (sourceOffsets.Count - 1))
                : 0;
            return targetTopology.RotateOffset(targetOffsets[targetIndex], targetShape, 0, targetOrientation);
        }
    }
}
