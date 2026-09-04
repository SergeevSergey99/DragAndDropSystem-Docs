using UnityEngine;
using UnityEngine.UI;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Restricts a hex slot's pointer hit area to the opaque part of its sprite.
    ///
    /// Hex cells interlock, so the rectangular bounds of one slot overlap the cells above and below
    /// it; without a hit area of some kind the corners of a slot's rect steal hover and clicks from
    /// its neighbours. <see cref="Image.alphaHitTestMinimumThreshold"/> solves that, but uGUI does
    /// not serialize it, so it has to be applied from code every time the object loads.
    ///
    /// <b>Prefer <see cref="UDND.UI.HexCellRaycastFilter"/></b>, which tests the hexagon
    /// geometrically: it costs no extra memory and works with any sprite. This one reads the
    /// artwork's alpha instead, which is what you want when the visible cell is not a regular
    /// hexagon — but it requires Read/Write on the texture (Unity throws when hit-testing without
    /// it, and the texture then also lives uncompressed in memory) and is unreliable for sprites
    /// packed into an atlas with tight packing.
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
