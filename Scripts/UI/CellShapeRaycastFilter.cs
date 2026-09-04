using UnityEngine;

namespace UDND.UI
{
    /// <summary>
    /// Restricts pointer hits on a slot to the shape of the cell it draws, instead of the rectangle
    /// its RectTransform occupies. Interlocking cells overlap each other's bounding boxes, so without
    /// this the corners of a slot's rect steal hover and clicks from its neighbours.
    ///
    /// The test is geometric, so it needs nothing from the sprite: no Read/Write texture, no alpha
    /// threshold, no dependency on how the cell artwork was drawn. A subclass supplies the shape.
    ///
    /// Put it on the same object as the slot's <see cref="UnityEngine.UI.Graphic"/>: a parent has
    /// different bounds and would test its shape rather than the cell's.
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

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rectTransform, screenPoint, eventCamera, out var localPoint))
                return false;

            return ContainsLocalPoint(localPoint, rect);
        }

        /// <summary>
        /// Whether the point is inside the drawn cell. Both are in the RectTransform's local space,
        /// so the rect is not necessarily centred on the origin.
        /// </summary>
        protected abstract bool ContainsLocalPoint(Vector2 localPoint, Rect rect);
    }
}
