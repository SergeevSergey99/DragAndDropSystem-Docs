using UnityEngine;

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
    public class ComplexShapedItemExampleSO : ShapedItemExampleSO
    {
        [SerializeField] private SquareFootprintMask _squareFootprint = new SquareFootprintMask();
        [SerializeField] private HexFootprintMask _hexFootprint = new HexFootprintMask();

        public SquareFootprintMask SquareFootprint => _squareFootprint;
        public HexFootprintMask HexFootprint => _hexFootprint;
    }
}
