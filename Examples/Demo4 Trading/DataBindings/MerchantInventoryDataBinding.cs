using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UDND.Core;
using UDND.DataBinding;
using UDND.Examples.Trading.Data;
using UDND.Inventories;
using UDND.Rules;
using UDND.Tools.Inspector;

namespace UDND.Examples.Trading
{
    /// <summary>
    /// DataBinding for a merchant inventory in the trading system.
    /// Uses ListInventoryDataBinding for automatic synchronization of the item list.
    /// Conversion is delegated to a separate inventory-side converter.
    /// </summary>
    public class MerchantInventoryDataBinding : ListInventoryDataBinding<TradableItemSO, TradableSoAdapter>,
        IMerchantInventory,
        ITransferDomainHandler
    {
        [FoldoutGroup("Merchant Settings")]
        [SerializeField, Tooltip("Merchant ID (must match the ID in TradingEconomyManager)")]
        private string _merchantId;

        [FoldoutGroup("UI References")] [SerializeField, Tooltip("Text for displaying the merchant's name")]
        private Text _merchantNameText;
#if UDND_TMP
        [FoldoutGroup("UI References")] [SerializeField, Tooltip("TextMeshPro text for displaying the merchant's name")]
        private TMPro.TMP_Text _merchantNameTextTMP;
#endif

        [FoldoutGroup("UI References")] [SerializeField, Tooltip("Text for displaying the merchant's money")]
        private Text _moneyText;
#if UDND_TMP
        [FoldoutGroup("UI References")] [SerializeField, Tooltip("TextMeshPro text for displaying the merchant's money")]
        private TMPro.TMP_Text _moneyTextTMP;
#endif

        [FoldoutGroup("Settings")] [SerializeField, Tooltip("Prefix for displaying money (e.g. 'Gold: ')")]
        private string _moneyPrefix = "Gold: ";

        [FoldoutGroup("Settings")] [SerializeField, Tooltip("Suffix for displaying money (e.g. 'g')")]
        private string _moneySuffix = "g";

        private MerchantData _merchantData;
        private MerchantData MerchantData => _merchantData ??= TradingEconomyManager.AutoCreateInstance.GetMerchant(_merchantId);

        protected override IItemAdapterConverter CreateItemConverter() => new MerchantItemAdapterConverter();

        // --- ListInventoryDataBinding primitives ---

        protected override IReadOnlyList<TradableItemSO> GetItems() => MerchantData?.Inventory;
        protected override TradableSoAdapter CreateAdapter(TradableItemSO item) => new(item);

        // --- Rules ---
        protected override RuleResult CanStartDrag(DragContext context, DragEntry entry) => RuleResult.Success();
        protected override RuleResult CanDrop(DragContext context, DragEntry entry) => TradingHelper.ValidateMerchantDrop(entry);

        protected override void AddToData(TradableSoAdapter adapter) => MerchantData.AddItem(adapter.Item);
        protected override void RemoveFromData(TradableSoAdapter adapter) => MerchantData.TryRemoveItem(adapter.Item);

        public RuleResult CanStartTransfer(DragContext context, IInventory targetInventory) => RuleResult.Success();

        public RuleResult CanCommitTransfer(TransferDomainContext context) => TradingHelper.ValidateMerchantTransfer(context, MerchantData);

        public void OnTransferSucceeded(TransferDomainContext context) => TradingHelper.ApplyMerchantTransferEffects(context, MerchantData);

        // --- Lifecycle ---

        protected override void OnEnable()
        {
            base.OnEnable();

            if (MerchantData != null)
            {
                MerchantData.OnMoneyChanged += UpdateMoneyUI;
                SetMerchantNameText(MerchantData.DisplayName);
            }

            UpdateMoneyUI();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (MerchantData != null)
            {
                MerchantData.OnMoneyChanged -= UpdateMoneyUI;
            }
        }

        protected override void OnReloadUI()
        {
            base.OnReloadUI();
            UpdateMoneyUI();
        }

        private void UpdateMoneyUI()
        {
            if (MerchantData == null)
                return;

            SetMoneyText($"{_moneyPrefix}{MerchantData.Money}{_moneySuffix}");
        }

        /// <summary>Writes the merchant name into the legacy Text and the TMP label, whichever is assigned.</summary>
        private void SetMerchantNameText(string value)
        {
            if (_merchantNameText != null)
                _merchantNameText.text = value;
#if UDND_TMP
            if (_merchantNameTextTMP != null)
                _merchantNameTextTMP.text = value;
#endif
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