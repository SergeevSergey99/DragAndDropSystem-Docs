using UnityEngine;
using UDND.Core;

namespace UDND.UI
{
    /// <summary>
    /// Hit area of a hexagonal slot: the hexagon inscribed in the slot's rect.
    ///
    /// The staggering only decides which way the hexagon is turned — pointy-top for row layouts,
    /// flat-top for column ones — so it has to match the grid the slot belongs to, like the layout
    /// component's does.
    /// </summary>
    [AddComponentMenu("UI/Hex Cell Raycast Filter", 154)]
    public sealed class HexCellRaycastFilter : CellShapeRaycastFilter
    {
        [SerializeField, Tooltip("Which line is shifted by half a cell in the grid this slot belongs to. Row layouts are pointy-top hexes, Column layouts flat-top.")]
        private HexOffsetLayout _offsetLayout = HexOffsetLayout.OddRow;

        public HexOffsetLayout OffsetLayout
        {
            get => _offsetLayout;
            set => _offsetLayout = value;
        }

        protected override bool ContainsLocalPoint(Vector2 localPoint, Rect rect)
            => HexCoordinateUtility.ContainsPoint(rect, _offsetLayout, localPoint);
    }
}
