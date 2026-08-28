using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// Hexagonal footprint authored as a set of axial cell offsets (q, r).
    /// Axial coordinates are used instead of staggered offset coordinates because only they are
    /// translation invariant: a footprint may be added to any anchor cell without depending on the
    /// anchor's row/column parity. <see cref="HexGridTopology"/> converts to and from the staggered
    /// coordinates the slot indices are laid out in.
    ///
    /// Precomputes the six 60-degree rotations, mirroring <see cref="ComplexPlacementShape"/>'s
    /// 4-step model for square grids.
    /// </summary>
    public sealed class HexPlacementShape : IPlacementShape
    {
        private const int OrientationSteps = HexCoordinateUtility.OrientationCount;

        // Keyed on the shape a footprint was derived from, so the conversion happens once per item
        // shape and is released together with it. One entry per staggering, because deriving a
        // footprint from a rectangle reads it through the staggering of the grid it lands on.
        private static readonly ConditionalWeakTable<IPlacementShape, HexPlacementShape[]> ConvertedShapes =
            new ConditionalWeakTable<IPlacementShape, HexPlacementShape[]>();

        private const int OffsetLayoutCount = 4;

        private readonly IReadOnlyList<Vector2Int>[] _offsetsByOrientation;

        public HexPlacementShape(IReadOnlyList<Vector2Int> axialCells)
        {
            var current = CopyCells(axialCells);
            _offsetsByOrientation = new IReadOnlyList<Vector2Int>[OrientationSteps];

            for (int step = 0; step < OrientationSteps; step++)
            {
                // Row-major (r, then q) keeps covered indices ascending: staggered column is
                // monotonic in q for a fixed row, so this order survives the axial -> index mapping.
                Array.Sort(current, CompareCells);
                // Anchor the footprint at its first occupied cell rather than at a bounding-box
                // corner, which for a hex ring can be a cell the item does not occupy.
                _offsetsByOrientation[step] = RebaseToFirstOccupied(current);
                current = RotateClockwise(current);
            }
        }

        public static HexPlacementShape One { get; } = new HexPlacementShape(new[] { Vector2Int.zero });

        /// <summary>
        /// Hex footprint to use for an arbitrary placement shape. Callers hand in the shape the hex
        /// variant key already resolved to (see <see cref="PlacementShapeUtility.ResolveVariant"/>);
        /// anything that is not already a hex footprint has its orientation-0 offsets read as
        /// staggered cells of <paramref name="layout"/> and converted to axial, which turns a WxH
        /// block into the patch of hexes drawn in the same place.
        ///
        /// The staggering is the target grid's, not the item's: the same asset then covers the cells
        /// it visually should in an OddRow inventory and in an EvenRow one, instead of being correct
        /// in whichever of the two it happened to be authored against.
        /// </summary>
        public static HexPlacementShape Resolve(IPlacementShape shape, HexOffsetLayout layout)
        {
            switch (shape)
            {
                case null:
                    return One;
                case HexPlacementShape hexShape:
                    // Already authored in axial cells, which are staggering-independent.
                    return hexShape;
                default:
                    var byLayout = ConvertedShapes.GetValue(shape, _ => new HexPlacementShape[OffsetLayoutCount]);
                    int index = (int)layout;
                    if (index < 0 || index >= OffsetLayoutCount)
                        index = 0;

                    return byLayout[index] ??= CreateFromSquareGridShape(shape, layout);
            }
        }

        public IReadOnlyList<Vector2Int> GetOffsets(int orientation)
            => _offsetsByOrientation[OrientationStepUtility.Normalize(orientation, OrientationSteps)];

        public bool SupportsOrientation(int orientation) => true;

        /// <summary>
        /// Row-major cell order shared by the shape's own normalization and by
        /// <see cref="HexGridTopology.RotateOffset"/>, which has to agree on which cell is "first"
        /// to rebase a rotated footprint onto the same anchor.
        /// </summary>
        public static int CompareCells(Vector2Int a, Vector2Int b)
        {
            int byRow = a.y.CompareTo(b.y);
            return byRow != 0 ? byRow : a.x.CompareTo(b.x);
        }

        private static HexPlacementShape CreateFromSquareGridShape(
            IPlacementShape shape,
            HexOffsetLayout layout)
        {
            if (shape.SupportsOrientation(0))
                return new HexPlacementShape(ToAxialCells(shape.GetOffsets(0), layout));

            // The shape knows exactly one orientation and it is not 0 — a footprint rebuilt from a
            // snapshot that predates captured shapes, typically. Those cells came out of a hex
            // topology and are already axial, so they are turned back to orientation 0 and not
            // converted again. Reading nothing instead would leave a single cell at the origin, and
            // unlike an empty footprint that one places successfully, silently freeing every other
            // cell the item used to cover.
            for (int orientation = 1; orientation < OrientationSteps; orientation++)
            {
                if (!shape.SupportsOrientation(orientation))
                    continue;

                var authored = shape.GetOffsets(orientation);
                if (authored == null || authored.Count == 0)
                    break;

                return new HexPlacementShape(RotateCells(CopyCells(authored), -orientation));
            }

            return One;
        }

        private static Vector2Int[] ToAxialCells(IReadOnlyList<Vector2Int> offsetCells, HexOffsetLayout layout)
        {
            if (offsetCells == null || offsetCells.Count == 0)
                return new[] { Vector2Int.zero };

            var result = new Vector2Int[offsetCells.Count];
            for (int i = 0; i < offsetCells.Count; i++)
                result[i] = HexCoordinateUtility.ToAxial(offsetCells[i], layout);
            return result;
        }

        private static Vector2Int[] CopyCells(IReadOnlyList<Vector2Int> cells)
        {
            if (cells == null || cells.Count == 0)
                return new[] { Vector2Int.zero };

            var unique = new List<Vector2Int>(cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                if (!unique.Contains(cells[i]))
                    unique.Add(cells[i]);
            }

            return unique.ToArray();
        }

        private static IReadOnlyList<Vector2Int> RebaseToFirstOccupied(Vector2Int[] sortedCells)
        {
            var origin = sortedCells[0];
            var result = new Vector2Int[sortedCells.Length];
            for (int i = 0; i < sortedCells.Length; i++)
                result[i] = sortedCells[i] - origin;
            return Array.AsReadOnly(result);
        }

        private static Vector2Int[] RotateClockwise(Vector2Int[] cells)
            => RotateCells(cells, 1);

        /// <summary>
        /// Turns every cell by <paramref name="steps"/> 60-degree steps around the axial origin.
        /// Negative steps turn the other way. Rotating a set of axial cells about any point yields a
        /// congruent set, so the caller is free to rebase the result onto whichever anchor it wants.
        /// </summary>
        private static Vector2Int[] RotateCells(Vector2Int[] cells, int steps)
        {
            var result = new Vector2Int[cells.Length];
            for (int i = 0; i < cells.Length; i++)
                result[i] = HexCoordinateUtility.Rotate(cells[i], steps);
            return result;
        }
    }
}
