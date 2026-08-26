using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;

        private IPlacementShape _placementShape;
        private int _shapeVersion = -1;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";

        /// <summary>
        /// Built once and rebuilt only when the item's authored data changes. This is read on every
        /// probe, preview and drop, and building it is not cheap — two cell lists plus ten
        /// precomputed rotations — so rebuilding per access would allocate through every hover.
        /// The artwork corrections do not need the rebuild at all: the hex footprint reads them from
        /// the item on each draw, so angle and inset edits show up immediately either way.
        /// </summary>
        public IPlacementShape PlacementShape
        {
            get
            {
                if (item == null)
                    return RectPlacementShape.One;

                if (_placementShape == null || _shapeVersion != item.AuthoringVersion)
                {
                    // Both footprints travel together on the shape, because that is all a topology
                    // is given when it resolves covered cells. Square inventories read the complex
                    // footprint and hex ones read the hex footprint off the very same object.
                    _placementShape = new DualTopologyPlacementShape(
                        new ComplexPlacementShape(item.GetOccupiedCells()),
                        new HexPlacementShape(item.GetHexOccupiedCells(), item.HexFootprint));
                    _shapeVersion = item.AuthoringVersion;
                }

                return _placementShape;
            }
        }
    }
}
