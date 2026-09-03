using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Turns an authored item into what the inventory needs: an icon, a name and a footprint.
    ///
    /// This is the whole seam between the example's data and the placement system. Item assets store
    /// numbers and masks; every conversion into <see cref="IPlacementShape"/> happens here and
    /// nowhere else.
    /// </summary>
    public sealed class ShapedItemAdapter : IItemAdapter, IItemPlacementShapeProvider
    {
        public readonly ShapedItemExampleSO item;

        private IPlacementShape _shape;
        private int _builtFrom;

        public ShapedItemAdapter(ShapedItemExampleSO item)
        {
            this.item = item;
        }

        public string ItemId => item.GetInstanceID().ToString();
        public Sprite Icon => item.Icon;
        public string DisplayName => item.ItemName;

        /// <summary>
        /// Built once and rebuilt when the authored footprint changes, so editing an item in Play
        /// Mode moves the cells it covers.
        ///
        /// This is read on every probe, preview and drop, and building it allocates a cell list plus
        /// the precomputed rotations, so it must not happen per access. What it is compared against
        /// is read off the item itself — the item stores no version to maintain, and re-authoring is
        /// noticed simply because the data is different.
        ///
        /// Artwork corrections are deliberately not part of that comparison: they reach the shape
        /// through <see cref="MaskArtwork"/>, which reads them as they are drawn, so changing an
        /// angle updates the drawing without rebuilding the footprint.
        /// </summary>
        public IPlacementShape PlacementShape
        {
            get
            {
                int authored = AuthoringStamp(item);
                if (_shape == null || _builtFrom != authored)
                {
                    _shape = BuildShape(item);
                    _builtFrom = authored;
                }

                return _shape;
            }
        }

        /// <summary>Everything about the item that decides which cells it covers, as one number.</summary>
        private static int AuthoringStamp(ShapedItemExampleSO item)
        {
            unchecked
            {
                if (item is RectShapedItemExampleSO rectangle)
                    return (rectangle.Width * 397) ^ rectangle.Height;

                if (item is ComplexShapedItemExampleSO complex)
                    return (StampMask(complex.SquareFootprint) * 397) ^ StampMask(complex.HexFootprint);

                return 0;
            }
        }

        private static int StampMask(FootprintMask mask)
        {
            unchecked
            {
                int stamp = (mask.Columns * 397) ^ mask.Rows;
                if (mask is HexFootprintMask hexMask)
                    stamp = (stamp * 397) ^ (int)hexMask.SheetLayout;
                for (int row = 0; row < mask.Rows; row++)
                {
                    for (int column = 0; column < mask.Columns; column++)
                        stamp = (stamp * 31) + (mask.IsOccupied(column, row) ? 1 : 0);
                }

                return stamp;
            }
        }

        /// <summary>
        /// A plain item is its rectangle. An item with masks carries the square-grid footprint as its
        /// shape and the hex one alongside it, so each inventory reads the mask meant for it.
        /// </summary>
        private static IPlacementShape BuildShape(ShapedItemExampleSO item)
        {
            if (item is RectShapedItemExampleSO rectangle)
                return new RectPlacementShape(rectangle.Width, rectangle.Height);

            if (item is not ComplexShapedItemExampleSO complex)
                return RectPlacementShape.One;

            var square = new ComplexPlacementShape(ReadCells(complex.SquareFootprint));
            var hex = new HexPlacementShape(ReadHexCells(complex.HexFootprint));

            return new VariantPlacementShape(
                square,
                new[]
                {
                    Variant(RectGridTopology.ShapeVariant, square, complex.SquareFootprint),
                    Variant(HexGridTopology.ShapeVariant, hex, complex.HexFootprint)
                });
        }

        private static PlacementShapeVariant Variant(string key, IPlacementShape shape, FootprintMask mask)
            => new PlacementShapeVariant(key, shape, new MaskArtwork(mask));

        /// <summary>Occupied cells of a mask, as drawn.</summary>
        private static IReadOnlyList<Vector2Int> ReadCells(FootprintMask mask)
        {
            var cells = new List<Vector2Int>();
            for (int row = 0; row < mask.Rows; row++)
            {
                for (int column = 0; column < mask.Columns; column++)
                {
                    if (mask.IsOccupied(column, row))
                        cells.Add(new Vector2Int(column, row));
                }
            }

            // A mask with nothing switched on would leave the item footprint-less.
            if (cells.Count == 0)
                cells.Add(Vector2Int.zero);

            return cells;
        }

        /// <summary>
        /// The same cells in the axial coordinates hex placement uses. Axial is what makes a
        /// footprint addable to any anchor: staggered coordinates depend on the anchor row's parity,
        /// axial ones do not.
        /// </summary>
        private static IReadOnlyList<Vector2Int> ReadHexCells(HexFootprintMask mask)
        {
            var drawn = ReadCells(mask);
            var axial = new Vector2Int[drawn.Count];
            for (int i = 0; i < drawn.Count; i++)
                axial[i] = HexCoordinateUtility.ToAxial(drawn[i], mask.SheetLayout);

            return axial;
        }

        /// <summary>
        /// Reads the mask's artwork corrections every time they are drawn, so editing an item shows
        /// up immediately instead of waiting for the footprint to be rebuilt. Corrections are
        /// presentation only, which is what makes re-reading them safe.
        /// </summary>
        private sealed class MaskArtwork : IPlacementSpriteTransformSource
        {
            private readonly FootprintMask _mask;

            public MaskArtwork(FootprintMask mask) => _mask = mask;

            public PlacementSpriteTransform SpriteTransform
                => new PlacementSpriteTransform(_mask.SpriteAngle, _mask.SpritePadding);
        }
    }
}
