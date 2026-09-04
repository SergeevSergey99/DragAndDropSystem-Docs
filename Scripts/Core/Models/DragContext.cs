using System.Collections.Generic;
using UnityEngine;
using UDND.Inventories;
using UDND.Slots;

namespace UDND.Core
{
    /// <summary>
    /// One entry in a drag operation (source + stack)
    /// </summary>
    public readonly struct DragEntry
    {
        public ItemStack Stack { get; }
        public BaseSlot SourceBaseSlot { get; }
        public IInventory SourceInventory { get; }
        public Placement SourcePlacement { get; }
        /// <summary>Oriented local footprint coordinate, resolved by the topology from the grabbed cell.</summary>
        public Vector2Int GrabOffset { get; }
        public IPlacementShape Shape { get; }
        public Vector2Int BoundingSize { get; }
        public int Orientation { get; }
        public IInventoryTopology OrientationTopology { get; }
        public bool IsShaped => !PlacementShapeUtility.IsSingleCell(
            Shape,
            Orientation,
            OrientationTopology);

        public DragEntry(
            ItemStack stack,
            BaseSlot sourceBaseSlot,
            IInventory sourceInventory,
            Placement sourcePlacement = null,
            Vector2Int? grabOffset = null,
            int? orientation = null,
            IInventoryTopology orientationTopology = null,
            IPlacementShape shape = null)
        {
            Stack = stack;
            SourceBaseSlot = sourceBaseSlot;
            SourceInventory = sourceInventory;
            SourcePlacement = sourcePlacement;

            var sourceStore = sourceInventory ?? sourceBaseSlot?.Inventory;
            if (SourcePlacement == null && sourceStore != null && sourceBaseSlot != null &&
                sourceStore.TryGetPlacementAt(sourceBaseSlot, out var resolvedPlacement))
                SourcePlacement = resolvedPlacement;

            // An explicit projected shape wins. Otherwise the placement records the footprint the
            // item was actually committed with, and
            // the drag has to stay consistent with the cells the source still occupies. An adapter
            // whose authored footprint changed mid-session would otherwise hand the drag a shape
            // that disagrees with the recorded anchor and covered cells.
            // Live authoring is served without this: artwork corrections are read from the item on
            // every draw (IPlacementSpriteTransformSource), and a changed footprint takes effect on
            // the next placement.
            OrientationTopology = orientationTopology ?? ResolveOrientationTopology(sourceStore);
            Shape = shape ?? SourcePlacement?.Shape ?? PlacementShapeUtility.Resolve(
                stack?.PrimaryAdapter,
                OrientationTopology);
            var sourceOrientation = OrientationTopology.NormalizeOrientation(
                SourcePlacement?.Orientation ?? 0);
            Orientation = OrientationTopology.NormalizeOrientation(orientation ?? sourceOrientation);
            BoundingSize = PlacementShapeUtility.GetBoundingSize(
                Shape,
                Orientation,
                OrientationTopology);

            var resolvedGrabOffset = grabOffset
                ?? (sourceStore != null
                    ? sourceStore.GetGrabOffset(SourcePlacement, sourceBaseSlot)
                    : Vector2Int.zero);
            GrabOffset = grabOffset.HasValue
                ? resolvedGrabOffset
                : OrientationTopology.RotateOffset(
                    resolvedGrabOffset,
                    Shape,
                    sourceOrientation,
                    Orientation);
        }

        public DragEntry WithOrientation(
            int orientation,
            IInventoryTopology orientationTopology = null,
            IPlacementShape targetShape = null)
        {
            var topology = orientationTopology ?? OrientationTopology;
            var normalizedOrientation = topology.NormalizeOrientation(orientation);
            return new DragEntry(
                Stack,
                SourceBaseSlot,
                SourceInventory,
                SourcePlacement,
                topology.ProjectGrabOffset(GrabOffset, Shape, Orientation, OrientationTopology,
                    targetShape ?? Shape, normalizedOrientation),
                normalizedOrientation,
                topology,
                targetShape);
        }

        private static IInventoryTopology ResolveOrientationTopology(IInventory inventory)
        {
            if (inventory is IPlacementInventory placementInventory &&
                placementInventory.Topology != null)
            {
                return placementInventory.Topology;
            }

            return new RectGridTopology(1, 1);
        }
    }

    /// <summary>
    /// Drag operation context
    /// Supports both single and multi-entry drag (batch)
    /// </summary>
    public class DragContext
    {
        public IReadOnlyList<DragEntry> Entries { get; }
        public bool IsBatchDrag => Entries.Count > 1;

