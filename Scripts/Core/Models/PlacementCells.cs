using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// Absolute cells of one projected footprint. A view over cached offsets and an origin avoids
    /// allocating a translated array for each probe. Use origin zero for an absolute cell list.
    /// The supplied list must remain unchanged while the projection is being consumed.
    /// </summary>
    public readonly struct PlacementCells : IReadOnlyList<Vector2Int>
    {
        private readonly Vector2Int _origin;
        private readonly IReadOnlyList<Vector2Int> _offsets;

        public PlacementCells(Vector2Int origin, IReadOnlyList<Vector2Int> offsets)
        {
            _origin = origin;
            _offsets = offsets;
        }

        public int Count => _offsets?.Count ?? 0;
        public Vector2Int this[int index] => _origin + _offsets[index];

        public IEnumerator<Vector2Int> GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
                yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
