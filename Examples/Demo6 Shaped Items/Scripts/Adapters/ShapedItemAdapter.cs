using System.Collections.Generic;
using UDND.Core;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Turns authored item data into the icon, name and topology-specific footprint used by the
    /// inventory.
    ///
    /// This is the whole seam between the example's data and the placement system. Item assets store
    /// sheets of cells and nothing else; picking the sheet meant for the inventory being placed in,
    /// converting it into an <see cref="IPlacementShape"/> and caching the result all happen here.
    /// A project organises its own data however it likes and writes its own adapter — that is the
    /// point of the seam, and why nothing below is required to look like this.
    /// </summary>
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;

        private readonly CachedFootprint _square = new CachedFootprint();
        private readonly CachedFootprint _hex = new CachedFootprint();
        private RectPlacementShape _rectangle;
        private Vector2Int _rectangleSize;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
        }

#if UNITY_6000_3_OR_NEWER
        public string ItemId => item.GetEntityId().ToString();
#else
        public string ItemId => item.GetInstanceID().ToString();
#endif
        public Sprite Icon => item.Icon;
        public string DisplayName => string.IsNullOrEmpty(item.ItemName) ? item.name : item.ItemName;

        /// <summary>
        /// The footprint for the inventory being placed in. A plain item is its rectangle whatever
        /// the cells are shaped like; an item with authored sheets picks the one drawn for that
        /// lattice, falling back to the square sheet for a lattice it says nothing about — which is
        /// also what a slot list gets, and what a null topology means.
        /// </summary>
        public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
        {
            if (item is RectShapedItemExampleSO rectangle)
                return ResolveRectangle(rectangle);

            if (item is not ComplexShapedItemExampleSO complex)
                return RectPlacementShape.One;

            return InventoryTopologyUtility.TryGet<HexGridTopology>(targetTopology, out _)
                ? ResolveHex(complex.HexFootprint)
                : ResolveSquare(complex.SquareFootprint);
        }

        private IPlacementShape ResolveRectangle(RectShapedItemExampleSO rectangle)
        {
            var size = new Vector2Int(
                Mathf.Max(1, rectangle.Width),
                Mathf.Max(1, rectangle.Height));
            if (_rectangle == null || _rectangleSize != size)
            {
                _rectangle = new RectPlacementShape(size.x, size.y);
                _rectangleSize = size;
            }

            return _rectangle;
        }

        private IPlacementShape ResolveSquare(SquareFootprintMask mask)
            => _square.Matches(mask, 0)
                ? _square.Shape
                : _square.Store(new ComplexPlacementShape(ReadCells(mask)), mask, 0);

        /// <summary>
        /// The hex sheet in the axial coordinates hex placement uses. Axial is what makes a footprint
        /// addable to any anchor: staggered coordinates depend on the anchor row's parity, axial ones
        /// do not. The staggering is the sheet's own, so what was drawn is what gets covered.
        /// </summary>
        private IPlacementShape ResolveHex(HexFootprintMask mask)
        {
            var layout = mask?.SheetLayout ?? HexOffsetLayout.OddRow;
            if (_hex.Matches(mask, (int)layout))
                return _hex.Shape;

            var drawn = ReadCells(mask);
            var axial = new Vector2Int[drawn.Count];
            for (int i = 0; i < drawn.Count; i++)
                axial[i] = HexCoordinateUtility.ToAxial(drawn[i], layout);

            return _hex.Store(new HexPlacementShape(axial), mask, (int)layout);
        }

        private static IReadOnlyList<Vector2Int> ReadCells(FootprintMask mask)
        {
            var cells = new List<Vector2Int>();
            int columns = GetColumns(mask);
            int rows = GetRows(mask);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    if (IsOccupied(mask, column, row, columns, rows))
                        cells.Add(new Vector2Int(column, row));
                }
            }

            // A sheet with nothing switched on would leave the item footprint-less.
            if (cells.Count == 0)
                cells.Add(Vector2Int.zero);
            return cells;
        }

        private static int GetColumns(FootprintMask mask) => Mathf.Max(1, mask?.Columns ?? 1);
        private static int GetRows(FootprintMask mask) => Mathf.Max(1, mask?.Rows ?? 1);

        /// <summary>
        /// Whether the sheet covers that cell. Cells the stored array does not reach — a fresh mask,
        /// or one whose sheet was resized outside the drawer — read as covered, so an unauthored
        /// sheet is the full rectangle and authoring means switching cells off.
        /// </summary>
        private static bool IsOccupied(
            FootprintMask mask,
            int column,
            int row,
            int columns,
            int rows)
        {
            if (column < 0 || column >= columns || row < 0 || row >= rows)
                return false;

            var cells = mask?.Cells;
            int index = row * columns + column;
            return cells == null || index >= cells.Count || cells[index];
        }

        /// <summary>
        /// One sheet's built footprint, rebuilt when the sheet is authored differently so that
        /// editing an item in Play Mode moves the cells it covers. Building allocates, so it must
        /// not happen per access, and the comparison reads the sheet itself rather than a version
        /// the item would have to maintain.
        ///
        /// Artwork corrections stay out of that comparison: this is also the shape's
        /// <see cref="IPlacementSpriteTransformSource"/> and reads them as they are drawn, so
        /// changing an angle updates the drawing without rebuilding the footprint.
        /// </summary>
        private sealed class CachedFootprint : IPlacementSpriteTransformSource
        {
            private FootprintMask _mask;
            private int _columns;
            private int _rows;
            private int _layout;
            private bool[] _cells;

            public IPlacementShape Shape { get; private set; }

            public PlacementSpriteTransform SpriteTransform => _mask == null
                ? PlacementSpriteTransform.None
                : new PlacementSpriteTransform(_mask.SpriteAngle, _mask.SpritePadding);

            public bool Matches(FootprintMask mask, int layout)
            {
                int columns = GetColumns(mask);
                int rows = GetRows(mask);
                if (Shape == null ||
                    !ReferenceEquals(_mask, mask) ||
                    _columns != columns ||
                    _rows != rows ||
                    _layout != layout ||
                    _cells == null ||
                    _cells.Length != columns * rows)
                    return false;

                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        if (_cells[row * columns + column] !=
                            IsOccupied(mask, column, row, columns, rows))
                            return false;
                    }
                }

                return true;
            }

            public IPlacementShape Store(IPlacementShape shape, FootprintMask mask, int layout)
            {
                _mask = mask;
                _columns = GetColumns(mask);
                _rows = GetRows(mask);
                _layout = layout;
                _cells = new bool[_columns * _rows];
                for (int row = 0; row < _rows; row++)
                {
                    for (int column = 0; column < _columns; column++)
                        _cells[row * _columns + column] =
                            IsOccupied(mask, column, row, _columns, _rows);
                }

                Shape = new StyledPlacementShape(shape, this);
                return Shape;
            }
        }
    }
}
