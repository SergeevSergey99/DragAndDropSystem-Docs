using System;
using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// How a shaped item looks on a hexagonal grid, authored as a cell mask over a
    /// <c>Columns x Rows</c> staggered sheet (index = row * Columns + column, same row-major order
    /// as the rectangular mask).
    ///
    /// The mask is converted to axial coordinates before it reaches the placement system, so the
    /// sheet's staggering is only an authoring convention: it decides which drawn cells are
    /// neighbours, not where the item may be placed. Pick the staggering the inventory uses and
    /// what you draw is what you get.
    ///
    /// While <see cref="OverrideFootprint"/> is off the item has no hex footprint of its own and
    /// its rectangular size is reused instead.
    /// </summary>
    [Serializable]
    public class HexFootprintDefinition : IPlacementSpriteTransformSource
    {
        [SerializeField, Tooltip("Author an explicit hex footprint. Off reuses the item's rectangular size.")]
        private bool _overrideFootprint;

        [SerializeField, Min(1), Tooltip("Cells across the authoring sheet.")]
        private int _columns = 1;

        [SerializeField, Min(1), Tooltip("Cells down the authoring sheet.")]
        private int _rows = 1;

        [SerializeField, Tooltip("Staggering of the authoring sheet. Row layouts are pointy-top hexes, Column layouts are flat-top.")]
        private HexOffsetLayout _sheetLayout = HexOffsetLayout.OddRow;

        [SerializeField, Range(-180f, 180f), Tooltip("Rotates the item's sprite on a hex grid only. A footprint derived from a square-grid rectangle runs diagonally, so upright artwork needs about 30 degrees to line up with its cells.")]
        private float _spriteAngleOffset;

        [SerializeField, Tooltip("Trims the box the sprite is drawn into, per edge, measured in cells. The box comes from the covered slots' outer edges, which on a hex grid reach past the cells; 0.5 on the left starts the artwork at the middle of the leftmost cell. Negative lets it spill outward.")]
        private PlacementSpriteInsets _spriteInsets;

        [SerializeField] private bool[] _cells;

        // Stored separately so OnValidate can distinguish a dimension change from a plain array
        // resize, including changes where Columns * Rows stays the same (2x3 -> 3x2).
        [SerializeField, HideInInspector] private int _maskColumns = 1;
        [SerializeField, HideInInspector] private int _maskRows = 1;

        public bool OverrideFootprint => _overrideFootprint;
        public int Columns => Mathf.Max(1, _columns);
        public int Rows => Mathf.Max(1, _rows);
        public HexOffsetLayout SheetLayout => _sheetLayout;

        /// <summary>
        /// Extra rotation for the item's artwork in hex inventories, in degrees. Placement is not
        /// affected: this only turns the sprite so it follows the cells the item actually covers.
        /// </summary>
        public float SpriteAngleOffset => _spriteAngleOffset;

        /// <summary>
        /// Per-edge trim of the box the artwork is drawn into, in cells. Placement is not affected.
        /// </summary>
        public PlacementSpriteInsets SpriteInsets => _spriteInsets;

        /// <summary>Both artwork corrections in the form the placement system consumes.</summary>
        public PlacementSpriteTransform SpriteTransform
            => new PlacementSpriteTransform(_spriteAngleOffset, _spriteInsets);

        public bool GetCell(int column, int row)
        {
            int index = CellIndex(column, row);
            // Unset mask cells default to occupied so a freshly authored footprint is the full sheet.
            return _cells == null || index < 0 || index >= _cells.Length || _cells[index];
        }

        /// <summary>Axial cells of the authored mask. Empty when nothing is marked as occupied.</summary>
        public IReadOnlyList<Vector2Int> GetAxialCells()
        {
            var result = new List<Vector2Int>();
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (GetCell(column, row))
                        result.Add(HexCoordinateUtility.ToAxial(new Vector2Int(column, row), _sheetLayout));
                }
            }

            return result;
        }

        /// <summary>
        /// Reads a rectangular footprint as if it had been drawn on this sheet, which is what an
        /// item without an authored hex footprint falls back to.
        /// </summary>
        public IReadOnlyList<Vector2Int> ConvertToAxial(IReadOnlyList<Vector2Int> rectangularCells)
        {
            if (rectangularCells == null || rectangularCells.Count == 0)
                return new[] { Vector2Int.zero };

            var result = new Vector2Int[rectangularCells.Count];
            for (int i = 0; i < rectangularCells.Count; i++)
                result[i] = HexCoordinateUtility.ToAxial(rectangularCells[i], _sheetLayout);

            return result;
        }

        /// <summary>
        /// Resizes the mask to Columns * Rows, preserving overlapping cells and defaulting newly
        /// exposed ones to occupied.
        /// </summary>
        public void EnsureMaskSize()
        {
            _columns = Mathf.Max(1, _columns);
            _rows = Mathf.Max(1, _rows);

            int expected = Columns * Rows;
            bool hasTrackedDimensions =
                _maskColumns > 0 && _maskRows > 0 &&
                _cells != null && _maskColumns * _maskRows == _cells.Length;

            // Assets authored before the tracking fields existed already have a correctly shaped
            // array. Adopt their current dimensions without reinterpreting their contents.
            if (!hasTrackedDimensions && _cells != null && _cells.Length == expected)
            {
                _maskColumns = Columns;
                _maskRows = Rows;
                return;
            }

            int previousColumns = hasTrackedDimensions ? _maskColumns : 0;
            int previousRows = hasTrackedDimensions ? _maskRows : 0;

            if (previousColumns == Columns && previousRows == Rows &&
                _cells != null && _cells.Length == expected)
                return;

            _cells = ResizeMask(_cells, previousColumns, previousRows, Columns, Rows);
            _maskColumns = Columns;
            _maskRows = Rows;
        }

        /// <summary>
        /// Resizes a row-major mask while preserving the cells whose row and column exist in both
        /// dimensions. Newly exposed cells start occupied.
        /// </summary>
        public static bool[] ResizeMask(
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

            if (cells != null && previousColumns > 0 && previousRows > 0)
            {
                for (int row = 0; row < Mathf.Min(rows, previousRows); row++)
                {
                    for (int column = 0; column < Mathf.Min(columns, previousColumns); column++)
                    {
                        int previousIndex = row * previousColumns + column;
                        if (previousIndex < cells.Count)
                            resized[row * columns + column] = cells[previousIndex];
                    }
                }
            }

            return resized;
        }

        private int CellIndex(int column, int row)
        {
            if (column < 0 || column >= Columns || row < 0 || row >= Rows)
                return -1;

            return row * Columns + column;
        }
    }
}
