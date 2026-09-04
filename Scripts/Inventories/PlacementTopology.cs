using System;
using System.Collections.Generic;
using UnityEngine;
using UDND.Core;

namespace UDND.Inventories
{
    /// <summary>
    /// The lattice an inventory places on, as an authorable object: it <b>is</b> the
    /// <see cref="IInventoryTopology"/> the placement pipeline uses, and it carries its own settings,
    /// dimensions included.
    ///
    /// The inventory holds one behind a <c>[SerializeReference]</c> field, so a project adds a
    /// lattice by deriving here — no enum to extend, no factory, no settings field on the inventory.
    /// Subclasses implement two things: <see cref="CreateTopology"/> and a <see cref="Fingerprint"/>
    /// that changes whenever the authored values do.
    /// </summary>
    [Serializable]
    public abstract class PlacementTopologyBase : IInventoryTopology, IInventoryTopologyWrapper
    {
        [NonSerialized] private IInventoryTopology _resolved;
        [NonSerialized] private string _resolvedFingerprint;
        [NonSerialized] private string _configurationFingerprint;
        [NonSerialized] private string _configurationKey;

        // Two different lattice types may use the same dimensions/fingerprint. The inventory's
        // configuration identity must still distinguish them, without formatting on every query.
        internal string ConfigurationKey
        {
            get
            {
                var fingerprint = Fingerprint;
                if (_configurationKey == null || _configurationFingerprint != fingerprint)
                {
                    _configurationFingerprint = fingerprint;
                    _configurationKey = GetType().AssemblyQualifiedName + ":" + fingerprint;
                }
                return _configurationKey;
            }
        }

        /// <summary>
        /// Everything about this lattice that changes which cells a footprint covers, as a string.
        ///
        /// It is what the inventory watches to know its placement store is stale, and it is what this
        /// class watches to know its own cached topology is. Any authored value a subclass adds has
        /// to appear here, or editing that value leaves placements resolved against the old lattice.
        /// Cache the string while settings are unchanged: Resolved reads it on every geometry query.
        /// </summary>
        public abstract string Fingerprint { get; }

        /// <summary>
        /// Builds the topology from the current authored values. Called again whenever
        /// <see cref="Fingerprint"/> changes, so it may return a fresh instance every time.
        /// </summary>
        protected abstract IInventoryTopology CreateTopology();

        /// <summary>
        /// The built topology, rebuilt when the authored values change and cached in between — the
        /// built-in lattices are structs that would otherwise be boxed on every call.
        ///
        /// The placement store holds this directly instead of going through the forwarding members,
        /// which re-check <see cref="Fingerprint"/> on every geometry query. Anything else that holds
        /// it must re-read on a fingerprint change, or it keeps answering for the old lattice.
        /// </summary>
        public IInventoryTopology Resolved
        {
            get
            {
                var fingerprint = Fingerprint;
                if (_resolved == null || !string.Equals(_resolvedFingerprint, fingerprint, StringComparison.Ordinal))
                {
                    _resolved = CreateTopology() ?? new SlotTopology(0);
                    _resolvedFingerprint = fingerprint;
                }

                return _resolved;
            }
        }

        public int CellCount => Resolved.CellCount;
        public int OrientationCount => Resolved.OrientationCount;
        public IInventoryTopology InnerTopology => Resolved;

        public bool Contains(Vector2Int cell) => Resolved.Contains(cell);
        public bool TryToIndex(Vector2Int cell, out int index) => Resolved.TryToIndex(cell, out index);
        public Vector2Int ToCell(int index) => Resolved.ToCell(index);
        public bool IsValidIndex(int index) => Resolved.IsValidIndex(index);
        public int NormalizeOrientation(int orientation) => Resolved.NormalizeOrientation(orientation);
        public int Rotate(int orientation, int steps) => Resolved.Rotate(orientation, steps);
        public float GetVisualAngleDegrees(int orientation) => Resolved.GetVisualAngleDegrees(orientation);

        public int GetOrientationForVisualAngleDegrees(float angle)
            => Resolved.GetOrientationForVisualAngleDegrees(angle);

        public Vector2Int ProjectGrabOffset(Vector2Int offset, IPlacementShape sourceShape,
            int sourceOrientation, IInventoryTopology sourceTopology,
            IPlacementShape targetShape, int targetOrientation)
            => Resolved.ProjectGrabOffset(offset, sourceShape, sourceOrientation, sourceTopology,
                targetShape, targetOrientation);

        public Vector2Int RotateOffset(Vector2Int offset, IPlacementShape shape, int from, int to)
            => Resolved.RotateOffset(offset, shape, from, to);

        public IReadOnlyList<Vector2Int> GetPlacementOffsets(IPlacementShape shape, int orientation)
            => Resolved.GetPlacementOffsets(shape, orientation);

        public override string ToString() => Fingerprint;

        public PlacementCells GetPlacementCells(Vector2Int anchorCell,
            IPlacementShape shape, int orientation)
            => Resolved.GetPlacementCells(anchorCell, shape, orientation);

