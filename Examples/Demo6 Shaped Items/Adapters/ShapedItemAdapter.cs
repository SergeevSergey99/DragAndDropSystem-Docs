using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;
        private readonly IPlacementShape _placementShape;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
            // Both footprints travel together on the shape, because that is all a topology is given
            // when it resolves covered cells. The square inventories read the complex footprint and
            // the hex ones read the hex footprint off the very same object.
            _placementShape = item != null
                ? new DualTopologyPlacementShape(
                    new ComplexPlacementShape(item.GetOccupiedCells()),
                    new HexPlacementShape(
                        item.GetHexOccupiedCells(),
                        item.HexFootprint.SpriteAngleOffset))
                : RectPlacementShape.One;
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";
        public IPlacementShape PlacementShape => _placementShape;
    }
}
