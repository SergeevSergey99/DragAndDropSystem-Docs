using System;
using System.Collections.Generic;
using UnityEngine;

namespace UDND.Core
{
    public interface IPlacementShape
    {
        IReadOnlyList<Vector2Int> GetOffsets(int orientation);
        bool SupportsOrientation(int orientation);
    }

    public interface IItemPlacementShapeProvider
    {
        IPlacementShape PlacementShape { get; }
    }

    /// <summary>
    /// What one item knows about a single lattice: the cells it covers there, and how its artwork
    /// has to be corrected to sit on them. Both are optional and independent — an item may need a
    /// footprint of its own, only a drawing correction, or both.
    /// </summary>
    public readonly struct PlacementShapeVariant
    {
        public PlacementShapeVariant(
            string key,
            IPlacementShape shape = null,
            IPlacementSpriteTransformSource spriteTransformSource = null)
        {
            Key = key;
            Shape = shape;
            SpriteTransformSource = spriteTransformSource;
        }

        /// <summary>The lattice this describes, matching that topology's <see cref="IInventoryTopology.ShapeVariantKey"/>.</summary>
        public string Key { get; }

        /// <summary>Cells covered on that lattice, or null to let the topology derive them from the base footprint.</summary>
        public IPlacementShape Shape { get; }

        /// <summary>
        /// Artwork correction for that lattice, read on every draw so re-authoring an item shows up
        /// immediately. Null means the artwork needs no correction there.
        /// </summary>
        public IPlacementSpriteTransformSource SpriteTransformSource { get; }
    }

    /// <summary>
    /// A shape that also carries what an item knows about lattices its base footprint does not
    /// describe.
    ///
    /// The same item covers different cells on different lattices — a 1x2 rectangle is a pair of
    /// hexes leaning south-east, and would be something else again on triangles — and its artwork
    /// may need turning or trimming to sit on them. Those travel together on the shape rather than
    /// on the item adapter, because a topology is only ever handed an <see cref="IPlacementShape"/>
    /// and cannot reach back to the adapter.
    ///
    /// Each topology looks its own entry up under <see cref="IInventoryTopology.ShapeVariantKey"/>,
    /// so adding a lattice never means adding an interface here: the new topology picks a key, items
    /// that care register a variant under it, and everything else falls back to the base shape.
    /// </summary>
    public interface IPlacementShapeVariants
    {
        /// <summary>
        /// The footprint registered under <paramref name="variantKey"/>, if there is one. Returning
        /// false means the base shape is what that lattice should derive its cells from.
        /// </summary>
        bool TryGetVariant(string variantKey, out IPlacementShape shape);

        /// <summary>
        /// Artwork correction registered under <paramref name="variantKey"/>, or
        /// <see cref="PlacementSpriteTransform.None"/> when the artwork needs none there.
        /// </summary>
        PlacementSpriteTransform GetVariantSpriteTransform(string variantKey);
    }

    /// <summary>
    /// Pairs a base footprint with any number of lattice-specific variants, so a single item can be
    /// placed in inventories of different cell shapes and each topology reads what was meant for it.
    /// Behaves exactly like the base shape for everything else.
    /// </summary>
    public sealed class VariantPlacementShape : IPlacementShape, IPlacementShapeVariants
    {
        private readonly IPlacementShape _baseShape;
        private readonly Dictionary<string, PlacementShapeVariant> _variants;

        public VariantPlacementShape(
            IPlacementShape baseShape,
            IReadOnlyList<PlacementShapeVariant> variants = null)
        {
            _baseShape = baseShape ?? RectPlacementShape.One;
            if (variants == null || variants.Count == 0)
                return;

            _variants = new Dictionary<string, PlacementShapeVariant>(variants.Count);
            for (int i = 0; i < variants.Count; i++)
            {
                var variant = variants[i];
                if (!string.IsNullOrEmpty(variant.Key))
                    _variants[variant.Key] = variant;
            }
        }

        /// <summary>The footprint any lattice without a variant of its own derives its cells from.</summary>
        public IPlacementShape BaseShape => _baseShape;

