using UnityEngine;
using UnityEngine.UI;
using UDND.Core;

namespace UDND.UI
{
    /// <summary>
    /// Hexagonal counterpart of Unity's <see cref="GridLayoutGroup"/>: children are placed on a
    /// staggered hex grid, in sibling order, row-major, filling <see cref="Columns"/> cells per row.
    /// Like every other layout group it only positions and sizes RectTransforms — it reads no
    /// inventory, no topology and no slot, and nothing it does depends on what the children are.
    ///
    /// <b>Usage:</b>
    /// <list type="number">
    /// <item>Put it on the container whose children should form the hex grid, in place of a
    /// GridLayoutGroup.</item>
    /// <item>Set Columns and Offset Layout. Driving an inventory's slots means matching the grid
    /// the inventory is configured with: slots take their index from sibling order, so with the
    /// same columns and staggering child <c>i</c> lands on cell <c>i</c> of a
    /// <see cref="HexGridTopology"/>.</item>
    /// <item>Give Cell Size the bounding box of the hex sprite; the layout handles the
    /// three-quarter overlap between neighbouring lines itself.</item>
    /// </list>
    /// </summary>
    [AddComponentMenu("Layout/Hex Grid Layout Group", 153)]
    public class HexGridLayoutGroup : LayoutGroup
    {
        [SerializeField, Tooltip("Bounding box of a single hex cell. For pointy-top hexes width is the flat-to-flat distance, height the corner-to-corner one.")]
        private Vector2 _cellSize = new Vector2(80f, 92f);

        [SerializeField, Tooltip("Extra gap inserted between neighbouring cells.")]
        private Vector2 _spacing = Vector2.zero;

        [SerializeField, Tooltip("Cells per row. Children fill rows left to right, top to bottom.")]
        private int _columns = 6;

        [SerializeField, Tooltip("Which line is shifted by half a cell. Row layouts are pointy-top hexes in staggered rows, Column layouts flat-top hexes in staggered columns.")]
        private HexOffsetLayout _offsetLayout = HexOffsetLayout.OddRow;

        public Vector2 CellSize
        {
            get => _cellSize;
            set => SetProperty(ref _cellSize, value);
        }

        public Vector2 Spacing
        {
            get => _spacing;
            set => SetProperty(ref _spacing, value);
        }

        public int Columns
        {
            get => Mathf.Max(1, _columns);
            set => SetProperty(ref _columns, Mathf.Max(1, value));
        }

        public HexOffsetLayout OffsetLayout
        {
            get => _offsetLayout;
            set => SetProperty(ref _offsetLayout, value);
        }

        /// <summary>Rows the current children fill, given <see cref="Columns"/>.</summary>
        public int Rows => GetRows(rectChildren.Count);

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();

            float width = GetGridSize().x + padding.horizontal;
            SetLayoutInput(width, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            float height = GetGridSize().y + padding.vertical;
            SetLayoutInput(height, 1);
        }

        private void SetLayoutInput(float size, int axis)
        {
#if UDND_UGUI_LAYOUT_MAX_SIZE
            SetLayoutInputForAxis(size, LayoutUtility.DefaultMaxSize, size, -1, axis);
#else
            SetLayoutInputForAxis(size, size, -1, axis);
#endif
        }

        public override void SetLayoutHorizontal() => SetCellsAlongAxis(0);

        public override void SetLayoutVertical() => SetCellsAlongAxis(1);

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            _columns = Mathf.Max(1, _columns);
            _cellSize = new Vector2(Mathf.Max(1f, _cellSize.x), Mathf.Max(1f, _cellSize.y));
            base.OnValidate();
        }
#endif

        // Mirrors GridLayoutGroup: the horizontal pass only sizes the children (both axes are known
        // up front), the vertical pass places them once the final content size is available.
        private void SetCellsAlongAxis(int axis)
        {
            int count = rectChildren.Count;
            if (axis == 0)
            {
                for (int i = 0; i < count; i++)
                {
                    RectTransform child = rectChildren[i];
                    m_Tracker.Add(this, child,
                        DrivenTransformProperties.Anchors |
                        DrivenTransformProperties.AnchoredPosition |
                        DrivenTransformProperties.SizeDelta);

                    child.anchorMin = Vector2.up;
                    child.anchorMax = Vector2.up;
                    child.sizeDelta = _cellSize;
                }

                return;
            }

            if (count == 0)
                return;

            int columns = Columns;
            var step = HexCoordinateUtility.GetCellStep(_offsetLayout, _cellSize, _spacing);
            var gridSize = GetGridSize();
            float startX = GetStartOffset(0, gridSize.x);
            float startY = GetStartOffset(1, gridSize.y);

            for (int i = 0; i < count; i++)
            {
                var cell = new Vector2Int(i % columns, i / columns);
                var position = HexCoordinateUtility.GetCellPosition(cell, _offsetLayout, step);

                SetChildAlongAxis(rectChildren[i], 0, startX + position.x, _cellSize.x);
                SetChildAlongAxis(rectChildren[i], 1, startY + position.y, _cellSize.y);
            }
        }

        private Vector2 GetGridSize()
        {
            int rows = GetRows(rectChildren.Count);
            if (rows == 0)
                return Vector2.zero;

            return HexCoordinateUtility.GetGridSize(_offsetLayout, Columns, rows, _cellSize, _spacing);
        }

        private int GetRows(int count)
            => count > 0 ? Mathf.CeilToInt(count / (float)Columns) : 0;
    }
}
