using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UDND.Core;
using UDND.Examples.ShapedItems;
using UDND.Inventories;

namespace UDND.Tests.Inventories
{
    [TestFixture]
    public class HexPlacementTests
    {
        private static readonly HexOffsetLayout[] AllLayouts =
        {
            HexOffsetLayout.OddRow,
            HexOffsetLayout.EvenRow,
            HexOffsetLayout.OddColumn,
            HexOffsetLayout.EvenColumn
        };

        [Test]
        public void HexCoordinates_RoundTripBetweenOffsetAndAxial()
        {
            foreach (var layout in AllLayouts)
            {
                // Negative coordinates matter: a footprint anchored near an edge is resolved by
                // adding offsets that can point outside the grid before the bounds check runs.
                for (int row = -4; row <= 4; row++)
                {
                    for (int column = -4; column <= 4; column++)
                    {
                        var offsetCell = new Vector2Int(column, row);
                        var axial = HexCoordinateUtility.ToAxial(offsetCell, layout);

                        Assert.AreEqual(
                            offsetCell,
                            HexCoordinateUtility.ToOffset(axial, layout),
                            $"Round trip failed for {offsetCell} in {layout}");
                    }
                }
            }
        }

        [Test]
        public void HexRotation_SixStepsReturnToOrigin()
        {
            var cell = new Vector2Int(2, -3);

            Assert.AreEqual(cell, HexCoordinateUtility.Rotate(cell, 6));
            Assert.AreEqual(cell, HexCoordinateUtility.Rotate(cell, -6));
            Assert.AreNotEqual(cell, HexCoordinateUtility.Rotate(cell, 1));
        }

        [Test]
        public void HexRotation_PreservesDistanceFromOrigin()
        {
            var cell = new Vector2Int(2, 1);
            int expectedDistance = AxialDistance(cell);

            for (int steps = 1; steps < 6; steps++)
                Assert.AreEqual(expectedDistance, AxialDistance(HexCoordinateUtility.Rotate(cell, steps)));
        }

        [Test]
        public void Topology_IndexAndCellAgreeInBothDirections()
        {
            foreach (var layout in AllLayouts)
            {
                var topology = new HexGridTopology(5, 4, layout);

                for (int index = 0; index < topology.CellCount; index++)
                {
                    var cell = topology.ToCell(index);
                    Assert.IsTrue(topology.TryToIndex(cell, out int roundTripped), $"Cell {cell} is out of bounds in {layout}");
                    Assert.AreEqual(index, roundTripped);
                }
            }
        }

        [Test]
        public void Topology_RejectsCellsOutsideTheGrid()
        {
            var topology = new HexGridTopology(3, 3);

            Assert.IsFalse(topology.TryToIndex(HexCoordinateUtility.ToAxial(new Vector2Int(3, 0), HexOffsetLayout.OddRow), out _));
            Assert.IsFalse(topology.TryToIndex(HexCoordinateUtility.ToAxial(new Vector2Int(0, 3), HexOffsetLayout.OddRow), out _));
            Assert.IsFalse(topology.TryToIndex(HexCoordinateUtility.ToAxial(new Vector2Int(-1, 0), HexOffsetLayout.OddRow), out _));
        }

        [Test]
        public void Topology_HasSixOrientationsWithMatchingVisualAngles()
        {
            var topology = new HexGridTopology(4, 4);

            Assert.AreEqual(6, topology.OrientationCount);
            for (int orientation = 0; orientation < 6; orientation++)
            {
                float angle = topology.GetVisualAngleDegrees(orientation);
                Assert.AreEqual(-60f * orientation, angle, 0.001f);
                Assert.AreEqual(orientation, topology.GetOrientationForVisualAngleDegrees(angle));
            }

            Assert.AreEqual(0, topology.Rotate(5, 1));
        }

        [Test]
        public void OrientationProjection_BreaksHalfStepTiesTowardsTheNextStep()
        {
            var rect = new RectGridTopology(8, 8);
            var hex = new HexGridTopology(6, 6);

            // Every quarter turn is exactly half a hex step, so all of these are ties.
            Assert.AreEqual(0, OrientationStepUtility.Project(rect, 0, hex));
            Assert.AreEqual(2, OrientationStepUtility.Project(rect, 1, hex), "90 degrees");
            Assert.AreEqual(3, OrientationStepUtility.Project(rect, 2, hex), "180 degrees");
            Assert.AreEqual(5, OrientationStepUtility.Project(rect, 3, hex), "270 degrees");
        }

        [Test]
        public void OrientationProjection_CommutesWithTurningTheItem()
        {
            var rect = new RectGridTopology(8, 8);
            var hex = new HexGridTopology(6, 6);

            // The property the tie rule exists for: projecting an orientation and then turning it
            // has to land where turning first and projecting after does. A half turn is 2 steps on
            // the square grid and 3 on the hex one. Rounding ties to even breaks this, sending
            // 90 degrees to 2 but 270 degrees to 4 instead of 5.
            for (int orientation = 0; orientation < rect.OrientationCount; orientation++)
            {
                int projectedThenTurned = hex.Rotate(
                    OrientationStepUtility.Project(rect, orientation, hex),
                    hex.OrientationCount / 2);
                int turnedThenProjected = OrientationStepUtility.Project(
                    rect,
                    rect.Rotate(orientation, rect.OrientationCount / 2),
                    hex);

                Assert.AreEqual(
                    projectedThenTurned,
                    turnedThenProjected,
                    $"Half turn did not commute with projection at orientation {orientation}");
            }
        }

