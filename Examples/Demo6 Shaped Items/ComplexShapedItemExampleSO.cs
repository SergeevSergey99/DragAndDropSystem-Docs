using System.Collections.Generic;
using UnityEngine;
using UDND.Core;
using UDND.Tools.Inspector;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Shaped item whose footprint is authored per lattice, as a list of variants.
    ///
    /// Every lattice is described the same way here: the square grid through a
    /// <see cref="RectFootprintVariant"/>, hexes through a <see cref="HexFootprintVariant"/>, and a
    /// lattice of your own through a variant you add — same list, same clickable sheet, no field on
    /// this asset per lattice and no special case anywhere.
    ///
    /// The inherited <c>Width x Height</c> stays the fallback rectangle for when no square-grid
    /// variant is authored.
    /// </summary>
    [CreateAssetMenu(fileName = "ComplexShapedItemExampleSO", menuName = "DragAndDrop/Examples/Complex Shaped Item", order = 7)]
    public class ComplexShapedItemExampleSO : ShapedItemExampleSO
    {
        [SerializeReference, ManagedReferencePicker, Tooltip("One entry per lattice. The entry without a lattice key is the square-grid footprint; the others describe the same item on their own lattice.")]
        private List<FootprintVariantBase> _footprintVariants = new List<FootprintVariantBase>
        {
            new RectFootprintVariant()
        };

        /// <summary>Per-lattice footprints and artwork corrections, in authoring order.</summary>
        public IReadOnlyList<FootprintVariantBase> FootprintVariants =>
            (IReadOnlyList<FootprintVariantBase>)_footprintVariants ?? System.Array.Empty<FootprintVariantBase>();

        /// <summary>
        /// Occupied cells on the square grid: those of the keyless variant, or the inherited
        /// rectangle when none is authored.
        /// </summary>
        public override IReadOnlyList<Vector2Int> GetOccupiedCells()
        {
            for (int i = 0; i < FootprintVariants.Count; i++)
            {
                if (FootprintVariants[i] is not RectFootprintVariant rectVariant ||
                    !rectVariant.AuthorsFootprint)
                {
                    continue;
                }

                var cells = rectVariant.GetOccupiedCells();
                if (cells.Count > 0)
                    return cells;
            }

            return base.GetOccupiedCells();
        }

        /// <summary>
        /// The square-grid footprint with every lattice-specific variant riding along on it. Each
        /// variant hands over itself as the artwork-correction source, so edits show up on the next
        /// draw rather than only on the next placement.
        /// </summary>
        public override IPlacementShape BuildPlacementShape()
        {
            IPlacementShape baseShape = null;
            List<PlacementShapeVariant> variants = null;

            for (int i = 0; i < FootprintVariants.Count; i++)
            {
                var variant = FootprintVariants[i];
                if (string.IsNullOrEmpty(variant?.VariantKey))
                    continue;

                var shape = variant.CreateShape();

                // The square-grid variant doubles as the base shape every other lattice derives
                // from when it has nothing of its own. First one wins; a second is an authoring
                // mistake, not a merge.
                if (shape != null && variant.VariantKey == RectGridTopology.ShapeVariant)
                    baseShape ??= shape;

                variants ??= new List<PlacementShapeVariant>();
                variants.Add(new PlacementShapeVariant(variant.VariantKey, shape, variant));
            }

            // No authored square-grid footprint: the item's own Width x Height is the base.
            baseShape ??= base.BuildPlacementShape();
            return variants == null
                ? baseShape
                : new VariantPlacementShape(baseShape, variants);
        }

        protected override void OnValidate()
        {
            base.OnValidate();

            if (_footprintVariants == null)
                return;

            for (int i = 0; i < _footprintVariants.Count; i++)
            {
                switch (_footprintVariants[i])
                {
                    case RectFootprintVariant rectVariant:
                        rectVariant.EnsureMaskSize();
                        break;
                    case HexFootprintVariant hexVariant:
                        hexVariant.EnsureMaskSize();
                        break;
                }
            }
        }
    }
}
