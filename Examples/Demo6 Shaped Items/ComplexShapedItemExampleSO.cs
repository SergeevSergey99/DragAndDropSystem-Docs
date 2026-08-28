using System.Collections.Generic;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Shaped item example with a non-rectangular footprint authored as a cell mask
    /// (L / T / cross / etc). The bounding box is <c>Width x Height</c>; each cell in the
    /// row-major mask (index = y * Width + x) toggles whether that cell is occupied.
    /// Like the base type it stays free of inventory/placement system types.
    /// </summary>
    [CreateAssetMenu(fileName = "ComplexShapedItemExampleSO", menuName = "DragAndDrop/Examples/Complex Shaped Item", order = 7)]
    public class ComplexShapedItemExampleSO : ShapedItemExampleSO
    {
        [SerializeField] private bool[] _cells;

        // Stored separately so OnValidate can tell a dimension change from a plain array resize,
        // including changes where Width * Height stays the same (2x3 -> 3x2). Without them a mask
        // that keeps its length is silently reinterpreted under the new width.
        [SerializeField, HideInInspector] private int _maskWidth = 1;
        [SerializeField, HideInInspector] private int _maskHeight = 1;

        public bool GetCell(int x, int y)
        {
            int index = CellIndex(x, y);
            // Unset mask cells default to occupied so a freshly authored item is a full rectangle.
            return _cells == null || index < 0 || index >= _cells.Length || _cells[index];
        }

        public override IReadOnlyList<Vector2Int> GetOccupiedCells()
        {
            var result = new List<Vector2Int>();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (GetCell(x, y))
                        result.Add(new Vector2Int(x, y));
                }
            }

            // An empty mask falls back to the base rectangle so the item is never footprint-less.
            return result.Count > 0 ? result : base.GetOccupiedCells();
        }

        private int CellIndex(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return -1;

            return y * Width + x;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            EnsureMaskSize();
        }

        // Resizes the mask to Width * Height, preserving overlapping cells and defaulting
        // newly exposed cells to occupied (keeps the default shape a full rectangle).
        private void EnsureMaskSize()
        {
            int expected = Width * Height;
            bool hasTrackedDimensions =
                _maskWidth > 0 && _maskHeight > 0 &&
                _cells != null && _maskWidth * _maskHeight == _cells.Length;

            // Masks authored before the tracking fields existed already have a correctly shaped
            // array. Adopt their current dimensions without reinterpreting their contents.
            if (!hasTrackedDimensions && _cells != null && _cells.Length == expected)
            {
                _maskWidth = Width;
                _maskHeight = Height;
                return;
            }

            int previousWidth = hasTrackedDimensions ? _maskWidth : 0;
            int previousHeight = hasTrackedDimensions ? _maskHeight : 0;

            if (previousWidth == Width && previousHeight == Height &&
                _cells != null && _cells.Length == expected)
                return;

            _cells = CellMaskUtility.Resize(_cells, previousWidth, previousHeight, Width, Height);
            _maskWidth = Width;
            _maskHeight = Height;
        }
    }
}
