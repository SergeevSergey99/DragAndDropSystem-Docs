using UnityEngine;
using UnityEngine.UI;
using UDND.Core;
using UDND.Inventories;

namespace UDND.UI
{
    /// <summary>
    /// Hexagonal counterpart of Unity's <see cref="GridLayoutGroup"/>: children are placed on a
    /// staggered hex grid, in sibling order, row-major. Because inventory slots take their index
    /// from sibling order, child <c>i</c> lands on cell <c>i</c> of a
    /// <see cref="HexGridTopology"/> with the same columns, rows and staggering.
    ///
    /// <b>Usage:</b>
    /// <list type="number">
    /// <item>Put it on the inventory's slot container, in place of a GridLayoutGroup.</item>
    /// <item>Assign the inventory (or leave it empty and let it find one on a parent) so columns,
    /// rows and staggering follow the inventory's hex placement settings.</item>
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

        [SerializeField, Tooltip("Inventory whose hex placement settings drive this layout. Empty searches this GameObject and its parents.")]
        private BaseInventory _inventory;

        [SerializeField, Tooltip("Columns used when no hex inventory drives the layout.")]
        private int _columns = 6;

        [SerializeField, Tooltip("Staggering used when no hex inventory drives the layout.")]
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
            get => ResolveColumns();
            set => SetProperty(ref _columns, Mathf.Max(1, value));
        }

        public HexOffsetLayout OffsetLayout
        {
            get => ResolveOffsetLayout();
            set => SetProperty(ref _offsetLayout, value);
        }

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();

            float width = GetGridSize().x + padding.horizontal;
            SetLayoutInputForAxis(width, width, -1, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            float height = GetGridSize().y + padding.vertical;
            SetLayoutInputForAxis(height, height, -1, 1);
        }

        public override void SetLayoutHorizontal() => SetCellsAlongAxis(0);

        public override void SetLayoutVertical() => SetCellsAlongAxis(1);

        protected override void OnEnable()
        {
            base.OnEnable();
            ResolveInventory();
        }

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

            var offsetLayout = ResolveOffsetLayout();
            int columns = Mathf.Max(1, ResolveColumns());
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)columns));

            var step = HexCoordinateUtility.GetCellStep(offsetLayout, _cellSize, _spacing);
            var gridSize = HexCoordinateUtility.GetGridSize(offsetLayout, columns, rows, _cellSize, _spacing);
            float startX = GetStartOffset(0, gridSize.x);
            float startY = GetStartOffset(1, gridSize.y);

            for (int i = 0; i < count; i++)
            {
                var cell = new Vector2Int(i % columns, i / columns);
                var position = HexCoordinateUtility.GetCellPosition(cell, offsetLayout, step);

                SetChildAlongAxis(rectChildren[i], 0, startX + position.x, _cellSize.x);
                SetChildAlongAxis(rectChildren[i], 1, startY + position.y, _cellSize.y);
            }
        }

        private Vector2 GetGridSize()
        {
            int count = rectChildren.Count;
            int columns = Mathf.Max(1, ResolveColumns());
            int rows = count > 0 ? Mathf.CeilToInt(count / (float)columns) : 1;
            return HexCoordinateUtility.GetGridSize(ResolveOffsetLayout(), columns, rows, _cellSize, _spacing);
        }

        // The inventory owns the authoritative grid: taking columns and staggering from its
        // topology is what keeps slot index i and hex cell i the same cell.
        private bool TryGetInventoryTopology(out HexGridTopology topology)
        {
            topology = default;
            var inventory = ResolveInventory();
            if (inventory is not UniversalInventory universalInventory ||
                !universalInventory.UsesHexGridTopology)
            {
                return false;
            }

            topology = new HexGridTopology(
                universalInventory.GridDimensions,
                universalInventory.HexOffsetLayout);
            return true;
        }

        private BaseInventory ResolveInventory()
        {
            if (_inventory == null)
                _inventory = GetComponentInParent<BaseInventory>();

            return _inventory;
        }

        private int ResolveColumns()
            => TryGetInventoryTopology(out var topology) ? topology.Columns : Mathf.Max(1, _columns);

        private HexOffsetLayout ResolveOffsetLayout()
            => TryGetInventoryTopology(out var topology) ? topology.Layout : _offsetLayout;
    }
}
