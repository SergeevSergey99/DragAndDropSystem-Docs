using System;
using System.Collections.Generic;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// The cell space an inventory places on: how many cells there are, how a footprint projects
    /// onto them, and how orientations turn.
    ///
    /// Every member is required. A lattice whose cells translate — the rectangular and hex grids
    /// here, and most of what a project will add — answers the last five with the shared bodies in
    /// <see cref="InventoryTopologyDefaults"/>, each a single line; the member docs name the one to
    /// use. Nothing is inherited silently, so adding a member to this interface stops every
    /// implementation at compile time, wrappers included, instead of leaving one of them quietly
    /// answering for itself.
    /// </summary>
    public interface IInventoryTopology
    {
        int CellCount { get; }
        int OrientationCount { get; }
        bool Contains(Vector2Int cell);
        bool TryToIndex(Vector2Int cell, out int index);
        Vector2Int ToCell(int index);
        bool IsValidIndex(int index);
        int NormalizeOrientation(int orientation);
        int Rotate(int orientation, int steps);
        float GetVisualAngleDegrees(int orientation);
        int GetOrientationForVisualAngleDegrees(float angle);

        /// <summary>
        /// How the item's artwork should be drawn, which is not always just the orientation angle:
        /// on a hex grid a footprint can run diagonally while the sprite was drawn for a square
        /// grid, so the shape may carry corrections on top of the orientation.
        ///
        /// Deliberately separate from <see cref="GetVisualAngleDegrees"/>, which defines the
        /// orientation step itself and is what orientations are projected between topologies by —
        /// artwork corrections must never leak into that. Only drawing code calls this.
        ///
        /// Artwork that needs no correction: <c>new PlacementSpriteTransform(GetVisualAngleDegrees(orientation))</c>.
        /// </summary>
        PlacementSpriteTransform GetSpriteTransform(IPlacementShape shape, int orientation);

        /// <summary>
        /// Name this topology looks an item's lattice-specific footprint up under, or null to use the
        /// item's base footprint. See <see cref="IPlacementShapeVariants"/>.
        ///
        /// A new lattice picks its own key and needs nothing added here; items that want a footprint
        /// drawn for it register one under that key, and every other item falls back to the base.
        /// </summary>
        string ShapeVariantKey { get; }

        /// <summary>
        /// Maps a grab between two oriented footprints. Unlike RotateOffset, this crosses cell
        /// coordinate systems and may cross item variants.
        ///
        /// <see cref="InventoryTopologyDefaults.ProjectGrabOffset"/> pairs occupied cells in
        /// orientation-zero order; implement it directly to supply a lattice-specific correspondence.
        /// </summary>
        Vector2Int ProjectGrabOffset(Vector2Int offset, IPlacementShape sourceShape,
            int sourceOrientation, IInventoryTopology sourceTopology,
            IPlacementShape targetShape, int targetOrientation);

        Vector2Int RotateOffset(
            Vector2Int offset,
            IPlacementShape shape,
            int from,
            int to);
        /// <summary>
        /// Oriented local footprint coordinates. These identify grabbed cells and support rotation;
        /// they are not necessarily vectors to add to inventory coordinates. Use GetPlacementCells
        /// for occupancy. The first local cell is zero and corresponds to the occupied anchor.
        /// </summary>
        IReadOnlyList<Vector2Int> GetPlacementOffsets(
            IPlacementShape shape,
            int orientation);

        /// <summary>
        /// Projects the footprint onto absolute inventory cells at this anchor. The returned cells
        /// correspond, in order, to GetPlacementOffsets (local footprint coordinates). Include
        /// out-of-bounds cells so callers can distinguish clipping from a complete placement.
        /// Return an empty list when this anchor/orientation cannot represent the footprint.
        /// The anchor is an occupied cell. Results must not contain duplicate cells.
        ///
        /// Translational lattices: <c>new PlacementCells(anchorCell, GetPlacementOffsets(shape, orientation))</c>.
        /// </summary>
        PlacementCells GetPlacementCells(Vector2Int anchorCell,
            IPlacementShape shape, int orientation);

        /// <summary>
        /// Resolves an occupied inventory cell to its oriented local footprint coordinate.
        /// <see cref="InventoryTopologyDefaults.GetGrabOffset"/> finds it through this topology's own
        /// projection, so it stays correct for any lattice that implements the two members above.
        /// </summary>
        Vector2Int GetGrabOffset(Vector2Int anchorCell, Vector2Int grabbedCell,
            IPlacementShape shape, int orientation);

        /// <summary>
        /// Inverse footprint projection. The grab is local to the oriented target footprint.
        /// An out-of-bounds anchor is allowed for clipped rejection previews; occupancy is checked later.
        /// Non-translational topologies implement this together with GetPlacementCells; translational
        /// ones use <see cref="InventoryTopologyDefaults.TryResolveAnchorCell"/>.
        /// </summary>
        bool TryResolveAnchorCell(Vector2Int hoveredCell, Vector2Int grabOffset,
            IPlacementShape shape, int orientation, out Vector2Int anchorCell);

        /// <summary>
        /// Maps a relative position between inventories for swap displacement. This is a spatial
        /// policy hint, not a valid placement guarantee. Implement it directly when lattice
        /// coordinates cannot be translated, including when mapping from another topology's cell
        /// space; otherwise use <see cref="InventoryTopologyDefaults.ProjectRelativeCell"/>.
        /// </summary>
        Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
            IInventoryTopology sourceTopology, Vector2Int targetOrigin);
    }

    public readonly struct SlotTopology : IInventoryTopology, IEquatable<SlotTopology>
    {
        private static readonly IReadOnlyList<Vector2Int> AnchorOnlyOffsets =
            Array.AsReadOnly(new[] { Vector2Int.zero });

        private readonly int _slotCount;
        private readonly Func<int> _slotCountProvider;

        public SlotTopology(int slotCount)
        {
            _slotCount = Math.Max(0, slotCount);
            _slotCountProvider = null;
        }

        public SlotTopology(Func<int> slotCountProvider)
        {
            _slotCount = 0;
            _slotCountProvider = slotCountProvider;
        }

        public int CellCount => _slotCountProvider != null
            ? Math.Max(0, _slotCountProvider())
            : _slotCount;
        public int OrientationCount => 1;

        public bool Contains(Vector2Int cell)
            => cell.y == 0 && cell.x >= 0 && cell.x < CellCount;

        public bool TryToIndex(Vector2Int cell, out int index)
        {
            if (!Contains(cell))
            {
                index = -1;
                return false;
            }

            index = cell.x;
            return true;
        }

        public Vector2Int ToCell(int index)
            => new Vector2Int(index, 0);

        public bool IsValidIndex(int index)
            => index >= 0 && index < CellCount;

        public int NormalizeOrientation(int orientation)
            => 0;

        public int Rotate(int orientation, int steps)
            => 0;

        public float GetVisualAngleDegrees(int orientation)
            => 0f;

        public int GetOrientationForVisualAngleDegrees(float angle)
            => 0;

        public Vector2Int RotateOffset(
            Vector2Int offset,
            IPlacementShape shape,
            int from,
            int to)
            => Vector2Int.zero;

        public IReadOnlyList<Vector2Int> GetPlacementOffsets(
            IPlacementShape shape,
            int orientation)
            => AnchorOnlyOffsets;

        public string ShapeVariantKey => null;

        public PlacementSpriteTransform GetSpriteTransform(IPlacementShape shape, int orientation)
            => new PlacementSpriteTransform(GetVisualAngleDegrees(orientation));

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

        public bool Equals(SlotTopology other)
            => CellCount == other.CellCount;

        public override bool Equals(object obj)
            => obj is SlotTopology other && Equals(other);

        public override int GetHashCode()
            => CellCount;

        public override string ToString()
            => $"Slots:{CellCount}";
    }

    public readonly struct RectGridTopology : IInventoryTopology, IEquatable<RectGridTopology>
    {
        private readonly GridTopology _grid;

        public RectGridTopology(GridTopology grid)
        {
            _grid = grid.Normalized();
        }

        public RectGridTopology(int columns, int rows)
            : this(new GridTopology(columns, rows))
        {
        }

        public int Columns => _grid.Columns;
        public int Rows => _grid.Rows;
        public int CellCount => _grid.CellCount;
        public int OrientationCount => 4;
        public GridTopology Grid => _grid;

        /// <summary>
        /// Name items register their square-grid footprint under. The square grid has a key like any
        /// other lattice rather than being the nameless default, so an item can carry an artwork
        /// correction for it too — and so that nothing here is special-cased.
        /// </summary>
        public const string ShapeVariant = "rect";

        public string ShapeVariantKey => ShapeVariant;

        public PlacementSpriteTransform GetSpriteTransform(IPlacementShape shape, int orientation)
            => new PlacementSpriteTransform(GetVisualAngleDegrees(orientation))
                .Combine(PlacementShapeUtility.ResolveVariantSpriteTransform(shape, ShapeVariant));

        public bool Contains(Vector2Int cell)
            => _grid.Contains(cell);

        public bool TryToIndex(Vector2Int cell, out int index)
        {
            if (!_grid.Contains(cell))
            {
                index = -1;
                return false;
            }

            index = _grid.ToIndex(cell);
            return true;
        }

        public Vector2Int ToCell(int index)
            => _grid.ToCell(index);

        public bool IsValidIndex(int index)
            => _grid.IsValidIndex(index);

        public int NormalizeOrientation(int orientation)
            => OrientationStepUtility.Normalize(orientation, OrientationCount);

        public int Rotate(int orientation, int steps)
            => OrientationStepUtility.Rotate(orientation, steps, OrientationCount);

        public float GetVisualAngleDegrees(int orientation)
            => -90f * NormalizeOrientation(orientation);

        public int GetOrientationForVisualAngleDegrees(float angle)
            => OrientationStepUtility.FromVisualAngleDegrees(angle, 90f, OrientationCount);

        public Vector2Int RotateOffset(
            Vector2Int offset,
            IPlacementShape shape,
            int from,
            int to)
        {
            var normalizedFrom = NormalizeOrientation(from);
            var normalizedTo = NormalizeOrientation(to);
            shape = PlacementShapeUtility.ResolveVariant(shape, ShapeVariant) ?? RectPlacementShape.One;
            int turns = OrientationStepUtility.Distance(
                normalizedFrom,
                normalizedTo,
                OrientationCount);

            // Offsets are anchored at the shape's first occupied cell, which can differ per
            // orientation and need not be the bounding-box corner. The 90-degree turn formula below
            // assumes bbox-corner coordinates, so convert into that space, rotate, then convert back
            // to the target orientation's anchor. For rectangles both deltas are zero (no-op).
            var anchorFrom = PlacementShapeUtility.GetAnchorOffsetInBounds(shape, normalizedFrom);
            var anchorTo = PlacementShapeUtility.GetAnchorOffsetInBounds(shape, normalizedTo);

            var rotated = offset + anchorFrom;
            var size = PlacementShapeUtility.GetBoundingSize(shape, normalizedFrom);

            for (int i = 0; i < turns; i++)
            {
                rotated = new Vector2Int(size.y - 1 - rotated.y, rotated.x);
                size = new Vector2Int(size.y, size.x);
            }

            return rotated - anchorTo;
        }

        public IReadOnlyList<Vector2Int> GetPlacementOffsets(
            IPlacementShape shape,
            int orientation)
        {
            shape = PlacementShapeUtility.ResolveVariant(shape, ShapeVariant) ?? RectPlacementShape.One;
            var normalized = NormalizeOrientation(orientation);
            if (!shape.SupportsOrientation(normalized))
                return Array.Empty<Vector2Int>();

            return shape.GetOffsets(normalized) ?? Array.Empty<Vector2Int>();
        }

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

        public bool Equals(RectGridTopology other)
            => _grid.Equals(other._grid);

        public override bool Equals(object obj)
            => obj is RectGridTopology other && Equals(other);

        public override int GetHashCode()
            => _grid.GetHashCode();

        public override string ToString()
            => _grid.ToString();
    }

    public sealed class SlotCountLimitedTopology : IInventoryTopology
    {
        private readonly IInventoryTopology _inner;
        private readonly Func<int> _slotCountProvider;

        public SlotCountLimitedTopology(IInventoryTopology inner, int slotCount)
            : this(inner, () => slotCount)
        {
        }

        public SlotCountLimitedTopology(IInventoryTopology inner, Func<int> slotCountProvider)
        {
            _inner = inner ?? new SlotTopology(0);
            _slotCountProvider = slotCountProvider ?? (() => _inner.CellCount);
        }

        public int CellCount => Math.Min(_inner.CellCount, CurrentSlotCount);
        public int OrientationCount => _inner.OrientationCount;

        public bool Contains(Vector2Int cell)
            => TryToIndex(cell, out _);

        public bool TryToIndex(Vector2Int cell, out int index)
        {
            if (!_inner.TryToIndex(cell, out index) || index < 0 || index >= CurrentSlotCount)
            {
                index = -1;
                return false;
            }

            return true;
        }

        public Vector2Int ToCell(int index)
            => _inner.ToCell(index);

        public bool IsValidIndex(int index)
            => index >= 0 && index < CurrentSlotCount && _inner.IsValidIndex(index);

        public int NormalizeOrientation(int orientation)
            => _inner.NormalizeOrientation(orientation);

        public int Rotate(int orientation, int steps)
            => _inner.Rotate(orientation, steps);

        public float GetVisualAngleDegrees(int orientation)
            => _inner.GetVisualAngleDegrees(orientation);

        public int GetOrientationForVisualAngleDegrees(float angle)
            => _inner.GetOrientationForVisualAngleDegrees(angle);

        public PlacementSpriteTransform GetSpriteTransform(IPlacementShape shape, int orientation)
            => _inner.GetSpriteTransform(shape, orientation);

        public string ShapeVariantKey => _inner.ShapeVariantKey;

        public Vector2Int ProjectGrabOffset(Vector2Int offset, IPlacementShape sourceShape,
            int sourceOrientation, IInventoryTopology sourceTopology,
            IPlacementShape targetShape, int targetOrientation)
            => _inner.ProjectGrabOffset(offset, sourceShape, sourceOrientation, sourceTopology,
                targetShape, targetOrientation);

        public Vector2Int RotateOffset(
            Vector2Int offset,
            IPlacementShape shape,
            int from,
            int to)
            => _inner.RotateOffset(offset, shape, from, to);

        public IReadOnlyList<Vector2Int> GetPlacementOffsets(
            IPlacementShape shape,
            int orientation)
            => _inner.GetPlacementOffsets(shape, orientation);

        private int CurrentSlotCount => Math.Max(0, _slotCountProvider());

        public PlacementCells GetPlacementCells(Vector2Int anchorCell,
            IPlacementShape shape, int orientation)
            => _inner.GetPlacementCells(anchorCell, shape, orientation);

        public Vector2Int GetGrabOffset(Vector2Int anchorCell, Vector2Int grabbedCell,
            IPlacementShape shape, int orientation)
            => _inner.GetGrabOffset(anchorCell, grabbedCell, shape, orientation);

        public bool TryResolveAnchorCell(Vector2Int hoveredCell, Vector2Int grabOffset,
            IPlacementShape shape, int orientation, out Vector2Int anchorCell)
            => _inner.TryResolveAnchorCell(hoveredCell, grabOffset, shape, orientation, out anchorCell);

        public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
            IInventoryTopology sourceTopology, Vector2Int targetOrigin)
            => _inner.ProjectRelativeCell(cell, sourceOrigin, sourceTopology, targetOrigin);
    }

    public static class OrientationStepUtility
    {
        /// <summary>
        /// Projects an orientation from one topology into another by preserving its visual angle.
        /// Orientation numbers are topology-local steps: step 1 may mean 60 degrees in one
        /// topology and 90 degrees in another, so normalizing the raw number is not sufficient.
        /// </summary>
        public static int Project(
            IInventoryTopology sourceTopology,
            int sourceOrientation,
            IInventoryTopology targetTopology)
        {
            if (targetTopology == null)
                return 0;

            if (sourceTopology == null)
                return targetTopology.NormalizeOrientation(sourceOrientation);

            float visualAngle = sourceTopology.GetVisualAngleDegrees(sourceOrientation);
            return targetTopology.GetOrientationForVisualAngleDegrees(visualAngle);
        }

        /// <summary>
        /// Converts a visual angle into a step count for a topology whose steps are
        /// <paramref name="degreesPerStep"/> apart.
        ///
        /// Ties matter here and are common: every quarter turn lands exactly halfway between two
        /// hex steps, so 90 degrees is 1.5 steps and 270 degrees is 4.5. They are broken upwards,
        /// always towards the next step, because that is the only rule under which projecting an
        /// orientation commutes with turning it: a half turn is +2 steps on a square grid and +3 on
        /// a hex one, and 90 -> 2 then has to imply 270 -> 5. <see cref="Mathf.RoundToInt"/> breaks
        /// ties towards even instead, which sends 90 to 2 but 270 to 4 and quietly loses a step.
        /// </summary>
        public static int FromVisualAngleDegrees(
            float angleDegrees,
            float degreesPerStep,
            int orientationCount)
        {
            if (Mathf.Approximately(degreesPerStep, 0f))
                return 0;

            float steps = -angleDegrees / degreesPerStep;
            return Normalize(Mathf.FloorToInt(steps + 0.5f), orientationCount);
        }

        public static int Normalize(
            int orientation,
            int orientationCount)
        {
            int count = Math.Max(1, orientationCount);
            return (orientation % count + count) % count;
        }

        public static int Rotate(
            int orientation,
            int steps,
            int orientationCount)
        {
            int count = Math.Max(1, orientationCount);
            int value = (Normalize(orientation, count) + steps) % count;
            if (value < 0)
                value += count;
            return value;
        }

        public static int Distance(
            int from,
            int to,
            int orientationCount)
        {
            int count = Math.Max(1, orientationCount);
            int distance =
                Normalize(to, count) -
                Normalize(from, count);
            return distance < 0 ? distance + count : distance;
        }
    }
}
