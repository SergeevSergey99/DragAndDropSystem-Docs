using System;
using UnityEngine;
using UDND.Core;

namespace UDND.Inventories
{
    /// <summary>
    /// Builds the topology an inventory's placement grid runs on.
    ///
    /// Everything downstream — the placement store, candidate search, previews, transfers — is
    /// written against <see cref="IInventoryTopology"/>, so the lattice is the one thing an inventory
    /// still has to be told. It is chosen through a serialized reference rather than an enum
    /// precisely so that a project can add a lattice of its own — triangles, for one — without
    /// editing this assembly: derive from this class, mark it <c>[Serializable]</c>, and the
    /// inspector's managed-reference picker lists it beside the built-in providers.
    /// </summary>
    [Serializable]
    public abstract class PlacementTopologyProviderBase
    {
        /// <summary>
        /// Topology covering a <paramref name="grid"/>-sized lattice, indexed row-major so that slot
        /// <c>i</c> is cell <c>i</c>. Called again whenever the configuration below changes.
        /// </summary>
        public abstract IInventoryTopology CreateTopology(GridTopology grid);

        /// <summary>
        /// Fingerprint of everything about this provider that changes which cells a footprint covers.
        ///
        /// The inventory rebuilds its placement store and re-applies its strategy when this string
        /// changes, so every setting a subclass adds has to appear in it — otherwise switching that
        /// setting leaves placements that were resolved against the previous lattice in place.
        /// </summary>
        public abstract string DescribeConfiguration(GridTopology grid);
    }

    /// <summary>
    /// Square cells turning in four 90-degree steps. The default, and what every inventory built
    /// before topologies became selectable behaves as.
    /// </summary>
    [Serializable]
    public sealed class RectGridTopologyProvider : PlacementTopologyProviderBase
    {
        public override IInventoryTopology CreateTopology(GridTopology grid)
            => new RectGridTopology(grid);

        public override string DescribeConfiguration(GridTopology grid)
            => grid.ToString();
    }

    /// <summary>
    /// Hexagonal cells turning in six 60-degree steps, laid out in staggered lines.
    /// </summary>
    [Serializable]
    public sealed class HexGridTopologyProvider : PlacementTopologyProviderBase
    {
        [SerializeField, Tooltip("Which hex line is shifted by half a cell. Row layouts are pointy-top hexes, Column layouts are flat-top.")]
        private HexOffsetLayout _offsetLayout = HexOffsetLayout.OddRow;

        public HexGridTopologyProvider()
        {
        }

        public HexGridTopologyProvider(HexOffsetLayout offsetLayout)
        {
            _offsetLayout = offsetLayout;
        }

        /// <summary>Staggering of the grid. Layout components read it so a drawn grid matches the indexing.</summary>
        public HexOffsetLayout OffsetLayout
        {
            get => _offsetLayout;
            set => _offsetLayout = value;
        }

        public override IInventoryTopology CreateTopology(GridTopology grid)
            => new HexGridTopology(grid, _offsetLayout);

        public override string DescribeConfiguration(GridTopology grid)
            => $"Hex {grid} ({_offsetLayout})";
    }
}
