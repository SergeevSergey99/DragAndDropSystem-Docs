using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// An item that covers a plain rectangle. Most items are this, and a size is the whole story:
    /// a hex inventory derives its own footprint from it, read through its own staggering, so there
    /// is nothing to author per lattice.
    /// </summary>
    [CreateAssetMenu(fileName = "RectShapedItemExampleSO", menuName = "DragAndDrop/Examples/Shaped Item", order = 6)]
    public class RectShapedItemExampleSO : ShapedItemExampleSO
    {
        [SerializeField, Min(1)] private int _width = 1;
        [SerializeField, Min(1)] private int _height = 1;

        public int Width => Mathf.Max(1, _width);
        public int Height => Mathf.Max(1, _height);
    }
}