        [Test]
        public void OrientationProjection_KeepsExactAnglesExact()
        {
            var rect = new RectGridTopology(8, 8);
            var hex = new HexGridTopology(6, 6);

            // Angles that land on a step in both topologies must not be nudged by the tie rule.
            Assert.AreEqual(0, OrientationStepUtility.Project(hex, 0, rect));
            Assert.AreEqual(2, OrientationStepUtility.Project(hex, 3, rect), "180 degrees");

            for (int orientation = 0; orientation < hex.OrientationCount; orientation++)
            {
                Assert.AreEqual(
                    orientation,
                    OrientationStepUtility.Project(hex, orientation, hex),
                    "Projecting onto the same topology must be identity");
            }
        }

        [Test]
        public void SpriteTransform_AddsTheFootprintCorrectionOnTopOfTheOrientation()
        {
            var topology = new HexGridTopology(6, 6);
            // A square-grid 1x2 derives into a pair leaning south-east, which sits 60 degrees off
            // horizontal while the artwork points straight down; +30 turns the sprite onto it.
            var shape = StyledHexShape(
                new[] { Vector2Int.zero, new Vector2Int(0, 1) },
                new PlacementSpriteTransform(30f));

            for (int orientation = 0; orientation < 6; orientation++)
            {
                Assert.AreEqual(
                    -60f * orientation + 30f,
                    PlacementShapeUtility.GetSpriteTransform(topology, shape, orientation).AngleDegrees,
                    0.001f,
                    $"Orientation {orientation} lost the sprite correction");
            }
        }

        [Test]
        public void SpritePadding_TrimOneCellPerUnitRegardlessOfSlotSize()
        {
            // Half a cell off the left edge: the artwork starts at the middle of the leftmost cell.
            var padding = new PlacementSpritePadding(0.5f, 0f, 0f, 0f);

            // Measured in cells, so the same authored value holds at any slot size.
            Assert.AreEqual(new Vector2(50f, 0f), padding.GetSizeReduction(new Vector2(100f, 80f)));
            Assert.AreEqual(new Vector2(100f, 0f), padding.GetSizeReduction(new Vector2(200f, 80f)));

            // Trimming only the left edge slides what is left towards the right.
            Assert.AreEqual(new Vector2(25f, 0f), padding.GetCenterShift(new Vector2(100f, 80f)));
        }

        [Test]
        public void SpritePadding_TrimEachEdgeIndependently()
        {
            var padding = new PlacementSpritePadding(0.25f, 0.75f, 1f, 0f);
            var cell = new Vector2(80f, 40f);

            // Width loses left + right, height loses top + bottom.
            Assert.AreEqual(new Vector2(80f, 40f), padding.GetSizeReduction(cell));

            // Y points up here, so trimming the top pulls the centre down.
            var shift = padding.GetCenterShift(cell);
            Assert.AreEqual((0.25f - 0.75f) * 0.5f * 80f, shift.x, 0.001f);
            Assert.AreEqual((0f - 1f) * 0.5f * 40f, shift.y, 0.001f);

            Assert.IsFalse(padding.IsZero);
            Assert.IsTrue(new PlacementSpritePadding().IsZero);
        }

        [Test]
        public void SpriteTransform_ReadsTheItemsCorrectionsWithoutRebuildingTheShape()
        {
            // Adapters build their shape once and reuse it. Snapshotting the artwork corrections
            // there would mean editing an item did nothing until the shape was rebuilt, and
            // rebuilding on every read would allocate through every hover probe. Reading them from
            // the item keeps both: one shape instance, always-current corrections.
            var source = new MutableSpriteTransformSource
            {
                SpriteTransform = new PlacementSpriteTransform(30f, new PlacementSpritePadding(0.5f, 0f, 0f, 0f))
            };
            var shape = StyledHexShape(new[] { Vector2Int.zero }, correctionSource: source);
            IInventoryTopology topology = new SlotCountLimitedTopology(new HexGridTopology(6, 6), 36);

            Assert.AreEqual(30f, PlacementShapeUtility.GetSpriteTransform(topology, shape, 0).AngleDegrees, 0.001f);

            source.SpriteTransform = new PlacementSpriteTransform(-75f, new PlacementSpritePadding(0f, 0.25f, 0f, 0f));

            var updated = PlacementShapeUtility.GetSpriteTransform(topology, shape, 0);
            Assert.AreEqual(-75f, updated.AngleDegrees, 0.001f);
            Assert.AreEqual(0.25f, updated.Padding.Right, 0.001f);
            Assert.AreEqual(0f, updated.Padding.Left, 0.001f);
        }

        [Test]
        public void SpriteTransform_IsScopedToTheLatticeItWasAuthoredFor()
        {
            // Corrections belong to one lattice, not to the item as a whole: a turn that lines the
            // artwork up with hexes would be plain wrong on the square grid the sprite was drawn for.
            IInventoryTopology hexTopology = new HexGridTopology(6, 6);
            IInventoryTopology rectTopology = new RectGridTopology(6, 6);
            var adapter = new HexShapeAdapter(
                "topology-aware",
                new[] { Vector2Int.zero },
                new PlacementSpriteTransform(15f));

            var hexShape = PlacementShapeUtility.Resolve(adapter, hexTopology);
            var rectShape = PlacementShapeUtility.Resolve(adapter, rectTopology);
            Assert.AreEqual(15f,
                PlacementShapeUtility.GetSpriteTransform(hexTopology, hexShape, 0).AngleDegrees,
                0.001f);
            Assert.AreEqual(0f,
                PlacementShapeUtility.GetSpriteTransform(rectTopology, rectShape, 0).AngleDegrees,
                0.001f);
        }

