using System.Collections.Generic;
using UDND.Core;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Turns authored item data into the icon, name and topology-specific footprint used by the
    /// inventory. All topology selection, conversion and caching for the example lives here.
    /// </summary>
    public class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;

        private readonly Dictionary<PlacementFootprintData, CachedFootprint> _footprintCache =
            new Dictionary<PlacementFootprintData, CachedFootprint>();
        private RectPlacementShape _rectangle;
        private Vector2Int _rectangleSize;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
        }

        public string ItemId => item.GetInstanceID().ToString();
        public Sprite Icon => item.Icon;
        public string DisplayName => string.IsNullOrEmpty(item.ItemName) ? item.name : item.ItemName;

        public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
        {
            if (item is RectShapedItemExampleSO rectangle)
                return ResolveRectangle(rectangle);

            if (item is ComplexShapedItemExampleSO complex)
                return ResolveComplex(complex, targetTopology);

            return RectPlacementShape.One;
        }

        /// <summary>
        /// Extension point for project-owned footprint data. Override it in a project adapter and
        /// return the shape selected for that project's topology; no runtime change is required.
        /// </summary>
        protected virtual bool TryResolveCustomFootprint(
            PlacementFootprintData footprint,
            IInventoryTopology targetTopology,
            out IPlacementShape shape)
        {
            shape = null;
            return false;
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

        private IPlacementShape ResolveComplex(
            ComplexShapedItemExampleSO complex,
            IInventoryTopology targetTopology)
        {
            SquarePlacementFootprintData squareFallback = null;
            var footprints = complex.Footprints;
            if (footprints == null)
                return RectPlacementShape.One;

            for (int i = 0; i < footprints.Count; i++)
            {
                var footprint = footprints[i];
                if (footprint == null)
                    continue;

                if (footprint is SquarePlacementFootprintData square)
                {
                    squareFallback ??= square;
                    if (InventoryTopologyUtility.TryGet<RectGridTopology>(targetTopology, out _))
                        return ResolveSquare(square);
                    continue;
                }

                if (footprint is HexPlacementFootprintData hex)
                {
                    if (InventoryTopologyUtility.TryGet<HexGridTopology>(targetTopology, out _))
                        return ResolveHex(hex);
                    continue;
                }

                if (TryResolveCustomFootprint(footprint, targetTopology, out var customShape) &&
                    customShape != null)
                    return customShape;
            }

            return squareFallback != null ? ResolveSquare(squareFallback) : RectPlacementShape.One;
        }

        private IPlacementShape ResolveSquare(SquarePlacementFootprintData data)
        {
            var mask = data.Footprint;
            var cache = GetCache(data);
            if (cache.Matches(mask, 0))
                return cache.Shape;

            return cache.Store(new ComplexPlacementShape(ReadCells(mask)), mask, 0);
        }

        private IPlacementShape ResolveHex(HexPlacementFootprintData data)
        {
            var mask = data.Footprint;
            int layout = (int)(mask?.SheetLayout ?? HexOffsetLayout.OddRow);
            var cache = GetCache(data);
            if (cache.Matches(mask, layout))
                return cache.Shape;

            var drawn = ReadCells(mask);
            var axial = new Vector2Int[drawn.Count];
            for (int i = 0; i < drawn.Count; i++)
                axial[i] = HexCoordinateUtility.ToAxial(drawn[i], (HexOffsetLayout)layout);

            return cache.Store(new HexPlacementShape(axial), mask, layout);
        }

        private CachedFootprint GetCache(PlacementFootprintData data)
        {
            if (!_footprintCache.TryGetValue(data, out var cache))
            {
                cache = new CachedFootprint();
                _footprintCache.Add(data, cache);
            }

            return cache;
        }

        private static IReadOnlyList<Vector2Int> ReadCells(FootprintMask mask)
        {
            var cells = new List<Vector2Int>();
            if (mask != null)
            {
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
            }

            if (cells.Count == 0)
                cells.Add(Vector2Int.zero);
            return cells;
        }

        private static int GetColumns(FootprintMask mask) => Mathf.Max(1, mask?.Columns ?? 1);
        private static int GetRows(FootprintMask mask) => Mathf.Max(1, mask?.Rows ?? 1);

        private static bool IsOccupied(
            FootprintMask mask,
            int column,
            int row,
            int columns,
            int rows)
        {
            if (mask == null || column < 0 || column >= columns || row < 0 || row >= rows)
                return mask == null && column == 0 && row == 0;

            int index = row * columns + column;
            var cells = mask.Cells;
            return cells == null || index >= cells.Count || cells[index];
        }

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
                    _columns != columns ||
                    _rows != rows ||
                    _layout != layout ||
                    _cells == null ||
                    _cells.Length != columns * rows)
                    return false;

                _mask = mask;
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
