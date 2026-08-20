using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UDND.Examples.Containers.UI
{
    public class ContainerUIController : MonoBehaviour
    {
        [FormerlySerializedAs("_openedContainerBinding")] [SerializeField] private ContainerInventoryDataBinding containerBinding;
        [SerializeField] private GameObject _containerPanel;
        
        [SerializeField] private Text _titleText;
#if UDND_TMP
        [SerializeField] private TMPro.TMP_Text _titleTextTMP;
#endif
        
        [SerializeField] private string _emptyTitle = "Open Container";

        private ContainerItemInstance _currentContainer;
        
        private void OnEnable()
        {
            Events.OnOpenClick += OpenContainer;
            Events.OnContainerContentChanged += HandleContainerContentChanged;
        }

        private void OnDisable()
        {
            Events.OnOpenClick -= OpenContainer;
            Events.OnContainerContentChanged -= HandleContainerContentChanged;
        }

        void OpenContainer(ContainerItemInstance container)
        {
            if (container == null || ReferenceEquals(_currentContainer, container))
                return;

            _currentContainer = container;
            containerBinding.SetContainer(_currentContainer);
            _containerPanel.SetActive(true);

            UpdateLabels();
        }

        public void CloseCurrentContainer()
        {
            _currentContainer = null;
            _containerPanel.SetActive(false);
        }

        private void HandleContainerContentChanged(ContainerItemInstance container)
        {
            if (_currentContainer != null && ReferenceEquals(_currentContainer, container))
                containerBinding.SetContainer(_currentContainer);
        }

        private void UpdateLabels()
        {
            if (_currentContainer != null)
                SetTitleText(_currentContainer.GetItem().DisplayName);
            else
                SetTitleText(_emptyTitle);
        }

        /// <summary>Writes the title into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetTitleText(string value)
        {
            if (_titleText != null)
                _titleText.text = value;
#if UDND_TMP
            if (_titleTextTMP != null)
                _titleTextTMP.text = value;
#endif
        }
    }
}