        /// <summary>
        /// Adapter conversions resolved during this drag. Shared by every derived context
        /// (<see cref="WithTarget"/>, <see cref="WithEntries"/>, split drops), so a probe, the
        /// drop preview and the final mutation all work with the same converted objects.
        /// Dies with the context.
        /// </summary>
        public TransferConversionSession ConversionSession { get; }
        public bool HasShapedEntries
        {
            get
            {
                for (int i = 0; i < Entries.Count; i++)
                {
                    if (Entries[i].IsShaped)
                        return true;
                }

                return false;
            }
        }

        public bool HasStackedShapedEntries
        {
            get
            {
                for (int i = 0; i < Entries.Count; i++)
                {
                    var entry = Entries[i];
                    if (entry.IsShaped && entry.Stack != null && entry.Stack.Count > 1)
                        return true;
                }

                return false;
            }
        }

        /// <summary>
        /// Target slot of the operation.
        /// <para>
        /// <b>null</b> means the target is not specified (auto-transfer, drop onto an inventory area, code-driven call).<br/>
        /// <b>Single drag:</b> exact final slot, slot rules are applied directly.<br/>
        /// <b>Batch drag:</b> UI hint (slot under the cursor). The final slot for each entry is unknown
        /// until the actual transfer and is determined by the JIT transfer service.
        /// Rules should use <see cref="IsBatchDrag"/> to ignore TargetSlot during batch validation.
        /// </para>
        /// </summary>
        public BaseSlot TargetBaseSlot { get; set; }

        public IInventory TargetInventory { get; set; }

        /// <summary>
        /// True if we have any target (slot or inventory).
        /// For world drops, both may be null - use processor-based validation instead.
        /// </summary>
        public bool HasTarget => TargetBaseSlot != null || TargetInventory != null;

        /// <summary>
        /// True if we have a specific target slot
        /// </summary>
        public bool HasTargetSlot => TargetBaseSlot != null;

        /// <summary>
        /// True if we have a target inventory
        /// </summary>
        public bool HasTargetInventory => TargetInventory != null;

        /// <summary>
        /// Constructor for a single entry (main scenario)
        /// </summary>
        public DragContext(ItemStack stack, BaseSlot sourceBaseSlot, IInventory sourceInventory)
        {
            Entries = new[] { new DragEntry(stack, sourceBaseSlot, sourceInventory) };
            ConversionSession = new TransferConversionSession();
        }
        /// <summary>
        /// Constructor for a single entry with a target (for example, a code call with a pre-known target)
        /// </summary>
        public DragContext(ItemStack stack, BaseSlot sourceBaseSlot, IInventory sourceInventory, BaseSlot targetBaseSlot, IInventory targetInventory)
        {
            Entries = new[] { new DragEntry(stack, sourceBaseSlot, sourceInventory) };
            ConversionSession = new TransferConversionSession();
            SetTarget(targetBaseSlot, targetInventory);
        }

        /// <summary>
        /// Constructor for multiple entries (batch drag)
        /// </summary>
        public DragContext(IReadOnlyList<DragEntry> entries)
        {
            Entries = entries;
            ConversionSession = new TransferConversionSession();
        }

        private DragContext(
            IReadOnlyList<DragEntry> entries,
            BaseSlot targetBaseSlot,
            IInventory targetInventory,
            TransferConversionSession conversionSession)
        {
            Entries = entries;
            TargetBaseSlot = targetBaseSlot;
            TargetInventory = targetInventory;
            ConversionSession = conversionSession ?? new TransferConversionSession();
        }

        /// <summary>
        /// Creates a copy of the context with a specified target for rule validation.
        /// The original context is not modified.
        /// </summary>
        public DragContext WithTarget(BaseSlot targetBaseSlot, IInventory targetInventory)
            => new DragContext(Entries, targetBaseSlot, targetInventory, ConversionSession);

        public DragContext WithEntries(IReadOnlyList<DragEntry> entries)
            => new DragContext(entries, TargetBaseSlot, TargetInventory, ConversionSession);

        /// <summary>
        /// Creates an independent context for a sub-operation of the same drag (for example a
        /// split drop) that keeps the conversion session, so the split portion reuses the objects
        /// the preview already resolved.
        /// </summary>
        public DragContext CreateDerived(IReadOnlyList<DragEntry> entries)
            => new DragContext(entries, null, null, ConversionSession);

        public void SetTarget(BaseSlot targetBaseSlot, IInventory targetInventory)
        {
            TargetBaseSlot = targetBaseSlot;
            TargetInventory = targetInventory;
        }

        public void ClearTarget()
        {
            TargetBaseSlot = null;
            TargetInventory = null;
        }
    }
}
