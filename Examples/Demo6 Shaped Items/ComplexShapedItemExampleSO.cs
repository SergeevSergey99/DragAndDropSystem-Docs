using UnityEngine;
using UnityEngine.Serialization;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// An item whose footprint is drawn per lattice instead of being a rectangle: one mask for
    /// square grids, one for hex grids. Each is authored on its own sheet, so an item can lean or
    /// bend differently on each.
    ///
    /// There is no width and height here — the masks are what the item covers.
    /// </summary>
    [CreateAssetMenu(fileName = "ComplexShapedItemExampleSO", menuName = "DragAndDrop/Examples/Complex Shaped Item", order = 7)]
    public class ComplexShapedItemExampleSO : ShapedItemExampleSO, ISerializationCallbackReceiver
    {
        [SerializeField] private SquareFootprintMask _squareFootprint;
        [SerializeField] private HexFootprintMask _hexFootprint = new HexFootprintMask();

        [SerializeField, HideInInspector, FormerlySerializedAs("_width")] private int _legacyWidth;
        [SerializeField, HideInInspector, FormerlySerializedAs("_height")] private int _legacyHeight;
        [SerializeField, HideInInspector, FormerlySerializedAs("_cells")] private bool[] _legacyCells;

        public SquareFootprintMask SquareFootprint
        {
            get
            {
                EnsureSquareFootprint();
                return _squareFootprint;
            }
        }
        public HexFootprintMask HexFootprint => _hexFootprint;

        public void OnBeforeSerialize() => EnsureSquareFootprint();
        public void OnAfterDeserialize() => EnsureSquareFootprint();

        private void EnsureSquareFootprint()
        {
            bool hasLegacyFootprint = _legacyWidth > 0 || _legacyHeight > 0 ||
                (_legacyCells != null && _legacyCells.Length > 0);
            if (!hasLegacyFootprint)
            {
                _squareFootprint ??= new SquareFootprintMask();
                return;
            }

            if (_squareFootprint != null && _squareFootprint.HasSerializedDimensions)
            {
                ClearLegacyFootprint();
                return;
            }

            // Unity materializes missing inline objects, so a non-null mask does not prove the
            // asset uses the new format. Consume legacy fields once, then leave later edits alone.
            // The old example treated a wholly empty mask as a full rectangle.
            var cells = _legacyCells;
            if (cells != null && cells.Length >= System.Math.Max(1, _legacyWidth) * System.Math.Max(1, _legacyHeight) &&
                !System.Array.Exists(cells, occupied => occupied))
                cells = null;
            _squareFootprint = new SquareFootprintMask(_legacyWidth, _legacyHeight, cells);
            ClearLegacyFootprint();
        }

        private void ClearLegacyFootprint()
        {
            _legacyWidth = 0;
            _legacyHeight = 0;
            _legacyCells = null;
        }
    }
}
