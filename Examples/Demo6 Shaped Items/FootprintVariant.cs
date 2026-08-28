using System;
using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// What an item knows about one lattice: the cells it covers there, and how its artwork has to be
    /// corrected to sit on them.
    ///
    /// A complex item is a list of these, so every lattice is authored the same way — the square grid
    /// through <see cref="RectFootprintVariant"/>, hexes through <see cref="HexFootprintVariant"/>,
    /// and a lattice of your own through a class you add here. None of them is special-cased anywhere.
    /// </summary>
    [Serializable]
    public abstract class FootprintVariantBase : IPlacementSpriteTransformSource
    {
        /// <summary>
        /// Lattice this describes, matching that topology's
        /// <see cref="IInventoryTopology.ShapeVariantKey"/>.
        ///
        /// Empty means the item's base footprint — what the square grid uses, and what every other
        /// lattice derives from when the item has no variant of its own. An item wants exactly one of
        /// those; the first in the list wins.
        /// </summary>
        public abstract string VariantKey { get; }

        /// <summary>
        /// Cells covered, or null to let the topology derive them from the base footprint. Returning
        /// null is the normal case for a variant that exists only to carry an artwork correction.
        /// </summary>
        public abstract IPlacementShape CreateShape();

        /// <summary>
        /// Artwork correction for that lattice. Read on every draw, so editing an item shows up
        /// immediately — including on items already placed. Presentation only.
        ///
        /// Ignored on the base footprint: the artwork was drawn for the square grid, so there is
        /// nothing to correct there.
        /// </summary>
        public virtual PlacementSpriteTransform SpriteTransform => PlacementSpriteTransform.None;

        public abstract void EnsureMaskSize();
    }

    /// <summary>
    /// The item's footprint on the square grid, authored as a cell mask over a
    /// <c>Columns x Rows</c> sheet (index = row * Columns + column). Unset cells default to occupied,
    /// so a fresh variant is the full rectangle and turning cells off carves out L, T and cross
    /// shapes.
    ///
    /// The hex counterpart is <see cref="HexFootprintVariant"/> and works the same way, down to the
    /// clickable sheet in the inspector; the two differ only in which lattice they describe.
    /// </summary>
    [Serializable]
    public sealed class RectFootprintVariant : FootprintVariantBase
    {
        [SerializeField, Tooltip("Author an explicit footprint here. Off covers the item's own Width x Height.")]
        private bool _authorsFootprint;

        [SerializeField, Min(1), Tooltip("Cells across the authoring sheet.")]
        private int _columns = 1;

        [SerializeField, Min(1), Tooltip("Cells down the authoring sheet.")]
        private int _rows = 1;

        [SerializeField, Range(-180f, 180f), Tooltip("Rotates the item's sprite on a square grid only. Placement is not affected.")]
        private float _spriteAngleOffset;

        [SerializeField, Tooltip("Trims the box the sprite is drawn into, per edge, measured in cells. Negative lets the artwork spill outward. Placement is not affected.")]
        private PlacementSpritePadding _spritePadding;

        [SerializeField] private bool[] _cells;

        // Stored separately so the dimensions can tell a shape change from a plain array resize,
        // including changes where Columns * Rows stays the same (2x3 -> 3x2).
        [SerializeField, HideInInspector] private int _maskColumns = 1;
        [SerializeField, HideInInspector] private int _maskRows = 1;

        public RectFootprintVariant()
        {
        }

        public RectFootprintVariant(int columns, int rows)
        {
            _columns = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _maskColumns = _columns;
            _maskRows = _rows;
        }

        public bool AuthorsFootprint => _authorsFootprint;
        public int Columns => Mathf.Max(1, _columns);
        public int Rows => Mathf.Max(1, _rows);

        /// <summary>Extra rotation for the artwork on a square grid, in degrees. Placement is unaffected.</summary>
        public float SpriteAngleOffset => _spriteAngleOffset;

        /// <summary>Per-edge trim of the box the artwork is drawn into, in cells. Placement is unaffected.</summary>
        public PlacementSpritePadding SpritePadding => _spritePadding;

        public override string VariantKey => RectGridTopology.ShapeVariant;

        public override PlacementSpriteTransform SpriteTransform
            => new PlacementSpriteTransform(_spriteAngleOffset, _spritePadding);

        public bool GetCell(int column, int row)
        {
            int index = CellIndex(column, row);
            // Unset mask cells default to occupied so a freshly authored footprint is the full sheet.
            return _cells == null || index < 0 || index >= _cells.Length || _cells[index];
        }

        /// <summary>Occupied cells of the authored mask. Empty when nothing is marked as occupied.</summary>
        public IReadOnlyList<Vector2Int> GetOccupiedCells()
        {
            var result = new List<Vector2Int>();
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (GetCell(column, row))
                        result.Add(new Vector2Int(column, row));
                }
            }

            return result;
        }

        /// <summary>
        /// The authored footprint, or null when this variant exists only for its artwork corrections
        /// and the item's own <c>Width x Height</c> should be used.
        /// </summary>
        public override IPlacementShape CreateShape()
        {
            if (!_authorsFootprint)
                return null;

            var cells = GetOccupiedCells();
            // An empty mask falls back to the full sheet so the item is never footprint-less.
            return cells.Count > 0
                ? new ComplexPlacementShape(cells)
                : new RectPlacementShape(Columns, Rows);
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
