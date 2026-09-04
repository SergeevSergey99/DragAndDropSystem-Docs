using UnityEngine;
using UnityEngine.UI;
using UDND.Core;

namespace UDND.UI
{
    /// <summary>
    /// Default dragged-item visualization
    /// A simple icon that follows the cursor
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DefaultBaseDragVisual : BaseDragVisual
    {
        [Header("Components")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private GameObject _countParent;
        
        [SerializeField] private Text _countText;
#if UDND_TMP
        [SerializeField] private TMPro.TMP_Text _countTextTMP;
#endif

        [Header("Settings")]
        [SerializeField] private bool _showCount = true;
        [SerializeField] private Color _normalColor = Color.white;

        public override void Show(DragEntry entry)
        {
            if (_iconImage == null)
            {
                Hide();
                return;
            }

            var stack = entry.Stack;
            if (stack == null || stack.IsEmpty)
            {
                Hide();
                return;
            }

            _iconImage.sprite = stack.Icon;
            _iconImage.color = _normalColor;
            ApplySpriteTransform(_iconImage.rectTransform, entry);

            if (_showCount && HasCountText)
            {
                if (stack.Count > 1)
                {
                    _countParent.gameObject.SetActive(true);
                    SetCountText(stack.Count.ToString());
                }
                else
                {
                    _countParent.gameObject.SetActive(false);
                }
            }

            gameObject.SetActive(true);
        }

        public override void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>True when at least one counter label (legacy Text or TMP) is assigned.</summary>
        private bool HasCountText
        {
            get
            {
                if (_countText != null)
                    return true;
#if UDND_TMP
                if (_countTextTMP != null)
                    return true;
#endif
                return false;
            }
        }

        /// <summary>Writes the counter value into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetCountText(string value)
        {
            if (_countText != null)
                _countText.text = value;
#if UDND_TMP
            if (_countTextTMP != null)
                _countTextTMP.text = value;
#endif
        }

        /// <summary>
        /// Turns the icon the way the target topology wants it drawn. Only the angle applies here:
        /// this visual draws at a fixed prefab size rather than from the item's cells, so insets
        /// measured in cells have nothing to bite on. Use SourceSizedDragVisual for cell-sized drags.
        /// </summary>
        private static void ApplySpriteTransform(RectTransform iconRect, DragEntry entry)
        {
            var spriteTransform = PlacementShapeUtility.GetSpriteTransform(
                entry.OrientationTopology,
                entry.Shape,
                entry.Orientation);
            iconRect.localEulerAngles = new Vector3(0f, 0f, spriteTransform.AngleDegrees);
        }
    }
}
