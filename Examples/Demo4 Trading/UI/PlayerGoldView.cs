using System;
using UDND.Examples.Trading.Data;
using UnityEngine;
using UnityEngine.UI;

namespace UDND.Examples.Trading.UI
{
    public class PlayerGoldView : MonoBehaviour
    {
        [SerializeField, Tooltip("Prefix for displaying money")]
        private string _moneyPrefix = "Gold: ";
        
        [SerializeField, Tooltip("Text for displaying the player's money")]
        private Text _moneyText;
#if UDND_TMP
        [SerializeField, Tooltip("TextMeshPro text for displaying the player's money")]
        private TMPro.TMP_Text _moneyTextTMP;
#endif

        [SerializeField, Tooltip("Suffix for displaying money")]
        private string _moneySuffix = "g";
        
        private void OnEnable()
        {
            UpdateMoneyUI();
            TradingEconomyManager.AutoCreateInstance.PlayerData.OnMoneyChanged += UpdateMoneyUI;
        }

        private void OnDisable()
        {
            if (TradingEconomyManager.IsInstanceExist)
                TradingEconomyManager.Instance.PlayerData.OnMoneyChanged -= UpdateMoneyUI;
        }

        private void UpdateMoneyUI()
        {
            SetMoneyText($"{_moneyPrefix}{TradingEconomyManager.AutoCreateInstance.PlayerData.Money}{_moneySuffix}");
        }

        /// <summary>Writes the money value into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetMoneyText(string value)
        {
            if (_moneyText != null)
                _moneyText.text = value;
#if UDND_TMP
            if (_moneyTextTMP != null)
                _moneyTextTMP.text = value;
#endif
        }
    }
}