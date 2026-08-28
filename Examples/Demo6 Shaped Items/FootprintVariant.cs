using System;
using UDND.Core;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// What an item knows about one lattice: the cells it covers there, and how its artwork has to
    /// be corrected to sit on them.
    ///
    /// Items keep these in a list rather than in a block of fields per cell shape, so supporting one
    /// more lattice means adding one more variant type — never another field on every item asset.
    /// An item that has nothing special to say about a lattice simply has no variant for it, and the
    /// topology derives its cells from the rectangular footprint.
    /// </summary>
    [Serializable]
    public abstract class FootprintVariantBase : IPlacementSpriteTransformSource
    {
        /// <summary>
        /// Lattice this describes, matching that topology's
        /// <see cref="IInventoryTopology.ShapeVariantKey"/>.
        /// </summary>
        public abstract string VariantKey { get; }

        /// <summary>
        /// Cells covered on that lattice, or null to let the topology derive them from the item's
        /// rectangular footprint. Returning null is the normal case for a variant that exists only
        /// to carry an artwork correction.
        /// </summary>
        public abstract IPlacementShape CreateShape();

        /// <summary>
        /// Artwork correction for that lattice. Read on every draw, so editing an item shows up
        /// immediately — including on items already placed. Presentation only.
        /// </summary>
        public abstract PlacementSpriteTransform SpriteTransform { get; }
    }
}
