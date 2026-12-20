using UnityEngine;
using UDND.Core;

namespace UDND.Examples.Craft
{
    /// <summary>
    /// Adapter for CraftItemSO.
    /// </summary>
    public class CraftItemAdapterAdapter : IItemAdapter
    {
        public readonly CraftItemSO ItemSO;

        public CraftItemAdapterAdapter(CraftItemSO item)
        {
            ItemSO = item;
        }

#if UNITY_6000_3_OR_NEWER
        public string ItemId => ItemSO.GetEntityId().ToString();
#else
        public string ItemId => ItemSO.GetInstanceID().ToString();
#endif
        public Sprite Icon => ItemSO.Icon;
        public string DisplayName => ItemSO.DisplayName;
    }
}