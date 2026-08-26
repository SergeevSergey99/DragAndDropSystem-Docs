using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// Optional contract for a placement shape that also knows its hexagonal footprint.
    /// A square-grid shape and a hex shape describe the same item with different cell sets, so an
    /// item that must look right in both kinds of inventory carries both and lets the target
    /// topology pick: <see cref="RectGridTopology"/> uses the shape itself,
    /// <see cref="HexGridTopology"/> uses the <see cref="HexPlacementShape"/> behind <see cref="HexShape"/>.
    ///
    /// This belongs on the <b>shape</b>, not on the item adapter: a topology is only ever handed an
    /// <see cref="IPlacementShape"/> and cannot reach back to the adapter. Adapters that describe
    /// both footprints pair them with <see cref="DualTopologyPlacementShape"/>.
    /// </summary>
    public interface IHexPlacementShapeProvider
    {
        IPlacementShape HexShape { get; }
    }

    /// <summary>
    /// Pairs an item's square-grid footprint with its hexagonal one in a single shape, so the same
    /// item can be placed in either kind of inventory and each topology reads the footprint meant
    /// for it. Behaves exactly like the square-grid shape it wraps for everything else.
    /// </summary>
    public sealed class DualTopologyPlacementShape : IPlacementShape, IHexPlacementShapeProvider
    {
        private readonly IPlacementShape _squareGridShape;

        public DualTopologyPlacementShape(IPlacementShape squareGridShape, IPlacementShape hexShape)
        {
            _squareGridShape = squareGridShape ?? RectPlacementShape.One;
            HexShape = hexShape ?? HexPlacementShape.One;
        }

        public IPlacementShape SquareGridShape => _squareGridShape;
        public IPlacementShape HexShape { get; }

        public IReadOnlyList<Vector2Int> GetOffsets(int orientation)
            => _squareGridShape.GetOffsets(orientation);

        public bool SupportsOrientation(int orientation)
            => _squareGridShape.SupportsOrientation(orientation);
    }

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

        // Keyed on the square-grid shape it was derived from, so a converted footprint is built once
        // per item shape and released together with it.
        private static readonly ConditionalWeakTable<IPlacementShape, HexPlacementShape> ConvertedShapes =
            new ConditionalWeakTable<IPlacementShape, HexPlacementShape>();

        private readonly IReadOnlyList<Vector2Int>[] _offsetsByOrientation;

        private readonly PlacementSpriteTransform _spriteTransform;
        private readonly IPlacementSpriteTransformSource _spriteTransformSource;

        public HexPlacementShape(IReadOnlyList<Vector2Int> axialCells, PlacementSpriteTransform spriteTransform = default)
            : this(axialCells, spriteTransform, null)
        {
        }

        /// <summary>
        /// Footprint whose artwork corrections are read from <paramref name="spriteTransformSource"/>
        /// each time they are drawn, so editing the item shows up immediately — including on
        /// placements that already hold this shape.
        /// </summary>
        public HexPlacementShape(
            IReadOnlyList<Vector2Int> axialCells,
            IPlacementSpriteTransformSource spriteTransformSource)
            : this(axialCells, default, spriteTransformSource)
        {
        }

        private HexPlacementShape(
            IReadOnlyList<Vector2Int> axialCells,
            PlacementSpriteTransform spriteTransform,
            IPlacementSpriteTransformSource spriteTransformSource)
        {
            _spriteTransform = spriteTransform;
            _spriteTransformSource = spriteTransformSource;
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
        /// Corrections applied to the item's artwork on top of its orientation. A footprint that
        /// runs diagonally across the hex grid — anything derived from a square grid rectangle, for
        /// one — is drawn from a sprite that was never tilted or nudged to match, and this is that
        /// correction. It affects drawing only, never which cells are covered.
        /// </summary>
        public PlacementSpriteTransform SpriteTransform
            => _spriteTransformSource?.SpriteTransform ?? _spriteTransform;

        /// <summary>
        /// Hex footprint to use for an arbitrary placement shape. Shapes that carry an authored hex
        /// footprint supply it through <see cref="IHexPlacementShapeProvider"/>; anything else has
        /// its orientation-0 offsets reinterpreted as axial cells, which turns a WxH rectangle into
        /// the equivalent hex rhombus.
        /// </summary>
        public static HexPlacementShape Resolve(IPlacementShape shape)
        {
            if (shape is IHexPlacementShapeProvider provider && provider.HexShape != null)
                shape = provider.HexShape;

            switch (shape)
            {
                case null:
                    return One;
                case HexPlacementShape hexShape:
                    return hexShape;
                default:
                    return ConvertedShapes.GetValue(shape, CreateFromSquareGridShape);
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

        private static HexPlacementShape CreateFromSquareGridShape(IPlacementShape shape)
        {
            var offsets = shape.SupportsOrientation(0) ? shape.GetOffsets(0) : null;
            return new HexPlacementShape(offsets);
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
        {
            var result = new Vector2Int[cells.Length];
            for (int i = 0; i < cells.Length; i++)
                result[i] = HexCoordinateUtility.Rotate(cells[i], 1);
            return result;
        }
    }
}