        [Test]
        public void SpritePadding_DoNotTurnWithTheItem()
        {
            var topology = new HexGridTopology(6, 6);
            var padding = new PlacementSpritePadding(0.5f, 0f, 0f, 0f);
            var shape = StyledHexShape(
                new[] { Vector2Int.zero },
                new PlacementSpriteTransform(0f, padding));

            // Padding describe the artwork's own box, which is trimmed before the sprite is rotated,
            // so they must arrive unchanged at every orientation.
            for (int orientation = 0; orientation < 6; orientation++)
            {
                Assert.AreEqual(
                    padding,
                    PlacementShapeUtility.GetSpriteTransform(topology, shape, orientation).Padding,
                    $"Orientation {orientation} altered the padding");
            }
        }

        [Test]
        public void SpriteTransform_LeavesOrientationProjectionAlone()
        {
            var topology = new HexGridTopology(6, 6);
            var tilted = StyledHexShape(
                new[] { Vector2Int.zero },
                new PlacementSpriteTransform(30f, new PlacementSpritePadding(0.1f, 0.2f, 0f, 0f)));

            // The artwork correction must not leak into the angle orientations are projected by,
            // or an item would drift a step every time it crossed between topologies.
            for (int orientation = 0; orientation < 6; orientation++)
            {
                Assert.AreEqual(-60f * orientation, topology.GetVisualAngleDegrees(orientation), 0.001f);
                Assert.AreEqual(
                    orientation,
                    OrientationStepUtility.Project(topology, orientation, topology),
                    $"Orientation {orientation} did not survive a round trip");
            }

            Assert.AreEqual(30f,
                PlacementShapeUtility.GetSpriteTransform(topology, tilted, 0).AngleDegrees,
                0.001f);
        }

        [Test]
        public void SpriteTransform_DefaultsToTheOrientationAngleWithoutACorrection()
        {
            var hexTopology = new HexGridTopology(6, 6);
            var plainHexShape = new HexPlacementShape(new[] { Vector2Int.zero, new Vector2Int(1, 0) });
            var plain = PlacementShapeUtility.GetSpriteTransform(hexTopology, plainHexShape, 2);

            Assert.AreEqual(hexTopology.GetVisualAngleDegrees(2), plain.AngleDegrees, 0.001f);
            Assert.IsTrue(plain.Padding.IsZero);
            Assert.IsTrue(new PlacementSpriteTransform(0f).IsIdentity);

            // Square grids have no notion of a tilted footprint and fall back to the interface default.
            IInventoryTopology rectTopology = new RectGridTopology(4, 4);
            var rect = PlacementShapeUtility.GetSpriteTransform(
                rectTopology,
                new RectPlacementShape(2, 1),
                1);

            Assert.AreEqual(rectTopology.GetVisualAngleDegrees(1), rect.AngleDegrees, 0.001f);
            Assert.IsTrue(rect.Padding.IsZero);
        }

        [Test]
        public void SpriteTransform_SurvivesTheSlotCountLimitedWrapper()
        {
            // Inventories always wrap their topology, so the correction has to be forwarded or it
            // would work in isolation and vanish in a real inventory.
            IInventoryTopology wrapped = new SlotCountLimitedTopology(new HexGridTopology(6, 6), 36);
            var shape = StyledHexShape(
                new[] { Vector2Int.zero },
                new PlacementSpriteTransform(30f, new PlacementSpritePadding(0.5f, 0f, 0f, 0f)));

            Assert.AreEqual(30f,
                PlacementShapeUtility.GetSpriteTransform(wrapped, shape, 0).AngleDegrees,
                0.001f);
            Assert.AreEqual(0.5f,
                PlacementShapeUtility.GetSpriteTransform(wrapped, shape, 0).Padding.Left,
                0.001f);
            Assert.AreEqual(-30f,
                PlacementShapeUtility.GetSpriteTransform(wrapped, shape, 1).AngleDegrees,
                0.001f);
        }

        [Test]
        public void SpriteTransform_RotatesLocalInsetShiftIntoParentSpace()
        {
            var transform = new PlacementSpriteTransform(90f);

            var actual = transform.TransformLocalOffset(new Vector2(10f, 0f));

            Assert.AreEqual(0f, actual.x, 0.001f);
            Assert.AreEqual(10f, actual.y, 0.001f);
        }

        [Test]
        public void HexGridSize_IncludesShiftOnSingleEvenRowAndColumn()
        {
            var cellSize = new Vector2(80f, 100f);
            var spacing = new Vector2(4f, 6f);

            var evenRow = HexCoordinateUtility.GetGridSize(
                HexOffsetLayout.EvenRow, 1, 1, cellSize, spacing);
            var evenColumn = HexCoordinateUtility.GetGridSize(
                HexOffsetLayout.EvenColumn, 1, 1, cellSize, spacing);

            Assert.AreEqual(cellSize.x + (cellSize.x + spacing.x) * 0.5f, evenRow.x, 0.001f);
            Assert.AreEqual(cellSize.y + (cellSize.y + spacing.y) * 0.5f, evenColumn.y, 0.001f);
        }

