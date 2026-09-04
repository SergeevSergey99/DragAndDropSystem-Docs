using System;
using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>Serialized item data. Topology selection and shape construction live in the adapter.</summary>
    [Serializable]
    public abstract class PlacementFootprintData
    {
    }

    [Serializable]
    public sealed class SquarePlacementFootprintData : PlacementFootprintData
    {
        [SerializeField] private SquareFootprintMask _footprint = new SquareFootprintMask();

        public SquareFootprintMask Footprint => _footprint;
    }

    [Serializable]
    public sealed class HexPlacementFootprintData : PlacementFootprintData
    {
        [SerializeField] private HexFootprintMask _footprint = new HexFootprintMask();

        public HexFootprintMask Footprint => _footprint;
    }
}
