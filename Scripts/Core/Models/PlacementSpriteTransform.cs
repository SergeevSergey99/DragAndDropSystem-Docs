using System;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// Per-edge insets, measured in cells, trimming the box an item's artwork is drawn into.
    ///
    /// By default that box is the bounding box of the covered slots, which is taken from the slots'
    /// outer edges. On a hex grid those edges sit well outside the hexes themselves — the corners of
    /// the box are empty — so artwork often reads better starting from, say, the middle of the
    /// leftmost cell. A left inset of <c>0.5</c> says exactly that.
    ///
    /// One cell is <c>1</c>, so a value carries over between inventories with different slot sizes.
    /// Positive trims inward, negative lets the artwork spill outside its cells. The insets are
    /// applied in the sprite's own unrotated frame, before any rotation, which is why they do not
    /// turn with the orientation the way a screen-space shift would have to.
    /// </summary>
    [Serializable]
    public struct PlacementSpriteInsets : IEquatable<PlacementSpriteInsets>
    {
        [SerializeField, Tooltip("Cells trimmed off the left edge. 0.5 starts at the middle of the leftmost cell.")]
        private float _left;

        [SerializeField, Tooltip("Cells trimmed off the right edge.")]
        private float _right;

        [SerializeField, Tooltip("Cells trimmed off the top edge.")]
        private float _top;

        [SerializeField, Tooltip("Cells trimmed off the bottom edge.")]
        private float _bottom;

        public PlacementSpriteInsets(float left, float right, float top, float bottom)
        {
            _left = left;
            _right = right;
            _top = top;
            _bottom = bottom;
        }

        public float Left => _left;
        public float Right => _right;
        public float Top => _top;
        public float Bottom => _bottom;

        public bool IsZero
            => _left == 0f && _right == 0f && _top == 0f && _bottom == 0f;

        /// <summary>How much narrower and shorter the artwork gets, in pixels.</summary>
        public Vector2 GetSizeReduction(Vector2 cellSize)
            => new Vector2((_left + _right) * cellSize.x, (_top + _bottom) * cellSize.y);

        /// <summary>
        /// How far the artwork's centre moves once the edges are trimmed, in pixels, for a space
        /// where Y points up. Trimming only one edge slides the artwork towards the opposite one.
        /// </summary>
        public Vector2 GetCenterShift(Vector2 cellSize)
            => new Vector2(
                (_left - _right) * 0.5f * cellSize.x,
                (_bottom - _top) * 0.5f * cellSize.y);

        public bool Equals(PlacementSpriteInsets other)
            => _left.Equals(other._left) && _right.Equals(other._right) &&
               _top.Equals(other._top) && _bottom.Equals(other._bottom);

        public override bool Equals(object obj) => obj is PlacementSpriteInsets other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = _left.GetHashCode();
                hash = (hash * 397) ^ _right.GetHashCode();
                hash = (hash * 397) ^ _top.GetHashCode();
                hash = (hash * 397) ^ _bottom.GetHashCode();
                return hash;
            }
        }

        public override string ToString() => $"L{_left} R{_right} T{_top} B{_bottom}";
    }

    /// <summary>
    /// How an item's artwork should be drawn for a placement: the angle to turn it by and the insets
    /// that trim the box it is drawn into. Presentation only — nothing here changes which cells an
    /// item covers.
    ///
    /// Grouped into a struct so another correction can be added later without changing the signature
    /// of every draw site.
    /// </summary>
    public readonly struct PlacementSpriteTransform : IEquatable<PlacementSpriteTransform>
    {
        public PlacementSpriteTransform(float angleDegrees, PlacementSpriteInsets insets = default)
        {
            AngleDegrees = angleDegrees;
            Insets = insets;
        }

        /// <summary>No rotation and no insets. Also what <c>default</c> gives.</summary>
        public static PlacementSpriteTransform None => default;

        public float AngleDegrees { get; }
        public PlacementSpriteInsets Insets { get; }

        public bool IsIdentity => Mathf.Approximately(AngleDegrees, 0f) && Insets.IsZero;

        /// <summary>
        /// Turns an offset authored in the sprite's local, unrotated frame into the parent/UI frame.
        /// Insets use this for their asymmetric centre shift so the shift follows the artwork when
        /// the artwork is rotated.
        /// </summary>
        public Vector2 TransformLocalOffset(Vector2 localOffset)
        {
            float radians = AngleDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(radians);
            float sine = Mathf.Sin(radians);
            return new Vector2(
                cosine * localOffset.x - sine * localOffset.y,
                sine * localOffset.x + cosine * localOffset.y);
        }

        /// <summary>
        /// Resolves the unrotated rectangle whose axis-aligned bounds after applying this transform's
        /// angle are <paramref name="rotatedBoundsSize"/>. Unlike footprint cell-count ratios, this
        /// works for staggered hex layouts and arbitrary topology-defined angles because it operates
        /// entirely in the UI's screen space.
        /// </summary>
        public bool TryGetUnrotatedSize(Vector2 rotatedBoundsSize, out Vector2 unrotatedSize)
        {
            float radians = AngleDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Abs(Mathf.Cos(radians));
            float sine = Mathf.Abs(Mathf.Sin(radians));
            float determinant = cosine * cosine - sine * sine;

            if (Mathf.Abs(determinant) <= 0.0001f)
            {
                unrotatedSize = rotatedBoundsSize;
                return false;
            }

            float width =
                (cosine * rotatedBoundsSize.x - sine * rotatedBoundsSize.y) / determinant;
            float height =
                (cosine * rotatedBoundsSize.y - sine * rotatedBoundsSize.x) / determinant;

            if (width <= 0f || height <= 0f ||
                float.IsNaN(width) || float.IsNaN(height) ||
                float.IsInfinity(width) || float.IsInfinity(height))
            {
                unrotatedSize = rotatedBoundsSize;
                return false;
            }

            unrotatedSize = new Vector2(width, height);
            return true;
        }

        /// <summary>
        /// Adds a correction authored for the item. Angles add up; insets pass through because they
        /// are already expressed in the artwork's own unrotated frame.
        /// </summary>
        public PlacementSpriteTransform Combine(PlacementSpriteTransform correction)
            => new PlacementSpriteTransform(
                AngleDegrees + correction.AngleDegrees,
                correction.Insets);

        public bool Equals(PlacementSpriteTransform other)
            => Mathf.Approximately(AngleDegrees, other.AngleDegrees) && Insets.Equals(other.Insets);

        public override bool Equals(object obj) => obj is PlacementSpriteTransform other && Equals(other);
        public override int GetHashCode() => (AngleDegrees.GetHashCode() * 397) ^ Insets.GetHashCode();
        public override string ToString() => $"{AngleDegrees}deg [{Insets}]";
    }
}
