using System;
using UnityEngine;

namespace UDND.Core
{
    /// <summary>
    /// Per-edge padding, measured in cells, trimming the box an item's artwork is drawn into.
    ///
    /// By default that box is the bounding box of the covered slots, which is taken from the slots'
    /// outer edges. On a hex grid those edges sit well outside the hexes themselves — the corners of
    /// the box are empty — so artwork often reads better starting from, say, the middle of the
    /// leftmost cell. A left padding of <c>0.5</c> says exactly that.
    ///
    /// One cell is <c>1</c>, so a value carries over between inventories with different slot sizes.
    /// Positive trims inward, negative lets the artwork spill outside its cells. The values are
    /// applied in the sprite's own unrotated frame, before any rotation, which is why they do not
    /// turn with the orientation the way a screen-space shift would have to.
    /// </summary>
    [Serializable]
    public struct PlacementSpritePadding : IEquatable<PlacementSpritePadding>
    {
        // Stored as two Vector2 pairs rather than four floats so Unity's own Vector2 field draws
        // them: two compact rows, and — unlike a hand-drawn multi-float row — with prefab override
        // highlighting, right-click revert, multi-object editing and third-party inspectors all
        // working, because every value is still an ordinary serialized property.
        [SerializeField, Tooltip("Cells trimmed off the left (X) and right (Y) edges. 0.5 on the left starts the artwork at the middle of the leftmost cell.")]
        private Vector2 _horizontal;

        [SerializeField, Tooltip("Cells trimmed off the top (X) and bottom (Y) edges.")]
        private Vector2 _vertical;

        public PlacementSpritePadding(float left, float right, float top, float bottom)
        {
            _horizontal = new Vector2(left, right);
            _vertical = new Vector2(top, bottom);
        }

        public PlacementSpritePadding(Vector2 horizontal, Vector2 vertical)
        {
            _horizontal = horizontal;
            _vertical = vertical;
        }

        /// <summary>Trim off the left (X) and right (Y) edges, in cells.</summary>
        public Vector2 Horizontal => _horizontal;

        /// <summary>Trim off the top (X) and bottom (Y) edges, in cells.</summary>
        public Vector2 Vertical => _vertical;

        public float Left => _horizontal.x;
        public float Right => _horizontal.y;
        public float Top => _vertical.x;
        public float Bottom => _vertical.y;

        public bool IsZero
            => _horizontal == Vector2.zero && _vertical == Vector2.zero;

        /// <summary>How much narrower and shorter the artwork gets, in pixels.</summary>
        public Vector2 GetSizeReduction(Vector2 cellSize)
            => new Vector2((Left + Right) * cellSize.x, (Top + Bottom) * cellSize.y);

        /// <summary>
        /// How far the artwork's centre moves once the edges are trimmed, in pixels, for a space
        /// where Y points up. Trimming only one edge slides the artwork towards the opposite one.
        /// </summary>
        public Vector2 GetCenterShift(Vector2 cellSize)
            => new Vector2(
                (Left - Right) * 0.5f * cellSize.x,
                (Bottom - Top) * 0.5f * cellSize.y);

        public bool Equals(PlacementSpritePadding other)
            => _horizontal.Equals(other._horizontal) && _vertical.Equals(other._vertical);

        public override bool Equals(object obj) => obj is PlacementSpritePadding other && Equals(other);

        public override int GetHashCode()
            => (_horizontal.GetHashCode() * 397) ^ _vertical.GetHashCode();

        public override string ToString() => $"L{Left} R{Right} T{Top} B{Bottom}";
    }

    /// <summary>
    /// Something that can hand out artwork corrections on demand — an item asset, typically.
    ///
    /// A shape holding one of these reads the corrections every time they are drawn instead of
    /// snapshotting them when the shape was built, so editing an item updates what is already on
    /// screen without rebuilding anything. Corrections are presentation only, which is what makes
    /// re-reading them safe; the footprint stays snapshotted because changing which cells an item
    /// covers has to go through placement, not through drawing.
    /// </summary>
    public interface IPlacementSpriteTransformSource
    {
        PlacementSpriteTransform SpriteTransform { get; }
    }

    /// <summary>
    /// How an item's artwork should be drawn for a placement: the angle to turn it by and the padding
    /// that trims the box it is drawn into. Presentation only — nothing here changes which cells an
    /// item covers.
    ///
    /// Grouped into a struct so another correction can be added later without changing the signature
    /// of every draw site.
    /// </summary>
    public readonly struct PlacementSpriteTransform : IEquatable<PlacementSpriteTransform>
    {
        public PlacementSpriteTransform(float angleDegrees, PlacementSpritePadding padding = default)
        {
            AngleDegrees = angleDegrees;
            Padding = padding;
        }

        /// <summary>No rotation and no padding. Also what <c>default</c> gives.</summary>
        public static PlacementSpriteTransform None => default;

        public float AngleDegrees { get; }
        public PlacementSpritePadding Padding { get; }

        public bool IsIdentity => Mathf.Approximately(AngleDegrees, 0f) && Padding.IsZero;

        /// <summary>
        /// Turns an offset authored in the sprite's local, unrotated frame into the parent/UI frame.
        /// Padding uses this for its asymmetric centre shift so the shift follows the artwork when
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
        /// Adds a correction authored for the item. Angles add up; padding passes through because it is
        /// already expressed in the artwork's own unrotated frame.
        /// </summary>
        public PlacementSpriteTransform Combine(PlacementSpriteTransform correction)
            => new PlacementSpriteTransform(
                AngleDegrees + correction.AngleDegrees,
                correction.Padding);

        public bool Equals(PlacementSpriteTransform other)
            => Mathf.Approximately(AngleDegrees, other.AngleDegrees) && Padding.Equals(other.Padding);

        public override bool Equals(object obj) => obj is PlacementSpriteTransform other && Equals(other);
        public override int GetHashCode() => (AngleDegrees.GetHashCode() * 397) ^ Padding.GetHashCode();
        public override string ToString() => $"{AngleDegrees}deg [{Padding}]";
    }
}
