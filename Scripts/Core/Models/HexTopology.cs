using System;
using System.Collections.Generic;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// How a hex grid's staggered rows/columns map onto the row-major slot indices.
    /// "Row" layouts are pointy-top hexes stacked in shifted rows, "Column" layouts are flat-top
    /// hexes stacked in shifted columns; the prefix says which line index is the shifted one.
    /// </summary>
    public enum HexOffsetLayout
    {
        OddRow = 0,
        EvenRow = 1,
        OddColumn = 2,
        EvenColumn = 3
    }

    /// <summary>
    /// Conversions between the staggered offset coordinates a hex grid is laid out and indexed in,
    /// and the axial coordinates footprints and rotations are expressed in.
    /// </summary>
    public static class HexCoordinateUtility
    {
        public const int OrientationCount = 6;
        public const float DegreesPerOrientationStep = 360f / OrientationCount;

        public static bool IsPointyTop(HexOffsetLayout layout)
            => layout == HexOffsetLayout.OddRow || layout == HexOffsetLayout.EvenRow;

        /// <summary>
        /// True when the cell sits on a shifted line (row for pointy-top, column for flat-top),
        /// i.e. one offset by half a cell against its neighbours.
        /// </summary>
        public static bool IsShiftedLine(Vector2Int offsetCell, HexOffsetLayout layout)
        {
            switch (layout)
            {
                case HexOffsetLayout.OddRow: return (offsetCell.y & 1) != 0;
                case HexOffsetLayout.EvenRow: return (offsetCell.y & 1) == 0;
                case HexOffsetLayout.OddColumn: return (offsetCell.x & 1) != 0;
                default: return (offsetCell.x & 1) == 0;
            }
        }

        public static Vector2Int ToAxial(Vector2Int offsetCell, HexOffsetLayout layout)
        {
            int column = offsetCell.x;
            int row = offsetCell.y;
            switch (layout)
            {
                case HexOffsetLayout.OddRow:
                    return new Vector2Int(column - ((row - (row & 1)) >> 1), row);
                case HexOffsetLayout.EvenRow:
                    return new Vector2Int(column - ((row + (row & 1)) >> 1), row);
                case HexOffsetLayout.OddColumn:
                    return new Vector2Int(column, row - ((column - (column & 1)) >> 1));
                default:
                    return new Vector2Int(column, row - ((column + (column & 1)) >> 1));
            }
        }

        public static Vector2Int ToOffset(Vector2Int axialCell, HexOffsetLayout layout)
        {
            int q = axialCell.x;
            int r = axialCell.y;
            switch (layout)
            {
                case HexOffsetLayout.OddRow:
                    return new Vector2Int(q + ((r - (r & 1)) >> 1), r);
                case HexOffsetLayout.EvenRow:
                    return new Vector2Int(q + ((r + (r & 1)) >> 1), r);
                case HexOffsetLayout.OddColumn:
                    return new Vector2Int(q, r + ((q - (q & 1)) >> 1));
                default:
                    return new Vector2Int(q, r + ((q + (q & 1)) >> 1));
            }
        }

        /// <summary>
        /// Rotates an axial cell around the origin by <paramref name="steps"/> 60-degree turns.
        /// The turn direction matches <see cref="HexGridTopology.GetVisualAngleDegrees"/>: on screen
        /// one step is 60 degrees clockwise, the hex counterpart of the square grid's 90.
        /// </summary>
        public static Vector2Int Rotate(Vector2Int axialCell, int steps)
        {
            int turns = OrientationStepUtility.Normalize(steps, OrientationCount);
            var cell = axialCell;
            for (int i = 0; i < turns; i++)
            {
                // Cube rotation (x, y, z) -> (-z, -x, -y), written in axial form.
                cell = new Vector2Int(-cell.y, cell.x + cell.y);
            }

            return cell;
        }

        /// <summary>
        /// Position of a cell's top-left corner in a Y-down layout space, given the distance between
        /// neighbouring cell origins along each axis. Shared by the layout component and the item
        /// editors so a drawn hex grid lines up with the topology's indexing.
        /// </summary>
        public static Vector2 GetCellPosition(Vector2Int offsetCell, HexOffsetLayout layout, Vector2 step)
        {
            bool shifted = IsShiftedLine(offsetCell, layout);
            if (IsPointyTop(layout))
            {
                return new Vector2(
                    offsetCell.x * step.x + (shifted ? step.x * 0.5f : 0f),
                    offsetCell.y * step.y);
            }

            return new Vector2(
                offsetCell.x * step.x,
                offsetCell.y * step.y + (shifted ? step.y * 0.5f : 0f));
        }

        /// <summary>
        /// Distance between neighbouring cell origins for hexes whose bounding box is
        /// <paramref name="cellSize"/>, plus <paramref name="spacing"/>. The staggered axis advances
        /// by three quarters of the cell because adjacent hex lines interlock.
        /// </summary>
        public static Vector2 GetCellStep(HexOffsetLayout layout, Vector2 cellSize, Vector2 spacing)
        {
            return IsPointyTop(layout)
                ? new Vector2(cellSize.x + spacing.x, cellSize.y * 0.75f + spacing.y)
                : new Vector2(cellSize.x * 0.75f + spacing.x, cellSize.y + spacing.y);
        }

        /// <summary>
        /// Whether a point falls inside the hexagon inscribed in <paramref name="rect"/>, both given
        /// in the same space. Used for pointer hit areas at runtime and for the cell sheet in the
        /// item editors, so a click lands on the cell it looks like it lands on in both.
        ///
        /// The test is symmetric around the rect's centre, so it does not care which way that space
        /// has Y pointing.
        /// </summary>
        public static bool ContainsPoint(Rect rect, HexOffsetLayout layout, Vector2 point)
        {
            if (rect.width <= 0f || rect.height <= 0f)
                return false;

            float x = Mathf.Abs(point.x - rect.center.x) / (rect.width * 0.5f);
            float y = Mathf.Abs(point.y - rect.center.y) / (rect.height * 0.5f);
            return IsInsideNormalizedHex(x, y, IsPointyTop(layout));
        }

        /// <summary>
        /// Hexagon coverage in normalized coordinates: absolute distances from the centre, where 1 is
        /// the edge of the bounding box. The slanted edge runs from (1, 0.5) to (0, 1) for a
        /// pointy-top hexagon, and the other way round for a flat-top one.
        /// </summary>
        public static bool IsInsideNormalizedHex(float x, float y, bool pointyTop)
        {
            return pointyTop
                ? x <= 1f && y <= 1f - x * 0.5f
                : y <= 1f && x <= 1f - y * 0.5f;
        }

        /// <summary>
        /// Total size covered by a columns x rows hex grid, including the half-cell stagger.
        /// </summary>
        public static Vector2 GetGridSize(
            HexOffsetLayout layout,
            int columns,
            int rows,
            Vector2 cellSize,
            Vector2 spacing)
        {
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            var step = GetCellStep(layout, cellSize, spacing);
            var size = new Vector2(
                (columns - 1) * step.x + cellSize.x,
                (rows - 1) * step.y + cellSize.y);

            if (IsPointyTop(layout))
            {
                bool hasShiftedRow = rows > 1 || layout == HexOffsetLayout.EvenRow;
                if (hasShiftedRow)
                    size.x += step.x * 0.5f;
            }
            else
            {
                bool hasShiftedColumn = columns > 1 || layout == HexOffsetLayout.EvenColumn;
                if (hasShiftedColumn)
                    size.y += step.y * 0.5f;
            }

            return size;
        }
    }

    /// <summary>
    /// Hexagonal placement topology over a columns x rows staggered grid indexed row-major, so a
    /// slot index means the same thing as in <see cref="RectGridTopology"/> and nothing outside the
    /// topology has to know the cells are hexes.
    ///
    /// Its cell space is axial: <see cref="ToCell"/> hands out axial coordinates and
    /// <see cref="TryToIndex"/> takes them, which is what lets the shared placement code add a
    /// footprint offset to an anchor cell without caring about the row stagger.
    /// </summary>
    public readonly struct HexGridTopology : IInventoryTopology, IEquatable<HexGridTopology>
    {
        private readonly GridTopology _grid;
        private readonly HexOffsetLayout _layout;

        public HexGridTopology(GridTopology grid, HexOffsetLayout layout = HexOffsetLayout.OddRow)
        {
            _grid = grid.Normalized();
            _layout = layout;
        }

        public HexGridTopology(int columns, int rows, HexOffsetLayout layout = HexOffsetLayout.OddRow)
            : this(new GridTopology(columns, rows), layout)
        {
        }

        public int Columns => _grid.Columns;
        public int Rows => _grid.Rows;
        public GridTopology Grid => _grid;
        public HexOffsetLayout Layout => _layout;
        public int CellCount => _grid.CellCount;
        public int OrientationCount => HexCoordinateUtility.OrientationCount;

        /// <summary>
        /// Name items register their hexagonal footprint under. Public so authoring code outside
        /// this assembly can key a variant to hex grids without hardcoding the string.
        /// </summary>
        public const string ShapeVariant = "hex";

        public string ShapeVariantKey => ShapeVariant;

        public bool Contains(Vector2Int cell)
            => TryToIndex(cell, out _);

        public bool TryToIndex(Vector2Int cell, out int index)
            => _grid.TryToIndex(HexCoordinateUtility.ToOffset(cell, _layout), out index);

        public Vector2Int ToCell(int index)
            => HexCoordinateUtility.ToAxial(_grid.ToCell(index), _layout);

        public bool IsValidIndex(int index)
            => _grid.IsValidIndex(index);

        public int NormalizeOrientation(int orientation)
            => OrientationStepUtility.Normalize(orientation, OrientationCount);

        public int Rotate(int orientation, int steps)
            => OrientationStepUtility.Rotate(orientation, steps, OrientationCount);

        public float GetVisualAngleDegrees(int orientation)
            => -HexCoordinateUtility.DegreesPerOrientationStep * NormalizeOrientation(orientation);

        public int GetOrientationForVisualAngleDegrees(float angle)
            => OrientationStepUtility.FromVisualAngleDegrees(
                angle,
                HexCoordinateUtility.DegreesPerOrientationStep,
                OrientationCount);

        /// <summary>
        /// Orientation angle composed with the footprint's own artwork corrections. Hex footprints
        /// often run diagonally — a square-grid 1x2 becomes a pair leaning south-east — while the
        /// sprite was drawn upright, so the item carries the turn and nudge that line its artwork up
        /// with the cells it covers.
        /// </summary>
        public PlacementSpriteTransform GetSpriteTransform(IPlacementShape shape, int orientation)
            => new PlacementSpriteTransform(GetVisualAngleDegrees(orientation))
                .Combine(PlacementShapeUtility.ResolveVariantSpriteTransform(shape, ShapeVariant));

        /// <summary>
        /// Moves an anchor-relative offset (a grab point, typically) from one orientation to another.
        /// Rotating the offset alone is not enough: stored footprints are anchored at their first
        /// occupied cell, and which cell that is changes as the footprint turns. Rebasing onto the
        /// rotated footprint's own first cell puts the result back into the target orientation's
        /// anchor space. Mirrors the bounding-box correction in
        /// <see cref="RectGridTopology.RotateOffset"/>.
        /// </summary>
        public Vector2Int RotateOffset(
            Vector2Int offset,
            IPlacementShape shape,
            int from,
            int to)
        {
            int steps = OrientationStepUtility.Distance(
                NormalizeOrientation(from),
                NormalizeOrientation(to),
                OrientationCount);
            if (steps == 0)
                return offset;

            var rotated = HexCoordinateUtility.Rotate(offset, steps);

            var sourceOffsets = GetPlacementOffsets(shape, from);
            if (sourceOffsets == null || sourceOffsets.Count == 0)
                return rotated;

            var rotatedAnchor = HexCoordinateUtility.Rotate(sourceOffsets[0], steps);
            for (int i = 1; i < sourceOffsets.Count; i++)
            {
                var candidate = HexCoordinateUtility.Rotate(sourceOffsets[i], steps);
                if (HexPlacementShape.CompareCells(candidate, rotatedAnchor) < 0)
                    rotatedAnchor = candidate;
            }

            return rotated - rotatedAnchor;
        }

        public IReadOnlyList<Vector2Int> GetPlacementOffsets(
            IPlacementShape shape,
            int orientation)
        {
            int normalized = NormalizeOrientation(orientation);
            var hexShape = PlacementShapeUtility.ResolveVariant(shape, ShapeVariant);

            // A footprint authored for one orientation only — a placement restored from a snapshot
            // that predates captured shapes, for instance — already holds that orientation's axial
            // cells. Rebuilding it from orientation 0 would turn it a second time and land the item
            // on the wrong cells.
            if (hexShape != null &&
                !hexShape.SupportsOrientation(0) &&
                hexShape.SupportsOrientation(normalized))
            {
                return hexShape.GetOffsets(normalized) ?? Array.Empty<Vector2Int>();
            }

            return HexPlacementShape.Resolve(hexShape, _layout).GetOffsets(normalized);
        }

        // Axial coordinates translate: a footprint is added to the anchor cell whatever the row
        // stagger does, which is the whole reason the cell space is axial and not staggered. So the
        // projection members below are the shared translational ones.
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

        public bool Equals(HexGridTopology other)
            => _grid.Equals(other._grid) && _layout == other._layout;

        public override bool Equals(object obj)
            => obj is HexGridTopology other && Equals(other);

        public override int GetHashCode()
            => (_grid.GetHashCode() * 397) ^ (int)_layout;

        public override string ToString()
            => $"Hex {_grid} ({_layout})";
    }
}
