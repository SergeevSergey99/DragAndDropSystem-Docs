using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UDND.Core;

namespace UDND.UI
{
    /// <summary>
    /// Example of a custom visual with animation and effects
    /// Demonstrates how the default visual can be overridden
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class FancyBaseDragVisual : BaseDragVisual
    {
        [Header("Components")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private GameObject _countParent;
        [SerializeField] private Text _countText;
#if UDND_TMP
        [SerializeField] private TMPro.TMP_Text _countTextTMP;
#endif
        [SerializeField] private GameObject _rotatingObject;
        [SerializeField] private Image _glowEffect;

        [Header("Animation")]
        [SerializeField] private float _bobSpeed = 5f;
        [SerializeField] private float _bobAmount = 8f;
        [SerializeField] private float _rotationSpeed = 50f;

        [Header("Colors")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _glowColor = new Color(1f, 1f, 0f, 0.5f);

        private Vector3 _basePosition;
        private float _bobTimer;
        private float _orientationAngle;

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

            // Only the angle applies here, feeding the sway animation below: this visual draws at a
            // fixed prefab size, so insets measured in cells have nothing to bite on.
            _orientationAngle = PlacementShapeUtility
                .GetSpriteTransform(entry.OrientationTopology, entry.Shape, entry.Orientation)
                .AngleDegrees;

            if (_glowEffect != null)
            {
                _glowEffect.color = _glowColor;
            }

            if (_countParent != null)
            {
                if (entry.Stack.Count > 1)
                {
                    _countParent.SetActive(true);
                    SetCountText(entry.Stack.Count.ToString());
                }
                else
                {
                    _countParent.SetActive(false);
                }
            }

            _bobTimer = 0f;
            gameObject.SetActive(true);
        }

        public override void Hide()
        {
            gameObject.SetActive(false);
        }

        public override void UpdatePosition(Vector3 position)
        {
            if (_rectTransform == null)
                return;

            _basePosition = position;

            // Sway animation
            float bobOffset = Mathf.Sin(_bobTimer * _bobSpeed) * _bobAmount;
            _rectTransform.position = _basePosition + Vector3.up * bobOffset;

            // Rotation
            if (_rotatingObject != null)
            {
                _rotatingObject.transform.rotation = Quaternion.Euler(0, 0, _orientationAngle + Mathf.Sin(_bobTimer) * _rotationSpeed);
            }

            // Glow pulse
            if (_glowEffect != null)
            {
                float glowAlpha = 0.3f + Mathf.Sin(_bobTimer * 3f) * 0.2f;
                var color = _glowColor;
                color.a = glowAlpha;
                _glowEffect.color = color;
            }

            _bobTimer += Time.deltaTime;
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
    }
}
