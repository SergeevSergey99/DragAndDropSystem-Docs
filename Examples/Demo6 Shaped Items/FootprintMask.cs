using System;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// An item's footprint drawn as a mask over a <c>Columns x Rows</c> sheet, plus how its artwork
    /// should be corrected to sit on those cells.
    ///
    /// Data only: it stores what was authored and answers questions about it. Turning any of this
    /// into a placement shape is the adapter's job.
    /// </summary>
    [Serializable]
    public abstract class FootprintMask
    {
        [SerializeField, Min(1), Tooltip("Cells across the sheet.")]
        private int _columns = 1;

        [SerializeField, Min(1), Tooltip("Cells down the sheet.")]
        private int _rows = 1;

        [SerializeField, Range(-180f, 180f), Tooltip("Turns the item's artwork. Does not move the cells it covers.")]
        private float _spriteAngle;

        [SerializeField, Tooltip("Trims the box the artwork is drawn into, per edge, in cells. Negative lets it spill outward. Does not move the cells it covers.")]
        private PlacementSpritePadding _spritePadding;

        [SerializeField, HideInInspector] private bool[] _cells;

        public int Columns => Mathf.Max(1, _columns);
        public int Rows => Mathf.Max(1, _rows);
        public float SpriteAngle => _spriteAngle;
        public PlacementSpritePadding SpritePadding => _spritePadding;

        /// <summary>
        /// Whether the cell is covered. Cells outside the sheet are not; unset ones are, so a fresh
        /// mask is the full rectangle and authoring means switching cells off.
        /// </summary>
        public bool IsOccupied(int column, int row)
        {
            if (column < 0 || column >= Columns || row < 0 || row >= Rows)
                return false;

            int index = row * Columns + column;
            return _cells == null || index >= _cells.Length || _cells[index];
        }
    }

    /// <summary>Footprint on a square grid: the cells are read as they are drawn.</summary>
    [Serializable]
    public sealed class SquareFootprintMask : FootprintMask
    {
    }

    /// <summary>
    /// Footprint on a hex grid. The staggering says which drawn cells are neighbours, which is what
    /// the adapter reads the sheet through when it converts to the axial coordinates hex placement
    /// uses.
    /// </summary>
    [Serializable]
    public sealed class HexFootprintMask : FootprintMask
    {
        [SerializeField, Tooltip("Staggering of the sheet. Row layouts are pointy-top hexes, Column layouts are flat-top.")]
        private HexOffsetLayout _sheetLayout = HexOffsetLayout.OddRow;

        public HexOffsetLayout SheetLayout => _sheetLayout;
    }
}