        public bool TryGetVariant(string variantKey, out IPlacementShape shape)
        {
            shape = null;
            if (string.IsNullOrEmpty(variantKey) || _variants == null)
                return false;

            if (!_variants.TryGetValue(variantKey, out var variant) || variant.Shape == null)
                return false;

            shape = variant.Shape;
            return true;
        }

        public PlacementSpriteTransform GetVariantSpriteTransform(string variantKey)
        {
            if (string.IsNullOrEmpty(variantKey) || _variants == null)
                return PlacementSpriteTransform.None;

            return _variants.TryGetValue(variantKey, out var variant)
                ? variant.SpriteTransformSource?.SpriteTransform ?? PlacementSpriteTransform.None
                : PlacementSpriteTransform.None;
        }

        public IReadOnlyList<Vector2Int> GetOffsets(int orientation)
            => _baseShape.GetOffsets(orientation);

        public bool SupportsOrientation(int orientation)
            => _baseShape.SupportsOrientation(orientation);
    }

    public sealed class RectPlacementShape : IPlacementShape, IEquatable<RectPlacementShape>
    {
        private readonly IReadOnlyList<Vector2Int>[] _offsetsByOrientation;

        public RectPlacementShape(int width, int height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            _offsetsByOrientation = new[]
            {
                BuildOffsets(Width, Height),
                BuildOffsets(Height, Width),
                BuildOffsets(Width, Height),
                BuildOffsets(Height, Width)
            };
        }

        public int Width { get; }
        public int Height { get; }

        public static RectPlacementShape One { get; } = new RectPlacementShape(1, 1);

        public IReadOnlyList<Vector2Int> GetOffsets(int orientation)
            => _offsetsByOrientation[NormalizeOrientationIndex(orientation)];

        public bool SupportsOrientation(int orientation) => true;

        public bool Equals(RectPlacementShape other)
            => other != null && Width == other.Width && Height == other.Height;

        public override bool Equals(object obj) => obj is RectPlacementShape other && Equals(other);
        public override int GetHashCode() => (Width * 397) ^ Height;
        public override string ToString() => $"{Width}x{Height}";

        private static IReadOnlyList<Vector2Int> BuildOffsets(int width, int height)
        {
            var offsets = new Vector2Int[Math.Max(1, width) * Math.Max(1, height)];
            int index = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                    offsets[index++] = new Vector2Int(x, y);
            }

            return Array.AsReadOnly(offsets);
        }

