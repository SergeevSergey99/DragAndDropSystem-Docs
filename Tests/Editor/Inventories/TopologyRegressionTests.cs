using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UDND.Core;
using UDND.Examples.ShapedItems;
using UDND.Inventories;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UDND.Tests.Inventories
{
    [TestFixture]
    [Category("TopologyRegression")]
    public class TopologyRegressionTests
    {
        [TestCase(HexOffsetLayout.OddRow, 1, 3, 0, 2)]
        [TestCase(HexOffsetLayout.EvenRow, 1, 3, 0, 2)]
        [TestCase(HexOffsetLayout.OddColumn, 3, 1, 2, 0)]
        [TestCase(HexOffsetLayout.EvenColumn, 3, 1, 2, 0)]
        public void RectToHex_ResolvedFootprintContainsTheHoveredSlot(
            HexOffsetLayout layout, int width, int height, int grabX, int grabY)
        {
            var source = new InventoryBuilder().WithGridTopology(8, 8).WithFixedSlots(64).Build();
            UniversalInventory target = null;
            try
            {
                target = new InventoryBuilder().WithHexGridTopology(8, 8, layout).WithFixedSlots(64).Build();
                var shape = new RectPlacementShape(width, height);
                var stack = ItemStackBuilder.Of(new ShapeAdapter(shape));
                const int sourceAnchor = 18;
                Assert.IsTrue(source.TryPlace(new PlacementRequest(stack, sourceAnchor), out _));

                // Grab the far end rather than the anchor: (0,0) hides a missing conversion
                // between Cartesian and axial cell coordinates. Keep both grids away from edges.
                var grabbedSlot = source.GetSlot(sourceAnchor + grabY * 8 + grabX);
                var context = new DragContext(stack, grabbedSlot, source);
                Assert.AreEqual(new Vector2Int(grabX, grabY), context.Entries[0].GrabOffset);
                var hoveredSlot = target.GetSlot(36);
                var request = new InventoryAcceptanceRequest(target, stack.PrimaryAdapter, 1,
                    context, context.Entries[0]);
                var geometry = new InventoryPlacementGeometry(target);

                Assert.IsTrue(geometry.TryResolveAnchor(hoveredSlot, request, out var anchor));
                var covered = geometry.GetCoveredSlots(anchor, shape, 0);
                Assert.AreEqual(width * height, covered.Count, "The full footprint must fit.");
                CollectionAssert.Contains(covered, hoveredSlot,
                    "The resolved drop must still cover the slot under the grabbed part of the item.");
            }
            finally
            {
                InventoryBuilder.Destroy(target);
                InventoryBuilder.Destroy(source);
            }
        }

        [TestCase(0, 1)]
        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 0)]
        public void RectShape_RotatingEveryGrabCellProducesTheTargetFootprint(int from, int to)
        {
            var shape = new RectPlacementShape(2, 3);
            var topology = new RectGridTopology(8, 8);
            var sourceOffsets = topology.GetPlacementOffsets(shape, from);
            var targetOffsets = topology.GetPlacementOffsets(shape, to);
            var rotatedOffsets = new List<Vector2Int>(sourceOffsets.Count);
            foreach (var offset in sourceOffsets)
                rotatedOffsets.Add(topology.RotateOffset(offset, shape, from, to));

            // Equivalence checks both coverage and multiplicity, so collapsing several grab
            // points onto one valid cell cannot make this pass.
            CollectionAssert.AreEquivalent(targetOffsets, rotatedOffsets,
                "Grab rotation must use the same shape as placement geometry.");
        }

        [TestCase(HexOffsetLayout.OddRow, HexOffsetLayout.EvenRow, 1, 2, -1, 1)]
        [TestCase(HexOffsetLayout.OddColumn, HexOffsetLayout.EvenColumn, 2, 1, -1, 1)]
        public void HexSheetLayoutChange_ExistingAdapterReturnsTheNewGeometry(
            HexOffsetLayout beforeLayout, HexOffsetLayout afterLayout,
            int columns, int rows, int expectedX, int expectedY)
        {
            var item = ScriptableObject.CreateInstance<ComplexShapedItemExampleSO>();
            try
            {
                var footprint = item.HexFootprint;
                SetField(footprint, "_columns", columns);
                SetField(footprint, "_rows", rows);
                SetField(footprint, "_sheetLayout", beforeLayout);
                var topology = new HexGridTopology(8, 8);
                var adapter = new ShapedItemAdapter(item);
                var previousShape = adapter.GetPlacementShape(topology);
                var previousOffsets = topology.GetPlacementOffsets(previousShape, 0);
                var expected = new[] { Vector2Int.zero, new Vector2Int(expectedX, expectedY) };
                CollectionAssert.AreNotEquivalent(expected, previousOffsets, "The edit must change geometry.");

                SetField(footprint, "_sheetLayout", afterLayout);

                CollectionAssert.AreEquivalent(expected,
                    topology.GetPlacementOffsets(new ShapedItemAdapter(item).GetPlacementShape(topology), 0),
                    "A newly built adapter must read the new sheet layout.");
                CollectionAssert.AreEquivalent(expected,
                    topology.GetPlacementOffsets(adapter.GetPlacementShape(topology), 0),
                    "An existing adapter must expose the same new geometry for subsequent placements.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(item);
            }
        }

        [TestCase(false, TestName = "RectTopology_WarmedCoordinateQueriesDoNotAllocate")]
        [TestCase(true, TestName = "HexTopology_WarmedCoordinateQueriesDoNotAllocate")]
        public void Topology_WarmedCoordinateQueriesDoNotAllocate(bool hex)
        {
            if (!Recorder.Get("GC.Alloc").isValid)
                Assert.Inconclusive("This Unity runtime cannot record GC.Alloc samples.");

            // A positive control prevents an unavailable allocation counter from silently
            // reporting success (some Unity versions return 0 from the .NET GC counter).
            TestDelegate allocatingControl = () => GC.KeepAlive(new byte[64]);
            Assert.That(allocatingControl, Is.AllocatingGCMemory(), "Allocation recorder sanity check.");

            IInventoryTopology raw = hex
                ? (IInventoryTopology)new HexGridTopology(8, 8)
                : new RectGridTopology(8, 8);
            IInventoryTopology configured = hex
                ? (IInventoryTopology)new HexGridPlacementTopology(8, 8)
                : new RectGridPlacementTopology(8, 8);
            TestDelegate baseline = () => QueryCoordinates(raw);
            TestDelegate queries = () => QueryCoordinates(configured);
            baseline();
            queries();

            Assert.That(baseline, Is.Not.AllocatingGCMemory(), "Coordinate math itself is allocation-free.");
            Assert.That(queries, Is.Not.AllocatingGCMemory(),
                "An unchanged topology must not allocate configuration strings for each cell query.");
        }

        private static void QueryCoordinates(IInventoryTopology topology)
        {
            for (int index = 0; index < 64; index++)
            {
                if (!topology.IsValidIndex(index))
                    throw new InvalidOperationException("Expected a valid index in an 8x8 grid.");
                var cell = topology.ToCell(index);
                if (!topology.TryToIndex(cell, out int actual) || actual != index)
                    throw new InvalidOperationException("Cell/index round trip failed.");
            }
        }

        [TestCase(HexOffsetLayout.OddRow)]
        [TestCase(HexOffsetLayout.EvenRow)]
        [TestCase(HexOffsetLayout.OddColumn)]
        [TestCase(HexOffsetLayout.EvenColumn)]
        public void RectHexGrabProjection_RoundTripPreservesEveryGrabAcrossRotations(HexOffsetLayout layout)
        {
            var shape = new RectPlacementShape(2, 3);
            var stack = ItemStackBuilder.Of(new ShapeAdapter(shape));
            IInventoryTopology rect = new RectGridTopology(8, 8);
            IInventoryTopology hex = new SlotCountLimitedTopology(new HexGridPlacementTopology(8, 8, layout), 64);
            for (int from = 0; from < 4; from++)
            foreach (var offset in rect.GetPlacementOffsets(shape, from))
            for (int to = 0; to < 6; to++)
            {
                var entry = new DragEntry(stack, null, null, grabOffset: offset,
                    orientation: from, orientationTopology: rect);
                var projected = entry.WithOrientation(to, hex);
                CollectionAssert.Contains(hex.GetPlacementOffsets(shape, to), projected.GrabOffset);
                Assert.AreEqual(offset, projected.WithOrientation(from, rect).GrabOffset,
                    $"Lost grab {offset} during rect {from} -> hex {to} -> rect {from}.");
            }
        }

        [Test]
        public void ConfiguredHex_ChangingLayoutOrDimensionsInvalidatesTheCachedTopology()
        {
            var topology = new HexGridPlacementTopology(8, 8);
            Assert.AreEqual(new Vector2Int(0, 1), topology.ToCell(8));
            topology.OffsetLayout = HexOffsetLayout.EvenRow;
            Assert.AreEqual(new Vector2Int(-1, 1), topology.ToCell(8));
            SetField(topology, "_columns", 4);
            Assert.AreEqual(32, topology.CellCount);
            Assert.AreEqual(new Vector2Int(-1, 2), topology.ToCell(8));
        }

        [Test]
        public void Inventory_ReplacingTopologyWithEqualFingerprintStillChangesTheLattice()
        {
            var inventory = new InventoryBuilder().WithGridTopology(8, 8).WithFixedSlots(64).Build();
            try
            {
                Assert.AreEqual(4, inventory.Topology.OrientationCount);
                SetField(inventory, "_placementTopology", new SameFingerprintHex());
                Assert.AreEqual(6, inventory.Topology.OrientationCount);
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Serializable]
        private sealed class SameFingerprintHex : PlacementTopologyBase
        {
            public override string Fingerprint => "8x8";
            protected override IInventoryTopology CreateTopology() => new HexGridTopology(8, 8);
        }

        [Test]
        public void Inventory_ChangingLatticeReselectsShapeAndProjectsOrientation()
        {
            var inventory = new InventoryBuilder().WithGridTopology(8, 8).WithFixedSlots(64).Build();
            try
            {
                var adapter = new LatticeShapeAdapter();
                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(ItemStackBuilder.Of(adapter), 18, 1)));
                var originalTopology = inventory.Topology;
                SetField(inventory, "_placementTopology", new HexGridPlacementTopology(8, 8));
                var hexPlacement = inventory.GetPlacementAt(18);
                Assert.AreSame(adapter.Hex, hexPlacement.Shape);
                Assert.AreEqual(OrientationStepUtility.Project(originalTopology, 1, inventory.Topology), hexPlacement.Orientation);
                Assert.AreEqual(3, hexPlacement.CoveredIndices.Count);

                SetField(inventory, "_placementTopology", new RectGridPlacementTopology(8, 8));
                var rectangle = inventory.GetPlacementAt(18);
                Assert.AreSame(adapter.Square, rectangle.Shape);
                Assert.AreEqual(2, rectangle.CoveredIndices.Count);
                Assert.AreSame(adapter, rectangle.Stack.PrimaryAdapter);
            }
            finally { InventoryBuilder.Destroy(inventory); }
        }

        [Test]
        public void Inventory_ChangingDimensionsReselectsShapeWithoutChangingOrientation()
        {
            var configuration = new RectGridPlacementTopology(8, 8);
            var inventory = new InventoryBuilder().WithPlacementTopology(configuration).WithFixedSlots(64).Build();
            try
            {
                var adapter = new LatticeShapeAdapter();
                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(ItemStackBuilder.Of(adapter), 18, 1)));
                SetField(configuration, "_columns", 7);
                var placement = inventory.GetPlacementAt(18);
                Assert.AreSame(adapter.Narrow, placement.Shape);
                Assert.AreEqual(1, placement.Orientation);
                Assert.AreEqual(1, placement.CoveredIndices.Count);
            }
            finally { InventoryBuilder.Destroy(inventory); }
        }

        private sealed class LatticeShapeAdapter : IItemAdapter, IItemPlacementShapeProvider
        {
            public readonly IPlacementShape Square = new RectPlacementShape(2, 1);
            public readonly IPlacementShape Narrow = RectPlacementShape.One;
            public readonly IPlacementShape Hex = new HexPlacementShape(new[] { Vector2Int.zero, Vector2Int.right, Vector2Int.up });
            public string ItemId => "lattice-change";
            public string DisplayName => ItemId;
            public Sprite Icon => null;
            public IPlacementShape GetPlacementShape(IInventoryTopology topology)
            {
                if (InventoryTopologyUtility.TryGet<HexGridTopology>(topology, out _)) return Hex;
                return InventoryTopologyUtility.TryGet<RectGridTopology>(topology, out var rect) && rect.Columns < 8
                    ? Narrow : Square;
            }
        }

        private static void SetField(object target, string name, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null)
                    continue;
                field.SetValue(target, value);
                return;
            }
            throw new MissingFieldException(target.GetType().FullName, name);
        }


        private sealed class ShapeAdapter : IItemAdapter, IItemPlacementShapeProvider
        {
            public ShapeAdapter(IPlacementShape shape) => PlacementShape = shape;
            public string ItemId => "topology-regression";
            public string DisplayName => ItemId;
            public Sprite Icon => null;
            public IPlacementShape PlacementShape { get; }
            public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology) => PlacementShape;
        }
    }
}