        [Test]
        public void SpriteTransform_ReachesTheTopologyThroughTheItemAdapter()
        {
            var adapter = new HexShapeAdapter(
                "sword",
                new[] { Vector2Int.zero, new Vector2Int(0, 1) },
                new PlacementSpriteTransform(30f, new PlacementSpritePadding(0f, 0f, 0.25f, 0f)));

            IInventoryTopology topology = new SlotCountLimitedTopology(new HexGridTopology(6, 6), 36);
            var shape = PlacementShapeUtility.Resolve(adapter, topology);
            var spriteTransform = PlacementShapeUtility.GetSpriteTransform(topology, shape, 0);

            Assert.AreEqual(30f, spriteTransform.AngleDegrees, 0.001f);
            Assert.AreEqual(0.25f, spriteTransform.Padding.Top, 0.001f);
        }

        [Test]
        public void ShapedItemAdapter_FollowsTheAuthoredFootprintAfterItChanges()
        {
            // Editing an item in Play Mode has to move the cells it covers. The adapter caches its
            // shape — rebuilding it on every probe would allocate through every hover — so without
            // an invalidation signal the cache silently outlives the authoring it was built from.
            var item = ScriptableObject.CreateInstance<RectShapedItemExampleSO>();
            try
            {
                SetPrivate(item, "_width", 1);
                SetPrivate(item, "_height", 1);

                var adapter = new ShapedItemAdapter(item);
                Assert.AreEqual(
                    1,
                    adapter.GetPlacementShape(new RectGridTopology(4, 4)).GetOffsets(0).Count,
                    "A 1x1 item covers one cell");

                SetPrivate(item, "_width", 2);
                SetPrivate(item, "_height", 3);

                Assert.AreEqual(
                    6,
                    adapter.GetPlacementShape(new RectGridTopology(4, 4)).GetOffsets(0).Count,
                    "The footprint did not follow the item's new size");
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void ShapedItemAuthoringTypes_DeclareDataOnly()
        {
            var dataTypes = new[]
            {
                typeof(ShapedItemExampleSO),
                typeof(RectShapedItemExampleSO),
                typeof(ComplexShapedItemExampleSO),
                typeof(FootprintMask),
                typeof(SquareFootprintMask),
                typeof(HexFootprintMask),
                typeof(PlacementFootprintData),
                typeof(SquarePlacementFootprintData),
                typeof(HexPlacementFootprintData)
            };

            foreach (var type in dataTypes)
            {
                var behavior = type
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public |
                                BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(method => !method.IsSpecialName)
                    .Select(method => method.Name)
                    .ToArray();
                Assert.IsEmpty(
                    behavior,
                    $"{type.Name} must contain serialized data/accessors only; behavior belongs in the adapter.");
            }
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            // Walks up: a mask's shared fields are declared on its base, and GetField only looks at
            // the type it is called on.
            FieldInfo field = null;
            for (var type = target.GetType(); type != null && field == null; type = type.BaseType)
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(field, $"Field {fieldName} must exist");
            field.SetValue(target, value);
        }

        [Test]
        public void ShapedItemAdapter_ExposesCurrentAuthoringWithoutRebuildingPerAccess()
        {
            // Per-lattice masks live on the complex item; the plain one is a size and nothing else.
            var item = ScriptableObject.CreateInstance<ComplexShapedItemExampleSO>();
            try
            {
                var adapter = new ShapedItemAdapter(item);
                IInventoryTopology topology = new HexGridTopology(4, 4);
                var initialShape = adapter.GetPlacementShape(topology);

                // PlacementShape is read on every probe, preview and drop, and building it is not
                // cheap, so repeated reads must hand back the same instance.
                Assert.AreSame(initialShape, adapter.GetPlacementShape(topology),
                    "Resolving the shape must not rebuild it on every access");

                SetPrivate(GetHexData(item).Footprint, "_spriteAngle", 30f);

                // Artwork corrections are read from the mask as they are drawn, so an edit shows up
                // immediately — on the cached shape and on placements already holding it.
                var transform = PlacementShapeUtility.GetSpriteTransform(
                    topology,
                    adapter.GetPlacementShape(topology),
                    0);
                Assert.AreEqual(30f, transform.AngleDegrees, 0.001f);
                Assert.AreSame(initialShape, adapter.GetPlacementShape(topology),
                    "A correction change must not rebuild the footprint");
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void DragEntry_CarriesTheFootprintTheSourcePlacementWasCommittedWith()
        {
            var item = ScriptableObject.CreateInstance<RectShapedItemExampleSO>();
            try
            {
                var stack = ItemStackBuilder.Of(new ShapedItemAdapter(item));

                // The placement was committed with a footprint of its own; a later adapter for the
                // same item is a different instance, standing in for a re-authored footprint.
                var topology = new RectGridTopology(1, 1);
                var committedShape = new ShapedItemAdapter(item).GetPlacementShape(topology);
                var placement = new Placement(
                    Vector2Int.zero,
                    0,
                    0,
                    committedShape,
                    stack,
                    new[] { 0 },
                    new[] { Vector2Int.zero });

                Assert.AreNotSame(
                    committedShape,
                    PlacementShapeUtility.Resolve(stack.PrimaryAdapter, topology),
                    "Precondition: the adapter's own shape differs from the committed one");

                // The drag still has to describe the cells the source actually occupies, or the
                // recorded anchor and covered cells stop matching the footprint being moved.
                Assert.AreSame(
                    committedShape,
                    new DragEntry(stack, null, null, placement).Shape,
                    "A drag must carry the placement's committed footprint, not a newer authored one");
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void PlacementShape_KeepsCellCountAcrossAllOrientations()
        {
            var shape = new HexPlacementShape(new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(0, 1)
            });

            for (int orientation = 0; orientation < 6; orientation++)
            {
                var offsets = shape.GetOffsets(orientation);
                Assert.AreEqual(3, offsets.Count, $"Orientation {orientation} lost cells");
                Assert.AreEqual(3, offsets.Distinct().Count(), $"Orientation {orientation} has duplicate cells");
                // Every footprint is anchored at its own first occupied cell.
                Assert.AreEqual(Vector2Int.zero, offsets[0], $"Orientation {orientation} is not anchored");
            }
        }

        [Test]
        public void PlacementShape_OrientationsAreOrderedRowMajor()
        {
            var shape = new HexPlacementShape(new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(2, 0),
                new Vector2Int(0, 1)
            });

            for (int orientation = 0; orientation < 6; orientation++)
            {
                var offsets = shape.GetOffsets(orientation);
                for (int i = 1; i < offsets.Count; i++)
                {
                    Assert.LessOrEqual(
                        HexPlacementShape.CompareCells(offsets[i - 1], offsets[i]),
                        0,
                        $"Orientation {orientation} is not row-major ordered");
                }
            }
        }

        [Test]
        public void PlacementShape_ResolvesRectangularShapeAsAxialCells()
        {
            var resolved = HexPlacementShape.Resolve(new RectPlacementShape(2, 1), HexOffsetLayout.OddRow);

            CollectionAssert.AreEqual(
                new[] { Vector2Int.zero, new Vector2Int(1, 0) },
                resolved.GetOffsets(0));
        }

        [Test]
        public void PlacementShape_DerivesARectangleThroughTheGridsOwnStaggering()
        {
            // The same 1x2 asset, read by two inventories that stagger opposite lines. Reading it
            // through the item's own staggering instead would make one of the two wrong, which is
            // what an authored-once sheet layout used to do.
            var shape = new RectPlacementShape(1, 2);

            // Offsets are anchored at the footprint's first occupied cell, so the difference shows
            // in the second cell: south-east of the anchor under OddRow, south-west under EvenRow.
            CollectionAssert.AreEqual(
                new[] { Vector2Int.zero, new Vector2Int(0, 1) },
                new HexGridTopology(4, 4, HexOffsetLayout.OddRow).GetPlacementOffsets(shape, 0),
                "OddRow shifts odd rows, so the lower cell keeps its axial column");

            CollectionAssert.AreEqual(
                new[] { Vector2Int.zero, new Vector2Int(-1, 1) },
                new HexGridTopology(4, 4, HexOffsetLayout.EvenRow).GetPlacementOffsets(shape, 0),
                "EvenRow shifts the other line, so the pair leans the other way");
        }

        [Test]
        public void PlacementShape_PrefersAnAuthoredHexFootprint()
        {
            var hexShape = new HexPlacementShape(new[] { Vector2Int.zero, new Vector2Int(0, 1) });
            var selected = new StyledPlacementShape(
                hexShape,
                new MutableSpriteTransformSource());

            CollectionAssert.AreEqual(
                hexShape.GetOffsets(0),
                new HexGridTopology(6, 6).GetPlacementOffsets(selected, 0),
                "The selected hex footprint must reach the topology unchanged");
        }

        [Test]
        public void AuthoredHexFootprint_SurvivesResolutionThroughTheItemAdapter()
        {
            // The topology never sees the adapter, only the shape it resolves to. An authored hex
            // footprint therefore has to be reachable from that shape, or a hex inventory silently
            // falls back to reinterpreting the square-grid footprint.
            var adapter = new HexShapeAdapter(
                "torch",
                new[] { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(2, 0) });

            var topology = new HexGridTopology(6, 6);
            var resolvedShape = PlacementShapeUtility.Resolve(adapter, topology);
            var entry = new DragEntry(
                ItemStackBuilder.Of(adapter),
                null,
                null,
                orientationTopology: new RectGridTopology(6, 6));
            var projected = entry.WithOrientation(0, topology, resolvedShape);
            var offsets = topology.GetPlacementOffsets(resolvedShape, 0);

            Assert.AreSame(resolvedShape, projected.Shape,
                "The target-aware shape must reach presentation and anchor projection.");
            CollectionAssert.AreEqual(
                new[] { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(2, 0) },
                offsets);
        }

        [Test]
        public void StyledShape_BehavesLikeItsGeometryOnARectGrid()
        {
            var squareShape = new RectPlacementShape(2, 3);
            var styled = new StyledPlacementShape(
                squareShape,
                new MutableSpriteTransformSource());

            var topology = new RectGridTopology(8, 8);
            for (int orientation = 0; orientation < 4; orientation++)
            {
                CollectionAssert.AreEqual(
                    topology.GetPlacementOffsets(squareShape, orientation),
                    topology.GetPlacementOffsets(styled, orientation),
                    $"Orientation {orientation} diverged from the square-grid footprint");
            }
        }

        [Test]
        public void RotateOffset_MapsEveryCellOfTheFootprintOntoTheRotatedOne()
        {
            var topology = new HexGridTopology(8, 8);
            var shape = new HexPlacementShape(new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(0, 1)
            });

            for (int from = 0; from < 6; from++)
            {
                for (int to = 0; to < 6; to++)
                {
                    var sourceOffsets = topology.GetPlacementOffsets(shape, from);
                    var targetOffsets = topology.GetPlacementOffsets(shape, to);
                    var mapped = new HashSet<Vector2Int>();

                    foreach (var offset in sourceOffsets)
                    {
                        var rotated = topology.RotateOffset(offset, shape, from, to);
                        Assert.Contains(
                            rotated,
                            targetOffsets.ToList(),
                            $"{offset} rotated from {from} to {to} left the footprint");
                        Assert.IsTrue(mapped.Add(rotated), $"Rotation {from}->{to} is not injective");
                    }

                    Assert.AreEqual(targetOffsets.Count, mapped.Count);
                }
            }
        }

        [Test]
        public void SnapshotRestoredFootprint_CoversTheSameCellsItWasCapturedOn()
        {
            var topology = new HexGridTopology(6, 6);
            var shape = new HexPlacementShape(new[]
            {
                new Vector2Int(0, 0),
                new Vector2Int(1, 0),
                new Vector2Int(0, 1)
            });
            const int anchorIndex = 14;

            for (int orientation = 0; orientation < 6; orientation++)
            {
                var original = GetCoveredIndices(topology, shape, anchorIndex, orientation);
                Assert.AreEqual(3, original.Count, $"Orientation {orientation} lost cells before capture");

                // PlacementSnapshotCodec rebuilds a placement from the cell offsets it was stored
                // with, as a shape that only supports that one orientation. Deriving those cells
                // from orientation 0 again would turn the footprint a second time.
                var restoredShape = new OffsetPlacementShape(
                    topology.GetPlacementOffsets(shape, orientation),
                    orientation);

                CollectionAssert.AreEqual(
                    original,
                    GetCoveredIndices(topology, restoredShape, anchorIndex, orientation),
                    $"Restored placement moved at orientation {orientation}");
            }
        }

        [Test]
        public void Inventory_PlacesHexItemOnTheStaggeredNeighbourCells()
        {
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(4, 3)
                .WithFixedSlots(12)
                .Build();

            try
            {
                // A pair of hexes side by side: axial (0,0) and (1,0) are horizontal neighbours,
                // which on an odd-row sheet are simply the next column of the same row.
                var stack = ItemStackBuilder.Of(new HexShapeAdapter(
                    "torch",
                    new[] { Vector2Int.zero, new Vector2Int(1, 0) }));

                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, 4), out var placement));
                CollectionAssert.AreEqual(new[] { 4, 5 }, placement.CoveredIndices);
                Assert.AreSame(placement, inventory.GetPlacementAt(5));
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Test]
        public void Inventory_RotatedHexItemFollowsTheRowStagger()
        {
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(4, 3)
                .WithFixedSlots(12)
                .Build();

            try
            {
                var stack = ItemStackBuilder.Of(new HexShapeAdapter(
                    "torch",
                    new[] { Vector2Int.zero, new Vector2Int(1, 0) }));

                // One 60-degree turn sends the second cell to the south-east neighbour. Anchored on
                // row 0 (unshifted on an odd-row sheet) that neighbour is the same column one row down.
                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, 1, 1), out var placement));
                CollectionAssert.AreEqual(new[] { 1, 5 }, placement.CoveredIndices);
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Test]
        public void Inventory_RotatedHexItemLeansTheOtherWayOnAShiftedRow()
        {
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(4, 3)
                .WithFixedSlots(12)
                .Build();

            try
            {
                var stack = ItemStackBuilder.Of(new HexShapeAdapter(
                    "torch",
                    new[] { Vector2Int.zero, new Vector2Int(1, 0) }));

                // Index 6 sits on row 1, which an odd-row sheet shifts half a cell to the right, so
                // its south-east neighbour is the *next* column of row 2 rather than the same one.
                // Straight index arithmetic would get this wrong; the axial cell space does not.
                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, 6, 1), out var placement));
                CollectionAssert.AreEqual(new[] { 6, 11 }, placement.CoveredIndices);
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Test]
        public void Inventory_RejectsOverlappingHexFootprints()
        {
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(4, 3)
                .WithFixedSlots(12)
                .Build();

            try
            {
                var first = ItemStackBuilder.Of(new HexShapeAdapter(
                    "torch",
                    new[] { Vector2Int.zero, new Vector2Int(1, 0) }));
                var second = ItemStackBuilder.Of(new HexShapeAdapter(
                    "gem",
                    new[] { Vector2Int.zero }));

                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(first, 4), out _));
                Assert.IsFalse(inventory.CanPlace(new PlacementRequest(second, 5)));
                Assert.IsTrue(inventory.CanPlace(new PlacementRequest(second, 6)));
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Test]
        public void Inventory_RejectsFootprintsRunningOffTheGridEdge()
        {
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(4, 3)
                .WithFixedSlots(12)
                .Build();

            try
            {
                var stack = ItemStackBuilder.Of(new HexShapeAdapter(
                    "torch",
                    new[] { Vector2Int.zero, new Vector2Int(1, 0) }));

                // Index 3 is the last column of row 0; its eastern neighbour is outside the grid and
                // must not wrap onto the next row.
                Assert.IsFalse(inventory.CanPlace(new PlacementRequest(stack, 3)));
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Test]
        public void Inventory_ExposesHexTopologyThroughThePlacementContract()
        {
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(4, 3, HexOffsetLayout.EvenRow)
                .WithFixedSlots(12)
                .Build();

            try
            {
                Assert.IsTrue(inventory.UsesGridTopology);
                var hexTopology = inventory.PlacementTopology as HexGridPlacementTopology;
                Assert.IsNotNull(hexTopology, "The lattice is read off PlacementTopology, not off an is-hex flag.");
                Assert.AreEqual(6, inventory.Topology.OrientationCount);
                Assert.AreEqual(HexOffsetLayout.EvenRow, hexTopology.OffsetLayout);
                Assert.AreEqual(new GridTopology(4, 3), inventory.GridDimensions);
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        private static IReadOnlyList<int> GetCoveredIndices(
            HexGridTopology topology,
            IPlacementShape shape,
            int anchorIndex,
            int orientation)
            => PlacementCellUtility.GetCoveredIndices(
                anchorIndex,
                shape,
                orientation,
                topology,
                PlacementBoundsMode.RequireAllInBounds);

        [Test]
        public void SnapshotRollback_KeepsAFootprintThatCanStillBeTurned()
        {
            // The bug this pins: a rollback used to rebuild placements from their covered offsets,
            // which record one orientation only. On a rect grid asking such a shape for another
            // orientation yields no cells and the placement is refused — visibly wrong, but safe.
            // On a hex grid it used to fall through to a single cell at the origin, which places
            // successfully and silently frees every other cell the item covered.
            var inventory = new InventoryBuilder()
                .WithHexGridTopology(5, 5)
                .WithFixedSlots(25)
                .Build();

            try
            {
                var stack = ItemStackBuilder.Of(new HexShapeAdapter(
                    "spear",
                    new[] { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(2, 0) }));

                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, 0, 1), out var placed));
                Assert.AreEqual(3, placed.CoveredIndices.Count);

                var snapshot = inventory.CaptureSnapshot();
                Assert.IsTrue(inventory.RemovePlacement(placed));
                Assert.IsTrue(inventory.TryRestoreSnapshot(snapshot));

                var restored = inventory.GetPlacementAt(placed.AnchorIndex);
                Assert.IsNotNull(restored, "The rolled-back placement is gone");
                Assert.AreEqual(3, restored.CoveredIndices.Count, "Restoring lost cells");

                // The real damage only shows on the next turn, which is why restoring alone passing
                // was never enough to call the footprint intact.
                for (int orientation = 0; orientation < 6; orientation++)
                {
                    Assert.AreEqual(
                        3,
                        inventory.Topology.GetPlacementOffsets(restored.Shape, orientation).Count,
                        $"Restored footprint collapsed at orientation {orientation}");
                }
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        [Test]
        public void OrientationLockedFootprint_IsTurnedRatherThanCollapsed()
        {
            // Defence in depth for the same failure, at the level it actually happened: a shape that
            // knows exactly one orientation and is asked for a different one. Anyone hand-building
            // an InventoryPlacementState still reaches this path.
            var topology = new HexGridTopology(6, 6);
            var cells = new[] { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(1, 1) };
            var locked = new OffsetPlacementShape(cells, 2);

            CollectionAssert.AreEqual(
                cells,
                topology.GetPlacementOffsets(locked, 2),
                "The authored orientation must come back untouched");

            for (int orientation = 0; orientation < 6; orientation++)
            {
                Assert.AreEqual(
                    cells.Length,
                    topology.GetPlacementOffsets(locked, orientation).Count,
                    $"Orientation {orientation} lost cells");
            }
        }

        [Test]
        public void CustomPlacementTopology_DrivesAnInventoryWithoutTouchingTheCore()
        {
            // The extensibility claim, tested rather than asserted in a comment: a lattice declared
            // entirely outside the runtime assembly configures a stock UniversalInventory. If this
            // ever needs an edit inside UDND.Inventories, the claim has stopped being true.
            var inventory = new InventoryBuilder()
                .WithPlacementTopology(new ColumnMajorTestTopology(3, 2))
                .WithFixedSlots(6)
                .Build();

            try
            {
                Assert.IsInstanceOf<ColumnMajorTestTopology>(inventory.PlacementTopology);

                // Both traits are unlike anything built in, so an inventory that quietly fell back
                // to a square grid fails here instead of passing by luck.
                Assert.AreEqual(3, inventory.Topology.OrientationCount, "The lattice's own orientation count");
                Assert.AreEqual(
                    new Vector2Int(2, 0),
                    inventory.Topology.ToCell(4),
                    "Slot 4 is column-major cell (2,0); row-major would make it (1,1)");

                // Dimensions came from the lattice, not from a field on the inventory.
                Assert.AreEqual(6, inventory.Topology.CellCount);

                var stack = ItemStackBuilder.Of(new HexShapeAdapter("rod", new[] { Vector2Int.zero }));
                Assert.IsTrue(inventory.TryPlace(new PlacementRequest(stack, 4), out var placement));
                CollectionAssert.AreEqual(new[] { 4 }, placement.CoveredIndices);
            }
            finally
            {
                InventoryBuilder.Destroy(inventory);
            }
        }

        /// <summary>
        /// A lattice declared outside the runtime assembly, existing only to prove one can be. It is
        /// a columns x rows grid indexed <b>column-major</b> and turning in three steps rather than
        /// four — deliberately unlike every built-in lattice, so the test can tell the inventory
        /// really used it apart from the inventory quietly defaulting to squares.
        ///
        /// It also shows the expected shape of such an extension: the authored values live on the
        /// serialized class, and the topology itself is a plain struct built from them.
        /// </summary>
        private sealed class ColumnMajorTestTopology : PlacementTopologyBase
        {
            private readonly int _columns;
            private readonly int _rows;

            public ColumnMajorTestTopology(int columns, int rows)
            {
                _columns = Mathf.Max(1, columns);
                _rows = Mathf.Max(1, rows);
            }

            public override string Fingerprint => $"ColumnMajor {_columns}x{_rows}";

            protected override IInventoryTopology CreateTopology() => new Lattice(_columns, _rows);

            private readonly struct Lattice : IInventoryTopology
            {
                private const int Orientations = 3;
                private const float DegreesPerStep = 360f / Orientations;

                private readonly int _columns;
                private readonly int _rows;

                public Lattice(int columns, int rows)
                {
                    _columns = columns;
                    _rows = rows;
                }

                public int CellCount => _columns * _rows;
                public int OrientationCount => Orientations;

                public bool Contains(Vector2Int cell)
                    => cell.x >= 0 && cell.y >= 0 && cell.x < _columns && cell.y < _rows;

                public bool TryToIndex(Vector2Int cell, out int index)
                {
                    if (!Contains(cell))
                    {
                        index = -1;
                        return false;
                    }

                    index = cell.x * _rows + cell.y;
                    return true;
                }

                public Vector2Int ToCell(int index)
                    => new Vector2Int(index / _rows, index % _rows);

                public bool IsValidIndex(int index) => index >= 0 && index < CellCount;

                public int NormalizeOrientation(int orientation)
                    => OrientationStepUtility.Normalize(orientation, Orientations);

                public int Rotate(int orientation, int steps)
                    => OrientationStepUtility.Rotate(orientation, steps, Orientations);

                public float GetVisualAngleDegrees(int orientation)
                    => -DegreesPerStep * NormalizeOrientation(orientation);

                public int GetOrientationForVisualAngleDegrees(float angle)
                    => OrientationStepUtility.FromVisualAngleDegrees(angle, DegreesPerStep, Orientations);

                public Vector2Int RotateOffset(Vector2Int offset, IPlacementShape shape, int from, int to)
                    => offset;

                public IReadOnlyList<Vector2Int> GetPlacementOffsets(IPlacementShape shape, int orientation)
                    => shape?.GetOffsets(0) ?? new[] { Vector2Int.zero };

                public Vector2Int ProjectGrabOffset(Vector2Int offset, IPlacementShape sourceShape,
                    int sourceOrientation, IInventoryTopology sourceTopology,
                    IPlacementShape targetShape, int targetOrientation)
                    => InventoryTopologyDefaults.ProjectGrabOffset(offset, sourceShape, sourceOrientation,
                        sourceTopology, targetShape, targetOrientation, this);

                public PlacementCells GetPlacementCells(Vector2Int anchorCell,
                    IPlacementShape shape, int orientation)
                    => new PlacementCells(anchorCell, GetPlacementOffsets(shape, orientation));

                public Vector2Int GetGrabOffset(Vector2Int anchorCell, Vector2Int grabbedCell,
                    IPlacementShape shape, int orientation)
                    => InventoryTopologyDefaults.GetGrabOffset(
                        GetPlacementOffsets(shape, orientation),
                        GetPlacementCells(anchorCell, shape, orientation),
                        grabbedCell);

                public bool TryResolveAnchorCell(Vector2Int hoveredCell, Vector2Int grabOffset,
                    IPlacementShape shape, int orientation, out Vector2Int anchorCell)
                    => InventoryTopologyDefaults.TryResolveAnchorCell(hoveredCell, grabOffset, out anchorCell);

                public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
                    IInventoryTopology sourceTopology, Vector2Int targetOrigin)
                    => InventoryTopologyDefaults.ProjectRelativeCell(cell, sourceOrigin, targetOrigin);
            }
        }

        private sealed class MutableSpriteTransformSource : IPlacementSpriteTransformSource
        {
            public PlacementSpriteTransform SpriteTransform { get; set; }
        }

        /// <summary>
        /// A final hex shape with a live artwork correction, matching what the topology-aware item
        /// provider returns after it has selected the target's source.
        /// </summary>
        private static IPlacementShape StyledHexShape(
            IReadOnlyList<Vector2Int> axialCells,
            PlacementSpriteTransform correction = default,
            IPlacementSpriteTransformSource correctionSource = null)
            => new StyledPlacementShape(
                new HexPlacementShape(axialCells),
                correctionSource ?? new MutableSpriteTransformSource { SpriteTransform = correction });

        private static HexPlacementFootprintData GetHexData(ComplexShapedItemExampleSO item)
        {
            foreach (var footprint in item.Footprints)
            {
                if (footprint is HexPlacementFootprintData hex)
                    return hex;
            }

            Assert.Fail("Complex item must contain hex footprint data");
            return null;
        }

        private static int AxialDistance(Vector2Int axial)
        {
            int x = axial.x;
            int z = axial.y;
            int y = -x - z;
            return (Mathf.Abs(x) + Mathf.Abs(y) + Mathf.Abs(z)) / 2;
        }

        // Mirrors ShapedItemAdapter: selection happens with the target topology before geometry is used.
        private sealed class HexShapeAdapter : IItemAdapter, IItemPlacementShapeProvider
        {
            public HexShapeAdapter(
                string itemId,
                IReadOnlyList<Vector2Int> axialCells,
                PlacementSpriteTransform spriteTransform = default)
            {
                ItemId = itemId;
                DisplayName = itemId;
                HexShape = StyledHexShape(axialCells, spriteTransform);
            }

            public string ItemId { get; }
            public string DisplayName { get; }
            public Sprite Icon => null;
            private IPlacementShape HexShape { get; }
            public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
                => InventoryTopologyUtility.TryGet<HexGridTopology>(targetTopology, out _)
                    ? HexShape
                    : RectPlacementShape.One;
        }

    }
}