        public Vector2Int GetGrabOffset(Vector2Int anchorCell, Vector2Int grabbedCell,
            IPlacementShape shape, int orientation)
            => Resolved.GetGrabOffset(anchorCell, grabbedCell, shape, orientation);

        public bool TryResolveAnchorCell(Vector2Int hoveredCell, Vector2Int grabOffset,
            IPlacementShape shape, int orientation, out Vector2Int anchorCell)
            => Resolved.TryResolveAnchorCell(hoveredCell, grabOffset, shape, orientation, out anchorCell);

        public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
            IInventoryTopology sourceTopology, Vector2Int targetOrigin)
            => Resolved.ProjectRelativeCell(cell, sourceOrigin, sourceTopology, targetOrigin);
    }

    /// <summary>
    /// A lattice laid out as columns x rows and indexed row-major, so slot <c>i</c> is cell <c>i</c>.
    /// Derive from this rather than <see cref="PlacementTopologyBase"/> when the lattice has grid
    /// dimensions at all — layout components read them from here to draw the matching grid.
    /// </summary>
    [Serializable]
    public abstract class GridPlacementTopologyBase : PlacementTopologyBase
    {
        // Two plain fields rather than a serialized GridTopology, which would draw as a foldout of
        // its own and read as a separate object instead of two of the lattice's values. GridTopology
        // is still what the placement code passes around at runtime.
        [SerializeField, Min(1), Tooltip("Cells across. Slots are indexed row-major, so slot i is cell i.")]
        private int _columns = 1;

        [SerializeField, Min(1), Tooltip("Cells down.")]
        private int _rows = 1;

        protected GridPlacementTopologyBase()
        {
        }

        protected GridPlacementTopologyBase(GridTopology grid)
        {
            _columns = grid.Columns;
            _rows = grid.Rows;
        }

        public int Columns => Mathf.Max(1, _columns);
        public int Rows => Mathf.Max(1, _rows);

        /// <summary>The dimensions in the form the placement code passes around.</summary>
        public GridTopology Grid => new GridTopology(Columns, Rows);
    }

    /// <summary>
    /// Square cells turning in four 90-degree steps. The default, and what every inventory built
    /// before the lattice became authorable behaves as.
    /// </summary>
    [Serializable]
    public sealed class RectGridPlacementTopology : GridPlacementTopologyBase
    {
        [NonSerialized] private GridTopology _fingerprintGrid;
        [NonSerialized] private string _fingerprint;
        public RectGridPlacementTopology()
        {
        }

        public RectGridPlacementTopology(GridTopology grid)
            : base(grid)
        {
        }

        public RectGridPlacementTopology(int columns, int rows)
            : base(new GridTopology(columns, rows))
        {
        }

        public override string Fingerprint
        {
            get
            {
                var grid = Grid;
                if (_fingerprint == null || !_fingerprintGrid.Equals(grid))
                {
                    _fingerprintGrid = grid;
                    _fingerprint = grid.ToString();
                }
                return _fingerprint;
            }
        }

        protected override IInventoryTopology CreateTopology() => new RectGridTopology(Grid);
    }

    /// <summary>
    /// Hexagonal cells turning in six 60-degree steps, laid out in staggered lines.
    /// </summary>
    [Serializable]
    public sealed class HexGridPlacementTopology : GridPlacementTopologyBase
    {
        [NonSerialized] private GridTopology _fingerprintGrid;
        [NonSerialized] private HexOffsetLayout _fingerprintLayout;
        [NonSerialized] private string _fingerprint;
        [SerializeField, Tooltip("Which hex line is shifted by half a cell. Row layouts are pointy-top hexes, Column layouts are flat-top.")]
        private HexOffsetLayout _offsetLayout = HexOffsetLayout.OddRow;

        public HexGridPlacementTopology()
        {
        }

        public HexGridPlacementTopology(GridTopology grid, HexOffsetLayout offsetLayout = HexOffsetLayout.OddRow)
            : base(grid)
        {
            _offsetLayout = offsetLayout;
        }

        public HexGridPlacementTopology(int columns, int rows, HexOffsetLayout offsetLayout = HexOffsetLayout.OddRow)
            : this(new GridTopology(columns, rows), offsetLayout)
        {
        }

        /// <summary>Staggering of the grid. Layout components read it so a drawn grid matches the indexing.</summary>
        public HexOffsetLayout OffsetLayout
        {
            get => _offsetLayout;
            set => _offsetLayout = value;
        }

        public override string Fingerprint
        {
            get
            {
                var grid = Grid;
                if (_fingerprint == null || !_fingerprintGrid.Equals(grid) || _fingerprintLayout != _offsetLayout)
                {
                    _fingerprintGrid = grid;
                    _fingerprintLayout = _offsetLayout;
                    _fingerprint = $"Hex {grid} ({_offsetLayout})";
                }
                return _fingerprint;
            }
        }

        protected override IInventoryTopology CreateTopology() => new HexGridTopology(Grid, _offsetLayout);
    }
}
