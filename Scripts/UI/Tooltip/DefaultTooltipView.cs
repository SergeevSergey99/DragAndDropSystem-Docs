using System;
using UnityEngine;
using UnityEngine.UI;
using UDND.Core;
using UDND.Tools;
using UDND.Tools.Inspector;

namespace UDND.UI
{
    /// <summary>
    /// Default item tooltip visualization.
    /// Simple card with a name, description, and icon.
    /// Custom visualizations can be created by implementing ITooltipView.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DefaultTooltipView : FadeTooltipView
    {
        [Header("UI Elements")]
        [SerializeField, Tooltip("Item name text")] 
        private Text _itemNameText;
#if UDND_TMP
        [SerializeField, Tooltip("Item name text (TextMeshPro)")]
        private TMPro.TMP_Text _itemNameTextTMP;
#endif

        [SerializeField, Tooltip("Item description text")]
        private Text _itemDescriptionText;
#if UDND_TMP
        [SerializeField, Tooltip("Item description text (TextMeshPro)")]
        private TMPro.TMP_Text _itemDescriptionTextTMP;
#endif

        [SerializeField, Tooltip("Item icon")]
        private Image _itemIcon;

        /// <summary>
        /// Fill tooltip content
        /// </summary>
        protected override void SetContent(IItemAdapter itemAdapter)
        {
            if (_itemIcon != null)
                _itemIcon.sprite = itemAdapter.Icon;
            
            SetItemNameText(itemAdapter.DisplayName);
            
            SetItemDescriptionText(itemAdapter is IDescribable describableItem
                ? describableItem.Description
                : string.Empty);
        }

        /// <summary>Writes the item name into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetItemNameText(string value)
        {
            if (_itemNameText != null)
                _itemNameText.text = value;
#if UDND_TMP
            if (_itemNameTextTMP != null)
                _itemNameTextTMP.text = value;
#endif
        }

        /// <summary>Writes the item description into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetItemDescriptionText(string value)
        {
            if (_itemDescriptionText != null)
                _itemDescriptionText.text = value;
#if UDND_TMP
            if (_itemDescriptionTextTMP != null)
                _itemDescriptionTextTMP.text = value;
#endif
        }
    }
}
