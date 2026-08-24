using UnityEngine;
using UnityEngine.UI;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Restricts a hex slot's pointer hit area to the visible hexagon.
    ///
    /// Hex cells interlock, so the rectangular bounds of one slot overlap the cells above and below
    /// it; without this the corners of a slot's rect steal hover and clicks from its neighbours.
    /// <see cref="Image.alphaHitTestMinimumThreshold"/> solves that, but uGUI does not serialize it,
    /// so it has to be applied from code every time the object loads.
    ///
    /// The sprite's texture must have Read/Write enabled, otherwise Unity throws when hit-testing.
    /// </summary>
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class HexSlotAlphaHitArea : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f), Tooltip("Minimum sprite alpha that still counts as a hit.")]
        private float _threshold = 0.5f;

        private void OnEnable() => Apply();

#if UNITY_EDITOR
        private void OnValidate() => Apply();
#endif

        private void Apply()
        {
            var image = GetComponent<Image>();
            if (image == null || image.sprite == null)
                return;

            image.alphaHitTestMinimumThreshold = _threshold;
        }
    }
}
