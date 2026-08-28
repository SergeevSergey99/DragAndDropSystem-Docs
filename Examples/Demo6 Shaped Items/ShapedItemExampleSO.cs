using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Base shaped item example. On its own it describes a plain rectangle; derived types
    /// (see <see cref="ComplexShapedItemExampleSO"/>) override the footprint. The base type exists so
    /// a single inventory binding can hold both rectangular and complex items in one seed list.
    ///
    /// The rectangular footprint is the item's base shape and stays plain authoring data. Anything a
    /// non-square lattice needs on top of it lives in <see cref="FootprintVariants"/> — one entry per
    /// lattice the item has something to say about, and none at all for the common case where the
    /// inventory can derive the footprint itself.
    /// </summary>
    [CreateAssetMenu(fileName = "ShapedItemExampleSO", menuName = "DragAndDrop/Examples/Shaped Item", order = 6)]
    public class ShapedItemExampleSO : ScriptableObject
    {
        [SerializeField] private string _itemName;
        [SerializeField] private Sprite _icon;
        [SerializeField, Min(1)] private int _width = 1;
        [SerializeField, Min(1)] private int _height = 1;

        // Plain [SerializeReference]: Unity's own managed-reference picker supplies the type dropdown
        // and, unlike the project's ManagedReferencePicker, leaves each element to be drawn by its
        // own property drawer — which is what puts the clickable hex sheet on screen.
        [SerializeReference, Tooltip("How this item behaves on lattices its rectangular footprint does not describe. Leave empty unless it needs a footprint or an artwork correction of its own there.")]
        private List<FootprintVariantBase> _footprintVariants = new List<FootprintVariantBase>();

        public string ItemName => string.IsNullOrEmpty(_itemName) ? name : _itemName;
        public Sprite Icon => _icon;
        public Vector2Int ShapeSize => new Vector2Int(Width, Height);

        /// <summary>Lattice-specific footprints and artwork corrections, in authoring order.</summary>
        public IReadOnlyList<FootprintVariantBase> FootprintVariants =>
            (IReadOnlyList<FootprintVariantBase>)_footprintVariants ?? System.Array.Empty<FootprintVariantBase>();

        protected int Width => _width;
        protected int Height => _height;

        /// <summary>
        /// Occupied cell offsets describing this item's footprint within its bounding box.
        /// The base implementation is the full <c>Width x Height</c> rectangle.
        /// </summary>
        public virtual IReadOnlyList<Vector2Int> GetOccupiedCells()
        {
            var cells = new List<Vector2Int>(_width * _height);
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                    cells.Add(new Vector2Int(x, y));
            }

            return cells;
        }

        /// <summary>
        /// The authored variants in the form the placement system consumes. Each variant hands over
        /// itself as the artwork-correction source, so edits to it show up on the next draw rather
        /// than only on the next placement.
        /// </summary>
        public IReadOnlyList<PlacementShapeVariant> BuildFootprintVariants()
        {
            if (_footprintVariants == null || _footprintVariants.Count == 0)
                return System.Array.Empty<PlacementShapeVariant>();

            var variants = new List<PlacementShapeVariant>(_footprintVariants.Count);
            for (int i = 0; i < _footprintVariants.Count; i++)
            {
                var variant = _footprintVariants[i];
                if (variant == null || string.IsNullOrEmpty(variant.VariantKey))
                    continue;

                variants.Add(new PlacementShapeVariant(
                    variant.VariantKey,
                    variant.CreateShape(),
                    variant));
            }

            return variants;
        }

        protected virtual void OnValidate()
        {
            _width = Mathf.Max(1, _width);
            _height = Mathf.Max(1, _height);

            if (_footprintVariants == null)
                return;

            for (int i = 0; i < _footprintVariants.Count; i++)
                (_footprintVariants[i] as HexFootprintVariant)?.EnsureMaskSize();
        }
    }
}
