using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
            PlacementShape = item.BuildPlacementShape();
        }

        public string ItemId => item.GetInstanceID().ToString();
        public Sprite Icon => item.Icon;
        public string DisplayName => item.ItemName;

        public IPlacementShape PlacementShape { get; }
    }
}
