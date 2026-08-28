using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Base shaped item example: a plain <c>Width x Height</c> rectangle, and nothing else to author.
    /// Most items are this, and for them a size is the whole story — there is no lattice they cover
    /// differently and no artwork to correct.
    ///
    /// Items that do need more derive from this: see <see cref="ComplexShapedItemExampleSO"/>, which
    /// replaces the rectangle with a list of per-lattice footprints. The base type exists so a single
    /// inventory binding can hold both kinds in one seed list.
    /// </summary>
    [CreateAssetMenu(fileName = "ShapedItemExampleSO", menuName = "DragAndDrop/Examples/Shaped Item", order = 6)]
    public class ShapedItemExampleSO : ScriptableObject
    {
        [SerializeField] private string _itemName;
        [SerializeField] private Sprite _icon;
        [SerializeField, Min(1)] private int _width = 1;
        [SerializeField, Min(1)] private int _height = 1;

        public string ItemName => string.IsNullOrEmpty(_itemName) ? name : _itemName;
        public Sprite Icon => _icon;
        public Vector2Int ShapeSize => new Vector2Int(Width, Height);

        protected int Width => _width;
        protected int Height => _height;

        /// <summary>
        /// Occupied cell offsets on the square grid. The base implementation is the full
        /// <c>Width x Height</c> rectangle.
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
        /// The footprint the placement system is handed. A rectangle needs nothing beyond its size;
        /// derived types build something richer.
        /// </summary>
        public virtual IPlacementShape BuildPlacementShape()
            => new RectPlacementShape(_width, _height);

        /// <summary>
        /// Bumped whenever the authored footprint changes. Adapters build their placement shape once
        /// and rebuild it only when this moves, so editing an item in Play Mode takes effect without
        /// rebuilding the footprint on every probe, preview and drop.
        ///
        /// Not serialized: it exists only to invalidate caches within a session, and a value carried
        /// in the asset would be meaningless the moment anyone edited it outside the editor.
        /// </summary>
        public int AuthoringRevision => _authoringRevision;

        [System.NonSerialized] private int _authoringRevision;

        /// <summary>Call after changing this item from code so cached shapes are rebuilt.</summary>
        public void MarkAuthoringChanged() => _authoringRevision++;

        protected virtual void OnValidate()
        {
            _width = Mathf.Max(1, _width);
            _height = Mathf.Max(1, _height);
            MarkAuthoringChanged();
        }
    }
}
