using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UDND.Core;
using UDND.Inventories;
using UDND.Rules;
using UDND.UI;
using UnityEngine;

namespace UDND.Tests.CustomTopologies
{
    // Deliberately implemented in the test assembly using only public extension contracts.
    // A triangular tessellation: neighbours are left, right and above/below according to parity.
    // This small example supports a single triangle or a two-triangle diamond, in three rotations.
    [Serializable]
    public sealed class TriangleTestConfiguration : GridPlacementTopologyBase
    {
        public TriangleTestConfiguration() : base(new GridTopology(6, 6)) { }
        public override string Fingerprint => "triangle-test-6x6";
        protected override IInventoryTopology CreateTopology() => new TriangleTestTopology();
    }

    public class TriangleTestTopology : IInventoryTopology
    {
        private readonly GridTopology _grid = new GridTopology(6, 6);
        private static readonly Vector2Int[][] Neighbours =
        {
            new[] { Vector2Int.zero, Vector2Int.up }, new[] { Vector2Int.zero, Vector2Int.right },
            new[] { Vector2Int.zero, Vector2Int.left }, new[] { Vector2Int.zero, Vector2Int.down }
        };
        public int CellCount => _grid.CellCount;
        public virtual int OrientationCount => 3;
        public bool Contains(Vector2Int cell) => _grid.Contains(cell);
        public bool TryToIndex(Vector2Int cell, out int index) => _grid.TryToIndex(cell, out index);
        public Vector2Int ToCell(int index) => _grid.ToCell(index);
        public bool IsValidIndex(int index) => _grid.IsValidIndex(index);
        public int NormalizeOrientation(int value) => OrientationStepUtility.Normalize(value, OrientationCount);
        public int Rotate(int value, int steps) => NormalizeOrientation(value + steps);
        public float GetVisualAngleDegrees(int value) => -120f * NormalizeOrientation(value);
        public int GetOrientationForVisualAngleDegrees(float angle)
            => OrientationStepUtility.FromVisualAngleDegrees(angle, 120, OrientationCount);
        public Vector2Int RotateOffset(Vector2Int offset, IPlacementShape shape, int from, int to) => offset;

        public IReadOnlyList<Vector2Int> GetPlacementOffsets(IPlacementShape shape, int orientation)
            => (PlacementShapeUtility.Unwrap(shape) ?? RectPlacementShape.One).GetOffsets(0);

        // Members a lattice only has to spell out, not decide: the shared bodies are correct here
        // because they are phrased in terms of this topology's own projection.
        public Vector2Int ProjectGrabOffset(Vector2Int offset, IPlacementShape sourceShape,
            int sourceOrientation, IInventoryTopology sourceTopology,
            IPlacementShape targetShape, int targetOrientation)
            => InventoryTopologyDefaults.ProjectGrabOffset(offset, sourceShape, sourceOrientation,
                sourceTopology, targetShape, targetOrientation, this);

        public Vector2Int GetGrabOffset(Vector2Int anchorCell, Vector2Int grabbedCell,
            IPlacementShape shape, int orientation)
            => InventoryTopologyDefaults.GetGrabOffset(
                GetPlacementOffsets(shape, orientation),
                GetPlacementCells(anchorCell, shape, orientation),
                grabbedCell);

        private static bool IsUp(Vector2Int cell) => ((cell.x + cell.y) & 1) == 0;

        private Vector2Int Direction(Vector2Int anchor, int orientation)
        {
            var direction = NormalizeOrientation(orientation) switch
            {
                0 => Vector2Int.up,
                1 => Vector2Int.right,
                _ => Vector2Int.left
            };
            return IsUp(anchor) ? direction : -direction;
        }

        public PlacementCells GetPlacementCells(Vector2Int anchor, IPlacementShape shape, int orientation)
        {
            var local = GetPlacementOffsets(shape, orientation);
            if (local.Count == 1)
                return new PlacementCells(anchor, local);
            if (local.Count != 2 || local[0] != Vector2Int.zero || local[1] != Vector2Int.right)
                throw new ArgumentException("This test topology authors single triangles and diamonds.");
            var direction = Direction(anchor, orientation);
            int index = direction == Vector2Int.up ? 0 : direction == Vector2Int.right ? 1
                : direction == Vector2Int.left ? 2 : 3;
            return new PlacementCells(anchor, Neighbours[index]);
        }

