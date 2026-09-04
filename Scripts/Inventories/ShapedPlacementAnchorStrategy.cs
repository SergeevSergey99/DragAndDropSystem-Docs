using System;
using UnityEngine;
using UDND.Core;
using UDND.Slots;

namespace UDND.Inventories
{
    public readonly struct ShapedPlacementAnchorContext
    {
        public ShapedPlacementAnchorContext(
            IPlacementInventory targetInventory,
            BaseSlot targetBaseSlot,
            DragContext dragContext,
            DragEntry entry,
            IPlacementShape shape,
            int orientation,
            IItemAdapter targetItemAdapter)
        {
            TargetInventory = targetInventory;
            TargetBaseSlot = targetBaseSlot;
            DragContext = dragContext;
            Entry = entry;
            Shape = shape ?? PlacementShapeUtility.Resolve(targetItemAdapter, targetInventory?.Topology);
            Orientation = orientation;
            TargetItemAdapter = targetItemAdapter;
        }

        public IPlacementInventory TargetInventory { get; }
        public BaseSlot TargetBaseSlot { get; }
        public DragContext DragContext { get; }
        public DragEntry Entry { get; }
        public IPlacementShape Shape { get; }
        public Vector2Int BoundingSize => PlacementShapeUtility.GetBoundingSize(
            Shape,
            Orientation,
            TargetInventory?.Topology);
        public int Orientation { get; }
        public IItemAdapter TargetItemAdapter { get; }

        public Vector2Int TargetCell => TargetInventory != null && TargetBaseSlot != null
            ? TargetInventory.Topology.ToCell(TargetBaseSlot.Index)
            : Vector2Int.zero;

        public Vector2Int SourceGrabOffset
        {
            get
            {
                if (Entry.SourcePlacement != null &&
                    Entry.SourceBaseSlot != null &&
                    Entry.SourceInventory != null)
                {
                    return Entry.SourceInventory.GetGrabOffset(Entry.SourcePlacement, Entry.SourceBaseSlot);
                }

                return Entry.GrabOffset;
            }
        }
    }

    public interface IShapedPlacementAnchorStrategy
    {
        bool TryResolveAnchorCell(ShapedPlacementAnchorContext context, out Vector2Int anchorCell);
    }

    [Serializable]
    public abstract class ShapedPlacementAnchorStrategyBase : IShapedPlacementAnchorStrategy
    {
        public abstract bool TryResolveAnchorCell(ShapedPlacementAnchorContext context, out Vector2Int anchorCell);
    }

    [Serializable]
    public sealed class RotatedGrabOffsetAnchorStrategy : ShapedPlacementAnchorStrategyBase
    {
        public override bool TryResolveAnchorCell(ShapedPlacementAnchorContext context, out Vector2Int anchorCell)
        {
            if (context.TargetInventory == null || context.TargetBaseSlot == null)
            {
                anchorCell = Vector2Int.zero;
                return false;
            }

            return context.TargetInventory.Topology.TryResolveAnchorCell(context.TargetCell,
                context.Entry.GrabOffset, context.Shape, context.Orientation, out anchorCell);
        }
    }

    [Serializable]
    public sealed class SourceGrabOffsetAnchorStrategy : ShapedPlacementAnchorStrategyBase
    {
        public override bool TryResolveAnchorCell(ShapedPlacementAnchorContext context, out Vector2Int anchorCell)
        {
            if (context.TargetInventory == null || context.TargetBaseSlot == null)
            {
                anchorCell = Vector2Int.zero;
                return false;
            }

            return context.TargetInventory.Topology.TryResolveAnchorCell(context.TargetCell,
                context.SourceGrabOffset, context.Shape, context.Orientation, out anchorCell);
        }
    }

    [Serializable]
    public sealed class TargetSlotAnchorStrategy : ShapedPlacementAnchorStrategyBase
    {
        public override bool TryResolveAnchorCell(ShapedPlacementAnchorContext context, out Vector2Int anchorCell)
        {
            if (context.TargetInventory == null || context.TargetBaseSlot == null)
            {
                anchorCell = Vector2Int.zero;
                return false;
            }

            anchorCell = context.TargetCell;
            return true;
        }
    }
}
