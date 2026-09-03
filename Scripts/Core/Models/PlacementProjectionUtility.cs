using System;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>Finds a local grabbed cell through a topology's actual footprint projection.</summary>
    public static class PlacementProjectionUtility
    {
        public static Vector2Int GetGrabOffset(IInventoryTopology topology, Vector2Int anchor,
            Vector2Int grabbedCell, IPlacementShape shape, int orientation)
        {
            var offsets = topology.GetPlacementOffsets(shape, orientation);
            var cells = topology.GetPlacementCells(anchor, shape, orientation);
            if (offsets != null)
                for (int i = 0; i < Math.Min(offsets.Count, cells.Count); i++)
                    if (cells[i] == grabbedCell)
                        return offsets[i];
            return Vector2Int.zero;
        }
    }
}