        public bool TryResolveAnchorCell(Vector2Int hovered, Vector2Int grab,
            IPlacementShape shape, int orientation, out Vector2Int anchor)
        {
            anchor = grab == Vector2Int.zero ? hovered : hovered + Direction(hovered, orientation);
            return grab == Vector2Int.zero || grab == Vector2Int.right;
        }

        public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
            IInventoryTopology sourceTopology, Vector2Int targetOrigin)
        {
            var delta = cell - sourceOrigin;
            // Opposite-facing triangle anchors require a half turn, not a Cartesian translation.
            if (InventoryTopologyUtility.TryGet<TriangleTestTopology>(sourceTopology, out _) &&
                IsUp(sourceOrigin) != IsUp(targetOrigin))
                delta = -delta;
            return targetOrigin + delta;
        }
    }

    [TestFixture]
    [Category("AnchorDependentTopology")]
    public sealed class AnchorDependentTopologyTests
    {
        private readonly List<UniversalInventory> _inventories = new List<UniversalInventory>();

        private UniversalInventory Build(bool triangle = true, int slots = 36)
        {
            var topology = triangle ? (PlacementTopologyBase)new TriangleTestConfiguration()
                : new RectGridPlacementTopology(6, 6);
            var inventory = new InventoryBuilder().WithPlacementTopology(topology).WithFixedSlots(slots).Build();
            _inventories.Add(inventory);
            return inventory;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var inventory in _inventories)
                InventoryBuilder.Destroy(inventory);
            _inventories.Clear();
        }

        private static ItemStack Stack(string id = "diamond", int cells = 2)
            => ItemStackBuilder.Of(new Adapter(id, new RectPlacementShape(cells, 1)));

        [TestCase(14, 20, 0)]
        [TestCase(15, 9, 0)]
        [TestCase(14, 15, 1)]
        [TestCase(15, 14, 1)]
        [TestCase(14, 13, 2)]
        [TestCase(15, 16, 2)]
        public void PlacementAndGrab_FollowTriangleFacing(int anchor, int neighbour, int orientation)
        {
            var inventory = Build();
            var stack = Stack();
            Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, anchor, orientation), out var placement));
            CollectionAssert.AreEqual(new[] { anchor, neighbour }, placement.CoveredIndices);
            Assert.AreSame(placement, inventory.GetPlacementAt(neighbour));
            Assert.AreEqual(inventory.Topology.ToCell(neighbour) - inventory.Topology.ToCell(anchor),
                placement.CoveredOffsets[1], "Events and snapshots must record the actual covered cells.");
            Assert.IsFalse(inventory.CanPlace(new PlacementRequest(Stack("blocker", 1), neighbour)));

            var entry = new DragEntry(stack, inventory.GetSlot(neighbour), inventory);
            Assert.AreEqual(Vector2Int.right, entry.GrabOffset, "Grab coordinates are local, not absolute deltas.");
            Assert.IsTrue(inventory.Topology.TryResolveAnchorCell(inventory.Topology.ToCell(neighbour),
                entry.GrabOffset, entry.Shape, orientation, out var restoredAnchor));
            Assert.AreEqual(inventory.Topology.ToCell(anchor), restoredAnchor);

            for (int rotated = 0; rotated < 3; rotated++)
            {
                var turned = entry.WithOrientation(rotated, inventory.Topology);
                Assert.IsTrue(inventory.Topology.TryResolveAnchorCell(inventory.Topology.ToCell(neighbour),
                    turned.GrabOffset, turned.Shape, rotated, out var turnedAnchor));
                CollectionAssert.Contains(inventory.Topology.GetPlacementCells(turnedAnchor, turned.Shape, rotated),
                    inventory.Topology.ToCell(neighbour));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PreviewAndDrop_UseTheSameAnchorProjection(bool triangleSource)
        {
            var source = Build(triangleSource);
            var target = Build();
            var stack = Stack();
            Assert.IsTrue(source.TryPlace(new PlacementRequest(stack, 14)));
            var context = new DragContext(stack, source.GetSlot(triangleSource ? 20 : 15), source);
            var hovered = target.GetSlot(9);
            Assert.IsTrue(target.TryGetDropPreviewSlots(hovered, context, out var preview, out bool canPlace));
            Assert.IsTrue(canPlace);
            CollectionAssert.AreEqual(new[] { 15, 9 }, preview.Select(slot => slot.Index).ToArray());

            var report = new InventoryDropProcessor(hovered, target, new GlobalRuleValidator()).ProcessDropWithReport(context);
            Assert.IsTrue(report.Success, report.FailureReason);
            CollectionAssert.AreEqual(new[] { 15, 9 }, target.GetPlacementAt(9).CoveredIndices);
            Assert.IsEmpty(source.Placements);

            // Returning from an opposite-facing triangle must preserve which part was grabbed.
            var back = new DragContext(stack, target.GetSlot(9), target);
            var backSlot = source.GetSlot(triangleSource ? 20 : 15);
            var returned = new InventoryDropProcessor(backSlot, source, new GlobalRuleValidator()).ProcessDropWithReport(back);
            Assert.IsTrue(returned.Success, returned.FailureReason);
            Assert.AreEqual(14, source.GetPlacementAt(backSlot).AnchorIndex);
        }

        [Test]
        public void RejectedPreview_ClipsProjectedCellsWithAnOutsideAnchor()
        {
            var source = Build();
            var target = Build();
            var stack = Stack();
            Assert.IsTrue(source.TryPlace(new PlacementRequest(stack, 14)));
            var context = new DragContext(stack, source.GetSlot(20), source);
            Assert.IsTrue(target.TryGetDropPreviewSlots(target.GetSlot(31), context, out var preview, out bool canPlace));
            Assert.IsFalse(canPlace);
            CollectionAssert.AreEqual(new[] { 31 }, preview.Select(slot => slot.Index).ToArray());
        }

        [Test]
        public void SlotCountWrapper_StillEnforcesBoundsAfterCustomProjection()
        {
            var inventory = Build(slots: 16);
            var shape = new RectPlacementShape(2, 1);
            Assert.IsEmpty(inventory.GetCoveredCells(14, shape, 0));
            CollectionAssert.AreEqual(new[] { 14 }, PlacementCellUtility.GetCoveredIndices(14, shape, 0,
                inventory.Topology, PlacementBoundsMode.IncludeOnlyInBounds));
        }

        [Test]
        public void TopologyAwareProvider_SelectsCustomShapeThroughInventoryWrappers()
        {
            var rectangle = Build(triangle: false);
            var triangle = Build();
            var adapter = new Adapter(
                "topology-aware",
                RectPlacementShape.One,
                new RectPlacementShape(2, 1));

            Assert.IsTrue(rectangle.TryPlace(new PlacementRequest(ItemStackBuilder.Of(adapter), 14)));
            Assert.IsTrue(triangle.TryPlace(new PlacementRequest(ItemStackBuilder.Of(adapter), 14)));

            CollectionAssert.AreEqual(
                new[] { 14 },
                rectangle.GetPlacementAt(14).CoveredIndices,
                "The ordinary grid must receive the provider's fallback shape.");
            CollectionAssert.AreEqual(
                new[] { 14, 20 },
                triangle.GetPlacementAt(14).CoveredIndices,
                "A topology implemented outside the runtime assembly must select its own shape.");
        }

        [Test]
        public void SnapshotRestore_RetainsTheShapeAndReprojectsAtTheAnchor()
        {
            var inventory = Build();
            Assert.IsTrue(inventory.TryPlace(new PlacementRequest(Stack(), 15), out var original));
            var snapshot = inventory.CaptureSnapshot();
            Assert.IsTrue(inventory.RemovePlacement(original));
            Assert.IsTrue(inventory.TryRestoreSnapshot(snapshot, logFailures: false));
            var restored = inventory.GetPlacementAt(9);
            Assert.AreSame(original.Shape, restored.Shape);
            CollectionAssert.AreEqual(new[] { 15, 9 }, restored.CoveredIndices);
            Assert.IsTrue(inventory.RemovePlacement(restored));
            Assert.IsTrue(inventory.TryPlace(new PlacementRequest(Stack(), 15, 1, restored.Shape), out var rotated));
            CollectionAssert.AreEqual(new[] { 15, 14 }, rotated.CoveredIndices);
        }

        [TestCase(PartialOverlapSwapMode.Reject)]
        [TestCase(PartialOverlapSwapMode.WithDragOffset)]
        [TestCase(PartialOverlapSwapMode.VacatedArea)]
        public void Swap_ProjectsCounterpartIntoTheVacatedTriangle(PartialOverlapSwapMode mode)
        {
            var source = Build();
            var target = Build();
            var stack = Stack();
            Assert.IsTrue(source.TryPlace(new PlacementRequest(stack, 14)));
            Assert.IsTrue(target.TryPlace(new PlacementRequest(Stack("gem", 1), 9)));
            var context = new DragContext(stack, source.GetSlot(20), source);
            var processor = new InventoryDropProcessor(target.GetSlot(9), target, new GlobalRuleValidator());
            var report = processor.ProcessDropWithReport(context,
                DropRequestPolicy.WithSwap(SwapDisplacementMode.AllCoveredPlacements, mode));
            Assert.IsTrue(report.Success, report.FailureReason);
            CollectionAssert.AreEqual(new[] { 15, 9 }, target.GetPlacementAt(9).CoveredIndices);
            Assert.AreEqual("gem", source.GetPlacementAt(20)?.Stack.ID);
            Assert.IsNull(source.GetPlacementAt(14));
        }

        [Test]
        public void PartialOverlapReject_TestsContainmentOnTheActualLattice()
        {
            var source = Build();
            var target = Build();
            var stack = Stack();
            Assert.IsTrue(source.TryPlace(new PlacementRequest(stack, 14)));
            Assert.IsTrue(target.TryPlace(new PlacementRequest(Stack("horizontal"), 9, 1)));
            var context = new DragContext(stack, source.GetSlot(20), source);
            var report = new InventoryDropProcessor(target.GetSlot(9), target, new GlobalRuleValidator())
                .ProcessDropWithReport(context, DropRequestPolicy.WithSwap(SwapDisplacementMode.AllCoveredPlacements));
            Assert.IsTrue(report.Success, report.FailureReason);
            CollectionAssert.AreEqual(new[] { 20, 19 }, source.GetPlacementAt(20).CoveredIndices);
        }

        [Test]
        public void NonRotatingLattice_KeepsItsTopologyAndShapeDuringDrag()
        {
            var inventory = new InventoryBuilder().WithPlacementTopology(new NonRotatingConfiguration())
                .WithFixedSlots(36).Build();
            _inventories.Add(inventory);
            var shape = new RectPlacementShape(2, 1);
            var stack = ItemStackBuilder.Of(new Adapter("fixed-diamond", shape));
            Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, 15)));
            var entry = new DragEntry(stack, inventory.GetSlot(9), inventory);
            Assert.AreSame(inventory.Topology, entry.OrientationTopology);
            Assert.IsTrue(entry.IsShaped);
            Assert.AreEqual(0, entry.WithOrientation(1).Orientation);
            Assert.AreEqual(Vector2Int.right, entry.GrabOffset);
        }

        [Serializable]
        private sealed class NonRotatingConfiguration : PlacementTopologyBase
        {
            public override string Fingerprint => "fixed-triangle";
            protected override IInventoryTopology CreateTopology() => new NonRotatingTopology();
        }

        private sealed class NonRotatingTopology : TriangleTestTopology
        {
            public override int OrientationCount => 1;
        }

        [Test]
        public void VisualMeasurement_UsesProjectedSlotRects()
        {
            var inventory = Build();
            var space = new GameObject("MeasureSpace", typeof(RectTransform));
            try
            {
                for (int i = 0; i < inventory.SlotCount; i++)
                {
                    var rect = inventory.GetSlot(i).gameObject.AddComponent<RectTransform>();
                    rect.sizeDelta = new Vector2(10, 10);
                    rect.position = new Vector3(i % 6 * 30, i / 6 * 30);
                }
                var measure = typeof(PlacementOverlay).Assembly.GetType("UDND.UI.FootprintRectMeasure")
                    .GetMethod("TryMeasure", BindingFlags.Static | BindingFlags.Public);
                var args = new object[] { inventory, new RectPlacementShape(2, 1), 0,
                    space.transform, new Vector3[4], null, null, 15 };
                Assert.IsTrue((bool)measure.Invoke(null, args));
                Assert.AreEqual(new Vector2(10, 40), (Vector2)args[5]);
            }
            finally { UnityEngine.Object.DestroyImmediate(space); }
        }

        private sealed class Adapter : IItemAdapter, IItemPlacementShapeProvider
        {
            private readonly IPlacementShape _triangleShape;

            public Adapter(string id, IPlacementShape shape)
                : this(id, shape, shape)
            {
            }

            public Adapter(
                string id,
                IPlacementShape placementShape,
                IPlacementShape triangleShape)
            {
                ItemId = id;
                PlacementShape = placementShape;
                _triangleShape = triangleShape;
            }

            public string ItemId { get; }
            public string DisplayName => ItemId;
            public Sprite Icon => null;
            public IPlacementShape PlacementShape { get; }
            public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
                => InventoryTopologyUtility.TryGet<TriangleTestTopology>(targetTopology, out _)
                    ? _triangleShape
                    : PlacementShape;
        }
    }
}
