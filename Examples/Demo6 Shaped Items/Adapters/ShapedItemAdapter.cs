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
            _placementShape = item != null ? BuildPlacementShape(item) : RectPlacementShape.One;
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";
        public IPlacementShape PlacementShape => _placementShape;

        /// <summary>
        /// Built once. PlacementShape is read on every probe, preview and drop, and building it is
        /// not cheap — a cell list plus the precomputed rotations of every variant — so it must not
        /// happen per access. It also does not need to: the footprint only changes when the item is
        /// re-authored, which takes effect the next time the binding creates adapters, and the
        /// artwork corrections are read live from the variant on every draw.
        ///
        /// Every footprint the item knows travels on one shape, because that is all a topology is
        /// given when it resolves covered cells: square inventories read the base footprint and each
        /// other lattice reads its own variant off the very same object.
        /// </summary>
        private static IPlacementShape BuildPlacementShape(ShapedItemExampleSO item)
        {
            var baseShape = new ComplexPlacementShape(item.GetOccupiedCells());
            var variants = item.BuildFootprintVariants();
            return variants == null || variants.Count == 0
                ? baseShape
                : new VariantPlacementShape(baseShape, variants);
        }
    }
}
