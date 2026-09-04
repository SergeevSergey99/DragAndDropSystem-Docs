using System;
using System.Collections.Generic;
using UnityEngine;

namespace UDND.Core
{
    public enum PlacementBoundsMode
    {
        RequireAllInBounds = 0,
        IncludeOnlyInBounds = 1
    }

    public static class PlacementCellUtility
    {
        private static readonly IReadOnlyList<int> EmptyIndices = Array.Empty<int>();

        public static IReadOnlyList<int> GetCoveredIndices(
            int anchorIndex,
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology,
            PlacementBoundsMode boundsMode)
        {
            if (topology == null || !topology.IsValidIndex(anchorIndex))
                return EmptyIndices;

            return GetCoveredIndices(
                topology.ToCell(anchorIndex),
                shape,
                orientation,
                topology,
                boundsMode);
        }

        public static IReadOnlyList<int> GetCoveredIndices(
            Vector2Int anchorCell,
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology,
            PlacementBoundsMode boundsMode)
        {
            if (topology == null || topology.CellCount <= 0)
                return EmptyIndices;

            return GetCoveredIndicesCore(
                anchorCell,
                shape,
                orientation,
                topology,
                boundsMode);
        }

        /// <summary>
        /// Same projection into <paramref name="buffer"/> instead of a fresh list. Probing walks
        /// every candidate anchor of an inventory, so the allocating overloads above are the wrong
        /// shape for those loops; this one lets the caller keep one buffer for the whole scan.
        ///
        /// The buffer is cleared first and holds nothing on a false result. It is the caller's, so
        /// it must be consumed before the next call: never hand it to something that keeps it.
        /// </summary>
        public static bool TryGetCoveredIndices(
            int anchorIndex,
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology,
            PlacementBoundsMode boundsMode,
            List<int> buffer)
        {
            if (buffer == null)
                return false;

            buffer.Clear();
            if (topology == null || !topology.IsValidIndex(anchorIndex))
                return false;

            return TryGetCoveredIndices(
                topology.ToCell(anchorIndex),
                shape,
                orientation,
                topology,
                boundsMode,
                buffer);
        }

        /// <inheritdoc cref="TryGetCoveredIndices(int,IPlacementShape,int,IInventoryTopology,PlacementBoundsMode,List{int})"/>
        public static bool TryGetCoveredIndices(
            Vector2Int anchorCell,
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology,
            PlacementBoundsMode boundsMode,
            List<int> buffer)
        {
            if (buffer == null)
                return false;

            buffer.Clear();
            if (topology == null || topology.CellCount <= 0)
                return false;

            var cells = topology.GetPlacementCells(anchorCell, shape, orientation);
            if (cells.Count == 0)
                return false;

            for (int i = 0; i < cells.Count; i++)
            {
                if (!topology.TryToIndex(cells[i], out int index))
                {
                    if (boundsMode == PlacementBoundsMode.RequireAllInBounds)
                    {
                        buffer.Clear();
                        return false;
                    }

                    continue;
                }

                buffer.Add(index);
            }

            return buffer.Count > 0;
        }

        private static IReadOnlyList<int> GetCoveredIndicesCore(
            Vector2Int anchorCell,
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology,
            PlacementBoundsMode boundsMode)
        {
            var cells = topology.GetPlacementCells(anchorCell, shape, orientation);
            if (cells.Count == 0)
                return EmptyIndices;

            var result = new List<int>(cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (!topology.TryToIndex(cell, out int index))
                {
                    if (boundsMode == PlacementBoundsMode.RequireAllInBounds)
                        return EmptyIndices;

                    continue;
                }

                result.Add(index);
            }

            return result.Count > 0 ? result : EmptyIndices;
        }

    }
}
