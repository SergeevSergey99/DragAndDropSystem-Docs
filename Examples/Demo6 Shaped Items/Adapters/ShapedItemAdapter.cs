using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;

        private IPlacementShape _placementShape;
        private int _builtRevision = -1;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";

        /// <summary>
        /// Built once and rebuilt only when the item's authored footprint moves.
        ///
        /// This is read on every probe, preview and drop, and building it is not cheap — a cell list
        /// plus the precomputed rotations of every variant — so rebuilding per access would allocate
        /// through every hover. Comparing one revision does not.
        ///
        /// The artwork corrections need none of this: each variant hands itself to the shape as the
        /// correction source, so angle and padding edits show up on the next draw either way. Only
        /// the cells covered require the rebuild.
        ///
        /// Which footprints exist is the item's business, not the adapter's: a plain rectangle and a
        /// per-lattice list answer the same call.
        /// </summary>
        public IPlacementShape PlacementShape
        {
            get
            {
                if (item == null)
                    return RectPlacementShape.One;

                if (_placementShape == null || _builtRevision != item.AuthoringRevision)
                {
                    _placementShape = item.BuildPlacementShape();
                    _builtRevision = item.AuthoringRevision;
                }

                return _placementShape;
            }
        }

    }
}
