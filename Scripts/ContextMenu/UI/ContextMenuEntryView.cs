using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UDND.Interaction;

namespace UDND.ContextMenu.UI
{
    public class ContextMenuEntryView : MonoBehaviour
    {
        [SerializeField] private Text label;
#if UDND_TMP
        [SerializeField] private TMPro.TMP_Text labelTMP;
#endif
        [SerializeField] private Button _button;
        
        public Selectable Selectable => _button;
        
        public void Setup(IContextMenuEntry entry, ContextMenuContext ctx)
        {
            SetLabelText(entry.GetLabel(ctx));
            _button.interactable = entry.IsEnabled(ctx);
            
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => Click(entry, ctx));
        }

        /// <summary>Writes the entry label into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetLabelText(string value)
        {
            if (label != null)
                label.text = value;
#if UDND_TMP
            if (labelTMP != null)
                labelTMP.text = value;
#endif
        }

        void Click(IContextMenuEntry entry, ContextMenuContext ctx)
        {
            entry.Execute(ctx);

            if (ContextMenuManager.IsInstanceExist)
                ContextMenuManager.AutoCreateInstance.Hide();

            if (InputModalityTracker.CurrentModality == InputModalityTracker.InputModality.Mouse)
            {
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void OnDisable()
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}