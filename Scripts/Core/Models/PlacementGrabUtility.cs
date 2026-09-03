using UnityEngine;

namespace UDND.Core
{
    /// <summary>Default occupied-cell correspondence for cross-topology drag anchoring.</summary>
    public static class PlacementGrabUtility
    {
        public static Vector2Int Project(Vector2Int offset, IPlacementShape sourceShape,
            int sourceOrientation, IInventoryTopology sourceTopology,
            IPlacementShape targetShape, int targetOrientation, IInventoryTopology targetTopology)
        {
            var targetOffsets = targetTopology.GetPlacementOffsets(targetShape, 0);
            if (targetOffsets == null || targetOffsets.Count == 0)
            {
                // An orientation-locked footprint may have no orientation zero.
                var oriented = targetTopology.GetPlacementOffsets(targetShape, targetOrientation);
                return oriented != null && oriented.Count > 0 ? oriented[0] : Vector2Int.zero;
            }

            var sourceOffsets = sourceTopology?.GetPlacementOffsets(sourceShape, 0);
            var sourceOffset = sourceTopology != null
                ? sourceTopology.RotateOffset(offset, sourceShape, sourceOrientation, 0)
                : offset;
            int sourceIndex = 0;
            if (sourceOffsets != null)
            {
                for (int i = 0; i < sourceOffsets.Count; i++)
                {
                    if (sourceOffsets[i] != sourceOffset)
                        continue;
                    sourceIndex = i;
                    break;
                }
            }

            // Never reinterpret Cartesian numbers as axial coordinates. Pair canonical occupied
            // cells instead. Equal-sized footprints map bijectively, so round trips retain the
            // grab. Different variants use the relative occupied-cell ordinal as a deterministic
            // fallback; topologies needing a semantic mapping can override ProjectGrabOffset.
            int targetIndex = sourceOffsets != null && sourceOffsets.Count > 1
                ? Mathf.RoundToInt(sourceIndex * (targetOffsets.Count - 1f) / (sourceOffsets.Count - 1))
                : 0;
            return targetTopology.RotateOffset(targetOffsets[targetIndex], targetShape, 0, targetOrientation);
        }
    }
}
