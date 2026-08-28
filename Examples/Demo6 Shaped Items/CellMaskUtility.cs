using System.Collections.Generic;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Resizing for the row-major occupied-cell masks item footprints are authored as.
    ///
    /// Shared by the rectangular and the hexagonal footprints on purpose: they had a copy each, and
    /// only one of them had been taught that a mask can change shape without changing length.
    /// </summary>
    public static class CellMaskUtility
    {
        /// <summary>
        /// Resizes a row-major mask while preserving the cells whose row and column exist in both
        /// dimensions. Newly exposed cells start occupied, which keeps the default footprint a full
        /// rectangle.
        ///
        /// The previous dimensions are passed in rather than inferred from the array's length: 2x3
        /// and 3x2 are both six cells, so a length alone cannot say which row a cell was on. Pass
        /// zero for either when they are unknown, and the old contents are dropped rather than
        /// silently reinterpreted under the new width.
        /// </summary>
        public static bool[] Resize(
            IReadOnlyList<bool> cells,
            int previousColumns,
            int previousRows,
            int columns,
            int rows)
        {
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            previousColumns = Mathf.Max(0, previousColumns);
            previousRows = Mathf.Max(0, previousRows);

            var resized = new bool[columns * rows];
            for (int i = 0; i < resized.Length; i++)
                resized[i] = true;

            if (cells == null || previousColumns <= 0 || previousRows <= 0)
                return resized;

            for (int row = 0; row < Mathf.Min(rows, previousRows); row++)
            {
                for (int column = 0; column < Mathf.Min(columns, previousColumns); column++)
                {
                    int previousIndex = row * previousColumns + column;
                    if (previousIndex < cells.Count)
                        resized[row * columns + column] = cells[previousIndex];
                }
            }

            return resized;
        }
    }
}
