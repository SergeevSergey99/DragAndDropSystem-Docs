using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider, IHexPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;
        private readonly IPlacementShape _placementShape;
        private readonly IPlacementShape _hexShape;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
            _placementShape = item != null
                ? new ComplexPlacementShape(item.GetOccupiedCells())
                : RectPlacementShape.One;
            // Both footprints are built up front so the same adapter can be dropped into a square
            // or a hex inventory; the target topology picks the one it needs.
            _hexShape = item != null
                ? new HexPlacementShape(item.GetHexOccupiedCells())
                : HexPlacementShape.One;
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";
        public IPlacementShape PlacementShape => _placementShape;
        public IPlacementShape HexShape => _hexShape;
    }
}
