using System.Collections.Generic;
using UDND.Tools.Inspector;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// An item whose footprints are stored as polymorphic data records. Selection, conversion and
    /// caching belong to the adapter.
    ///
    /// There is no width and height here — the masks are what the item covers.
    /// </summary>
    [CreateAssetMenu(fileName = "ComplexShapedItemExampleSO", menuName = "DragAndDrop/Examples/Complex Shaped Item", order = 7)]
    public class ComplexShapedItemExampleSO : ShapedItemExampleSO
    {
        [SerializeReference, ManagedReferencePicker]
        private List<PlacementFootprintData> _footprints = new List<PlacementFootprintData>
        {
            new SquarePlacementFootprintData(),
            new HexPlacementFootprintData()
        };

        public IReadOnlyList<PlacementFootprintData> Footprints => _footprints;
    }
}
