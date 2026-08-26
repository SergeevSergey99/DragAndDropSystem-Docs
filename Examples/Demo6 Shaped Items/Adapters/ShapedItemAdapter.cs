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

            // Built once. PlacementShape is read on every probe, preview and drop, and building it
            // is not cheap — two cell lists plus ten precomputed rotations — so it must not happen
            // per access. It also does not need to: the footprint only changes when the item is
            // re-authored, which takes effect the next time the binding creates adapters, and the
            // artwork corrections are read live from the item on every draw (see below).
            //
            // Both footprints travel together on one shape, because that is all a topology is given
            // when it resolves covered cells: square inventories read the complex footprint and hex
            // ones read the hex footprint off the very same object.
            _placementShape = item != null
                ? new DualTopologyPlacementShape(
                    new ComplexPlacementShape(item.GetOccupiedCells()),
                    // Passing the definition rather than its current values keeps angle and inset
                    // edits visible immediately, including on placements already holding this shape.
                    new HexPlacementShape(item.GetHexOccupiedCells(), item.HexFootprint))
                : RectPlacementShape.One;
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";
        public IPlacementShape PlacementShape => _placementShape;
    }
}
