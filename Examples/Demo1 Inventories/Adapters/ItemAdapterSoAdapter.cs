using System;
using UDND.Examples.General;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.General
{
    /// <summary>
    /// Adapter for ItemSO to work with the new system
    /// Allows existing ScriptableObjects to be used without modification
    /// </summary>
    public class ItemAdapterSoAdapter : IItemAdapter
    {
        public readonly ItemExampleSO item;

        public ItemAdapterSoAdapter(ItemExampleSO item)
        {
            this.item = item;
        }

#if UNITY_6000_3_OR_NEWER
        public string ItemId => item.GetEntityId().ToString();
#else
        public string ItemId => item.GetInstanceID().ToString();
#endif
        public Sprite Icon => item.Icon;
        public string DisplayName => item.ItemName;
    }
}