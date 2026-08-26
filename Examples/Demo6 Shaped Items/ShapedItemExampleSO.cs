using System.Collections.Generic;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Base shaped item example. This is pure authoring data and intentionally has no dependency
    /// on the inventory/placement system types — the Demo6 adapter converts <see cref="GetOccupiedCells"/>
    /// and <see cref="GetHexOccupiedCells"/> into placement shapes; the only system type it touches is
    /// the hex coordinate helper, which is plain geometry. On its own it describes a plain rectangle
    /// (and the matching patch of hexes); derived types
    /// (see <see cref="ComplexShapedItemExampleSO"/>) override the footprint. The base type exists so a
    /// single inventory binding can hold both rectangular and complex items in one seed list.
    /// </summary>
    [CreateAssetMenu(fileName = "ShapedItemExampleSO", menuName = "DragAndDrop/Examples/Shaped Item", order = 6)]
    public class ShapedItemExampleSO : ScriptableObject
    {
        [SerializeField] private string _itemName;
        [SerializeField] private Sprite _icon;
        [SerializeField, Min(1)] private int _width = 1;
        [SerializeField, Min(1)] private int _height = 1;
        [SerializeField] private HexFootprintDefinition _hexFootprint = new HexFootprintDefinition();

        public string ItemName => string.IsNullOrEmpty(_itemName) ? name : _itemName;
        public Sprite Icon => _icon;
        public Vector2Int ShapeSize => new Vector2Int(Width, Height);
        public HexFootprintDefinition HexFootprint => _hexFootprint ??= new HexFootprintDefinition();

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
        /// Occupied cells of this item's hexagonal footprint, in axial coordinates. Items that do
        /// not author one fall back to their rectangular footprint read as a hex sheet, which turns
        /// a WxH block into the equivalent staggered patch of hexes.
        /// </summary>
        public virtual IReadOnlyList<Vector2Int> GetHexOccupiedCells()
        {
            var footprint = HexFootprint;
            if (footprint.OverrideFootprint)
            {
                var authored = footprint.GetAxialCells();
                if (authored.Count > 0)
                    return authored;
            }

            return footprint.ConvertToAxial(GetOccupiedCells());
        }

        /// <summary>
        /// Bumped whenever the authored data changes. Adapters build a placement shape once and
        /// rebuild it only when this moves, which keeps editing an item in Play Mode effective
        /// without rebuilding the footprint on every probe.
        /// </summary>
        public int AuthoringVersion => _authoringVersion;

        [System.NonSerialized] private int _authoringVersion;

        /// <summary>Call after changing this item from code so cached shapes are rebuilt.</summary>
        public void MarkAuthoringChanged() => _authoringVersion++;

        protected virtual void OnValidate()
        {
            _width = Mathf.Max(1, _width);
            _height = Mathf.Max(1, _height);
            HexFootprint.EnsureMaskSize();
            MarkAuthoringChanged();
        }
    }
}
