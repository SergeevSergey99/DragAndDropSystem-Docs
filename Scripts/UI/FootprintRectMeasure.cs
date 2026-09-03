using UnityEngine;
using UDND.Core;
using UDND.Inventories;
using UDND.Slots;

namespace UDND.UI
{
    /// <summary>
    /// Measures how much room a footprint takes on screen by looking at the inventory's real slot
    /// rects, instead of reading a cell count as if it were a width and a height.
    ///
    /// The two differ wherever the lattice staggers: on a hex grid a pair of cells running
    /// south-east counts one cell across but spans one and a half of them. Measuring the actual
    /// rects also picks up spacing and any layout the slots happen to use.
    ///
    /// Shared by the placement overlay and the drag visual so both size the same footprint the same
    /// way — they used to carry separate copies of this that had already drifted apart.
    /// </summary>
    internal static class FootprintRectMeasure
    {
        /// <summary>
        /// Bounds of <paramref name="shape"/> at <paramref name="orientation"/>, expressed in
        /// <paramref name="space"/>, plus the size of a single slot.
        ///
        /// Tries the preferred anchor first, then scans for a fit if that orientation does not fit
        /// there. This preserves anchor-dependent geometry while still measuring orientation zero
        /// for artwork whose item may currently sit rotated.
        /// </summary>
        public static bool TryMeasure(
            IPlacementInventory inventory,
            IPlacementShape shape,
            int orientation,
            RectTransform space,
            Vector3[] cornerBuffer,
            out Vector2 size,
            out Vector2 cellSize,
            int preferredAnchorIndex = -1)
        {
            size = default;
            cellSize = default;

            if (inventory == null || space == null || cornerBuffer == null)
                return false;

            var topology = inventory.Topology;
            if (topology == null)
                return false;

            // Try the item's anchor first: a custom lattice's physical footprint can change there.
            for (int attempt = -1; attempt < inventory.SlotCount; attempt++)
            {
                int anchorIndex = attempt < 0 ? preferredAnchorIndex : attempt;
                if (attempt >= 0 && anchorIndex == preferredAnchorIndex)
                    continue;
                if (!topology.IsValidIndex(anchorIndex))
                    continue;

                var anchorCell = topology.ToCell(anchorIndex);
                var cells = topology.GetPlacementCells(anchorCell, shape, orientation);
                if (cells.Count == 0)
                    continue;
                bool hasPoint = false;
                var min = Vector2.zero;
                var max = Vector2.zero;
                var measuredCell = Vector2.zero;

                for (int i = 0; i < cells.Count; i++)
                {
                    if (!topology.TryToIndex(cells[i], out int index) ||
                        !TryGetRect(inventory.GetSlot(index), out var slotRect))
                    {
                        hasPoint = false;
                        break;
                    }

                    slotRect.GetWorldCorners(cornerBuffer);
                    var slotMin = ToSpace(cornerBuffer[0], space);
                    var slotMax = slotMin;

                    for (int corner = 1; corner < cornerBuffer.Length; corner++)
                    {
                        var point = ToSpace(cornerBuffer[corner], space);
                        slotMin = Vector2.Min(slotMin, point);
                        slotMax = Vector2.Max(slotMax, point);
                    }

                    if (!hasPoint)
                    {
                        min = slotMin;
                        max = slotMax;
                        measuredCell = slotMax - slotMin;
                        hasPoint = true;
                    }
                    else
                    {
                        min = Vector2.Min(min, slotMin);
                        max = Vector2.Max(max, slotMax);
                    }
                }

                if (!hasPoint)
                    continue;

                var measured = max - min;
                if (measured.x <= 0f || measured.y <= 0f)
                    continue;

                size = measured;
                cellSize = measuredCell;
                return true;
            }

            return false;
        }

        private static Vector2 ToSpace(Vector3 worldPoint, RectTransform space)
            => space.InverseTransformPoint(worldPoint);

        private static bool TryGetRect(BaseSlot slot, out RectTransform rect)
        {
            rect = slot?.Transform as RectTransform ?? slot?.GetComponent<RectTransform>();
            if (rect == null)
                return false;

            var size = rect.rect.size;
            return size.x > 0f && size.y > 0f;
        }
    }
}
