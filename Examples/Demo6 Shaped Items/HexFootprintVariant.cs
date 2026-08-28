using System;
using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// What a shaped item looks like on a hexagonal grid.
    ///
    /// Two independent things live here, and an item may want either on its own:
    ///
    /// <list type="bullet">
    /// <item>an explicit footprint, authored as a cell mask over a <c>Columns x Rows</c> staggered
    /// sheet (index = row * Columns + column, the same row-major order as the rectangular mask);</item>
    /// <item>artwork corrections — a turn and a per-edge trim — for a sprite that was not drawn for
    /// the cells the item ends up on.</item>
    /// </list>
    ///
    /// While <see cref="AuthorsFootprint"/> is off the item covers whatever the inventory derives
    /// from its rectangular size, read through <i>that inventory's</i> staggering. The sheet layout
    /// below only decides which drawn cells are neighbours while authoring an explicit mask; it is
    /// not something the item carries into inventories.
    /// </summary>
    [Serializable]
    public sealed class HexFootprintVariant : FootprintVariantBase
    {
        [SerializeField, Tooltip("Author an explicit hex footprint. Off covers whatever the inventory derives from the item's rectangular size.")]
        private bool _authorsFootprint;

        [SerializeField, Min(1), Tooltip("Cells across the authoring sheet.")]
        private int _columns = 1;

        [SerializeField, Min(1), Tooltip("Cells down the authoring sheet.")]
        private int _rows = 1;

        [SerializeField, Tooltip("Staggering of the authoring sheet, which decides which drawn cells are neighbours. Row layouts are pointy-top hexes, Column layouts are flat-top.")]
        private HexOffsetLayout _sheetLayout = HexOffsetLayout.OddRow;

        [SerializeField, Range(-180f, 180f), Tooltip("Rotates the item's sprite on a hex grid only. A footprint derived from a square-grid rectangle runs diagonally, so upright artwork needs about 30 degrees to line up with its cells.")]
        private float _spriteAngleOffset;

        [SerializeField, Tooltip("Trims the box the sprite is drawn into, per edge, measured in cells. The box comes from the covered slots' outer edges, which on a hex grid reach past the cells; 0.5 on the left starts the artwork at the middle of the leftmost cell. Negative lets it spill outward.")]
        private PlacementSpritePadding _spritePadding;

        [SerializeField] private bool[] _cells;

        // Stored separately so OnValidate can distinguish a dimension change from a plain array
        // resize, including changes where Columns * Rows stays the same (2x3 -> 3x2).
        [SerializeField, HideInInspector] private int _maskColumns = 1;
        [SerializeField, HideInInspector] private int _maskRows = 1;

        public override string VariantKey => HexGridTopology.ShapeVariant;

        public bool AuthorsFootprint => _authorsFootprint;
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
        public PlacementSpritePadding SpritePadding => _spritePadding;

        public override PlacementSpriteTransform SpriteTransform
            => new PlacementSpriteTransform(_spriteAngleOffset, _spritePadding);

        /// <summary>
        /// The authored footprint, or null when this variant exists only for its artwork corrections
        /// and the inventory should derive the cells itself.
        /// </summary>
        public override IPlacementShape CreateShape()
        {
            if (!_authorsFootprint)
                return null;

            var axialCells = GetAxialCells();
            return axialCells.Count > 0 ? new HexPlacementShape(axialCells) : null;
        }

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
        /// Resizes the mask to Columns * Rows, preserving overlapping cells and defaulting newly
        /// exposed ones to occupied.
        /// </summary>
        public override void EnsureMaskSize()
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

            _cells = CellMaskUtility.Resize(_cells, previousColumns, previousRows, Columns, Rows);
            _maskColumns = Columns;
            _maskRows = Rows;
        }


        private int CellIndex(int column, int row)
        {
            if (column < 0 || column >= Columns || row < 0 || row >= Rows)
                return -1;

            return row * Columns + column;
        }
    }
}
