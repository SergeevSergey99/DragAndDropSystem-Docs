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
        }

        public string ItemId => item != null ? item.GetInstanceID().ToString() : "missing-shaped-item";
        public Sprite Icon => item != null ? item.Icon : null;
        public string DisplayName => item != null ? item.ItemName : "Missing shaped item";
        public IPlacementShape PlacementShape
        {
            get
            {
                if (item == null)
                    return RectPlacementShape.One;

                // Resolve from the ScriptableObject at the JIT call site. Placement shapes are
                // immutable snapshots, so an already committed placement stays stable while the
                // next drag/probe/drop sees the current authoring values immediately.
                return new DualTopologyPlacementShape(
                    new ComplexPlacementShape(item.GetOccupiedCells()),
                    new HexPlacementShape(
                        item.GetHexOccupiedCells(),
                        item.HexFootprint.SpriteTransform));
            }
        }
    }
}
