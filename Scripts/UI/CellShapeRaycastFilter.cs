using UnityEngine;
using UDND.Core;

namespace UDND.UI
{
    /// <summary>
    /// Restricts pointer hits on a slot to the shape of the cell it draws, instead of the rectangle
    /// its RectTransform occupies.
    ///
    /// Cells that are not rectangles interlock: the bounding box of one hexagon overlaps the cells
    /// above and below it, so without this the corners of a slot's rect steal hover and clicks from
    /// its neighbours. Every non-rectangular lattice has this problem, which is why the shape test is
    /// the only thing a subclass supplies.
    ///
    /// The test is geometric, so it needs nothing from the sprite: no Read/Write texture, no alpha
    /// threshold, and no dependency on how the cell artwork was drawn.
    ///
    /// <b>Usage:</b> put it on the same object and <see cref="RectTransform"/> as the slot's
    /// <see cref="UnityEngine.UI.Graphic"/>. A parent has different bounds and would test the shape
    /// of that parent rather than the individual cell.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public abstract class CellShapeRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
    {
        private RectTransform _rectTransform;

        protected RectTransform RectTransform
            => _rectTransform != null ? _rectTransform : _rectTransform = (RectTransform)transform;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            var rectTransform = RectTransform;
            if (rectTransform == null)
                return true;

            var rect = rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f)
                return true;

            // A point that cannot be projected into this rect is not a hit on this cell.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rectTransform, screenPoint, eventCamera, out var localPoint))
                return false;

            return ContainsLocalPoint(localPoint, rect);
        }

        /// <summary>
        /// Whether the point is inside the drawn cell. Both the point and the rect are in the
        /// RectTransform's local space, so the rect is not necessarily centred on the origin.
        /// </summary>
        protected abstract bool ContainsLocalPoint(Vector2 localPoint, Rect rect);
    }

    /// <summary>
    /// Hit area of a hexagonal slot: the hexagon inscribed in the slot's rect.
    ///
    /// The staggering only says which way the hexagon is turned — pointy-top for row layouts,
    /// flat-top for column ones — so it has to match the grid the slot belongs to, the same way the
    /// layout component's does.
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