        private static int NormalizeOrientationIndex(int orientation)
            => OrientationStepUtility.Normalize(orientation, 4);
    }

    public sealed class OffsetPlacementShape : IPlacementShape
    {
        private readonly IReadOnlyList<Vector2Int> _offsets;
        private readonly int _supportedOrientation;

        public OffsetPlacementShape(
            IReadOnlyList<Vector2Int> offsets,
            int supportedOrientation = 0)
        {
            _offsets = CopyOffsets(offsets);
            _supportedOrientation = supportedOrientation;
        }

        public IReadOnlyList<Vector2Int> GetOffsets(int orientation)
            => SupportsOrientation(orientation) ? _offsets : Array.Empty<Vector2Int>();

        public bool SupportsOrientation(int orientation)
            => orientation == _supportedOrientation;

        private static IReadOnlyList<Vector2Int> CopyOffsets(IReadOnlyList<Vector2Int> offsets)
        {
            if (offsets == null || offsets.Count == 0)
                return Array.AsReadOnly(new[] { Vector2Int.zero });

            var copy = new Vector2Int[offsets.Count];
            for (int i = 0; i < offsets.Count; i++)
                copy[i] = offsets[i];
            return Array.AsReadOnly(copy);
        }
    }

    /// <summary>
    /// Arbitrary (non-rectangular) footprint authored as a set of cell offsets.
    /// Precomputes the four 90-degree rotations using the same per-cell transform as
    /// <see cref="RectGridTopology.RotateOffset"/>, so covered cells stay consistent with the
    /// topology's grab-offset rotation. Mirrors <see cref="RectPlacementShape"/>'s 4-step model.
    /// </summary>
    public sealed class ComplexPlacementShape : IPlacementShape
    {
        private const int OrientationSteps = 4;

        private readonly IReadOnlyList<Vector2Int>[] _offsetsByOrientation;

        public ComplexPlacementShape(IReadOnlyList<Vector2Int> offsets)
        {
            var normalized = Normalize(offsets);
            _offsetsByOrientation = new IReadOnlyList<Vector2Int>[OrientationSteps];

            var current = normalized;
            for (int step = 0; step < OrientationSteps; step++)
            {
                // Order cells row-major so covered indices stay ascending and deterministic,
                // matching RectPlacementShape and the rest of the placement code.
                Array.Sort(current, CompareCells);
                // Anchor the footprint at its first occupied cell (row-major), not the bounding-box
                // corner: the corner can be an empty notch, so anchoring there would let the anchor
                // index name a cell the item doesn't occupy. The rotation chain below keeps operating
                // on the bbox-normalized `current`; only the stored copy is rebased to first-occupied.
                _offsetsByOrientation[step] = RebaseToFirstOccupied(current);
                current = RotateClockwise(current);
            }
        }

        private static IReadOnlyList<Vector2Int> RebaseToFirstOccupied(Vector2Int[] sortedOffsets)
        {
            var origin = sortedOffsets[0];
            var result = new Vector2Int[sortedOffsets.Length];
            for (int i = 0; i < sortedOffsets.Length; i++)
                result[i] = sortedOffsets[i] - origin;
            return Array.AsReadOnly(result);
        }

        private static int CompareCells(Vector2Int a, Vector2Int b)
        {
            int byY = a.y.CompareTo(b.y);
            return byY != 0 ? byY : a.x.CompareTo(b.x);
        }

        public IReadOnlyList<Vector2Int> GetOffsets(int orientation)
            => _offsetsByOrientation[OrientationStepUtility.Normalize(orientation, OrientationSteps)];

        public bool SupportsOrientation(int orientation) => true;

        private static Vector2Int[] Normalize(IReadOnlyList<Vector2Int> offsets)
        {
            if (offsets == null || offsets.Count == 0)
                return new[] { Vector2Int.zero };

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            for (int i = 0; i < offsets.Count; i++)
            {
                minX = Math.Min(minX, offsets[i].x);
                minY = Math.Min(minY, offsets[i].y);
            }

            var result = new Vector2Int[offsets.Count];
            for (int i = 0; i < offsets.Count; i++)
                result[i] = new Vector2Int(offsets[i].x - minX, offsets[i].y - minY);
            return result;
        }

        private static Vector2Int[] RotateClockwise(Vector2Int[] offsets)
        {
            var size = PlacementShapeUtility.GetBoundingSize(offsets);
            var result = new Vector2Int[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
                result[i] = new Vector2Int(size.y - 1 - offsets[i].y, offsets[i].x);
            return result;
        }
    }

    public static class PlacementShapeUtility
    {
        public static IPlacementShape Resolve(IItemAdapter adapter)
        {
            if (adapter is IItemPlacementShapeProvider shapeProvider)
            {
                var shape = shapeProvider.PlacementShape;
                if (shape != null)
                    return shape;
            }

            return RectPlacementShape.One;
        }

        public static IPlacementShape FromRectSize(Vector2Int size)
        {
            return new RectPlacementShape(size.x, size.y);
        }

        /// <summary>
        /// The footprint <paramref name="variantKey"/>'s lattice should read. Shapes that carry no
        /// variant for it — the common case — answer with themselves, so a topology can call this
        /// unconditionally instead of testing for a variant-carrying shape first.
        /// </summary>
        public static IPlacementShape ResolveVariant(IPlacementShape shape, string variantKey)
        {
            if (string.IsNullOrEmpty(variantKey))
                return shape;

            return shape is IPlacementShapeVariants variants &&
                   variants.TryGetVariant(variantKey, out var variant)
                ? variant
                : shape;
        }

        /// <summary>
        /// Artwork correction the item authored for <paramref name="variantKey"/>'s lattice, or
        /// <see cref="PlacementSpriteTransform.None"/> when it authored none. Presentation only —
        /// this never changes which cells an item covers.
        /// </summary>
        public static PlacementSpriteTransform ResolveVariantSpriteTransform(
            IPlacementShape shape,
            string variantKey)
        {
            if (string.IsNullOrEmpty(variantKey) || shape is not IPlacementShapeVariants variants)
                return PlacementSpriteTransform.None;

            return variants.GetVariantSpriteTransform(variantKey);
        }

        public static bool IsSingleCell(IPlacementShape shape, int orientation)
        {
            if (!TryGetOffsets(shape, orientation, out var offsets))
                return false;

            return offsets.Count == 1 && offsets[0] == Vector2Int.zero;
        }

        public static bool IsSingleCell(
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology)
        {
            if (topology == null)
                return IsSingleCell(shape, orientation);

            var offsets = topology.GetPlacementOffsets(shape, orientation);
            return offsets != null &&
                   offsets.Count == 1 &&
                   offsets[0] == Vector2Int.zero;
        }

        public static Vector2Int GetBoundingSize(IPlacementShape shape, int orientation)
        {
            if (!TryGetOffsets(shape, orientation, out var offsets))
                return Vector2Int.zero;

            return GetBoundingSize(offsets);
        }

        public static Vector2Int GetBoundingSize(
            IPlacementShape shape,
            int orientation,
            IInventoryTopology topology)
        {
            if (topology == null)
                return GetBoundingSize(shape, orientation);

            return GetBoundingSize(topology.GetPlacementOffsets(shape, orientation));
        }

        /// <summary>
        /// Position of the shape's anchor (its first occupied cell, at offset (0,0)) relative to the
        /// bounding-box corner. Equals -min(offsets). Zero for rectangles. Used to convert between
        /// anchor-relative and bbox-corner-relative coordinates when rotating offsets.
        /// </summary>
        public static Vector2Int GetAnchorOffsetInBounds(IPlacementShape shape, int orientation)
        {
            if (!TryGetOffsets(shape, orientation, out var offsets))
                return Vector2Int.zero;

            int minX = offsets[0].x;
            int minY = offsets[0].y;
            for (int i = 1; i < offsets.Count; i++)
            {
                minX = Math.Min(minX, offsets[i].x);
                minY = Math.Min(minY, offsets[i].y);
            }

            return new Vector2Int(-minX, -minY);
        }

        public static Vector2Int GetBoundingSize(IReadOnlyList<Vector2Int> offsets)
        {
            if (offsets == null || offsets.Count == 0)
                return Vector2Int.zero;

            int minX = offsets[0].x;
            int minY = offsets[0].y;
            int maxX = offsets[0].x;
            int maxY = offsets[0].y;
            for (int i = 0; i < offsets.Count; i++)
            {
                minX = Math.Min(minX, offsets[i].x);
                minY = Math.Min(minY, offsets[i].y);
                maxX = Math.Max(maxX, offsets[i].x);
                maxY = Math.Max(maxY, offsets[i].y);
            }

            return new Vector2Int(maxX - minX + 1, maxY - minY + 1);
        }

        public static bool OffsetsEqual(
            IPlacementShape left,
            IPlacementShape right,
            int orientation)
        {
            if (ReferenceEquals(left, right))
                return true;

            if (left == null || right == null)
                return false;

            if (!left.SupportsOrientation(orientation) || !right.SupportsOrientation(orientation))
                return false;

            var leftOffsets = left.GetOffsets(orientation);
            var rightOffsets = right.GetOffsets(orientation);
            if (leftOffsets == null || rightOffsets == null || leftOffsets.Count != rightOffsets.Count)
                return false;

            for (int i = 0; i < leftOffsets.Count; i++)
            {
                if (leftOffsets[i] != rightOffsets[i])
                    return false;
            }

            return true;
        }

        private static bool TryGetOffsets(
            IPlacementShape shape,
            int orientation,
            out IReadOnlyList<Vector2Int> offsets)
        {
            shape ??= RectPlacementShape.One;
            offsets = null;

            if (!shape.SupportsOrientation(orientation))
                return false;

            offsets = shape.GetOffsets(orientation);
            return offsets != null && offsets.Count > 0;
        }
    }
}
